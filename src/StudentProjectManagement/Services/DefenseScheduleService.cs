using Microsoft.EntityFrameworkCore;
using System.Data;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Defense;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class DefenseScheduleService : IDefenseScheduleService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public DefenseScheduleService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    private bool IsAdmin => string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
    private bool IsLecturer => string.Equals(_currentUserService.Role, "Lecturer", StringComparison.OrdinalIgnoreCase);

    public async Task<IReadOnlyCollection<DefenseCommitteeDto>> GetCommitteesAsync(CancellationToken cancellationToken = default)
    {
        var committees = await _context.DefenseCommittees
            .Include(c => c.Members).ThenInclude(m => m.Lecturer)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Student)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .OrderByDescending(c => c.DefenseDate)
            .ToListAsync(cancellationToken);

        return committees
            .Select(MapCommitteeToDto)
            .Where(x => x.Slots.Count > 0 || IsAdmin)
            .ToList();
    }

    public Task<IReadOnlyCollection<DefenseCommitteeDto>> GetMyScheduleAsync(
        CancellationToken cancellationToken = default) =>
        GetCommitteesAsync(cancellationToken);

    public async Task<DefenseCommitteeDto> GetCommitteeByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var committee = await _context.DefenseCommittees
            .Include(c => c.Members).ThenInclude(m => m.Lecturer)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Student)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{id}' was not found.");

        var dto = MapCommitteeToDto(committee);
        if (!IsAdmin && dto.Slots.Count == 0)
            throw new UnauthorizedAccessException("You do not have permission to view this defense committee.");
        return dto;
    }

    public async Task<DefenseCommitteeDto> CreateCommitteeAsync(
        CreateDefenseCommitteeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage();
        if (request.DefenseDate <= DateTimeOffset.UtcNow)
            throw new ArgumentException("Defense date must be in the future.");
        if (request.Members.Select(x => x.LecturerId).Distinct().Count() != request.Members.Count)
            throw new ArgumentException("A lecturer can only be added once to a committee.");

        var committee = new DefenseCommittee
        {
            Name = request.Name.Trim(),
            DefenseDate = request.DefenseDate,
            AcademicYear = request.AcademicYear?.Trim(),
            Semester = request.Semester?.Trim(),
            Location = request.Location?.Trim(),
            Note = request.Note?.Trim()
        };

        if (request.Members != null && request.Members.Count > 0)
        {
            foreach (var m in request.Members)
            {
                var lecturer = await _context.Users
                    .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                    .FirstOrDefaultAsync(u => u.Id == m.LecturerId, cancellationToken)
                    ?? throw new KeyNotFoundException($"Lecturer with ID '{m.LecturerId}' not found.");

                var isLecturer = lecturer.UserRoles.Any(ur => ur.Role.Name == nameof(UserRole.Lecturer) || ur.Role.Name == nameof(UserRole.Admin));
                if (!isLecturer || lecturer.AccountStatus != AccountStatus.Active || lecturer.ApprovalStatus != ApprovalStatus.Approved || lecturer.EmailVerificationStatus != EmailVerificationStatus.Verified)
                {
                    throw new InvalidOperationException($"User '{lecturer.FullName}' does not have the Lecturer role and cannot be added to a committee.");
                }

                var memberRole = NormalizeMemberRole(m.MemberRole);
                if (committee.Members.Any(x => string.Equals(x.MemberRole, memberRole, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException($"The {memberRole} role can be assigned only once per committee.");

                committee.Members.Add(new CommitteeMember
                {
                    Committee = committee,
                    LecturerId = m.LecturerId,
                    MemberRole = memberRole
                });
            }
        }

        _context.DefenseCommittees.Add(committee);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCommitteeByIdAsync(committee.Id, cancellationToken);
    }

    public async Task DeleteCommitteeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var committee = await _context.DefenseCommittees
            .Include(c => c.Members)
            .Include(c => c.Slots)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{id}' was not found.");

        _context.CommitteeMembers.RemoveRange(committee.Members);
        _context.DefenseSlots.RemoveRange(committee.Slots);
        _context.DefenseCommittees.Remove(committee);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<CommitteeMemberDto> AddMemberAsync(
        Guid committeeId,
        AddCommitteeMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var committee = await _context.DefenseCommittees
            .FirstOrDefaultAsync(c => c.Id == committeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{committeeId}' was not found.");

        var lecturer = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.LecturerId, cancellationToken)
            ?? throw new KeyNotFoundException($"Lecturer with ID '{request.LecturerId}' was not found.");

        var isLecturer = lecturer.UserRoles.Any(ur => ur.Role.Name == nameof(UserRole.Lecturer) || ur.Role.Name == nameof(UserRole.Admin));
        if (!isLecturer || lecturer.AccountStatus != AccountStatus.Active || lecturer.ApprovalStatus != ApprovalStatus.Approved || lecturer.EmailVerificationStatus != EmailVerificationStatus.Verified)
        {
            throw new InvalidOperationException($"User '{lecturer.FullName}' does not have the Lecturer role and cannot be added to a committee.");
        }

        var existing = await _context.CommitteeMembers
            .AnyAsync(m => m.CommitteeId == committeeId && m.LecturerId == request.LecturerId, cancellationToken);
        if (existing)
            throw new InvalidOperationException("This lecturer is already a member of this committee.");

        var memberRole = NormalizeMemberRole(request.MemberRole);
        if (await _context.CommitteeMembers.AnyAsync(m => m.CommitteeId == committeeId &&
                string.Equals(m.MemberRole, memberRole), cancellationToken))
            throw new InvalidOperationException($"The {memberRole} role is already assigned to this committee.");
        if (await _context.CommitteeMembers.CountAsync(m => m.CommitteeId == committeeId, cancellationToken) >= 3)
            throw new InvalidOperationException("A defense committee can contain exactly three role assignments.");

        var member = new CommitteeMember
        {
            CommitteeId = committeeId,
            LecturerId = request.LecturerId,
            MemberRole = memberRole
        };

        _context.CommitteeMembers.Add(member);
        await _context.SaveChangesAsync(cancellationToken);

        return new CommitteeMemberDto
        {
            Id = member.Id,
            LecturerId = member.LecturerId,
            LecturerName = lecturer.FullName,
            LecturerEmail = lecturer.Email,
            MemberRole = member.MemberRole
        };
    }

    public async Task RemoveMemberAsync(Guid committeeId, Guid memberId, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var member = await _context.CommitteeMembers
            .FirstOrDefaultAsync(m => m.Id == memberId && m.CommitteeId == committeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Committee member '{memberId}' was not found.");

        _context.CommitteeMembers.Remove(member);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<DefenseSlotDto> AssignSlotAsync(
        Guid committeeId,
        AssignDefenseSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var committee = await _context.DefenseCommittees
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.Id == committeeId, cancellationToken)
                ?? throw new KeyNotFoundException($"Defense committee with ID '{committeeId}' was not found.");
    
            var start = request.ScheduledTime.ToUniversalTime();
            var end = (request.EndTime ?? start.AddMinutes(20)).ToUniversalTime();
            if (start <= DateTimeOffset.UtcNow)
                throw new ArgumentException("Defense slot must be scheduled in the future.");
            if (start.UtcDateTime.Date != committee.DefenseDate.UtcDateTime.Date)
                throw new ArgumentException("Defense slot must be scheduled on the committee's defense date.");
            if (end - start != TimeSpan.FromMinutes(20))
                throw new ArgumentException("Each defense slot must be exactly 20 minutes.");
            if (string.IsNullOrWhiteSpace(request.Room))
                throw new ArgumentException("A room is required for the defense day.");
    
            var registration = await _context.TopicRegistrations
                .Include(r => r.Student)
                .Include(r => r.Topic)
                .FirstOrDefaultAsync(r => r.Id == request.TopicRegistrationId, cancellationToken)
                ?? throw new KeyNotFoundException($"TopicRegistration with ID '{request.TopicRegistrationId}' was not found.");
            if (registration.Status != RegistrationStatus.Approved)
                throw new InvalidOperationException("Can only schedule defense for approved topic registrations.");
    
            var requiredRoles = new[] { "Chairman", "Reviewer", "Supervisor" };
            if (committee.Members.Count != 3 ||
                committee.Members.Select(m => m.LecturerId).Distinct().Count() != 3 ||
                committee.Members.Select(m => m.MemberRole.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 3 ||
                requiredRoles.Any(role => !committee.Members.Any(m => string.Equals(m.MemberRole.Trim(), role, StringComparison.OrdinalIgnoreCase))))
                throw new InvalidOperationException("A defense committee must contain exactly three different lecturers: Chairman, Reviewer and Supervisor.");
            if (!committee.Members.Any(m =>
                    m.LecturerId == registration.Topic!.SupervisorId &&
                    string.Equals(m.MemberRole.Trim(), "Supervisor", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("The committee Supervisor must be the actual Supervisor assigned to the topic.");
    
            var alreadyScheduled = await _context.DefenseSlots
                .AnyAsync(s => s.TopicRegistrationId == request.TopicRegistrationId && s.Status.ToUpper() != "CANCELLED", cancellationToken);
            if (alreadyScheduled)
                throw new InvalidOperationException("This topic registration already has an active defense schedule.");
    
            // All sessions on one defense date share one room and run sequentially, without overlap.
            var dayStart = new DateTimeOffset(start.UtcDateTime.Date, TimeSpan.Zero);
            var dayEnd = dayStart.AddDays(1);
            var existingDaySlots = await _context.DefenseSlots
                .Where(s => s.ScheduledTime >= dayStart && s.ScheduledTime < dayEnd && s.Status.ToUpper() != "CANCELLED")
                .ToListAsync(cancellationToken);
            var normalizedRoom = request.Room.Trim();
            if (existingDaySlots.Any(s => !string.Equals(s.Room?.Trim(), normalizedRoom, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("All defense sessions on the same day must use one shared room.");
            foreach (var existing in existingDaySlots)
            {
                var existingEnd = existing.EndTime ?? existing.ScheduledTime.AddMinutes(20);
                if (start < existingEnd && end > existing.ScheduledTime)
                    throw new InvalidOperationException("Defense sessions on the same day must run sequentially and must not overlap.");
            }
    
            var slot = new DefenseSlot
            {
                CommitteeId = committeeId,
                TopicRegistrationId = request.TopicRegistrationId,
                ScheduledTime = start,
                EndTime = end,
                Room = normalizedRoom,
                Status = "Scheduled"
            };
            _context.DefenseSlots.Add(slot);
            await _context.SaveChangesAsync(cancellationToken);
    
            var response = new DefenseSlotDto
            {
                Id = slot.Id,
                CommitteeId = slot.CommitteeId,
                TopicRegistrationId = slot.TopicRegistrationId,
                StudentName = registration.Student?.FullName ?? string.Empty,
                TopicTitle = registration.Topic?.Title ?? string.Empty,
                ScheduledTime = slot.ScheduledTime,
                EndTime = slot.EndTime ?? slot.ScheduledTime.AddMinutes(20),
                Room = slot.Room,
                Status = slot.Status
            };
            await transaction.CommitAsync(cancellationToken);
            return response;
        });
    }
    public async Task<DefenseSlotDto> UpdateSlotStatusAsync(
        Guid slotId,
        UpdateDefenseSlotStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var slot = await _context.DefenseSlots
            .Include(s => s.TopicRegistration)!.ThenInclude(r => r!.Student)
            .Include(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .FirstOrDefaultAsync(s => s.Id == slotId, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense slot '{slotId}' was not found.");

        var requestedStatus = request.Status.Trim();
        var allowedStatuses = new[] { "Scheduled", "Completed", "Cancelled" };
        var canonicalStatus = allowedStatuses.FirstOrDefault(
            status => string.Equals(status, requestedStatus, StringComparison.OrdinalIgnoreCase));
        if (canonicalStatus is null)
            throw new ArgumentException("Status must be Scheduled, Completed or Cancelled.");
        if (!string.Equals(slot.Status, "Scheduled", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(slot.Status, canonicalStatus, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Completed or cancelled defense slots are terminal; create a new slot to reschedule.");

        slot.Status = canonicalStatus;
        await _context.SaveChangesAsync(cancellationToken);

        return new DefenseSlotDto
        {
            Id = slot.Id,
            CommitteeId = slot.CommitteeId,
            TopicRegistrationId = slot.TopicRegistrationId,
            StudentName = slot.TopicRegistration?.Student?.FullName ?? string.Empty,
            TopicTitle = slot.TopicRegistration?.Topic?.Title ?? string.Empty,
            ScheduledTime = slot.ScheduledTime,
            EndTime = slot.EndTime ?? slot.ScheduledTime.AddMinutes(20),
            Room = slot.Room,
            Status = slot.Status
        };
    }

    private void EnsureCanManage()
    {
        if (!IsAdmin)
            throw new UnauthorizedAccessException("Only administrators can manage defense schedules.");
    }

    private static string NormalizeMemberRole(string? role)
    {
        var value = role?.Trim();
        return new[] { "Chairman", "Reviewer", "Supervisor" }
            .FirstOrDefault(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Committee roles must be Chairman, Reviewer or Supervisor.");
    }

    private bool CanViewSlot(DefenseSlot slot)
    {
        if (IsAdmin) return true;
        var registration = slot.TopicRegistration;
        if (registration is null) return false;

        if (IsLecturer)
        {
            var supervisesTopic = registration.Topic?.SupervisorId == _currentUserService.UserId;
            var assignedChairOrReviewer = slot.Committee?.Members.Any(m =>
                m.LecturerId == _currentUserService.UserId &&
                (string.Equals(m.MemberRole, "Chairman", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(m.MemberRole, "Reviewer", StringComparison.OrdinalIgnoreCase))) == true;
            return supervisesTopic || assignedChairOrReviewer;
        }

        return string.Equals(_currentUserService.Role, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase) &&
               registration.StudentId == _currentUserService.UserId;
    }

    private DefenseCommitteeDto MapCommitteeToDto(DefenseCommittee c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        DefenseDate = c.DefenseDate,
        AcademicYear = c.AcademicYear,
        Semester = c.Semester,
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
        Slots = c.Slots.Where(CanViewSlot).Select(s => new DefenseSlotDto
        {
            Id = s.Id,
            CommitteeId = s.CommitteeId,
            TopicRegistrationId = s.TopicRegistrationId,
            StudentName = s.TopicRegistration?.Student?.FullName ?? string.Empty,
            TopicTitle = s.TopicRegistration?.Topic?.Title ?? string.Empty,
            ScheduledTime = s.ScheduledTime,
            EndTime = s.EndTime ?? s.ScheduledTime.AddMinutes(20),
            Room = s.Room,
            Status = s.Status
        }).ToList(),
        CreatedAt = c.CreatedAt
    };
}
