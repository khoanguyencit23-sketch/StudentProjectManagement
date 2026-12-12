using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Validation;
using StudentProjectManagement.DTOs.Milestones;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;

namespace StudentProjectManagement.Services;

public sealed class SubmissionService : ISubmissionService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly TimeProvider _timeProvider;
    private readonly INotificationService? _notificationService;

    public SubmissionService(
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

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);

    private bool IsStudent => string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Quy tắc: (1) chỉ nộp URL http/https, (2) không nộp sau deadline,
    /// (3) chỉ sinh viên đã được duyệt vào đề tài, (4) bài đã Approved thì khóa.
    /// Nộp lại (Pending/Rejected) ghi đè bài cũ và đưa trạng thái về Pending.
    /// </summary>
    public async Task<SubmissionDto> SubmitAsync(
        SubmitMilestoneRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid studentId)
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        if (!SubmissionUrlRules.IsValid(request.SubmissionUrl))
        {
            throw new ArgumentException("SubmissionUrl must be a valid http or https URL (links only, no file upload).");
        }

        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .FirstOrDefaultAsync(m => m.Id == request.MilestoneId, cancellationToken);

        if (milestone is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{request.MilestoneId}' was not found.");
        }

        var now = _timeProvider.GetUtcNow();
        if (now > milestone.Deadline)
        {
            throw new ArgumentException("The milestone deadline has passed. Submissions are no longer accepted.");
        }

        var isApprovedMember = await _context.TopicRegistrations.AnyAsync(
            r => r.TopicId == milestone.TopicId
                 && r.StudentId == studentId
                 && r.Status == RegistrationStatus.Approved,
            cancellationToken);

        if (!isApprovedMember)
        {
            throw new UnauthorizedAccessException("You are not an approved member of the topic that owns this milestone.");
        }

        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.MilestoneId == milestone.Id && s.StudentId == studentId, cancellationToken);

        if (submission is null)
        {
            submission = new Submission
            {
                MilestoneId = milestone.Id,
                StudentId = studentId
            };
            _context.Submissions.Add(submission);
        }
        else if (submission.Status == SubmissionStatus.Approved)
        {
            throw new InvalidOperationException("This submission has already been approved and can no longer be changed.");
        }

        submission.SubmissionUrl = request.SubmissionUrl.Trim();
        submission.Note = request.Note?.Trim();
        submission.SubmittedAt = now;
        submission.Status = SubmissionStatus.Pending;
        submission.ReviewNotes = null;
        submission.ReviewedBy = null;
        submission.ReviewedAt = null;

        await _context.SaveChangesAsync(cancellationToken);

        submission.Milestone = milestone;
        await _context.Entry(submission)
            .Reference(s => s.Student)
            .LoadAsync(cancellationToken);

        return MapToDto(submission);
    }

    public async Task<IReadOnlyCollection<SubmissionDto>> GetSubmissionsAsync(
        Guid milestoneId,
        CancellationToken cancellationToken = default)
    {
        var milestone = await _context.Milestones
            .Include(m => m.Topic)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);

        if (milestone is null || milestone.Topic is null)
        {
            throw new KeyNotFoundException($"Milestone with ID '{milestoneId}' was not found.");
        }

        var currentUserId = _currentUserService.UserId;

        var query = _context.Submissions
            .Include(s => s.Milestone)
            .Include(s => s.Student)
            .AsNoTracking()
            .Where(s => s.MilestoneId == milestoneId);

        if (IsStudent)
        {
            query = query.Where(s => s.StudentId == currentUserId);
        }
        else if (!IsAdmin && milestone.Topic.SupervisorId != currentUserId)
        {
            throw new UnauthorizedAccessException("You do not have permission to view submissions of this milestone.");
        }

        var items = await query
            .OrderBy(s => s.SubmittedAt)
            .ToListAsync(cancellationToken);

        return items.Select(MapToDto).ToList();
    }

    public async Task<SubmissionDto> GetSubmissionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var submission = await LoadSubmissionAsync(id, track: false, cancellationToken);

        var currentUserId = _currentUserService.UserId;
        var allowed = IsAdmin
                      || (IsStudent && submission.StudentId == currentUserId)
                      || (!IsStudent && submission.Milestone?.Topic?.SupervisorId == currentUserId);

        if (!allowed)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this submission.");
        }

        return MapToDto(submission);
    }

    /// <summary>Giảng viên hướng dẫn (hoặc Admin) xác nhận hoặc từ chối bài nộp.</summary>
    public async Task<SubmissionDto> ReviewSubmissionAsync(
        Guid id,
        ReviewSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Status is not (SubmissionStatus.Approved or SubmissionStatus.Rejected))
        {
            throw new ArgumentException("Status must be Approved (1) or Rejected (2).");
        }

        if (request.Status == SubmissionStatus.Rejected && string.IsNullOrWhiteSpace(request.ReviewNotes))
        {
            throw new ArgumentException("ReviewNotes is required when rejecting a submission.");
        }

        var submission = await LoadSubmissionAsync(id, track: true, cancellationToken);

        if (!IsAdmin && submission.Milestone?.Topic?.SupervisorId != _currentUserService.UserId)
        {
            throw new UnauthorizedAccessException("Only the topic supervisor or an administrator can review this submission.");
        }

        submission.Status = request.Status;
        submission.ReviewNotes = request.ReviewNotes?.Trim();
        submission.ReviewedBy = _currentUserService.UserId;
        submission.ReviewedAt = _timeProvider.GetUtcNow();

        _notificationService?.Queue(
            submission.StudentId,
            request.Status == SubmissionStatus.Approved ? "Submission approved" : "Submission needs revision",
            $"Your submission for milestone '{submission.Milestone?.Title ?? "your milestone"}' was {request.Status.ToString().ToLowerInvariant()}." +
            (string.IsNullOrWhiteSpace(submission.ReviewNotes) ? string.Empty : $" Review note: {submission.ReviewNotes}"),
            "Submission",
            "/student/submissions",
            "Submission",
            submission.Id);

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(submission);
    }

    private async Task<Submission> LoadSubmissionAsync(Guid id, bool track, CancellationToken cancellationToken)
    {
        var query = _context.Submissions
            .Include(s => s.Student)
            .Include(s => s.Milestone)
            .ThenInclude(m => m!.Topic)
            .AsQueryable();

        if (!track)
        {
            query = query.AsNoTracking();
        }

        var submission = await query.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (submission is null)
        {
            throw new KeyNotFoundException($"Submission with ID '{id}' was not found.");
        }

        return submission;
    }

    private static SubmissionDto MapToDto(Submission submission)
    {
        return new SubmissionDto
        {
            Id = submission.Id,
            MilestoneId = submission.MilestoneId,
            MilestoneTitle = submission.Milestone?.Title ?? string.Empty,
            MilestoneType = submission.Milestone?.Type ?? default,
            StudentId = submission.StudentId,
            StudentName = submission.Student?.FullName ?? string.Empty,
            SubmissionUrl = submission.SubmissionUrl,
            Note = submission.Note,
            SubmittedAt = submission.SubmittedAt,
            Status = submission.Status,
            ReviewNotes = submission.ReviewNotes,
            ReviewedBy = submission.ReviewedBy,
            ReviewedAt = submission.ReviewedAt
        };
    }
}
