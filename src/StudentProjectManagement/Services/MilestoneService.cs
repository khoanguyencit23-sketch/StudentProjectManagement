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

    public MilestoneService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        TimeProvider timeProvider)
    {
        _context = context;
        _currentUserService = currentUserService;
        _timeProvider = timeProvider;
    }

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);

    private bool IsStudent => string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);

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
            query = query.Where(m => m.TopicId == topicId.Value);
        }

        if (IsAdmin)
        {
            // Admin may inspect all project milestones.
        }
        else if (IsStudent)
        {
            var userId = _currentUserService.UserId;
            var approvedTopicIds = _context.TopicRegistrations
                .Where(r => r.StudentId == userId && r.Status == RegistrationStatus.Approved)
                .Select(r => r.TopicId);
            query = query.Where(m => approvedTopicIds.Contains(m.TopicId));
        }
        else if (string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase))
        {
            var userId = _currentUserService.UserId;
            query = query.Where(m => m.Topic != null && m.Topic.SupervisorId == userId);
        }
        else
        {
            throw new UnauthorizedAccessException("You are not allowed to view project milestones.");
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

        if (!IsAdmin && milestone.Topic is not null)
        {
            if (IsStudent)
            {
                var isApprovedMember = await _context.TopicRegistrations.AnyAsync(r =>
                    r.TopicId == milestone.TopicId && r.StudentId == _currentUserService.UserId &&
                    r.Status == RegistrationStatus.Approved, cancellationToken);
                if (!isApprovedMember) throw new UnauthorizedAccessException("You are not an approved member of this project.");
            }
            else
            {
                EnsureCanManage(milestone.Topic);
            }
        }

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

        EnsureCanManage(topic);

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
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (milestone is null || milestone.Topic is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
        }

        EnsureCanManage(milestone.Topic);

        var now = _timeProvider.GetUtcNow();
        if (request.Deadline <= now)
        {
            throw new ArgumentException("Deadline must be in the future.");
        }

        milestone.Title = request.Title.Trim();
        milestone.Description = request.Description?.Trim();
        milestone.Deadline = request.Deadline.ToUniversalTime();

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(milestone, now);
    }

    public async Task DeleteMilestoneAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

        if (milestone is null || milestone.Topic is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{id}' was not found.");
        }

        EnsureCanManage(milestone.Topic);

        var hasSubmissions = await _context.Submissions
            .AnyAsync(s => s.MilestoneId == id, cancellationToken);

        if (hasSubmissions)
        {
            throw new InvalidOperationException("Cannot delete milestone because students have already submitted work.");
        }

        _context.Milestones.Remove(milestone); // DbContext chuyển thành xóa mềm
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

        var registrations = await _context.TopicRegistrations
            .Include(r => r.Student)
            .AsNoTracking()
            .Where(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved)
            .ToListAsync(cancellationToken);

        if (IsStudent)
        {
            // Sinh viên chỉ xem tiến độ của chính mình trong đề tài mình đã được duyệt.
            registrations = registrations.Where(r => r.StudentId == currentUserId).ToList();
            if (registrations.Count == 0)
            {
                throw new UnauthorizedAccessException("You are not an approved member of this topic.");
            }
        }
        else
        {
            EnsureCanManage(topic);
        }

        var milestones = await _context.Milestones
            .AsNoTracking()
            .Where(m => m.TopicId == topicId)
            .OrderBy(m => m.Deadline)
            .ToListAsync(cancellationToken);

        var milestoneIds = milestones.Select(m => m.Id).ToList();
        var studentIds = registrations.Select(r => r.StudentId).ToList();

        var submissions = await _context.Submissions
            .AsNoTracking()
            .Where(s => milestoneIds.Contains(s.MilestoneId) && studentIds.Contains(s.StudentId))
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow();

        var students = registrations.Select(registration =>
        {
            var items = milestones.Select(m =>
            {
                var submission = submissions.FirstOrDefault(s =>
                    s.MilestoneId == m.Id && s.StudentId == registration.StudentId);

                return new MilestoneProgressItemDto
                {
                    MilestoneId = m.Id,
                    Type = m.Type,
                    Title = m.Title,
                    Deadline = m.Deadline,
                    IsOverdue = now > m.Deadline,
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
                StudentId = registration.StudentId,
                StudentName = registration.Student?.FullName ?? string.Empty,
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
            Students = students
        };
    }

    private void EnsureCanManage(Topic topic)
    {
        if (IsAdmin || topic.SupervisorId == _currentUserService.UserId)
        {
            return;
        }

        throw new UnauthorizedAccessException("Only the topic supervisor or an administrator can manage milestones of this topic.");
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
            IsOverdue = now > milestone.Deadline,
            CreatedAt = milestone.CreatedAt,
            UpdatedAt = milestone.UpdatedAt
        };
    }
}
