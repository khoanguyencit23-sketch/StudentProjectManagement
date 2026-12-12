using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class GradingService : IGradingService
{
    private static readonly string[] RequiredEvaluationRoles = ["Supervisor", "Chairman", "Reviewer"];
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GradingService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
    private Guid CurrentUserId => _currentUserService.UserId ?? throw new UnauthorizedAccessException("User is not authenticated.");

    // Evaluation criteria -----------------------------------------------------

    public async Task<IReadOnlyCollection<EvaluationCriteriaDto>> GetCriteriaAsync(CancellationToken cancellationToken = default)
    {
        var criteria = await _context.EvaluationCriteria.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
        return criteria.Select(MapCriteriaToDto).ToList();
    }

    public async Task<EvaluationCriteriaDto> CreateCriteriaAsync(CreateEvaluationCriteriaRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanManageCriteria();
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

    public async Task<EvaluationCriteriaDto> UpdateCriteriaAsync(Guid id, CreateEvaluationCriteriaRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanManageCriteria();
        ValidateCriteriaRequest(request);
        var criteria = await _context.EvaluationCriteria.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"EvaluationCriteria '{id}' was not found.");
        criteria.Name = request.Name.Trim();
        criteria.Description = request.Description?.Trim();
        criteria.MaxScore = request.MaxScore;
        criteria.Weight = request.Weight;
        await _context.SaveChangesAsync(cancellationToken);
        return MapCriteriaToDto(criteria);
    }

    public async Task DeleteCriteriaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageCriteria();
        var criteria = await _context.EvaluationCriteria.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"EvaluationCriteria '{id}' was not found.");
        if (await _context.GradeDetails.AnyAsync(gd => gd.CriteriaId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete criteria that has been used in grading.");
        _context.EvaluationCriteria.Remove(criteria);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // Evaluator grades -------------------------------------------------------

    public async Task<GradeDto> GetGradeByRegistrationAsync(Guid topicRegistrationId, CancellationToken cancellationToken = default)
    {
        var registration = await LoadRegistrationAsync(topicRegistrationId, cancellationToken);
        var currentUserId = CurrentUserId;
        var isStudent = string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);
        if (isStudent)
            throw new UnauthorizedAccessException("Students must use the published final-result endpoint, not evaluator-level grade details.");
        var studentId = registration.StudentId;

        if (!IsAdmin && registration.Topic?.SupervisorId != currentUserId &&
            !await IsAssignedCommitteeMemberAsync(topicRegistrationId, currentUserId, cancellationToken))
            throw new UnauthorizedAccessException("You do not have permission to view grades for this registration.");

        var grades = await LoadGradesQuery()
            .Where(g => g.TopicRegistrationId == topicRegistrationId && g.StudentId == studentId)
            .OrderBy(g => g.EvaluationType)
            .ToListAsync(cancellationToken);
        var ownOrRoleGrade = grades.FirstOrDefault(g => g.GradedBy == currentUserId) ?? grades.FirstOrDefault();
        return ownOrRoleGrade is null
            ? throw new KeyNotFoundException($"No evaluator grade exists yet for student '{studentId}'.")
            : MapGradeToDto(ownOrRoleGrade);
    }

    public async Task<IReadOnlyCollection<GradeDto>> GetGradesByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics.FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken)
            ?? throw new KeyNotFoundException($"Topic '{topicId}' was not found.");
        var currentUserId = CurrentUserId;
        var approvedRegistrationIds = await _context.TopicRegistrations
            .Where(r => r.TopicId == topicId && r.Status == RegistrationStatus.Approved)
            .Select(r => r.Id).ToListAsync(cancellationToken);
        var isTopicSupervisor = topic.SupervisorId == currentUserId;
        var assignedRegistrationIds = await _context.DefenseSlots
            .Where(s => approvedRegistrationIds.Contains(s.TopicRegistrationId) && s.Status.ToUpper() != "CANCELLED" &&
                s.Committee!.Members.Any(m => m.LecturerId == currentUserId))
            .Select(s => s.TopicRegistrationId).ToListAsync(cancellationToken);
        if (!IsAdmin && !isTopicSupervisor && assignedRegistrationIds.Count == 0)
            throw new UnauthorizedAccessException("Only the topic supervisor, assigned committee members or Admin can view evaluator grades.");

        var visibleRegistrationIds = IsAdmin || isTopicSupervisor
            ? approvedRegistrationIds
            : assignedRegistrationIds.Distinct().ToList();
        var grades = await LoadGradesQuery().AsNoTracking()
            .Where(g => visibleRegistrationIds.Contains(g.TopicRegistrationId))
            .OrderBy(g => g.StudentId).ThenBy(g => g.EvaluationType)
            .ToListAsync(cancellationToken);
        return grades.Select(MapGradeToDto).ToList();
    }

    public async Task<GradeDto> CreateGradeAsync(CreateGradeRequest request, CancellationToken cancellationToken = default)
    {
        var registration = await ResolveRegistrationAsync(request, cancellationToken);
        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("Only approved topic registrations can be graded.");

        var currentUserId = CurrentUserId;
        var studentId = request.StudentId ?? registration.StudentId;

        var slot = await _context.DefenseSlots
            .Include(s => s.Committee).ThenInclude(c => c!.Members)
            .FirstOrDefaultAsync(s => s.TopicRegistrationId == registration.Id && s.Status.ToUpper() != "CANCELLED", cancellationToken)
            ?? throw new InvalidOperationException("A defense slot must be assigned before grading.");

        // The roster captured when the slot was scheduled is authoritative. Current GroupMember
        // rows may legitimately change later; they must not add/remove students from this defense.
        var result = await _context.StudentDefenseResults
            .FirstOrDefaultAsync(r => r.DefenseSlotId == slot.Id && r.StudentId == studentId, cancellationToken)
            ?? throw new UnauthorizedAccessException("The selected student is not part of the scheduled defense roster.");
        if (string.Equals(result.AttendanceStatus, "Absent", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("An absent student cannot receive manual grades; the system has already generated zero grades.");
        if (!string.Equals(result.AttendanceStatus, "Present", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The Admin must record the student's attendance as Present before grading can begin.");
        if (result.IsFinalLocked)
            throw new InvalidOperationException("The student's final result is already locked.");

        var assignedMember = slot.Committee!.Members.FirstOrDefault(m => m.LecturerId == currentUserId);
        var isActualSupervisor = registration.Topic?.SupervisorId == currentUserId;
        if (assignedMember is null || !RequiredEvaluationRoles.Contains(assignedMember.MemberRole, StringComparer.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only the assigned Supervisor, Chairman or Reviewer can grade this student.");
        if (string.Equals(assignedMember.MemberRole, "Supervisor", StringComparison.OrdinalIgnoreCase) && !isActualSupervisor)
            throw new UnauthorizedAccessException("The committee Supervisor must be the topic's assigned supervisor.");
        if (isActualSupervisor && !string.Equals(assignedMember.MemberRole, "Supervisor", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("The topic supervisor must grade under the Supervisor evaluation role.");

        var evaluationType = RequiredEvaluationRoles.Single(role =>
            string.Equals(role, assignedMember.MemberRole, StringComparison.OrdinalIgnoreCase));
        var duplicate = await _context.Grades.AnyAsync(g => g.TopicRegistrationId == registration.Id &&
            g.StudentId == studentId && g.EvaluationType == evaluationType, cancellationToken);
        if (duplicate)
            throw new InvalidOperationException("This student already has a grade for this evaluation role. Update the existing grade instead.");

        var (totalScore, details) = await CalculateScoreAsync(request.Details, request.ManualTotalScore, cancellationToken);
        var grade = new Grade
        {
            TopicRegistrationId = registration.Id,
            StudentId = studentId,
            GradedBy = currentUserId,
            EvaluationType = evaluationType,
            IsLocked = false,
            IsSystemGenerated = false,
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
        return await ReloadAndMapGradeAsync(grade.Id, cancellationToken);
    }

    public async Task<GradeDto> UpdateGradeAsync(Guid gradeId, UpdateGradeRequest request, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades.Include(g => g.Details)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");
        if (grade.IsLocked)
            throw new InvalidOperationException("A locked evaluator grade cannot be modified.");
        if (grade.IsSystemGenerated)
            throw new InvalidOperationException("System-generated absence grades cannot be modified.");
        if (grade.GradedBy != CurrentUserId)
            throw new UnauthorizedAccessException("Only the assigned evaluator can update this grade.");

        var (totalScore, details) = await CalculateScoreAsync(request.Details, request.ManualTotalScore, cancellationToken);
        _context.GradeDetails.RemoveRange(grade.Details);
        grade.TotalScore = Math.Round(totalScore, 2);
        grade.Comment = request.Comment?.Trim();
        foreach (var detail in details)
        {
            detail.GradeId = grade.Id;
            grade.Details.Add(detail);
        }
        await _context.SaveChangesAsync(cancellationToken);
        return await ReloadAndMapGradeAsync(grade.Id, cancellationToken);
    }

    public async Task DeleteGradeAsync(Guid gradeId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades.Include(g => g.Details)
            .FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");
        if (grade.IsLocked || grade.IsSystemGenerated)
            throw new InvalidOperationException("Locked or system-generated grades cannot be deleted.");
        if (grade.GradedBy != CurrentUserId)
            throw new UnauthorizedAccessException("Only the assigned evaluator can delete this grade.");
        _context.GradeDetails.RemoveRange(grade.Details);
        _context.Grades.Remove(grade);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Each evaluator locks their own assessment. Admin locks the final student result separately.</summary>
    public async Task<GradeDto> LockGradeAsync(Guid gradeId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades.FirstOrDefaultAsync(g => g.Id == gradeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Grade '{gradeId}' was not found.");
        if (grade.GradedBy != CurrentUserId)
            throw new UnauthorizedAccessException("Only the evaluator who created this grade can lock it.");
        if (grade.IsSystemGenerated)
            return await ReloadAndMapGradeAsync(grade.Id, cancellationToken);
        grade.IsLocked = true;
        await _context.SaveChangesAsync(cancellationToken);
        return await ReloadAndMapGradeAsync(grade.Id, cancellationToken);
    }

    // Per-student final result -----------------------------------------------

    public async Task<FinalGradeSummaryDto> GetFinalGradeByRegistrationAsync(Guid topicRegistrationId, CancellationToken cancellationToken = default)
    {
        var registration = await LoadRegistrationAsync(topicRegistrationId, cancellationToken);
        var currentUserId = CurrentUserId;
        var isStudent = string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);
        var studentId = isStudent ? currentUserId : registration.StudentId;
        if (isStudent && !await _context.StudentDefenseResults.AnyAsync(r =>
                r.TopicRegistrationId == topicRegistrationId && r.StudentId == currentUserId &&
                r.DefenseSlot!.Status.ToUpper() != "CANCELLED", cancellationToken))
            throw new UnauthorizedAccessException("You are not part of the scheduled defense roster for this registration.");
        return await GetFinalGradeByStudentAsync(topicRegistrationId, studentId, cancellationToken);
    }

    public async Task<FinalGradeSummaryDto> GetFinalGradeByStudentAsync(Guid topicRegistrationId, Guid studentId, CancellationToken cancellationToken = default)
    {
        var registration = await LoadRegistrationAsync(topicRegistrationId, cancellationToken);
        var currentUserId = CurrentUserId;
        var isStudent = string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);
        if (isStudent && currentUserId != studentId)
            throw new UnauthorizedAccessException("Students can only view their own final result.");

        var result = await _context.StudentDefenseResults
            .Include(r => r.Student)
            .Include(r => r.DefenseSlot)
            .Where(r => r.TopicRegistrationId == topicRegistrationId && r.StudentId == studentId && r.DefenseSlot!.Status.ToUpper() != "CANCELLED")
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Student does not have an active defense roster entry for this registration.");

        var isOwner = isStudent && currentUserId == studentId;
        var isSupervisor = registration.Topic?.SupervisorId == currentUserId;
        var isCouncilMember = await IsAssignedCommitteeMemberAsync(topicRegistrationId, currentUserId, cancellationToken);
        if (!IsAdmin && !isOwner && !isSupervisor && !isCouncilMember)
            throw new UnauthorizedAccessException("You do not have permission to view this final result.");

        var grades = await _context.Grades.AsNoTracking()
            .Where(g => g.TopicRegistrationId == topicRegistrationId && g.StudentId == studentId && g.IsLocked)
            .ToListAsync(cancellationToken);

        var supervisor = grades.FirstOrDefault(g =>
            g.GradedBy == registration.Topic?.SupervisorId &&
            string.Equals(g.EvaluationType, "Supervisor", StringComparison.OrdinalIgnoreCase));
        var chairman = grades.FirstOrDefault(g => string.Equals(g.EvaluationType, "Chairman", StringComparison.OrdinalIgnoreCase));
        var reviewer = grades.FirstOrDefault(g => string.Equals(g.EvaluationType, "Reviewer", StringComparison.OrdinalIgnoreCase));
        var isAbsent = string.Equals(result?.AttendanceStatus, "Absent", StringComparison.OrdinalIgnoreCase);
        var allThreeLocked = supervisor is not null && chairman is not null && reviewer is not null;
        var complete = isAbsent || allThreeLocked;
        double? previewScore = isAbsent ? 0 : allThreeLocked
            ? Math.Round((supervisor!.TotalScore + chairman!.TotalScore + reviewer!.TotalScore) / 3d, 2)
            : null;

        // Students receive no evaluator-level scores or provisional result status until Admin publishes.
        var isPublishedToOwner = !isOwner || result?.IsFinalLocked == true;
        return new FinalGradeSummaryDto
        {
            TopicRegistrationId = topicRegistrationId,
            StudentId = studentId,
            StudentName = result?.Student?.FullName ?? registration.Group?.Members.FirstOrDefault(m => m.StudentId == studentId)?.Student?.FullName ?? registration.Student?.FullName ?? string.Empty,
            TopicTitle = registration.Topic?.Title ?? string.Empty,
            AttendanceStatus = result?.AttendanceStatus ?? "Pending",
            IsComplete = isOwner ? result?.IsFinalLocked == true : complete,
            IsFinalLocked = result?.IsFinalLocked ?? false,
            ResultStatus = result?.IsFinalLocked == true ? result.ResultStatus : isOwner ? "Pending" : isAbsent ? "Absent" : previewScore.HasValue ? (previewScore.Value > 40 ? "Pass" : "Fail") : "Pending",
            ChairmanScore = isPublishedToOwner ? chairman?.TotalScore : null,
            ReviewerScore = isPublishedToOwner ? reviewer?.TotalScore : null,
            SupervisorScore = isPublishedToOwner ? supervisor?.TotalScore : null,
            FinalScore = isPublishedToOwner ? (result?.IsFinalLocked == true ? result.FinalScore : previewScore) : null,
            FinalLockedAt = result?.FinalLockedAt
        };
    }

    public async Task<IReadOnlyCollection<FinalGradeSummaryDto>> GetFinalGradesByRegistrationAsync(Guid topicRegistrationId, CancellationToken cancellationToken = default)
    {
        var registration = await LoadRegistrationAsync(topicRegistrationId, cancellationToken);
        var currentUserId = CurrentUserId;
        if (!IsAdmin && registration.Topic?.SupervisorId != currentUserId &&
            !await IsAssignedCommitteeMemberAsync(topicRegistrationId, currentUserId, cancellationToken))
            throw new UnauthorizedAccessException("Only Admin, the topic supervisor or assigned committee members can list group final results.");

        var studentIds = await _context.StudentDefenseResults
            .Where(r => r.TopicRegistrationId == topicRegistrationId && r.DefenseSlot!.Status.ToUpper() != "CANCELLED")
            .Select(r => r.StudentId).ToListAsync(cancellationToken);
        var summaries = new List<FinalGradeSummaryDto>();
        foreach (var studentId in studentIds.Distinct())
            summaries.Add(await GetFinalGradeByStudentAsync(topicRegistrationId, studentId, cancellationToken));
        return summaries;
    }

    public async Task<FinalGradeSummaryDto> LockFinalResultAsync(Guid topicRegistrationId, Guid studentId, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin)
            throw new UnauthorizedAccessException("Only Admin can lock the final result of a student.");
        var result = await _context.StudentDefenseResults
            .Include(r => r.DefenseSlot)
            .Where(r => r.TopicRegistrationId == topicRegistrationId && r.StudentId == studentId && r.DefenseSlot!.Status.ToUpper() != "CANCELLED")
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Student defense result was not found. Assign a defense slot first.");
        if (result.IsFinalLocked)
            throw new InvalidOperationException("The student's final result has already been locked.");
        if (!string.Equals(result.AttendanceStatus, "Present", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(result.AttendanceStatus, "Absent", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Admin must record attendance before locking the final result.");

        var grades = await _context.Grades
            .Where(g => g.TopicRegistrationId == topicRegistrationId && g.StudentId == studentId && g.IsLocked)
            .ToListAsync(cancellationToken);
        var isAbsent = string.Equals(result.AttendanceStatus, "Absent", StringComparison.OrdinalIgnoreCase);
        double finalScore;
        string status;
        if (isAbsent)
        {
            finalScore = 0;
            status = "Absent";
        }
        else
        {
            var supervisor = grades.SingleOrDefault(g => string.Equals(g.EvaluationType, "Supervisor", StringComparison.OrdinalIgnoreCase));
            var chairman = grades.SingleOrDefault(g => string.Equals(g.EvaluationType, "Chairman", StringComparison.OrdinalIgnoreCase));
            var reviewer = grades.SingleOrDefault(g => string.Equals(g.EvaluationType, "Reviewer", StringComparison.OrdinalIgnoreCase));
            if (supervisor is null || chairman is null || reviewer is null)
                throw new InvalidOperationException("Admin can lock the final result only after the Supervisor, Chairman and Reviewer have each locked their grade.");
            finalScore = Math.Round((supervisor.TotalScore + chairman.TotalScore + reviewer.TotalScore) / 3d, 2);
            status = finalScore > 40 ? "Pass" : "Fail";
        }

        result.FinalScore = finalScore;
        result.ResultStatus = status;
        result.IsFinalLocked = true;
        result.FinalLockedBy = CurrentUserId;
        result.FinalLockedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return await GetFinalGradeByStudentAsync(topicRegistrationId, studentId, cancellationToken);
    }

    // Helpers ----------------------------------------------------------------

    private IQueryable<Grade> LoadGradesQuery() => _context.Grades
        .Include(g => g.Details).ThenInclude(d => d.Criteria)
        .Include(g => g.StudentUser)
        .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
        .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
        .Include(g => g.Grader);

    private async Task<GradeDto> ReloadAndMapGradeAsync(Guid id, CancellationToken cancellationToken)
    {
        var grade = await LoadGradesQuery().FirstAsync(g => g.Id == id, cancellationToken);
        return MapGradeToDto(grade);
    }

    private async Task<TopicRegistration> LoadRegistrationAsync(Guid id, CancellationToken cancellationToken) =>
        await _context.TopicRegistrations
            .Include(r => r.Student)
            .Include(r => r.Topic)
            .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw new KeyNotFoundException($"TopicRegistration '{id}' was not found.");

    private async Task<TopicRegistration> ResolveRegistrationAsync(CreateGradeRequest request, CancellationToken cancellationToken)
    {
        if (request.TopicRegistrationId != Guid.Empty)
            return await LoadRegistrationAsync(request.TopicRegistrationId, cancellationToken);
        if (request.TopicId.HasValue && request.StudentId.HasValue)
        {
            var registrationId = await _context.TopicRegistrations
                .Where(r => r.TopicId == request.TopicId.Value && r.Status == RegistrationStatus.Approved &&
                    (r.StudentId == request.StudentId.Value || (r.GroupId.HasValue &&
                     _context.GroupMembers.Any(m => m.GroupId == r.GroupId.Value && m.StudentId == request.StudentId.Value))))
                .Select(r => r.Id).FirstOrDefaultAsync(cancellationToken);
            if (registrationId != Guid.Empty)
                return await LoadRegistrationAsync(registrationId, cancellationToken);
        }
        throw new KeyNotFoundException("An approved TopicRegistrationId is required for grading.");
    }

    private Task<bool> IsAssignedCommitteeMemberAsync(Guid registrationId, Guid userId, CancellationToken cancellationToken) =>
        _context.DefenseSlots.AnyAsync(s => s.TopicRegistrationId == registrationId &&
            s.Status.ToUpper() != "CANCELLED" && s.Committee!.Members.Any(m => m.LecturerId == userId), cancellationToken);

    private async Task<(double Score, List<GradeDetail> Details)> CalculateScoreAsync(
        IReadOnlyCollection<GradeDetailRequest>? detailRequests,
        double? manualScore,
        CancellationToken cancellationToken)
    {
        var requestedDetails = detailRequests ?? Array.Empty<GradeDetailRequest>();
        var details = new List<GradeDetail>();
        if (requestedDetails.Count > 0)
        {
            var criteriaIds = requestedDetails.Select(d => d.CriteriaId).ToList();
            if (criteriaIds.Distinct().Count() != criteriaIds.Count)
                throw new ArgumentException("A grade can contain only one detail per evaluation criterion.");
            var criteria = await _context.EvaluationCriteria.Where(c => criteriaIds.Contains(c.Id)).ToListAsync(cancellationToken);
            foreach (var item in requestedDetails)
            {
                var criterion = criteria.FirstOrDefault(c => c.Id == item.CriteriaId)
                    ?? throw new KeyNotFoundException($"EvaluationCriteria '{item.CriteriaId}' was not found.");
                ValidateCriteriaDefinition(criterion);
                if (!double.IsFinite(item.Score) || item.Score < 0 || item.Score > criterion.MaxScore)
                    throw new ArgumentException($"Score for '{criterion.Name}' must be between 0 and {criterion.MaxScore}.");
                details.Add(new GradeDetail
                {
                    CriteriaId = criterion.Id,
                    Criteria = criterion,
                    Score = item.Score,
                    Comment = item.Comment?.Trim()
                });
            }
            var totalWeight = criteria.Sum(c => c.Weight);
            if (totalWeight <= 0)
                throw new InvalidOperationException("The total weight of evaluation criteria must be greater than zero.");
            var weightedScore = details.Sum(d =>
            {
                var criterion = criteria.Single(c => c.Id == d.CriteriaId);
                return d.Score / criterion.MaxScore * criterion.Weight;
            }) / totalWeight;
            return (weightedScore * 100d, details);
        }
        if (!manualScore.HasValue)
            throw new ArgumentException("Either Details or ManualTotalScore must be provided.");
        ValidateManualScore(manualScore.Value);
        return (manualScore.Value, details);
    }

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
        if (!double.IsFinite(criteria.MaxScore) || criteria.MaxScore <= 0 ||
            !double.IsFinite(criteria.Weight) || criteria.Weight <= 0)
            throw new InvalidOperationException($"Evaluation criterion '{criteria.Name}' has invalid score or weight settings.");
    }

    private static void ValidateManualScore(double score)
    {
        if (!double.IsFinite(score) || score < 0 || score > 100)
            throw new ArgumentException("Manual total score must be between 0 and 100.");
    }

    private void EnsureCanManageCriteria()
    {
        if (!IsAdmin && !string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only lecturers or administrators can manage evaluation criteria.");
    }

    private static EvaluationCriteriaDto MapCriteriaToDto(EvaluationCriteria c) => new()
    {
        Id = c.Id, Name = c.Name, Description = c.Description, MaxScore = c.MaxScore, Weight = c.Weight
    };

    private static GradeDto MapGradeToDto(Grade g) => new()
    {
        Id = g.Id,
        TopicRegistrationId = g.TopicRegistrationId,
        StudentId = g.StudentId,
        IsSystemGenerated = g.IsSystemGenerated,
        StudentName = g.StudentUser?.FullName ?? g.TopicRegistration?.Student?.FullName ?? string.Empty,
        StudentEmail = g.StudentUser?.Email ?? g.TopicRegistration?.Student?.Email ?? string.Empty,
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
            Id = d.Id, CriteriaId = d.CriteriaId, CriteriaName = d.Criteria?.Name ?? string.Empty,
            MaxScore = d.Criteria?.MaxScore ?? 0, Weight = d.Criteria?.Weight ?? 0,
            Score = d.Score, Comment = d.Comment
        }).ToList(),
        CreatedAt = g.CreatedAt,
        UpdatedAt = g.UpdatedAt
    };
}
