
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    // BR-DEF-02: Admin phân công giảng viên vào từng vị trí của hội đồng
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class CommitteeMemberController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public CommitteeMemberController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/CommitteeMember
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var members = await _context.CommitteeMembers
                .Include(m => m.Committee)
                .Include(m => m.Lecturer)
                .ToListAsync();

            return Ok(members);
        }

        // GET: api/CommitteeMember/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var member = await _context.CommitteeMembers
                .Include(m => m.Committee)
                .Include(m => m.Lecturer)
                .FirstOrDefaultAsync(m => m.CommitteeMemberId == id);

            if (member == null)
            {
                return NotFound();
            }

            return Ok(member);
        }

        // POST: api/CommitteeMember
        [HttpPost]
        public async Task<IActionResult> Create(CommitteeMember member)
        {
            var committee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c =>
                    c.CommitteeId == member.CommitteeId &&
                    !c.IsDeleted);

            if (committee == null)
            {
                return BadRequest("Committee does not exist.");
            }

            var lecturer = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == member.LecturerId &&
                    u.Role == "Lecturer" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (lecturer == null)
            {
                return BadRequest("Lecturer does not exist or is inactive.");
            }

            var ruleError = await ValidateMemberRulesAsync(member, null);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            member.Committee = null!;
            member.Lecturer = null!;

            _context.CommitteeMembers.Add(member);
            await _context.SaveChangesAsync();

            return Ok(member);
        }

        // PUT: api/CommitteeMember/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CommitteeMember member)
        {
            if (id != member.CommitteeMemberId)
            {
                return BadRequest();
            }

            var existingMember = await _context.CommitteeMembers
                .FirstOrDefaultAsync(m => m.CommitteeMemberId == id);

            if (existingMember == null)
            {
                return NotFound();
            }

            var committee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c =>
                    c.CommitteeId == member.CommitteeId &&
                    !c.IsDeleted);

            if (committee == null)
            {
                return BadRequest("Committee does not exist.");
            }

            var lecturer = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == member.LecturerId &&
                    u.Role == "Lecturer" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (lecturer == null)
            {
                return BadRequest("Lecturer does not exist or is inactive.");
            }

            // Hội đồng cũ cũng không được thay đổi nếu lịch đã công bố
            if (await IsCommitteeInPublishedScheduleAsync(existingMember.CommitteeId))
            {
                return BadRequest("Cannot change the committee of a published schedule. Unpublish it first.");
            }

            var ruleError = await ValidateMemberRulesAsync(member, id);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            existingMember.CommitteeId = member.CommitteeId;
            existingMember.LecturerId = member.LecturerId;
            existingMember.Role = member.Role;

            await _context.SaveChangesAsync();

            return Ok(existingMember);
        }

        // DELETE: api/CommitteeMember/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var member = await _context.CommitteeMembers
                .FirstOrDefaultAsync(m => m.CommitteeMemberId == id);

            if (member == null)
            {
                return NotFound();
            }

            if (await IsCommitteeInPublishedScheduleAsync(member.CommitteeId))
            {
                return BadRequest("Cannot change the committee of a published schedule. Unpublish it first.");
            }

            _context.CommitteeMembers.Remove(member);
            await _context.SaveChangesAsync();

            return Ok();
        }

        // PATCH: api/CommitteeMember/5/replace
        // BR-DEF-14: giảng viên vắng mặt -> Admin thay bằng giảng viên khác, giữ nguyên vai trò.
        // Dùng được cả khi lịch đã công bố, miễn giảng viên vắng chưa chấm điểm và kết quả chưa khóa.
        [HttpPatch("{id}/replace")]
        public async Task<IActionResult> Replace(int id, ReplaceLecturerRequest request)
        {
            var member = await _context.CommitteeMembers
                .FirstOrDefaultAsync(m => m.CommitteeMemberId == id);

            if (member == null)
            {
                return NotFound();
            }

            if (request.LecturerId == member.LecturerId)
            {
                return BadRequest("The new lecturer is the same as the current one.");
            }

            var lecturer = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == request.LecturerId &&
                    u.Role == "Lecturer" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (lecturer == null)
            {
                return BadRequest("Lecturer does not exist or is inactive.");
            }

            // BR-DEF-06: người thay không được đang giữ vị trí khác trong cùng hội đồng
            var alreadyInCommittee = await _context.CommitteeMembers
                .AnyAsync(m =>
                    m.CommitteeId == member.CommitteeId &&
                    m.CommitteeMemberId != id &&
                    m.LecturerId == request.LecturerId);

            if (alreadyInCommittee)
            {
                return BadRequest("This lecturer already holds another position in the committee.");
            }

            var schedules = await _context.DefenseSchedules
                .Where(s => s.CommitteeId == member.CommitteeId && !s.IsDeleted)
                .ToListAsync();

            if (schedules.Any(s => s.IsResultLocked))
            {
                return BadRequest("Results are locked. The committee can no longer be changed.");
            }

            var scheduleIds = schedules.Select(s => s.ScheduleId).ToList();

            var hasScored = await _context.DefenseScores
                .AnyAsync(sc =>
                    scheduleIds.Contains(sc.ScheduleId) &&
                    sc.LecturerId == member.LecturerId);

            if (hasScored)
            {
                return BadRequest("This lecturer has already entered scores and cannot be replaced.");
            }

            // Nếu Supervisor (GVHD) vắng, người thay đảm nhận vị trí Supervisor cho phiên đó
            // (ngoại lệ của BR-DEF-03 theo BR-DEF-14).
            member.LecturerId = request.LecturerId!.Value;

            await _context.SaveChangesAsync();

            return Ok(member);
        }

        // ================= Kiểm tra nghiệp vụ =================

        private async Task<bool> IsCommitteeInPublishedScheduleAsync(int committeeId)
        {
            return await _context.DefenseSchedules
                .AnyAsync(s =>
                    s.CommitteeId == committeeId &&
                    !s.IsDeleted &&
                    (s.IsPublished || s.IsResultLocked));
        }

        // BR-DEF-01, BR-DEF-03, BR-DEF-06
        private async Task<string?> ValidateMemberRulesAsync(CommitteeMember member, int? excludeMemberId)
        {
            if (!DefenseRules.IsValidRole(member.Role))
            {
                return "Role must be Chairman, Reviewer or Supervisor.";
            }

            if (await IsCommitteeInPublishedScheduleAsync(member.CommitteeId))
            {
                return "Cannot change the committee of a published schedule. Unpublish it first.";
            }

            var otherMembers = await _context.CommitteeMembers
                .Where(m =>
                    m.CommitteeId == member.CommitteeId &&
                    (excludeMemberId == null || m.CommitteeMemberId != excludeMemberId))
                .ToListAsync();

            // BR-DEF-01: đúng 3 giảng viên
            if (otherMembers.Count >= DefenseRules.CommitteeSize)
            {
                return "Committee already has 3 members.";
            }

            // BR-DEF-01: mỗi vai trò chỉ 1 người
            if (otherMembers.Any(m => m.Role == member.Role))
            {
                return $"Role {member.Role} is already assigned in this committee.";
            }

            // BR-DEF-06: 1 giảng viên không giữ 2 vị trí trong cùng hội đồng
            if (otherMembers.Any(m => m.LecturerId == member.LecturerId))
            {
                return "A lecturer cannot hold two positions in the same committee.";
            }

            // Các nhóm (lịch bảo vệ) đang dùng hội đồng này
            var schedules = await _context.DefenseSchedules
                .Include(s => s.Topic)
                .Where(s =>
                    s.CommitteeId == member.CommitteeId &&
                    !s.IsDeleted &&
                    s.Status != DefenseRules.ScheduleCancelled)
                .ToListAsync();

            // BR-DEF-03: Supervisor phải là GVHD của đề tài; GVHD phải giữ vai trò Supervisor
            foreach (var schedule in schedules)
            {
                var topicError = DefenseRules.ValidateMembersForTopic(
                    new[] { (member.LecturerId, member.Role) },
                    schedule.Topic?.SupervisorId);

                if (topicError != null)
                {
                    return topicError;
                }
            }

            // BR-DEF-06: giảng viên có thể ở nhiều hội đồng (Supervisor nhóm này, Chairman nhóm khác)
            // nhưng không được trùng giờ với phiên của hội đồng khác
            var otherSessions = await _context.DefenseSchedules
                .Where(s =>
                    !s.IsDeleted &&
                    s.Status != DefenseRules.ScheduleCancelled &&
                    s.CommitteeId != null &&
                    s.CommitteeId != member.CommitteeId &&
                    s.Committee != null &&
                    s.Committee.Members.Any(m => m.LecturerId == member.LecturerId))
                .ToListAsync();

            foreach (var schedule in schedules)
            {
                var hasConflict = otherSessions.Any(o =>
                    schedule.StartTime.HasValue && schedule.EndTime.HasValue &&
                    o.StartTime.HasValue && o.EndTime.HasValue &&
                    DefenseRules.IsTimeOverlap(
                        schedule.StartTime.Value, schedule.EndTime.Value,
                        o.StartTime.Value, o.EndTime.Value));

                if (hasConflict)
                {
                    return "Lecturer has another defense session at the same time.";
                }
            }

            return null;
        }
    }
}
