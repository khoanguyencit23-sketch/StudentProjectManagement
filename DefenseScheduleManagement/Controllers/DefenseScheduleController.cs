
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DefenseScheduleController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseScheduleController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/DefenseSchedule
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var schedules = await _context.DefenseSchedules
                .Where(s => !s.IsDeleted)
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                .Include(s => s.Committee)
                    .ThenInclude(c => c!.Members)
                .Include(s => s.Students)
                    .ThenInclude(ss => ss.Student)
                .ToListAsync();

            return Ok(schedules);
        }

        // GET: api/DefenseSchedule/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var schedule = await _context.DefenseSchedules
                .Where(s => s.ScheduleId == id && !s.IsDeleted)
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                .Include(s => s.Committee)
                    .ThenInclude(c => c!.Members)
                .Include(s => s.Students)
                    .ThenInclude(ss => ss.Student)
                .FirstOrDefaultAsync();

            if (schedule == null)
            {
                return NotFound();
            }

            // Lecturer / Student chỉ xem được lịch đã công bố mà mình tham gia
            if (!User.IsInRole("Admin") && !IsParticipant(schedule, UserClaims.GetUserId(User)))
            {
                return Forbid();
            }

            return Ok(schedule);
        }

        // GET: api/DefenseSchedule/my
        // BR-DEF-11: sinh viên xem đề tài, GVHD; lịch + hội đồng khi đã công bố
        // BR-DEF-12: giảng viên xem các nhóm mình hướng dẫn (ngày, giờ bảo vệ)
        //            và vai trò của mình trong hội đồng của từng nhóm
        [Authorize(Roles = "Lecturer,Student")]
        [HttpGet("my")]
        public async Task<IActionResult> GetMySchedules()
        {
            var userId = UserClaims.GetUserId(User);

            if (userId == null)
            {
                return Unauthorized();
            }

            if (User.IsInRole("Student"))
            {
                // Đề tài đã đăng ký thành công (Approved) của sinh viên
                var registrations = await _context.TopicRegistrations
                    .Include(r => r.Topic)
                        .ThenInclude(t => t!.Supervisor)
                    .Where(r =>
                        r.StudentId == userId.Value &&
                        r.Status == DefenseRules.RegistrationApproved &&
                        r.Topic != null &&
                        !r.Topic.IsDeleted)
                    .ToListAsync();

                var topicIds = registrations.Select(r => r.TopicId!.Value).ToList();

                // Chỉ lịch đã công bố mới hiện ngày, giờ, phòng, hội đồng
                var schedules = await ScheduleViewQuery()
                    .Where(s =>
                        topicIds.Contains(s.TopicId) &&
                        s.IsPublished &&
                        s.Status != DefenseRules.ScheduleCancelled)
                    .ToListAsync();

                var result = registrations.Select(r =>
                {
                    // Ưu tiên lịch có tên sinh viên (lịch bù khi vắng mặt), nếu chưa xếp thì lấy lịch của đề tài
                    var schedule =
                        schedules.FirstOrDefault(s =>
                            s.TopicId == r.TopicId &&
                            s.Students.Any(ss => ss.StudentId == userId.Value)) ??
                        schedules
                            .Where(s => s.TopicId == r.TopicId)
                            .OrderBy(s => s.StartTime)
                            .FirstOrDefault();
                    var supervisor = r.Topic!.Supervisor;

                    return new
                    {
                        r.TopicId,
                        TopicTitle = r.Topic.Title,
                        Supervisor = supervisor == null ? null : new
                        {
                            supervisor.UserId,
                            supervisor.Fullname,
                            supervisor.Email
                        },
                        HasSchedule = schedule != null,
                        Schedule = schedule == null ? null : ToScheduleView(schedule)
                    };
                }).ToList();

                return Ok(result);
            }

            // ===== Giảng viên (BR-DEF-12) =====

            // 1) Các nhóm mình hướng dẫn = đề tài mình là GVHD và đã có sinh viên được duyệt
            var supervisedTopics = await _context.Topics
                .Where(t => t.SupervisorId == userId.Value && !t.IsDeleted)
                .ToListAsync();

            var supervisedIds = supervisedTopics.Select(t => t.TopicId).ToList();

            var groupMembers = await _context.TopicRegistrations
                .Include(r => r.Student)
                .Where(r =>
                    r.TopicId != null &&
                    supervisedIds.Contains(r.TopicId.Value) &&
                    r.Status == DefenseRules.RegistrationApproved)
                .ToListAsync();

            // Lịch đã công bố của nhóm mình hướng dẫn + các phiên mình ngồi hội đồng
            var publishedSchedules = await ScheduleViewQuery()
                .Where(s =>
                    s.IsPublished &&
                    s.Status != DefenseRules.ScheduleCancelled &&
                    (supervisedIds.Contains(s.TopicId) ||
                     (s.Committee != null &&
                      s.Committee.Members.Any(m => m.LecturerId == userId.Value))))
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            var supervisedGroups = supervisedTopics
                .Where(t => groupMembers.Any(r => r.TopicId == t.TopicId))
                .Select(t =>
                {
                    // 1 nhóm có thể có thêm lịch bù cho sinh viên vắng mặt
                    var groupSchedules = publishedSchedules
                        .Where(s => s.TopicId == t.TopicId)
                        .ToList();

                    return new
                    {
                        t.TopicId,
                        TopicTitle = t.Title,
                        Students = groupMembers
                            .Where(r => r.TopicId == t.TopicId)
                            .Select(r => new
                            {
                                r.StudentId,
                                StudentName = r.Student?.Fullname,
                                StudentEmail = r.Student?.Email
                            })
                            .ToList(),
                        HasSchedule = groupSchedules.Any(),
                        Schedules = groupSchedules.Select(s => new
                        {
                            MyRole = s.Committee?.Members
                                .FirstOrDefault(m => m.LecturerId == userId.Value)?.Role,
                            Schedule = ToScheduleView(s)
                        }).ToList()
                    };
                })
                .ToList();

            // 2) Vai trò của mình trong hội đồng của từng nhóm (kể cả nhóm khác)
            var committeeSessions = publishedSchedules
                .Where(s =>
                    s.Committee != null &&
                    s.Committee.Members.Any(m => m.LecturerId == userId.Value))
                .Select(s => new
                {
                    s.TopicId,
                    TopicTitle = s.Topic?.Title,
                    IsMyGroup = supervisedIds.Contains(s.TopicId),
                    MyRole = s.Committee!.Members.First(m => m.LecturerId == userId.Value).Role,
                    Schedule = ToScheduleView(s)
                })
                .ToList();

            return Ok(new
            {
                SupervisedGroups = supervisedGroups,
                CommitteeSessions = committeeSessions
            });
        }

        // POST: api/DefenseSchedule
        // BR-DEF-09: chỉ Admin tạo và phân công lịch bảo vệ
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create(DefenseSchedule schedule)
        {
            var topic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == schedule.TopicId &&
                    !t.IsDeleted);

            if (topic == null)
            {
                return BadRequest("Topic does not exist.");
            }

            var defenseDay = await _context.DefenseDays
                .FirstOrDefaultAsync(d => d.DefenseDayId == schedule.DefenseDayId);

            if (defenseDay == null)
            {
                return BadRequest("Defense day does not exist.");
            }

            // BR-DEF-10: không nhập giờ kết thúc thì tự tính = giờ bắt đầu + 20 phút
            if (schedule.StartTime.HasValue && schedule.EndTime == null)
            {
                schedule.EndTime = schedule.StartTime.Value.AddMinutes(DefenseRules.DefenseDurationMinutes);
            }

            var ruleError = await ValidateScheduleRulesAsync(schedule, topic, defenseDay, null, true);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            // Phòng lấy theo ngày bảo vệ (BR-DEF-08)
            schedule.Location = defenseDay.Room;
            schedule.Status = DefenseRules.ScheduleScheduled;
            schedule.IsPublished = false;
            schedule.PublishedDate = null;
            schedule.IsResultLocked = false;
            schedule.LockedDate = null;
            schedule.CreatedDate = DateTime.Now;
            schedule.IsDeleted = false;

            schedule.Topic = null;
            schedule.DefenseDay = null;
            schedule.Committee = null;
            schedule.Students = new List<DefenseScheduleStudent>();
            schedule.Scores = new List<DefenseScore>();

            _context.DefenseSchedules.Add(schedule);
            await _context.SaveChangesAsync();

            return Ok(schedule);
        }

        // PUT: api/DefenseSchedule/5
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, DefenseSchedule schedule)
        {
            if (id != schedule.ScheduleId)
            {
                return BadRequest();
            }

            var existingSchedule = await _context.DefenseSchedules
                .Include(s => s.Students)
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == id &&
                    !s.IsDeleted);

            if (existingSchedule == null)
            {
                return NotFound();
            }

            if (existingSchedule.IsResultLocked)
            {
                return BadRequest("Results are locked. The schedule can no longer be changed.");
            }

            // Đã công bố thì không đổi đề tài / hội đồng
            if (existingSchedule.IsPublished &&
                (schedule.TopicId != existingSchedule.TopicId ||
                 schedule.CommitteeId != existingSchedule.CommitteeId))
            {
                return BadRequest("Cannot change topic or committee of a published schedule. Unpublish it first.");
            }

            if (schedule.TopicId != existingSchedule.TopicId && existingSchedule.Students.Any())
            {
                return BadRequest("Cannot change the topic because students have been assigned.");
            }

            var topic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == schedule.TopicId &&
                    !t.IsDeleted);

            if (topic == null)
            {
                return BadRequest("Topic does not exist.");
            }

            var defenseDay = await _context.DefenseDays
                .FirstOrDefaultAsync(d => d.DefenseDayId == schedule.DefenseDayId);

            if (defenseDay == null)
            {
                return BadRequest("Defense day does not exist.");
            }

            // BR-DEF-10: không nhập giờ kết thúc thì tự tính = giờ bắt đầu + 20 phút
            if (schedule.StartTime.HasValue && schedule.EndTime == null)
            {
                schedule.EndTime = schedule.StartTime.Value.AddMinutes(DefenseRules.DefenseDurationMinutes);
            }

            // Lịch đã công bố mà giữ nguyên hội đồng thì không kiểm tra lại hội đồng
            // (có thể đã thay giảng viên vắng mặt theo BR-DEF-14)
            var checkCommittee = !existingSchedule.IsPublished ||
                                 schedule.CommitteeId != existingSchedule.CommitteeId;

            var ruleError = await ValidateScheduleRulesAsync(schedule, topic, defenseDay, id, checkCommittee);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            existingSchedule.TopicId = schedule.TopicId;
            existingSchedule.DefenseDayId = schedule.DefenseDayId;
            existingSchedule.CommitteeId = schedule.CommitteeId;
            existingSchedule.StartTime = schedule.StartTime;
            existingSchedule.EndTime = schedule.EndTime;
            existingSchedule.Location = defenseDay.Room;
            existingSchedule.Notes = schedule.Notes;
            existingSchedule.Status = schedule.Status;

            await _context.SaveChangesAsync();

            return Ok(existingSchedule);
        }

        // PATCH: api/DefenseSchedule/5/publish
        // Công bố lịch: hội đồng đủ 3 người hợp lệ và đã có sinh viên
        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:int}/publish")]
        public async Task<IActionResult> Publish(int id)
        {
            var schedule = await _context.DefenseSchedules
                .Include(s => s.Topic)
                .Include(s => s.Students)
                .Include(s => s.DefenseDay)
                .Include(s => s.Committee)
                    .ThenInclude(c => c!.Members)
                .FirstOrDefaultAsync(s => s.ScheduleId == id && !s.IsDeleted);

            if (schedule == null)
            {
                return NotFound();
            }

            if (schedule.Status == DefenseRules.ScheduleCancelled)
            {
                return BadRequest("Cannot publish a cancelled schedule.");
            }

            if (schedule.IsPublished)
            {
                return BadRequest("Schedule is already published.");
            }

            var committee = schedule.Committee;

            if (committee == null || committee.IsDeleted)
            {
                return BadRequest("Schedule has no committee.");
            }

            // BR-DEF-01, BR-DEF-03: hội đồng của nhóm phải đủ 3 người và Supervisor = GVHD đề tài
            var committeeError = DefenseRules.ValidateCommitteeComposition(
                committee.Members.Select(m => (m.LecturerId, m.Role)),
                schedule.Topic?.SupervisorId);

            if (committeeError != null)
            {
                return BadRequest(committeeError);
            }

            if (!schedule.Students.Any())
            {
                return BadRequest("Schedule has no students.");
            }

            schedule.IsPublished = true;
            schedule.PublishedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(schedule);
        }

        // PATCH: api/DefenseSchedule/5/unpublish
        // Hủy công bố để chỉnh hội đồng (chỉ khi chưa có điểm)
        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:int}/unpublish")]
        public async Task<IActionResult> Unpublish(int id)
        {
            var schedule = await _context.DefenseSchedules
                .FirstOrDefaultAsync(s => s.ScheduleId == id && !s.IsDeleted);

            if (schedule == null)
            {
                return NotFound();
            }

            if (!schedule.IsPublished)
            {
                return BadRequest("Schedule is not published.");
            }

            var hasScores = await _context.DefenseScores.AnyAsync(sc => sc.ScheduleId == id);

            if (schedule.IsResultLocked || hasScores)
            {
                return BadRequest("Cannot unpublish a schedule that already has scores.");
            }

            schedule.IsPublished = false;
            schedule.PublishedDate = null;

            await _context.SaveChangesAsync();

            return Ok(schedule);
        }

        // DELETE: api/DefenseSchedule/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var schedule = await _context.DefenseSchedules
                .Include(s => s.Students)
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == id &&
                    !s.IsDeleted);

            if (schedule == null)
            {
                return NotFound();
            }

            if (schedule.Students.Any())
            {
                return BadRequest(
                    "Cannot delete this schedule because it has students.");
            }

            var hasScores = await _context.DefenseScores.AnyAsync(sc => sc.ScheduleId == id);

            if (schedule.IsResultLocked || hasScores)
            {
                return BadRequest("Cannot delete this schedule because it has scores.");
            }

            schedule.IsDeleted = true;

            await _context.SaveChangesAsync();

            return Ok();
        }

        // ================= Xem lịch (BR-DEF-11, BR-DEF-12) =================

        private IQueryable<DefenseSchedule> ScheduleViewQuery()
        {
            return _context.DefenseSchedules
                .Where(s => !s.IsDeleted)
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                .Include(s => s.Committee)
                    .ThenInclude(c => c!.Members)
                        .ThenInclude(m => m.Lecturer)
                .Include(s => s.Students)
                    .ThenInclude(ss => ss.Student);
        }

        // Chỉ trả các trường cần xem, không trả Password của User
        private static object ToScheduleView(DefenseSchedule s)
        {
            return new
            {
                s.ScheduleId,
                DefenseDate = s.DefenseDay?.DefenseDate,
                s.StartTime,
                s.EndTime,
                Room = s.Location ?? s.DefenseDay?.Room,
                Committee = s.Committee == null ? null : new
                {
                    s.Committee.CommitteeId,
                    s.Committee.Name,
                    Members = s.Committee.Members
                        .OrderBy(m => Array.IndexOf(DefenseRules.CommitteeRoles, m.Role))
                        .Select(m => new
                        {
                            m.LecturerId,
                            LecturerName = m.Lecturer?.Fullname,
                            m.Role
                        })
                        .ToList()
                },
                Students = s.Students.Select(ss => new
                {
                    ss.StudentId,
                    StudentName = ss.Student?.Fullname
                }).ToList()
            };
        }

        // ================= Kiểm tra nghiệp vụ =================

        private static bool IsParticipant(DefenseSchedule schedule, int? userId)
        {
            if (!schedule.IsPublished || userId == null)
            {
                return false;
            }

            return schedule.Students.Any(ss => ss.StudentId == userId.Value) ||
                   (schedule.Committee != null &&
                    schedule.Committee.Members.Any(m => m.LecturerId == userId.Value));
        }

        // BR-DEF-03, BR-DEF-06, BR-DEF-08, BR-DEF-09
        private async Task<string?> ValidateScheduleRulesAsync(
            DefenseSchedule schedule, Topic topic, DefenseDay defenseDay, int? excludeScheduleId,
            bool checkCommittee)
        {
            if (topic.SupervisorId == null)
            {
                return "Topic has no supervisor.";
            }

            // Mỗi lịch ứng với 1 nhóm sinh viên đã được duyệt đề tài
            var hasApprovedStudents = await _context.TopicRegistrations
                .AnyAsync(r =>
                    r.TopicId == topic.TopicId &&
                    r.Status == DefenseRules.RegistrationApproved);

            if (!hasApprovedStudents)
            {
                return "Topic has no approved student group.";
            }

            // Một đề tài có thể có thêm lịch bù cho sinh viên vắng mặt (BR-DEF-13);
            // mỗi sinh viên chỉ thuộc 1 lịch còn hiệu lực (kiểm tra ở DefenseScheduleStudentController).

            var timeError = DefenseRules.ValidateScheduleTime(
                schedule.StartTime, schedule.EndTime, defenseDay.DefenseDate);

            if (timeError != null)
            {
                return timeError;
            }

            // BR-DEF-08: 1 phòng / ngày -> các nhóm không được chồng giờ
            var sameDaySchedules = await _context.DefenseSchedules
                .Where(s =>
                    s.DefenseDayId == defenseDay.DefenseDayId &&
                    !s.IsDeleted &&
                    s.Status != DefenseRules.ScheduleCancelled &&
                    (excludeScheduleId == null || s.ScheduleId != excludeScheduleId))
                .ToListAsync();

            var isOverlap = sameDaySchedules.Any(s =>
                s.StartTime.HasValue &&
                s.EndTime.HasValue &&
                DefenseRules.IsTimeOverlap(
                    schedule.StartTime!.Value, schedule.EndTime!.Value,
                    s.StartTime.Value, s.EndTime.Value));

            if (isOverlap)
            {
                return "Time overlaps another group on the same day (single defense room).";
            }

            // Hội đồng có thể gán sau; bắt buộc phải có khi công bố lịch
            if (schedule.CommitteeId == null || !checkCommittee)
            {
                return null;
            }

            var committee = await _context.DefenseCommittees
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.CommitteeId == schedule.CommitteeId && !c.IsDeleted);

            if (committee == null)
            {
                return "Committee does not exist.";
            }

            // BR-DEF-03: Supervisor của hội đồng phải là GVHD của nhóm
            // (nhiều nhóm dùng chung 1 hội đồng thì phải cùng GVHD)
            var committeeError = DefenseRules.ValidateMembersForTopic(
                committee.Members.Select(m => (m.LecturerId, m.Role)),
                topic.SupervisorId);

            if (committeeError != null)
            {
                return committeeError;
            }

            // BR-DEF-06: thành viên hội đồng không bị trùng giờ với phiên khác mình tham gia
            var lecturerIds = committee.Members.Select(m => m.LecturerId).ToList();

            var otherSessions = await _context.DefenseSchedules
                .Where(s =>
                    !s.IsDeleted &&
                    s.Status != DefenseRules.ScheduleCancelled &&
                    (excludeScheduleId == null || s.ScheduleId != excludeScheduleId) &&
                    s.Committee != null &&
                    s.Committee.Members.Any(m => lecturerIds.Contains(m.LecturerId)))
                .ToListAsync();

            var hasConflict = otherSessions.Any(o =>
                o.StartTime.HasValue &&
                o.EndTime.HasValue &&
                DefenseRules.IsTimeOverlap(
                    schedule.StartTime!.Value, schedule.EndTime!.Value,
                    o.StartTime.Value, o.EndTime.Value));

            if (hasConflict)
            {
                return "A committee member has another defense session at the same time.";
            }

            return null;
        }
    }
}
