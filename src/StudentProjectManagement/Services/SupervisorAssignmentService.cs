using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class SupervisorAssignmentService : ISupervisorAssignmentService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationService _notifications;

    public SupervisorAssignmentService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<SupervisorAssignmentDto> AssignAsync(
        Guid registrationId,
        AssignSupervisorRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        if (request.LecturerId == Guid.Empty)
            throw new ArgumentException("Select a Lecturer to assign as Supervisor.");

        var lecturer = await _context.Users
            .Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == request.LecturerId, cancellationToken);
        if (lecturer is null || lecturer.AccountStatus != AccountStatus.Active || lecturer.ApprovalStatus != ApprovalStatus.Approved ||
            !lecturer.UserRoles.Any(x => x.Role != null && x.Role.Name == nameof(UserRole.Lecturer)))
            throw new ArgumentException("The selected Lecturer account is not active and approved.");

        var registration = await _context.TopicRegistrations
            .Include(x => x.Topic)
            .Include(x => x.Student)
            .Include(x => x.Group).ThenInclude(x => x!.Members).ThenInclude(x => x.Student)
            .Include(x => x.SupervisorAssignments).ThenInclude(x => x.Lecturer)
            .FirstOrDefaultAsync(x => x.Id == registrationId, cancellationToken);
        if (registration is null)
            throw new KeyNotFoundException("Topic registration was not found.");
        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("Only an approved topic registration can receive a Supervisor assignment.");
        if (registration.Topic is null || registration.Topic.RequiresProposalReviewWorkflowForRegistration())
            throw new InvalidOperationException("Student proposals and unpublished lecturer proposals must be processed through the separate proposal review workflow.");

        var active = registration.SupervisorAssignments
            .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
            .OrderByDescending(x => x.AssignedAt)
            .FirstOrDefault();
        if (active?.Status == SupervisorAssignmentStatus.Accepted)
            throw new InvalidOperationException("This registration already has an accepted Supervisor. The assignment cannot be changed.");
        if (active?.LecturerId == lecturer.Id)
            return Map(active, registration);

        if (active is not null)
            active.Status = SupervisorAssignmentStatus.Cancelled;

        var assignment = new SupervisorAssignment
        {
            RegistrationId = registration.Id,
            LecturerId = lecturer.Id,
            AssignedByUserId = _currentUser.UserId,
            AssignedAt = DateTimeOffset.UtcNow,
            Status = SupervisorAssignmentStatus.PendingAcceptance
        };
        _context.SupervisorAssignments.Add(assignment);

        // Do not expose a pre-selected/default Lecturer as the actual Supervisor before acceptance.
        registration.Topic.SupervisorId = null;
        var recipientIds = new List<Guid> { lecturer.Id };
        _notifications.QueueForUsers(
            recipientIds,
            "New Supervisor assignment",
            $"You have been assigned as Supervisor for {registration.Topic.Title}. Please review and accept the assignment.",
            "Topic",
            "/lecturer/assignments",
            "SupervisorAssignment",
            assignment.Id);

        await _context.SaveChangesAsync(cancellationToken);

        var saved = await _context.SupervisorAssignments
            .Include(x => x.Lecturer)
            .Include(x => x.AssignedByUser)
            .Include(x => x.Registration).ThenInclude(x => x!.Topic)
            .Include(x => x.Registration).ThenInclude(x => x!.Student)
            .Include(x => x.Registration).ThenInclude(x => x!.Group).ThenInclude(x => x!.Members).ThenInclude(x => x.Student)
            .FirstAsync(x => x.Id == assignment.Id, cancellationToken);
        return Map(saved, saved.Registration!);
    }

    public async Task<IReadOnlyCollection<SupervisorAssignmentDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var lecturerId = EnsureLecturer();
        var assignments = await _context.SupervisorAssignments
            .Where(x => x.LecturerId == lecturerId)
            .Include(x => x.Lecturer)
            .Include(x => x.AssignedByUser)
            .Include(x => x.Registration).ThenInclude(x => x!.Topic)
            .Include(x => x.Registration).ThenInclude(x => x!.Student)
            .Include(x => x.Registration).ThenInclude(x => x!.Group).ThenInclude(x => x!.Members).ThenInclude(x => x.Student)
            .OrderByDescending(x => x.AssignedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return assignments.Select(x => Map(x, x.Registration!)).ToList();
    }

    public async Task<SupervisorAssignmentDto> AcceptAsync(Guid assignmentId, CancellationToken cancellationToken = default)
    {
        var lecturerId = EnsureLecturer();
        var assignment = await _context.SupervisorAssignments
            .Include(x => x.Lecturer)
            .Include(x => x.AssignedByUser)
            .Include(x => x.Registration).ThenInclude(x => x!.Topic)
            .Include(x => x.Registration).ThenInclude(x => x!.Student)
            .Include(x => x.Registration).ThenInclude(x => x!.Group).ThenInclude(x => x!.Members).ThenInclude(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == assignmentId, cancellationToken);
        if (assignment is null)
            throw new KeyNotFoundException("Supervisor assignment was not found.");
        if (assignment.LecturerId != lecturerId)
            throw new UnauthorizedAccessException("Only the assigned Lecturer can accept this assignment.");
        if (assignment.Status != SupervisorAssignmentStatus.PendingAcceptance)
            throw new InvalidOperationException("Only a pending Supervisor assignment can be accepted.");

        var registration = assignment.Registration ?? throw new InvalidOperationException("The registration for this assignment no longer exists.");
        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("The registration must remain approved before the assignment can be accepted.");
        var topic = registration.Topic ?? throw new InvalidOperationException("The registered topic no longer exists.");

        if (registration.GroupId.HasValue)
        {
            var group = registration.Group ?? await _context.StudentGroups
                .FirstOrDefaultAsync(x => x.Id == registration.GroupId.Value, cancellationToken);
            if (group is null)
                throw new InvalidOperationException("The student group no longer exists.");
            var settings = await _context.SystemSettings.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
            var minMembers = settings?.MinMembers ?? 2;
            var maxMembers = settings?.MaxMembers ?? 4;
            var memberCount = await _context.GroupMembers.CountAsync(x => x.GroupId == group.Id, cancellationToken);
            if (memberCount < minMembers || memberCount > maxMembers)
                throw new InvalidOperationException($"The group must contain between {minMembers} and {maxMembers} confirmed members before Supervisor acceptance.");
            if (group.IsLocked)
                throw new InvalidOperationException("This group is already locked by another accepted topic assignment.");
            group.IsLocked = true;
        }

        assignment.Status = SupervisorAssignmentStatus.Accepted;
        assignment.AcceptedAt = DateTimeOffset.UtcNow;
        topic.SupervisorId = lecturerId;
        topic.Status = TopicStatus.Closed;

        var recipients = registration.Group?.Members.Select(x => x.StudentId).Distinct().ToList()
            ?? new List<Guid> { registration.StudentId };
        if (!recipients.Contains(registration.StudentId)) recipients.Add(registration.StudentId);
        _notifications.QueueForUsers(
            recipients,
            "Supervisor assignment accepted",
            $"{assignment.Lecturer?.FullName ?? "Your Lecturer"} accepted the Supervisor assignment for {topic.Title}. Your group is now confirmed.",
            "Topic",
            "/student/my-project",
            "SupervisorAssignment",
            assignment.Id);

        await _context.SaveChangesAsync(cancellationToken);
        return Map(assignment, registration);
    }

    private Guid EnsureLecturer()
    {
        if (_currentUser.UserId is not Guid id || !string.Equals(_currentUser.Role, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only an authenticated Lecturer can access Supervisor assignments.");
        return id;
    }

    private void EnsureAdmin()
    {
        if (_currentUser.UserId is null || !string.Equals(_currentUser.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only an administrator can assign a Supervisor.");
    }

    private static SupervisorAssignmentDto Map(SupervisorAssignment assignment, TopicRegistration registration) => new()
    {
        Id = assignment.Id,
        RegistrationId = registration.Id,
        TopicId = registration.TopicId,
        TopicTitle = registration.Topic?.Title ?? string.Empty,
        ProposalUrl = registration.ProposalUrl,
        LecturerId = assignment.LecturerId,
        LecturerName = assignment.Lecturer?.FullName ?? string.Empty,
        AssignedByUserId = assignment.AssignedByUserId,
        AssignedByName = assignment.AssignedByUser?.FullName,
        StudentName = registration.Student?.FullName ?? string.Empty,
        StudentEmail = registration.Student?.Email ?? string.Empty,
        GroupId = registration.GroupId,
        GroupName = registration.Group?.Name,
        StudentMembers = registration.Group?.Members.Select(x => new TopicRegistrationMemberDto
        {
            StudentId = x.StudentId,
            FullName = x.Student?.FullName ?? string.Empty,
            Email = x.Student?.Email ?? string.Empty
        }).OrderBy(x => x.FullName).ToList() ?? new List<TopicRegistrationMemberDto>(),
        Status = assignment.Status,
        AssignedAt = assignment.AssignedAt,
        AcceptedAt = assignment.AcceptedAt
    };
}
