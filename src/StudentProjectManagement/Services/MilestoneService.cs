using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Milestones;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;

namespace StudentProjectManagement.Services;

public sealed class MilestoneService : IMilestoneService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly TimeProvider _timeProvider;
    private readonly INotificationService? _notificationService;

    public MilestoneService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        TimeProvider timeProvider,
        INotificationService? notificationService = null)
    {
        _context = context;
        _currentUserService = currentUserService;
        _timeProvider = timeProvider;
        _notificationService = notificationService;
    }

    private bool IsStudent => string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);
    private bool IsLecturer => string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase);
    private Guid UserId => _currentUserService.UserId ?? throw new UnauthorizedAccessException("Authenticated user is required.");

    public async Task<IReadOnlyCollection<MilestoneDto>> GetMilestonesAsync(
        Guid? topicId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Milestones
            .Include(m => m.Topic)
            .AsNoTracking()
            .AsQueryable();

        if (topicId.HasValue)
        {
            var topic = await _context.Topics.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == topicId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"Topic with ID '{topicId.Value}' was not found.");
            await EnsureCanViewAsync(topic, cancellationToken);
            query = query.Where(m => m.TopicId == topicId.Value);
        }
        else if (IsStudent)
        {
            query = query.Where(m => _context.TopicRegistrations.Any(r =>
                r.TopicId == m.TopicId && r.Status == RegistrationStatus.Approved &&
                (r.StudentId == UserId || (r.GroupId != null && _context.GroupMembers.Any(gm =>
                    gm.GroupId == r.GroupId && gm.StudentId == UserId)))));
        }
        else if (IsLecturer)
        {
            query = query.Where(m => m.Topic != null && m.Topic.SupervisorId == UserId);
        }
        else
        {
            throw new UnauthorizedAccessException("Only an approved project member or assigned Supervisor may view project milestones.");
        }

        var items = await query
            .OrderBy(m => m.Deadline)
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow();
        return items.Select(m => MapToDto(m, now)).ToList();
    }

    public async Task<MilestoneDto> GetMilestoneByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (milestone is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
        }

        await EnsureCanViewAsync(milestone.Topic!, cancellationToken);
        return MapToDto(milestone, _timeProvider.GetUtcNow());
    }

    public async Task<MilestoneDto> CreateMilestoneAsync(
        CreateMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Type))
        {
            throw new ArgumentException("Type must be Proposal (1), Midterm (2) or Final (3).");
        }

        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == request.TopicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{request.TopicId}' was not found.");
        }

        await EnsureCanManageAsync(topic, cancellationToken);

        var now = _timeProvider.GetUtcNow();
        if (request.Deadline <= now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        var duplicated = await _context.Milestones
            .AnyAsync(m => m.TopicId == request.TopicId && m.Type == request.Type, cancellationToken);

        if (duplicated)
        {
            throw new InvalidOperationException($"This topic already has a {request.Type} milestone.");
        }

        var milestone = new Milestone
        {
            TopicId = topic.Id,
            Topic = topic,
            Type = request.Type,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Deadline = request.Deadline.ToUniversalTime()
        };

        _context.Milestones.Add(milestone);
        AddHistory(milestone.Id, "MilestoneCreated", null, $"{milestone.Title}|{milestone.Description}|{milestone.Deadline:O}");
        if (_notificationService is not null)
        {
            var studentIds = await GetTopicStudentIdsAsync(topic.Id, cancellationToken);
            _notificationService.QueueForUsers(
                studentIds,
                "New milestone created",
                $"A new milestone, '{milestone.Title}', has been created for your project.",
                "Milestone",
                "/student/milestones",
                "Milestone",
                milestone.Id);
        }
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(milestone, now);
    }

    public async Task<MilestoneDto> UpdateMilestoneAsync(
        Guid id,
        UpdateMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .Include(m => m.Tasks)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (milestone is null || milestone.Topic is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
        }

        await EnsureCanManageAsync(milestone.Topic, cancellationToken);

        var currentLastModifiedAt = milestone.UpdatedAt ?? milestone.CreatedAt;
        if (request.LastModifiedAt != currentLastModifiedAt)
            throw new InvalidOperationException("This milestone was changed by another user. Reload it before saving your changes.");
        _context.Entry(milestone).Property(x => x.UpdatedAt).OriginalValue = milestone.UpdatedAt;

        var now = _timeProvider.GetUtcNow();
        if (request.Deadline <= now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        var previous = $"{milestone.Title}|{milestone.Description}|{milestone.Deadline:O}";
        milestone.Title = request.Title.Trim();
        milestone.Description = request.Description?.Trim();
        milestone.Deadline = request.Deadline.ToUniversalTime();
        var updated = $"{milestone.Title}|{milestone.Description}|{milestone.Deadline:O}";
        var hasChanged = !string.Equals(previous, updated, StringComparison.Ordinal);
        if (hasChanged)
        {
            AddHistory(milestone.Id, "MilestoneUpdated", previous, updated);
            if (_notificationService is not null)
            {
                var studentIds = await GetTopicStudentIdsAsync(milestone.TopicId, cancellationToken);
                _notificationService.QueueForUsers(
                    studentIds,
                    "Milestone updated",
                    $"The milestone, '{milestone.Title}', has been updated. Check its latest details and deadline.",
                    "Milestone",
                    "/student/milestones",
                    "Milestone",
                    milestone.Id);
            }
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("This milestone was changed by another user. Reload it before saving your changes.");
        }

        return MapToDto(milestone, now);
    }

    public async Task DeleteMilestoneAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .Include(m => m.Tasks)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (milestone is null || milestone.Topic is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
        }

        await EnsureCanManageAsync(milestone.Topic, cancellationToken);

        var hasSubmissions = await _context.Submissions
            .AnyAsync(s => s.MilestoneId == id, cancellationToken);

        if (hasSubmissions)
        {
            throw new InvalidOperationException("Cannot delete milestone because students have already submitted work.");
        }

        if (milestone.Tasks.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete milestone while tasks are attached. Remove or reassign its tasks first.");
        }

        AddHistory(milestone.Id, "MilestoneDeleted", $"{milestone.Title}|{milestone.Deadline:O}", "SoftDeleted");
        _context.Milestones.Remove(milestone); // DbContext chuyển thành xóa mềm; history vẫn được lưu.
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<TopicProgressDto> GetTopicProgressAsync(
        Guid topicId,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");
        }

        var currentUserId = _currentUserService.UserId;
        var approvedRegistrations = await _context.TopicRegistrations
            .AsNoTracking()
            .Where(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved)
            .Select(r => new { r.StudentId, r.GroupId })
            .ToListAsync(cancellationToken);

        var studentIds = new HashSet<Guid>();
        foreach (var registration in approvedRegistrations)
        {
            if (registration.GroupId.HasValue)
            {
                var groupStudentIds = await _context.GroupMembers.AsNoTracking()
                    .Where(m => m.GroupId == registration.GroupId.Value)
                    .Select(m => m.StudentId).ToListAsync(cancellationToken);
                foreach (var id in groupStudentIds) studentIds.Add(id);
                if (groupStudentIds.Count == 0) studentIds.Add(registration.StudentId);
            }
            else
            {
                studentIds.Add(registration.StudentId);
            }
        }

        if (IsStudent)
        {
            if (!currentUserId.HasValue || !studentIds.Contains(currentUserId.Value))
                throw new UnauthorizedAccessException("You are not an approved member of this topic.");
            // Personal milestone/submission details are visible only to the requesting student.
            studentIds.Clear();
            studentIds.Add(currentUserId.Value);
        }
        else
        {
            await EnsureCanManageAsync(topic, cancellationToken);
        }

        var students = await _context.Users.AsNoTracking()
            .Where(u => studentIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName })
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        var milestones = await _context.Milestones
            .AsNoTracking()
            .Where(m => m.TopicId == topicId)
            .OrderBy(m => m.Deadline)
            .ToListAsync(cancellationToken);

        var milestoneIds = milestones.Select(m => m.Id).ToList();
        var studentIdList = studentIds.ToList();

        var submissions = await _context.Submissions
            .AsNoTracking()
            .Where(s => milestoneIds.Contains(s.MilestoneId) && studentIdList.Contains(s.StudentId))
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow();

        var studentProgress = students.Select(student =>
        {
            var items = milestones.Select(m =>
            {
                var submission = submissions.FirstOrDefault(s =>
                    s.MilestoneId == m.Id && s.StudentId == student.Id);

                return new MilestoneProgressItemDto
                {
                    MilestoneId = m.Id,
                    Type = m.Type,
                    Title = m.Title,
                    Deadline = m.Deadline,
                    IsOverdue = now > m.Deadline && m.Status != MilestoneProgressStatus.Completed,
                    Status = submission is null ? "NotSubmitted" : submission.Status.ToString(),
                    SubmissionId = submission?.Id
                };
            }).ToList();

            var approved = items.Count(i => i.Status == nameof(SubmissionStatus.Approved));
            var percent = milestones.Count == 0
                ? 0
                : Math.Round(100.0 * approved / milestones.Count, 1);

            return new StudentProgressDto
            {
                StudentId = student.Id,
                StudentName = student.FullName,
                ApprovedCount = approved,
                CompletionPercent = percent,
                Milestones = items
            };
        }).ToList();

        return new TopicProgressDto
        {
            TopicId = topic.Id,
            TopicTitle = topic.Title,
            TotalMilestones = milestones.Count,
            Students = studentProgress
        };
    }

    private async Task EnsureCanViewAsync(Topic topic, CancellationToken cancellationToken)
    {
        if (IsLecturer)
        {
            if (topic.SupervisorId == UserId)
                return;

            throw new UnauthorizedAccessException("You are not the assigned Supervisor of this project.");
        }

        if (IsStudent)
        {
            var isApprovedMember = await _context.TopicRegistrations.AnyAsync(r =>
                r.TopicId == topic.Id && r.Status == RegistrationStatus.Approved &&
                (r.StudentId == UserId || (r.GroupId != null && _context.GroupMembers.Any(gm =>
                    gm.GroupId == r.GroupId && gm.StudentId == UserId))), cancellationToken);
            if (isApprovedMember)
                return;

            throw new UnauthorizedAccessException("You are not an approved member of this project.");
        }

        throw new UnauthorizedAccessException("Only an approved project member or assigned Supervisor may view milestones.");
    }

    private async Task EnsureCanManageAsync(Topic topic, CancellationToken cancellationToken)
    {
        if (IsLecturer && topic.SupervisorId == UserId)
            return;

        if (IsStudent && await _context.StudentGroups.AnyAsync(g => g.LeaderId == UserId &&
            g.TopicRegistrations.Any(r => r.TopicId == topic.Id && r.Status == RegistrationStatus.Approved), cancellationToken))
            return;

        throw new UnauthorizedAccessException("Only the assigned Supervisor or Group Leader may manage milestones.");
    }

    private async Task<IReadOnlyCollection<Guid>> GetTopicStudentIdsAsync(
        Guid topicId,
        CancellationToken cancellationToken)
    {
        var registrations = await _context.TopicRegistrations.AsNoTracking()
            .Where(registration => registration.TopicId == topicId && registration.Status == RegistrationStatus.Approved)
            .Select(registration => new { registration.StudentId, registration.GroupId })
            .ToListAsync(cancellationToken);

        var studentIds = new HashSet<Guid>();
        foreach (var registration in registrations)
        {
            if (registration.GroupId is Guid groupId)
            {
                var memberIds = await _context.GroupMembers.AsNoTracking()
                    .Where(member => member.GroupId == groupId)
                    .Select(member => member.StudentId)
                    .ToListAsync(cancellationToken);
                foreach (var memberId in memberIds)
                    studentIds.Add(memberId);
            }
            else
            {
                studentIds.Add(registration.StudentId);
            }
        }

        return studentIds.ToList();
    }

    private void AddHistory(Guid milestoneId, string action, string? previous, string? updated)
    {
        _context.ProgressHistories.Add(new ProgressHistory
        {
            MilestoneId = milestoneId,
            ActorId = UserId,
            Action = action,
            PreviousValue = previous,
            NewValue = updated
        });
    }

    private static MilestoneDto MapToDto(Milestone milestone, DateTimeOffset now)
    {
        return new MilestoneDto
        {
            Id = milestone.Id,
            TopicId = milestone.TopicId,
            TopicTitle = milestone.Topic?.Title ?? string.Empty,
            Type = milestone.Type,
            Title = milestone.Title,
            Description = milestone.Description,
            Deadline = milestone.Deadline,
            Status = milestone.Status,
            IsOverdue = now > milestone.Deadline && milestone.Status != MilestoneProgressStatus.Completed,
            CreatedAt = milestone.CreatedAt,
            UpdatedAt = milestone.UpdatedAt,
            LastModifiedAt = milestone.UpdatedAt ?? milestone.CreatedAt
        };
    }
}
