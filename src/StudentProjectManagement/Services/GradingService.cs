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
        var grade = await _context.Grades
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.TopicRegistrationId == topicRegistrationId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade for registration '{topicRegistrationId}' was not found.");

        var currentUserId = _currentUserService.UserId;
        var isSupervisor = grade.TopicRegistration?.Topic?.SupervisorId == currentUserId;
        var isGrader = grade.GradedBy == currentUserId;

        // Students must use the final-grade endpoint; this endpoint returns evaluator-level details.
        if (!IsAdmin && !isSupervisor && !isGrader)
        {
            var isCouncilMember = await _context.DefenseSlots
                .AnyAsync(s => s.TopicRegistrationId == topicRegistrationId &&
                               s.Committee != null &&
                               s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                          cancellationToken);

            if (!isCouncilMember)
            {
                throw new UnauthorizedAccessException("You do not have permission to view this grade.");
            }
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
            throw new UnauthorizedAccessException("Only the topic supervisor, council members, or an administrator can view grades.");

        var grades = await _context.Grades
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .AsNoTracking()
            .Where(g => registrationIds.Contains(g.TopicRegistrationId))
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
        var isAdmin = IsAdmin;
        var isCouncilMember = await _context.DefenseSlots
            .AnyAsync(s => s.TopicRegistrationId == topicRegistrationId &&
                           s.Committee != null &&
                           s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                      cancellationToken);

        if (!isAdmin && !isStudentOwner && !isSupervisor && !isCouncilMember)
            throw new UnauthorizedAccessException("You do not have permission to view the final grade.");

        var grades = await _context.Grades
            .Include(g => g.Grader)
            .AsNoTracking()
            .Where(g => g.TopicRegistrationId == topicRegistrationId && g.IsLocked)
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
        if (!IsAdmin && !IsLecturer)
            throw new UnauthorizedAccessException("Only lecturers or administrators can grade.");

        if (request.TopicRegistrationId == Guid.Empty && request.TopicId.HasValue && request.StudentId.HasValue)
        {
            var reg = await _context.TopicRegistrations
                .FirstOrDefaultAsync(r => r.TopicId == request.TopicId.Value &&
                                          r.StudentId == request.StudentId.Value &&
                                          r.Status == RegistrationStatus.Approved,
                                     cancellationToken);
            if (reg != null)
            {
                request.TopicRegistrationId = reg.Id;
            }
        }

        var registration = await _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == request.TopicRegistrationId, cancellationToken)
            ?? throw new KeyNotFoundException($"TopicRegistration '{request.TopicRegistrationId}' was not found.");

        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("Can only grade approved topic registrations.");

        var currentUserId = _currentUserService.UserId ?? throw new UnauthorizedAccessException("User is not authenticated.");
        var isSupervisor = registration.Topic?.SupervisorId == currentUserId;

        var isCouncilMember = await _context.DefenseSlots
            .AnyAsync(s => s.TopicRegistrationId == registration.Id &&
                           s.Committee != null &&
                           s.Committee.Members.Any(m => m.LecturerId == currentUserId),
                      cancellationToken);

        if (!IsAdmin && !isSupervisor && !isCouncilMember)
            throw new UnauthorizedAccessException("Only the topic supervisor or council members can grade this registration.");

        // Check trùng theo (StudentId, TopicId, EvaluatorId) tức (TopicRegistrationId, GradedBy)
        var existingGrade = await _context.Grades
            .AnyAsync(g => g.TopicRegistrationId == request.TopicRegistrationId && g.GradedBy == currentUserId, cancellationToken);
        if (existingGrade)
            throw new InvalidOperationException("This evaluator has already submitted a grade for this registration. Use update instead.");

        // Role is derived from trusted server-side assignments, never from client input.
        string evalType;
        if (isSupervisor)
        {
            evalType = "Supervisor";
        }
        else if (isCouncilMember)
        {
            var assignedRole = await _context.DefenseSlots
                .Where(s => s.TopicRegistrationId == registration.Id && s.Committee != null)
                .SelectMany(s => s.Committee!.Members)
                .Where(m => m.LecturerId == currentUserId)
                .Select(m => m.MemberRole)
                .FirstOrDefaultAsync(cancellationToken);

            evalType = assignedRole?.Trim() switch
            {
                var role when string.Equals(role, "Chairman", StringComparison.OrdinalIgnoreCase) => "Chairman",
                var role when string.Equals(role, "Reviewer", StringComparison.OrdinalIgnoreCase) => "Reviewer",
                _ => "CouncilMember" // Backward compatibility with existing committees.
            };
        }
        else
        {
            evalType = "Supervisor";
        }

        double totalScore;
        List<GradeDetail> details = new();
        var detailRequests = request.Details ?? new List<GradeDetailRequest>();

        if (detailRequests.Count > 0)
        {
            var criteriaIds = detailRequests.Select(d => d.CriteriaId).ToList();
            if (criteriaIds.Distinct().Count() != criteriaIds.Count)
                throw new ArgumentException("A grade can contain only one detail per evaluation criterion.");
            var criteriaList = await _context.EvaluationCriteria
                .Where(c => criteriaIds.Contains(c.Id))
                .ToListAsync(cancellationToken);

            foreach (var detailReq in detailRequests)
            {
                var criteria = criteriaList.FirstOrDefault(c => c.Id == detailReq.CriteriaId)
                    ?? throw new KeyNotFoundException($"EvaluationCriteria '{detailReq.CriteriaId}' was not found.");

                ValidateCriteriaDefinition(criteria);
                ValidateDetailScore(detailReq, criteria);

                details.Add(new GradeDetail
                {
                    CriteriaId = detailReq.CriteriaId,
                    Score = detailReq.Score,
                    Comment = detailReq.Comment?.Trim(),
                    Criteria = criteria
                });
            }

            // Tính điểm theo trọng số (normalized về 10)
            var totalWeight = criteriaList.Sum(c => c.Weight);
            totalScore = totalWeight > 0
                ? details.Sum(d =>
                {
                    var criteria = criteriaList.First(c => c.Id == d.CriteriaId);
                    return (d.Score / criteria.MaxScore) * criteria.Weight;
                }) / totalWeight * 10
                : 0;
        }
        else if (request.ManualTotalScore.HasValue)
        {
            ValidateManualTotalScore(request.ManualTotalScore.Value);
            totalScore = request.ManualTotalScore.Value;
        }
        else
        {
            throw new ArgumentException("Either Details or ManualTotalScore must be provided.");
        }

        var grade = new Grade
        {
            TopicRegistrationId = request.TopicRegistrationId,
            GradedBy = currentUserId,
            EvaluationType = evalType,
            IsLocked = false,
            TotalScore = Math.Round(totalScore, 2),
            Comment = request.Comment?.Trim()
        };

        foreach (var detail in details)
        {
            detail.Grade = grade;
            grade.Details.Add(detail);
        }

        _context.Grades.Add(grade);
        await _context.SaveChangesAsync(cancellationToken);

        // Load navigation cho response
        await _context.Entry(grade).Reference(g => g.Grader).LoadAsync(cancellationToken);
        await _context.Entry(grade).Reference(g => g.TopicRegistration).LoadAsync(cancellationToken);
        if (grade.TopicRegistration is not null)
        {
            await _context.Entry(grade.TopicRegistration).Reference(r => r.Student).LoadAsync(cancellationToken);
            await _context.Entry(grade.TopicRegistration).Reference(r => r.Topic).LoadAsync(cancellationToken);
        }

        return MapGradeToDto(grade);
    }

    public async Task<GradeDto> UpdateGradeAsync(
        Guid gradeId,
        UpdateGradeRequest request,
        CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .Include(g => g.Details)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");

        if (grade.IsLocked)
            throw new InvalidOperationException("Grade is locked and cannot be modified.");

        var currentUserId = _currentUserService.UserId;
        var isSupervisor = grade.TopicRegistration?.Topic?.SupervisorId == currentUserId;
        var isGrader = grade.GradedBy == currentUserId;

        if (!IsAdmin && !isSupervisor && !isGrader)
            throw new UnauthorizedAccessException("Only the grader, topic supervisor, or an administrator can update this grade.");

        double totalScore;
        List<GradeDetail> newDetails = new();
        var detailRequests = request.Details ?? new List<GradeDetailRequest>();

        if (detailRequests.Count > 0)
        {
            var criteriaIds = detailRequests.Select(d => d.CriteriaId).ToList();
            if (criteriaIds.Distinct().Count() != criteriaIds.Count)
                throw new ArgumentException("A grade can contain only one detail per evaluation criterion.");
            var criteriaList = await _context.EvaluationCriteria
                .Where(c => criteriaIds.Contains(c.Id))
                .ToListAsync(cancellationToken);

            foreach (var detailReq in detailRequests)
            {
                var criteria = criteriaList.FirstOrDefault(c => c.Id == detailReq.CriteriaId)
                    ?? throw new KeyNotFoundException($"EvaluationCriteria '{detailReq.CriteriaId}' was not found.");

                ValidateCriteriaDefinition(criteria);
                ValidateDetailScore(detailReq, criteria);

                newDetails.Add(new GradeDetail
                {
                    GradeId = grade.Id,
                    CriteriaId = detailReq.CriteriaId,
                    Score = detailReq.Score,
                    Comment = detailReq.Comment?.Trim(),
                    Criteria = criteria
                });
            }

            var totalWeight = criteriaList.Sum(c => c.Weight);
            totalScore = totalWeight > 0
                ? newDetails.Sum(d =>
                {
                    var criteria = criteriaList.First(c => c.Id == d.CriteriaId);
                    return (d.Score / criteria.MaxScore) * criteria.Weight;
                }) / totalWeight * 10
                : 0;
        }
        else if (request.ManualTotalScore.HasValue)
        {
            ValidateManualTotalScore(request.ManualTotalScore.Value);
            totalScore = request.ManualTotalScore.Value;
        }
        else
        {
            throw new ArgumentException("Either Details or ManualTotalScore must be provided.");
        }

        _context.GradeDetails.RemoveRange(grade.Details);
        grade.TotalScore = Math.Round(totalScore, 2);
        grade.Comment = request.Comment?.Trim();
        _context.GradeDetails.AddRange(newDetails);

        await _context.SaveChangesAsync(cancellationToken);

        // Reload
        await _context.Entry(grade).Collection(g => g.Details).Query()
            .Include(d => d.Criteria).LoadAsync(cancellationToken);
        await _context.Entry(grade).Reference(g => g.Grader).LoadAsync(cancellationToken);
        await _context.Entry(grade).Reference(g => g.TopicRegistration).LoadAsync(cancellationToken);
        if (grade.TopicRegistration is not null)
        {
            await _context.Entry(grade.TopicRegistration).Reference(r => r.Student).LoadAsync(cancellationToken);
            await _context.Entry(grade.TopicRegistration).Reference(r => r.Topic).LoadAsync(cancellationToken);
        }

        return MapGradeToDto(grade);
    }

    public async Task DeleteGradeAsync(Guid gradeId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .Include(g => g.Details)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");

        if (grade.IsLocked)
            throw new InvalidOperationException("Grade is locked and cannot be deleted.");

        var currentUserId = _currentUserService.UserId;
        var isSupervisor = grade.TopicRegistration?.Topic?.SupervisorId == currentUserId;
        var isGrader = grade.GradedBy == currentUserId;

        if (!IsAdmin && !isSupervisor && !isGrader)
        {
            throw new UnauthorizedAccessException("Only the grader, topic supervisor, or an administrator can delete this grade.");
        }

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
        if (!double.IsFinite(score) || score < 0 || score > 10)
            throw new ArgumentException("Manual total score must be between 0 and 10.");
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
        StudentName = g.TopicRegistration?.Student?.FullName ?? string.Empty,
        StudentEmail = g.TopicRegistration?.Student?.Email ?? string.Empty,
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
