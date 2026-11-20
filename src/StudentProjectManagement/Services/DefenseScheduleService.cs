using Microsoft.EntityFrameworkCore;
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
        var viewerId = _currentUserService.UserId;
        var query = _context.DefenseCommittees
            .Include(c => c.Members).ThenInclude(m => m.Lecturer)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Student)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .AsQueryable();

        if (!IsAdmin)
        {
            if (viewerId is not Guid userId)
                throw new UnauthorizedAccessException("An authenticated user is required to view defense schedules.");

            if (IsLecturer)
            {
                query = query.Where(c =>
                    c.CreatedBy == userId ||
                    c.Members.Any(m => m.LecturerId == userId &&
                        (m.MemberRole == "Chairman" || m.MemberRole == "Reviewer")) ||
                    c.Slots.Any(s => s.TopicRegistration != null &&
                        s.TopicRegistration.Topic != null &&
                        s.TopicRegistration.Topic.SupervisorId == userId));
            }
            else if (string.Equals(_currentUserService.Role, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase))
            {
                // Students can see only their own scheduled defense, never other groups in the same committee.
                query = query.Where(c => c.Slots.Any(s =>
                    s.Status == "Scheduled" && s.TopicRegistration != null &&
                    s.TopicRegistration.StudentId == userId));
            }
            else
            {
                throw new UnauthorizedAccessException("This account cannot view defense schedules.");
            }
        }

        var committees = await query
            .OrderByDescending(c => c.DefenseDate)
            .ToListAsync(cancellationToken);

        if (!IsAdmin && viewerId is Guid currentViewerId)
        {
            foreach (var committee in committees)
            {
                if (IsLecturer)
                {
                    var isChairmanOrReviewer = committee.Members.Any(m =>
                        m.LecturerId == currentViewerId &&
                        (m.MemberRole == "Chairman" || m.MemberRole == "Reviewer"));

                    if (!isChairmanOrReviewer)
                    {
                        committee.Slots = committee.Slots
                            .Where(s => s.TopicRegistration?.Topic?.SupervisorId == currentViewerId)
                            .ToList();
                    }
                }
                else
                {
                    committee.Slots = committee.Slots
                        .Where(s => s.Status == "Scheduled" &&
                                    s.TopicRegistration?.StudentId == currentViewerId)
                        .ToList();
                }
            }
        }

        return committees.Select(MapCommitteeToDto).ToList();
    }

        public Task<IReadOnlyCollection<DefenseCommitteeDto>> GetMyScheduleAsync(CancellationToken cancellationToken = default) =>
        GetCommitteesAsync(cancellationToken);

    public async Task<DefenseCommitteeDto> GetCommitteeByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var visibleCommittees = await GetCommitteesAsync(cancellationToken);
        return visibleCommittees.FirstOrDefault(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{id}' was not found.");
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

                committee.Members.Add(new CommitteeMember
                {
                    Committee = committee,
                    LecturerId = m.LecturerId,
                    MemberRole = string.IsNullOrWhiteSpace(m.MemberRole) ? "Member" : m.MemberRole.Trim()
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

        var member = new CommitteeMember
        {
            CommitteeId = committeeId,
            LecturerId = request.LecturerId,
            MemberRole = string.IsNullOrWhiteSpace(request.MemberRole) ? "Member" : request.MemberRole.Trim()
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

        var committee = await _context.DefenseCommittees
            .FirstOrDefaultAsync(c => c.Id == committeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Defense committee with ID '{committeeId}' was not found.");

        if (request.ScheduledTime <= DateTimeOffset.UtcNow)
            throw new ArgumentException("Defense slot must be scheduled in the future.");
        if (request.ScheduledTime.UtcDateTime.Date != committee.DefenseDate.UtcDateTime.Date)
            throw new ArgumentException("Defense slot must be scheduled on the committee's defense date.");

        var registration = await _context.TopicRegistrations
            .Include(r => r.Student)
            .Include(r => r.Topic)
            .FirstOrDefaultAsync(r => r.Id == request.TopicRegistrationId, cancellationToken)
            ?? throw new KeyNotFoundException($"TopicRegistration with ID '{request.TopicRegistrationId}' was not found.");

        if (registration.Status != RegistrationStatus.Approved)
            throw new InvalidOperationException("Can only schedule defense for approved topic registrations.");

        // 1. Kiểm tra đăng ký đã được xếp lịch bảo vệ đang hoạt động chưa
        var alreadyScheduled = await _context.DefenseSlots
            .AnyAsync(s => s.TopicRegistrationId == request.TopicRegistrationId && s.Status.ToUpper() != "CANCELLED", cancellationToken);
        if (alreadyScheduled)
            throw new InvalidOperationException("This topic registration already has an active defense schedule.");

        // 2. Kiểm tra trùng phòng tại cùng thời điểm
        if (!string.IsNullOrWhiteSpace(request.Room))
        {
            var roomConflict = await _context.DefenseSlots
                .AnyAsync(s => s.Room != null && s.Room.ToLower() == request.Room.Trim().ToLower()
                            && s.ScheduledTime == request.ScheduledTime
                            && s.Status.ToUpper() != "CANCELLED", cancellationToken);
            if (roomConflict)
                throw new InvalidOperationException($"Room '{request.Room.Trim()}' is already booked for another defense at {request.ScheduledTime:HH:mm dd/MM/yyyy}.");
        }

        // 3. Kiểm tra trùng lịch của cùng hội đồng tại cùng thời điểm
        var committeeConflict = await _context.DefenseSlots
            .AnyAsync(s => s.CommitteeId == committeeId
                        && s.ScheduledTime == request.ScheduledTime
                        && s.Status.ToUpper() != "CANCELLED", cancellationToken);
        if (committeeConflict)
            throw new InvalidOperationException($"This committee already has a defense scheduled at {request.ScheduledTime:HH:mm dd/MM/yyyy}.");

        // 4. Kiểm tra sinh viên có bị trùng lịch bảo vệ tại cùng thời điểm
        var studentConflict = await _context.DefenseSlots
            .Include(s => s.TopicRegistration)
            .AnyAsync(s => s.TopicRegistration != null
                        && s.TopicRegistration.StudentId == registration.StudentId
                        && s.ScheduledTime == request.ScheduledTime
                        && s.Status.ToUpper() != "CANCELLED", cancellationToken);
        if (studentConflict)
            throw new InvalidOperationException($"Student '{registration.Student?.FullName}' is already scheduled for another defense at {request.ScheduledTime:HH:mm dd/MM/yyyy}.");

        var slot = new DefenseSlot
        {
            CommitteeId = committeeId,
            TopicRegistrationId = request.TopicRegistrationId,
            ScheduledTime = request.ScheduledTime,
            Room = request.Room?.Trim(),
            Status = "Scheduled"
        };

        _context.DefenseSlots.Add(slot);
        await _context.SaveChangesAsync(cancellationToken);

        return new DefenseSlotDto
        {
            Id = slot.Id,
            CommitteeId = slot.CommitteeId,
            TopicRegistrationId = slot.TopicRegistrationId,
            StudentName = registration.Student?.FullName ?? string.Empty,
            TopicTitle = registration.Topic?.Title ?? string.Empty,
            ScheduledTime = slot.ScheduledTime,
            Room = slot.Room,
            Status = slot.Status
        };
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
            Room = slot.Room,
            Status = slot.Status
        };
    }

    private void EnsureCanManage()
    {
        if (!IsAdmin && !IsLecturer)
            throw new UnauthorizedAccessException("Only lecturers or administrators can manage defense schedules.");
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
        Slots = c.Slots.Select(s => new DefenseSlotDto
        {
            Id = s.Id,
            CommitteeId = s.CommitteeId,
            TopicRegistrationId = s.TopicRegistrationId,
            StudentName = s.TopicRegistration?.Student?.FullName ?? string.Empty,
            TopicTitle = s.TopicRegistration?.Topic?.Title ?? string.Empty,
            ScheduledTime = s.ScheduledTime,
            Room = s.Room,
            Status = s.Status
        }).ToList(),
        CreatedAt = c.CreatedAt
    };
}
