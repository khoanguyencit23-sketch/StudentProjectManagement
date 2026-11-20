using Microsoft.EntityFrameworkCore;
using System.Text.Json;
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
    private readonly IEmailSender? _emailSender;
    private readonly ILogger<MilestoneService>? _logger;

    public MilestoneService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        TimeProvider timeProvider,
        IEmailSender? emailSender = null,
        ILogger<MilestoneService>? logger = null)
    {
        _context = context;
        _currentUserService = currentUserService;
        _timeProvider = timeProvider;
        _emailSender = emailSender;
        _logger = logger;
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
            .Include(m => m.Tasks)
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

        var oldDeadline = milestone.Deadline;
        var newDeadline = request.Deadline.ToUniversalTime();
        var oldTitle = milestone.Title;

        milestone.Title = request.Title.Trim();
        milestone.Description = request.Description?.Trim();
        milestone.Deadline = newDeadline;

        if (oldDeadline != newDeadline)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = _currentUserService.UserId,
                Action = "MILESTONE_DEADLINE_CHANGED",
                EntityName = "Milestone",
                EntityId = milestone.Id,
                BeforeData = JsonSerializer.Serialize(new { Deadline = oldDeadline }),
                AfterData = JsonSerializer.Serialize(new { Deadline = newDeadline })
            });
        }

        // Task deadlines are intentionally left unchanged (EX-PRO-06).
        await _context.SaveChangesAsync(cancellationToken);

        if (oldDeadline != newDeadline)
            await NotifyApprovedStudentsOfDeadlineChangeAsync(milestone, oldDeadline, cancellationToken);

        return MapToDto(milestone, now);
    }

    private async Task NotifyApprovedStudentsOfDeadlineChangeAsync(
        Milestone milestone,
        DateTimeOffset oldDeadline,
        CancellationToken cancellationToken)
    {
        if (_emailSender is null || milestone.Topic is null)
            return;

        var recipients = await _context.TopicRegistrations
            .Where(r => r.TopicId == milestone.TopicId &&
                        r.Status == RegistrationStatus.Approved &&
                        r.Student != null)
            .Select(r => r.Student!.Email)
            .Distinct()
            .ToListAsync(cancellationToken);

        var subject = $"Project milestone deadline changed: {milestone.Title}";
        var body =
            $"The deadline for milestone '{milestone.Title}' has changed.\n" +
            $"Previous deadline: {oldDeadline:yyyy-MM-dd HH:mm} UTC\n" +
            $"New deadline: {milestone.Deadline:yyyy-MM-dd HH:mm} UTC\n\n" +
            "Task deadlines inside this milestone have not been changed automatically.";

        foreach (var recipient in recipients)
        {
            try
            {
                await _emailSender.SendEmailAsync(recipient, subject, body, cancellationToken);
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(exception,
                    "Milestone deadline notification could not be delivered for milestone {MilestoneId}.",
                    milestone.Id);
            }
        }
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

        if (milestone.Tasks.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete milestone while tasks are attached. Remove or reassign its tasks first.");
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
            IsOverdue = now > milestone.Deadline,
            CreatedAt = milestone.CreatedAt,
            UpdatedAt = milestone.UpdatedAt
        };
    }
}
