using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class GradingService : IGradingService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GradingService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
    private bool IsLecturer => string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase);

    // ─── Evaluation Criteria ──────────────────────────────────────────────────

    public async Task<IReadOnlyCollection<EvaluationCriteriaDto>> GetCriteriaAsync(
        CancellationToken cancellationToken = default)
    {
        var criteria = await _context.EvaluationCriteria
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return criteria.Select(MapCriteriaToDto).ToList();
    }

    public async Task<EvaluationCriteriaDto> CreateCriteriaAsync(
        CreateEvaluationCriteriaRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManageGrading();
        ValidateCriteriaRequest(request);

        var criteria = new EvaluationCriteria
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            MaxScore = request.MaxScore,
            Weight = request.Weight
        };

        _context.EvaluationCriteria.Add(criteria);
        await _context.SaveChangesAsync(cancellationToken);
        return MapCriteriaToDto(criteria);
    }

    public async Task<EvaluationCriteriaDto> UpdateCriteriaAsync(
        Guid id,
        CreateEvaluationCriteriaRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManageGrading();
        ValidateCriteriaRequest(request);

        var criteria = await _context.EvaluationCriteria
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"EvaluationCriteria with ID '{id}' was not found.");

        criteria.Name = request.Name.Trim();
        criteria.Description = request.Description?.Trim();
        criteria.MaxScore = request.MaxScore;
        criteria.Weight = request.Weight;

        await _context.SaveChangesAsync(cancellationToken);
        return MapCriteriaToDto(criteria);
    }

    public async Task DeleteCriteriaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageGrading();

        var criteria = await _context.EvaluationCriteria
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"EvaluationCriteria with ID '{id}' was not found.");

        var inUse = await _context.GradeDetails
            .AnyAsync(gd => gd.CriteriaId == id, cancellationToken);
        if (inUse)
            throw new InvalidOperationException("Cannot delete criteria that has been used in grading.");

        _context.EvaluationCriteria.Remove(criteria);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // ─── Grading ──────────────────────────────────────────────────────────────

    public async Task<GradeDto> GetGradeByRegistrationAsync(
        Guid topicRegistrationId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;
        var gradeQuery = _context.Grades
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .AsNoTracking()
            .Where(g => g.TopicRegistrationId == topicRegistrationId);

        if (!IsAdmin && currentUserId is Guid graderId)
            gradeQuery = gradeQuery.Where(g => g.GradedBy == graderId);

        var grade = await gradeQuery
            .OrderByDescending(g => g.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"Grade for registration '{topicRegistrationId}' was not found for this evaluator.");

        var isSupervisor = grade.TopicRegistration?.Topic?.SupervisorId == currentUserId;
        if (!IsAdmin && !isSupervisor && grade.GradedBy != currentUserId)
        {
            var isCouncilMember = await _context.DefenseSlots
                .AnyAsync(s => s.TopicRegistrationId == topicRegistrationId &&
                               s.Committee != null &&
                               s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                          cancellationToken);

            if (!isCouncilMember)
                throw new UnauthorizedAccessException("You do not have permission to view this grade.");
        }

        return MapGradeToDto(grade);
    }

        public async Task<IReadOnlyCollection<GradeDto>> GetGradesByTopicAsync(
        Guid topicId,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken)
            ?? throw new KeyNotFoundException($"Topic '{topicId}' was not found.");

        var registrationIds = await _context.TopicRegistrations
            .Where(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var currentUserId = _currentUserService.UserId;
        var isSupervisor = topic.SupervisorId == currentUserId;
        var isCouncilMember = await _context.DefenseSlots
            .AnyAsync(s => registrationIds.Contains(s.TopicRegistrationId) &&
                           s.Committee != null &&
                           s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                      cancellationToken);

        if (!IsAdmin && !isSupervisor && !isCouncilMember)
            throw new UnauthorizedAccessException("Only the topic supervisor, assigned council members, or an administrator can view grades.");

        return await _context.Grades
            .Include(g => g.Student)
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .AsNoTracking()
            .Where(g => registrationIds.Contains(g.TopicRegistrationId))
            .OrderBy(g => g.StudentId).ThenBy(g => g.EvaluationType)
            .ToListAsync(cancellationToken)
            .ContinueWith(task => (IReadOnlyCollection<GradeDto>)task.Result.Select(MapGradeToDto).ToList(), cancellationToken);
    }

    public async Task<IReadOnlyCollection<GradeDto>> GetMyGradesByTopicAsync(
        Guid topicId,
        CancellationToken cancellationToken = default)
    {
        if (!IsLecturer || _currentUserService.UserId is not Guid userId)
            throw new UnauthorizedAccessException("Only an authenticated Lecturer can retrieve their own grades.");

        var topicExists = await _context.Topics.AnyAsync(t => t.Id == topicId, cancellationToken);
        if (!topicExists)
            throw new KeyNotFoundException($"Topic '{topicId}' was not found.");

        var grades = await _context.Grades
            .Include(g => g.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .AsNoTracking()
            .Where(g => g.TopicRegistration != null &&
                        g.TopicRegistration.TopicId == topicId &&
                        g.GradedBy == userId)
            .OrderBy(g => g.StudentId)
            .ToListAsync(cancellationToken);

        return grades.Select(MapGradeToDto).ToList();
    }

        public async Task<FinalGradeSummaryDto> GetFinalGradeByRegistrationAsync(
        Guid topicRegistrationId,
        CancellationToken cancellationToken = default)
    {
        var registration = await _context.TopicRegistrations
            .Include(r => r.Student)
            .Include(r => r.Topic)
            .FirstOrDefaultAsync(r => r.Id == topicRegistrationId, cancellationToken)
            ?? throw new KeyNotFoundException($"TopicRegistration '{topicRegistrationId}' was not found.");

        var currentUserId = _currentUserService.UserId;
        var isStudentOwner = registration.StudentId == currentUserId;
        var isSupervisor = registration.Topic?.SupervisorId == currentUserId;
        var isCouncilMember = await _context.DefenseSlots
            .AnyAsync(s => s.TopicRegistrationId == topicRegistrationId &&
                           s.Committee != null &&
                           s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                      cancellationToken);

        if (!IsAdmin && !isStudentOwner && !isSupervisor && !isCouncilMember)
            throw new UnauthorizedAccessException("You do not have permission to view the final grade.");

        var grades = await _context.Grades
            .Include(g => g.Student)
            .AsNoTracking()
            .Where(g => g.TopicRegistrationId == topicRegistrationId &&
                        g.StudentId == registration.StudentId && g.IsLocked)
            .ToListAsync(cancellationToken);

        var supervisorGrade = grades.FirstOrDefault(g =>
            g.GradedBy == registration.Topic!.SupervisorId &&
            string.Equals(g.EvaluationType, "Supervisor", StringComparison.OrdinalIgnoreCase));
        var chairmanGrade = grades.FirstOrDefault(g =>
            string.Equals(g.EvaluationType, "Chairman", StringComparison.OrdinalIgnoreCase));
        var reviewerGrade = grades.FirstOrDefault(g =>
            string.Equals(g.EvaluationType, "Reviewer", StringComparison.OrdinalIgnoreCase));

        var hasAllGrades = supervisorGrade != null && chairmanGrade != null && reviewerGrade != null;
        return new FinalGradeSummaryDto
        {
            TopicRegistrationId = topicRegistrationId,
            StudentId = registration.StudentId,
            StudentName = registration.Student?.FullName ?? string.Empty,
            TopicTitle = registration.Topic?.Title ?? string.Empty,
            IsComplete = hasAllGrades,
            ChairmanScore = chairmanGrade?.TotalScore,
            ReviewerScore = reviewerGrade?.TotalScore,
            SupervisorScore = supervisorGrade?.TotalScore,
            FinalScore = hasAllGrades
                ? Math.Round((supervisorGrade!.TotalScore + chairmanGrade!.TotalScore + reviewerGrade!.TotalScore) / 3d, 2)
                : null
        };
    }

        public async Task<GradeDto> CreateGradeAsync(
        CreateGradeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsLecturer)
            throw new UnauthorizedAccessException("Only an assigned Lecturer can submit an evaluation.");

        if (request.Details is { Count: > 0 })
            throw new ArgumentException("Official grading accepts one total score per student; criterion scoring is not supported.");

        if (request.TopicRegistrationId == Guid.Empty && request.TopicId.HasValue && request.StudentId.HasValue)
        {
            var reg = await _context.TopicRegistrations
                .FirstOrDefaultAsync(r => r.TopicId == request.TopicId.Value &&
                                          r.StudentId == request.StudentId.Value &&
                                          r.Status == RegistrationStatus.Approved,
                                     cancellationToken);
            if (reg != null)
                request.TopicRegistrationId = reg.Id;
        }

        var registration = await _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == request.TopicRegistrationId, cancellationToken)
            ?? throw new KeyNotFoundException($"TopicRegistration '{request.TopicRegistrationId}' was not found.");

        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("Can only grade approved topic registrations.");

        var currentUserId = _currentUserService.UserId
            ?? throw new UnauthorizedAccessException("User is not authenticated.");

        // In the current schema a registration has one StudentId. Never accept a different
        // StudentId from the client; after GroupRegistration is introduced, validate membership here.
        if (request.StudentId.HasValue && request.StudentId.Value != registration.StudentId)
            throw new UnauthorizedAccessException("The student does not belong to this topic registration.");

        var isSupervisor = registration.Topic?.SupervisorId == currentUserId;
        var assignedRole = await _context.DefenseSlots
            .Where(s => s.TopicRegistrationId == registration.Id && s.Committee != null)
            .SelectMany(s => s.Committee!.Members)
            .Where(m => m.LecturerId == currentUserId)
            .Select(m => m.MemberRole)
            .FirstOrDefaultAsync(cancellationToken);

        string evaluationType;
        if (isSupervisor)
        {
            evaluationType = "Supervisor";
        }
        else if (string.Equals(assignedRole, "Chairman", StringComparison.OrdinalIgnoreCase))
        {
            evaluationType = "Chairman";
        }
        else if (string.Equals(assignedRole, "Reviewer", StringComparison.OrdinalIgnoreCase))
        {
            evaluationType = "Reviewer";
        }
        else
        {
            throw new UnauthorizedAccessException("Only the assigned Supervisor, Chairman or Reviewer may grade this student.");
        }

        var existingGrade = await _context.Grades.AnyAsync(
            g => g.TopicRegistrationId == registration.Id &&
                 g.StudentId == registration.StudentId &&
                 g.GradedBy == currentUserId,
            cancellationToken);
        if (existingGrade)
            throw new InvalidOperationException("You have already submitted a grade for this student. Update your own grade instead.");

        if (!request.ManualTotalScore.HasValue)
            throw new ArgumentException("A single total score from 0 to 100 is required.");

        ValidateManualTotalScore(request.ManualTotalScore.Value);

        var grade = new Grade
        {
            TopicRegistrationId = registration.Id,
            StudentId = registration.StudentId,
            GradedBy = currentUserId,
            EvaluationType = evaluationType,
            IsLocked = false,
            TotalScore = Math.Round(request.ManualTotalScore.Value, 2),
            Comment = request.Comment?.Trim()
        };

        _context.Grades.Add(grade);
        await _context.SaveChangesAsync(cancellationToken);

        await _context.Entry(grade).Reference(g => g.Student).LoadAsync(cancellationToken);
        await _context.Entry(grade).Reference(g => g.Grader).LoadAsync(cancellationToken);
        await _context.Entry(grade).Reference(g => g.TopicRegistration).LoadAsync(cancellationToken);
        if (grade.TopicRegistration is not null)
            await _context.Entry(grade.TopicRegistration).Reference(r => r.Topic).LoadAsync(cancellationToken);

        return MapGradeToDto(grade);
    }

        public async Task<GradeDto> UpdateGradeAsync(
        Guid gradeId,
        UpdateGradeRequest request,
        CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .Include(g => g.Details)
            .Include(g => g.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");

        if (grade.IsLocked)
            throw new InvalidOperationException("Grade is locked and cannot be modified.");

        if (_currentUserService.UserId is not Guid currentUserId || grade.GradedBy != currentUserId)
            throw new UnauthorizedAccessException("Only the lecturer who created this grade may update it.");

        if (request.Details is { Count: > 0 })
            throw new ArgumentException("Official grading accepts one total score per student; criterion scoring is not supported.");

        if (!request.ManualTotalScore.HasValue)
            throw new ArgumentException("A single total score from 0 to 100 is required.");

        ValidateManualTotalScore(request.ManualTotalScore.Value);

        // Remove legacy criterion details when converting a pre-v1.2 grade to the official total-score contract.
        _context.GradeDetails.RemoveRange(grade.Details);
        grade.TotalScore = Math.Round(request.ManualTotalScore.Value, 2);
        grade.Comment = request.Comment?.Trim();
        await _context.SaveChangesAsync(cancellationToken);

        return MapGradeToDto(grade);
    }

        public async Task DeleteGradeAsync(Guid gradeId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .Include(g => g.Details)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");

        if (grade.IsLocked)
            throw new InvalidOperationException("Grade is locked and cannot be deleted.");

        if (_currentUserService.UserId is not Guid currentUserId || grade.GradedBy != currentUserId)
            throw new UnauthorizedAccessException("Only the lecturer who created this grade may delete it.");

        _context.GradeDetails.RemoveRange(grade.Details);
        _context.Grades.Remove(grade);
        await _context.SaveChangesAsync(cancellationToken);
    }

        public async Task<GradeDto> LockGradeAsync(Guid gradeId, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin)
            throw new UnauthorizedAccessException("Only administrators can lock grades.");

        var grade = await _context.Grades
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");

        grade.IsLocked = true;
        await _context.SaveChangesAsync(cancellationToken);

        return MapGradeToDto(grade);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static void ValidateCriteriaRequest(CreateEvaluationCriteriaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200)
            throw new ArgumentException("Criteria name is required and must not exceed 200 characters.");
        if (!double.IsFinite(request.MaxScore) || request.MaxScore < 0.1 || request.MaxScore > 1000)
            throw new ArgumentException("Criteria MaxScore must be between 0.1 and 1000.");
        if (!double.IsFinite(request.Weight) || request.Weight < 0.1 || request.Weight > 100)
            throw new ArgumentException("Criteria Weight must be between 0.1 and 100.");
    }

    private static void ValidateCriteriaDefinition(EvaluationCriteria criteria)
    {
        if (!double.IsFinite(criteria.MaxScore) || criteria.MaxScore <= 0)
            throw new InvalidOperationException($"Criteria '{criteria.Name}' has an invalid MaxScore.");
        if (!double.IsFinite(criteria.Weight) || criteria.Weight <= 0)
            throw new InvalidOperationException($"Criteria '{criteria.Name}' has an invalid Weight.");
    }

    private static void ValidateDetailScore(GradeDetailRequest detail, EvaluationCriteria criteria)
    {
        if (!double.IsFinite(detail.Score) || detail.Score < 0 || detail.Score > criteria.MaxScore)
            throw new ArgumentException($"Score for criteria '{criteria.Name}' must be between 0 and {criteria.MaxScore}.");
    }

    private static void ValidateManualTotalScore(double score)
    {
        if (!double.IsFinite(score) || score < 0 || score > 100)
            throw new ArgumentException("Manual total score must be between 0 and 100.");
    }

    private void EnsureCanManageGrading()
    {
        if (!IsAdmin && !IsLecturer)
            throw new UnauthorizedAccessException("Only lecturers or administrators can manage grading.");
    }

    private static EvaluationCriteriaDto MapCriteriaToDto(EvaluationCriteria c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Description = c.Description,
        MaxScore = c.MaxScore,
        Weight = c.Weight
    };

    private static GradeDto MapGradeToDto(Grade g) => new()
    {
        Id = g.Id,
        TopicRegistrationId = g.TopicRegistrationId,
        StudentId = g.StudentId,
        StudentName = g.Student?.FullName ?? g.TopicRegistration?.Student?.FullName ?? string.Empty,
        StudentEmail = g.Student?.Email ?? g.TopicRegistration?.Student?.Email ?? string.Empty,
        TopicTitle = g.TopicRegistration?.Topic?.Title ?? string.Empty,
        GradedBy = g.GradedBy,
        GraderName = g.Grader?.FullName ?? string.Empty,
        EvaluationType = g.EvaluationType,
        IsLocked = g.IsLocked,
        TotalScore = g.TotalScore,
        LetterGrade = g.LetterGrade,
        IsPassed = g.IsPassed,
        Comment = g.Comment,
        Details = g.Details.Select(d => new GradeDetailDto
        {
            Id = d.Id,
            CriteriaId = d.CriteriaId,
            CriteriaName = d.Criteria?.Name ?? string.Empty,
            MaxScore = d.Criteria?.MaxScore ?? 0,
            Weight = d.Criteria?.Weight ?? 0,
            Score = d.Score,
            Comment = d.Comment
        }).ToList(),
        CreatedAt = g.CreatedAt,
        UpdatedAt = g.UpdatedAt
    };
}
