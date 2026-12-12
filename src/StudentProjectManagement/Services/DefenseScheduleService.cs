using System.Data;
using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Defense;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class DefenseScheduleService : IDefenseScheduleService
{
    public const int DefenseDurationMinutes = 20;
    private static readonly string[] CommitteeRoles = ["Chairman", "Reviewer", "Supervisor"];

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationService? _notificationService;

    public DefenseScheduleService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        INotificationService? notificationService = null)
    {
        _context = context;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
    }

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
    private bool IsStudent => string.Equals(_currentUserService.Role, "Student", StringComparison.OrdinalIgnoreCase);
    private bool IsLecturer => string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase);

    public async Task<IReadOnlyCollection<EligibleLecturerDto>> GetEligibleLecturersAsync(CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var lecturers = await _context.Users
            .Where(u => u.AccountStatus == AccountStatus.Active &&
                        u.ApprovalStatus == ApprovalStatus.Approved &&
                        u.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                        u.UserRoles.Any(ur => ur.Role.Name == nameof(UserRole.Lecturer)))
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new EligibleLecturerDto { Id = u.Id, FullName = u.FullName, Email = u.Email })
            .ToListAsync(cancellationToken);
        return lecturers;
    }

    public async Task<IReadOnlyCollection<DefenseCommitteeDto>> GetCommitteesAsync(CancellationToken cancellationToken = default)
    {
        if (!IsAdmin && !IsStudent && !IsLecturer)
            throw new UnauthorizedAccessException("Only Admin, Lecturer or Student accounts can view defense schedules.");

        var committees = await LoadCommitteesQuery()
            .AsNoTracking()
            .OrderBy(c => c.DefenseDate)
            .ToListAsync(cancellationToken);

        if (IsStudent)
        {
            var studentId = _currentUserService.UserId;
            committees = committees
                .Select(c =>
                {
                    c.Slots = c.Slots.Where(s =>
                            !string.Equals(s.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) &&
                            s.StudentResults.Any(r => r.StudentId == studentId))
                        .Select(s =>
                        {
                            // A group member may see their own attendance/result only.
                            s.StudentResults = s.StudentResults.Where(r => r.StudentId == studentId).ToList();
                            return s;
                        }).ToList();
                    return c;
                })
                .Where(c => c.Slots.Count > 0)
                .ToList();
        }
        else if (IsLecturer)
        {
            var lecturerId = _currentUserService.UserId;
            committees = committees
                .Select(c =>
                {
                    var isCommitteeMember = c.Members.Any(m => m.LecturerId == lecturerId);
                    c.Slots = c.Slots.Where(s => isCommitteeMember || s.TopicRegistration?.Topic?.SupervisorId == lecturerId).ToList();
                    return c;
                })
                .Where(c => c.Members.Any(m => m.LecturerId == lecturerId) || c.Slots.Count > 0)
                .ToList();
        }

        return committees.Select(MapCommitteeToDto).ToList();
    }

    public async Task<DefenseCommitteeDto> GetCommitteeByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin && !IsStudent && !IsLecturer)
            throw new UnauthorizedAccessException("Only Admin, Lecturer or Student accounts can view defense schedules.");

        var committee = await LoadCommitteesQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{id}' was not found.");

        if (IsStudent)
        {
            var studentId = _currentUserService.UserId;
            committee.Slots = committee.Slots.Where(s =>
                    !string.Equals(s.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) &&
                    s.StudentResults.Any(r => r.StudentId == studentId))
                .Select(s =>
                {
                    // Do not expose another group member's attendance or final grade.
                    s.StudentResults = s.StudentResults.Where(r => r.StudentId == studentId).ToList();
                    return s;
                }).ToList();
            if (committee.Slots.Count == 0)
                throw new UnauthorizedAccessException("You do not have access to this defense committee.");
        }
        else if (IsLecturer)
        {
            var lecturerId = _currentUserService.UserId;
            if (!committee.Members.Any(m => m.LecturerId == lecturerId) &&
                !committee.Slots.Any(s => s.TopicRegistration?.Topic?.SupervisorId == lecturerId))
                throw new UnauthorizedAccessException("You do not have access to this defense committee.");
            var isCommitteeMember = committee.Members.Any(m => m.LecturerId == lecturerId);
            committee.Slots = committee.Slots.Where(s => isCommitteeMember || s.TopicRegistration?.Topic?.SupervisorId == lecturerId).ToList();
        }

        return MapCommitteeToDto(committee);
    }

    public async Task<DefenseCommitteeDto> CreateCommitteeAsync(
        CreateDefenseCommitteeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        if (request.DefenseDate <= DateTimeOffset.UtcNow)
            throw new ArgumentException("Defense date must be in the future.");

        var canonicalMembers = ValidateCommitteeMembers(request.Members);
        var lecturerIds = canonicalMembers.Select(m => m.LecturerId).ToList();
        var lecturers = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Where(u => lecturerIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        if (lecturers.Count != 3)
            throw new ArgumentException("The committee must contain exactly three eligible lecturers.");

        foreach (var member in canonicalMembers)
        {
            var lecturer = lecturers.Single(u => u.Id == member.LecturerId);
            var isEligibleLecturer = lecturer.UserRoles.Any(ur =>
                string.Equals(ur.Role.Name, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase));
            if (!isEligibleLecturer || lecturer.AccountStatus != AccountStatus.Active ||
                lecturer.ApprovalStatus != ApprovalStatus.Approved ||
                lecturer.EmailVerificationStatus != EmailVerificationStatus.Verified)
            {
                throw new InvalidOperationException($"User '{lecturer.FullName}' is not an active, approved and verified Lecturer.");
            }
        }

        var committee = new DefenseCommittee
        {
            Name = request.Name.Trim(),
            DefenseDate = request.DefenseDate,
            Location = request.Location?.Trim(),
            Note = request.Note?.Trim()
        };
        foreach (var member in canonicalMembers)
        {
            committee.Members.Add(new CommitteeMember
            {
                Committee = committee,
                LecturerId = member.LecturerId,
                MemberRole = member.MemberRole
            });
        }

        _context.DefenseCommittees.Add(committee);
        await _context.SaveChangesAsync(cancellationToken);
        return await GetCommitteeByIdAsync(committee.Id, cancellationToken);
    }

    public async Task DeleteCommitteeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var committee = await _context.DefenseCommittees
            .Include(c => c.Members)
            .Include(c => c.Slots)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{id}' was not found.");

        if (committee.Slots.Any())
            throw new InvalidOperationException("A committee with defense slots cannot be deleted. Cancel the slots and retain its audit history.");

        _context.CommitteeMembers.RemoveRange(committee.Members);
        _context.DefenseCommittees.Remove(committee);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // Roster changes are deliberately disabled: every persisted committee must always have exactly
    // one Chairman, one Reviewer and one Supervisor. Create a replacement committee instead.
    public Task<CommitteeMemberDto> AddMemberAsync(Guid committeeId, AddCommitteeMemberRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        throw new InvalidOperationException("Committee roster is fixed at exactly three roles. Create a new committee with the complete roster instead.");
    }

    public Task RemoveMemberAsync(Guid committeeId, Guid memberId, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        throw new InvalidOperationException("A committee must retain exactly three members. Delete and recreate it only before any defense slot is assigned.");
    }

    public async Task<DefenseSlotDto> AssignSlotAsync(
        Guid committeeId,
        AssignDefenseSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
            transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var committee = await _context.DefenseCommittees
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.Id == committeeId, cancellationToken)
                ?? throw new KeyNotFoundException($"Defense committee with ID '{committeeId}' was not found.");

            EnsureValidCommitteeRoster(committee.Members);

            if (request.ScheduledTime <= DateTimeOffset.UtcNow)
                throw new ArgumentException("Defense slot must be scheduled in the future.");
            if (request.ScheduledTime.Date != committee.DefenseDate.Date)
                throw new ArgumentException("Defense slot must be scheduled on the committee's defense date.");
            if (string.IsNullOrWhiteSpace(request.Room))
                throw new ArgumentException("A defense room is required. All groups assigned to one committee must defend in the same room/day.");

            var registration = await _context.TopicRegistrations
                .Include(r => r.Student)
                .Include(r => r.Topic)
                .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
                .FirstOrDefaultAsync(r => r.Id == request.TopicRegistrationId, cancellationToken)
                ?? throw new KeyNotFoundException($"TopicRegistration with ID '{request.TopicRegistrationId}' was not found.");

            if (registration.Status != RegistrationStatus.Approved)
                throw new InvalidOperationException("Can only schedule defense for approved topic registrations.");

            var supervisorMember = committee.Members.Single(m => string.Equals(m.MemberRole, "Supervisor", StringComparison.OrdinalIgnoreCase));
            if (registration.Topic is null || supervisorMember.LecturerId != registration.Topic.SupervisorId)
                throw new InvalidOperationException("The committee member assigned as Supervisor must be the actual supervisor of this topic/group.");

            var existingSlot = await _context.DefenseSlots
                .AnyAsync(s => s.TopicRegistrationId == registration.Id &&
                               s.Status.ToUpper() != "CANCELLED", cancellationToken);
            if (existingSlot)
                throw new InvalidOperationException("This topic registration already has an active defense schedule.");

            if (await _context.Grades.AnyAsync(g => g.TopicRegistrationId == registration.Id, cancellationToken))
                throw new InvalidOperationException("This registration already has evaluation records. A graded defense cannot be rescheduled by creating another slot; preserve its audit history.");

            var participantIds = await GetParticipantIdsAsync(registration, cancellationToken);
            var endTime = request.ScheduledTime.AddMinutes(DefenseDurationMinutes);
            var activeSlots = await _context.DefenseSlots
                .Include(s => s.Committee).ThenInclude(c => c!.Members)
                .Include(s => s.StudentResults)
                .AsNoTracking()
                .Where(s => s.Status.ToUpper() != "CANCELLED")
                .ToListAsync(cancellationToken);

            foreach (var existing in activeSlots)
            {
                var existingEnd = existing.EndTime > existing.ScheduledTime
                    ? existing.EndTime
                    : existing.ScheduledTime.AddMinutes(DefenseDurationMinutes);
                var overlaps = request.ScheduledTime < existingEnd && existing.ScheduledTime < endTime;
                // BR-DEF-07/08: a defense day uses exactly one room and all groups
                // present sequentially; this applies across committees, not just one committee.
                if (existing.ScheduledTime.Date == request.ScheduledTime.Date &&
                    !string.Equals(existing.Room?.Trim(), request.Room.Trim(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("All defense groups on the same day must use one common room.");
                if (!overlaps)
                    continue;

                if (existing.ScheduledTime.Date == request.ScheduledTime.Date)
                    throw new InvalidOperationException("Defense sessions cannot overlap. Groups must defend sequentially in the same room/day.");

                if (!string.IsNullOrWhiteSpace(request.Room) &&
                    !string.IsNullOrWhiteSpace(existing.Room) &&
                    string.Equals(request.Room.Trim(), existing.Room.Trim(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Room '{request.Room.Trim()}' is already booked during the requested 20-minute interval.");

                var currentCommitteeLecturers = committee.Members.Select(m => m.LecturerId).ToHashSet();
                var existingCommitteeLecturers = existing.Committee?.Members.Select(m => m.LecturerId).ToHashSet() ?? new HashSet<Guid>();
                if (currentCommitteeLecturers.Overlaps(existingCommitteeLecturers))
                    throw new InvalidOperationException("A lecturer in this committee already has another defense during the requested interval.");

                var existingParticipants = existing.StudentResults.Select(r => r.StudentId).ToHashSet();
                if (participantIds.Overlaps(existingParticipants))
                    throw new InvalidOperationException("A student in this group already has another defense during the requested interval.");
            }

            var slot = new DefenseSlot
            {
                CommitteeId = committeeId,
                TopicRegistrationId = request.TopicRegistrationId,
                ScheduledTime = request.ScheduledTime,
                EndTime = endTime,
                Room = request.Room?.Trim(),
                Status = "Scheduled"
            };
            _context.DefenseSlots.Add(slot);

            foreach (var studentId in participantIds)
            {
                _context.StudentDefenseResults.Add(new StudentDefenseResult
                {
                    DefenseSlot = slot,
                    TopicRegistrationId = registration.Id,
                    StudentId = studentId,
                    AttendanceStatus = "Pending",
                    ResultStatus = "Pending"
                });
            }

            _notificationService?.QueueForUsers(
                participantIds,
                "Defense schedule assigned",
                $"Your defense is scheduled for {slot.ScheduledTime:dd MMM yyyy HH:mm} UTC at {slot.Room ?? "the assigned room"}. The session lasts 20 minutes.",
                "Defense",
                "/student/defense",
                "DefenseSlot",
                slot.Id);

            await _context.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);

            return await GetSlotDtoAsync(slot.Id, cancellationToken);
        }
        catch
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();
        }
    }

    public async Task<DefenseSlotDto> UpdateSlotStatusAsync(
        Guid slotId,
        UpdateDefenseSlotStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var slot = await _context.DefenseSlots
            .FirstOrDefaultAsync(s => s.Id == slotId, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense slot '{slotId}' was not found.");

        var requestedStatus = request.Status.Trim();
        var allowedStatuses = new[] { "Scheduled", "Completed", "Cancelled" };
        var canonicalStatus = allowedStatuses.FirstOrDefault(s =>
            string.Equals(s, requestedStatus, StringComparison.OrdinalIgnoreCase));
        if (canonicalStatus is null)
            throw new ArgumentException("Status must be Scheduled, Completed or Cancelled.");
        if (!string.Equals(slot.Status, "Scheduled", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(slot.Status, canonicalStatus, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Completed or cancelled defense slots are terminal; create a new slot to reschedule.");

        if (canonicalStatus == "Cancelled")
        {
            var hasAttendanceOrPublishedResult = await _context.StudentDefenseResults.AnyAsync(r =>
                r.DefenseSlotId == slotId &&
                (r.AttendanceStatus.ToUpper() != "PENDING" || r.IsFinalLocked), cancellationToken);
            var hasGrades = await _context.Grades.AnyAsync(g => g.TopicRegistrationId == slot.TopicRegistrationId, cancellationToken);
            if (hasAttendanceOrPublishedResult || hasGrades)
                throw new InvalidOperationException("A defense slot cannot be cancelled after attendance or evaluation has been recorded. Keep the audit history and complete the current process.");
        }

        var previousStatus = slot.Status;
        slot.Status = canonicalStatus;
        if (!string.Equals(previousStatus, canonicalStatus, StringComparison.OrdinalIgnoreCase))
        {
            var studentIds = await _context.StudentDefenseResults
                .Where(result => result.DefenseSlotId == slotId)
                .Select(result => result.StudentId)
                .ToListAsync(cancellationToken);
            var message = canonicalStatus == "Cancelled"
                ? "Your scheduled defense has been cancelled. Please check the Defense Schedule for updates."
                : $"Your defense schedule status is now {canonicalStatus}.";
            _notificationService?.QueueForUsers(
                studentIds,
                canonicalStatus == "Cancelled" ? "Defense cancelled" : "Defense schedule updated",
                message,
                "Defense",
                "/student/defense",
                "DefenseSlot",
                slot.Id);
        }
        await _context.SaveChangesAsync(cancellationToken);
        return await GetSlotDtoAsync(slotId, cancellationToken);
    }

    public async Task<StudentDefenseResultDto> UpdateAttendanceAsync(
        Guid slotId,
        Guid studentId,
        UpdateDefenseAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var status = request.AttendanceStatus.Trim();
        if (!string.Equals(status, "Present", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(status, "Absent", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("AttendanceStatus must be Present or Absent.");

        var result = await _context.StudentDefenseResults
            .Include(r => r.DefenseSlot).ThenInclude(s => s!.Committee).ThenInclude(c => c!.Members)
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.DefenseSlotId == slotId && r.StudentId == studentId, cancellationToken)
            ?? throw new KeyNotFoundException("This student is not part of the scheduled defense group.");

        if (string.Equals(result.DefenseSlot?.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Attendance cannot be changed for a cancelled defense slot.");
        if (result.IsFinalLocked)
            throw new InvalidOperationException("Attendance cannot be changed after the final result has been locked.");
        if (!string.Equals(result.AttendanceStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Attendance has already been recorded and cannot be changed through this endpoint.");

        var canonicalStatus = status.Equals("Present", StringComparison.OrdinalIgnoreCase) ? "Present" : "Absent";
        if (canonicalStatus == "Absent" && await _context.Grades.AnyAsync(
                g => g.TopicRegistrationId == result.TopicRegistrationId && g.StudentId == studentId, cancellationToken))
            throw new InvalidOperationException("A student with an existing evaluator grade cannot be marked absent. Resolve the existing assessment through the academic review process.");

        result.AttendanceStatus = canonicalStatus;
        if (canonicalStatus == "Absent")
        {
            var members = result.DefenseSlot!.Committee!.Members;
            foreach (var role in CommitteeRoles)
            {
                var evaluator = members.Single(m => string.Equals(m.MemberRole, role, StringComparison.OrdinalIgnoreCase));
                _context.Grades.Add(new Grade
                {
                    TopicRegistrationId = result.TopicRegistrationId,
                    StudentId = studentId,
                    GradedBy = evaluator.LecturerId,
                    EvaluationType = role,
                    IsLocked = true,
                    IsSystemGenerated = true,
                    TotalScore = 0,
                    Comment = "System-generated zero grade: student was marked absent from the defense."
                });
            }
            result.FinalScore = 0;
            result.ResultStatus = "Absent";
        }

        await _context.SaveChangesAsync(cancellationToken);
        return MapStudentResult(result);
    }

    private IQueryable<DefenseCommittee> LoadCommitteesQuery() => _context.DefenseCommittees
        .Include(c => c.Members).ThenInclude(m => m.Lecturer)
        .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration).ThenInclude(r => r!.Student)
        .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration).ThenInclude(r => r!.Topic)
        .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration).ThenInclude(r => r!.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
        .Include(c => c.Slots).ThenInclude(s => s.StudentResults).ThenInclude(r => r.Student);

    private async Task<DefenseSlotDto> GetSlotDtoAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await _context.DefenseSlots
            .Include(s => s.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(s => s.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(s => s.TopicRegistration).ThenInclude(r => r!.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .Include(s => s.StudentResults).ThenInclude(r => r.Student)
            .FirstAsync(s => s.Id == slotId, cancellationToken);
        return MapSlotToDto(slot);
    }

    private async Task<HashSet<Guid>> GetParticipantIdsAsync(TopicRegistration registration, CancellationToken cancellationToken)
    {
        if (registration.GroupId.HasValue)
        {
            var memberIds = await _context.GroupMembers
                .Where(m => m.GroupId == registration.GroupId.Value)
                .Select(m => m.StudentId)
                .ToListAsync(cancellationToken);
            if (registration.Group is not null && registration.Group.LeaderId != Guid.Empty)
                memberIds.Add(registration.Group.LeaderId);
            if (memberIds.Count > 0)
                return memberIds.ToHashSet();
        }
        return new HashSet<Guid> { registration.StudentId };
    }

    private static List<AddCommitteeMemberRequest> ValidateCommitteeMembers(IReadOnlyCollection<AddCommitteeMemberRequest>? members)
    {
        if (members is null || members.Count != 3)
            throw new ArgumentException("A defense committee must contain exactly three members: Chairman, Reviewer and Supervisor.");

        var canonical = new List<AddCommitteeMemberRequest>();
        foreach (var member in members)
        {
            var role = CommitteeRoles.FirstOrDefault(r => string.Equals(r, member.MemberRole?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (role is null)
                throw new ArgumentException("Committee roles must be exactly Chairman, Reviewer and Supervisor.");
            canonical.Add(new AddCommitteeMemberRequest { LecturerId = member.LecturerId, MemberRole = role });
        }

        if (canonical.Select(m => m.MemberRole).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 3)
            throw new ArgumentException("The committee must contain one Chairman, one Reviewer and one Supervisor.");
        if (canonical.Select(m => m.LecturerId).Distinct().Count() != 3)
            throw new ArgumentException("Chairman, Reviewer and Supervisor must be three different lecturers.");
        if (canonical.Any(m => m.LecturerId == Guid.Empty))
            throw new ArgumentException("Every committee role must be assigned to a lecturer.");
        return canonical;
    }

    private static void EnsureValidCommitteeRoster(ICollection<CommitteeMember> members)
    {
        if (members.Count != 3 || CommitteeRoles.Any(role => members.Count(m => string.Equals(m.MemberRole, role, StringComparison.OrdinalIgnoreCase)) != 1) ||
            members.Select(m => m.LecturerId).Distinct().Count() != 3)
            throw new InvalidOperationException("The committee roster is invalid. It must have exactly one Chairman, one Reviewer and one Supervisor.");
    }

    private void EnsureAdmin()
    {
        if (!IsAdmin)
            throw new UnauthorizedAccessException("Only administrators can manage defense committees, schedules and attendance.");
    }

    private static StudentDefenseResultDto MapStudentResult(StudentDefenseResult r) => new()
    {
        Id = r.Id,
        DefenseSlotId = r.DefenseSlotId,
        TopicRegistrationId = r.TopicRegistrationId,
        StudentId = r.StudentId,
        StudentName = r.Student?.FullName ?? string.Empty,
        AttendanceStatus = r.AttendanceStatus,
        ResultStatus = r.ResultStatus,
        FinalScore = r.FinalScore,
        IsFinalLocked = r.IsFinalLocked,
        FinalLockedAt = r.FinalLockedAt
    };

    private static DefenseSlotDto MapSlotToDto(DefenseSlot s)
    {
        var studentNames = s.StudentResults
            .Select(r => r.Student?.FullName ?? string.Empty)
            .Where(n => n.Length > 0)
            .ToList();

        return new DefenseSlotDto
        {
            Id = s.Id,
            CommitteeId = s.CommitteeId,
            TopicRegistrationId = s.TopicRegistrationId,
            TopicId = s.TopicRegistration?.TopicId ?? Guid.Empty,
            StudentName = studentNames.Count == 1 ? studentNames[0] : string.Join(", ", studentNames),
            StudentNames = studentNames,
            GroupName = s.TopicRegistration?.Group?.Name,
            TopicTitle = s.TopicRegistration?.Topic?.Title ?? string.Empty,
            ScheduledTime = s.ScheduledTime,
            EndTime = s.EndTime > s.ScheduledTime ? s.EndTime : s.ScheduledTime.AddMinutes(DefenseDurationMinutes),
            DurationMinutes = DefenseDurationMinutes,
            Room = s.Room,
            Status = s.Status,
            StudentResults = s.StudentResults.Select(MapStudentResult).ToList()
        };
    }

    private static DefenseCommitteeDto MapCommitteeToDto(DefenseCommittee c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        DefenseDate = c.DefenseDate,
        Location = c.Location,
        Note = c.Note,
        Members = c.Members.Select(m => new CommitteeMemberDto
        {
            Id = m.Id,
            LecturerId = m.LecturerId,
            LecturerName = m.Lecturer?.FullName ?? string.Empty,
            LecturerEmail = m.Lecturer?.Email ?? string.Empty,
            MemberRole = m.MemberRole
        }).ToList(),
        Slots = c.Slots.OrderBy(s => s.ScheduledTime).Select(MapSlotToDto).ToList(),
        CreatedAt = c.CreatedAt
    };
}
