
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    // Xếp sinh viên (nhóm) vào lịch bảo vệ — chỉ Admin (BR-DEF-09)
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class DefenseScheduleStudentController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseScheduleStudentController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/DefenseScheduleStudent
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var students = await _context.DefenseScheduleStudents
                .Include(s => s.Schedule)
                .Include(s => s.Student)
                .ToListAsync();

            return Ok(students);
        }

        // GET: api/DefenseScheduleStudent/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var student = await _context.DefenseScheduleStudents
                .Include(s => s.Schedule)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s =>
                    s.DefenseScheduleStudentId == id);

            if (student == null)
            {
                return NotFound();
            }

            return Ok(student);
        }

        // POST: api/DefenseScheduleStudent
        [HttpPost]
        public async Task<IActionResult> Create(DefenseScheduleStudent item)
        {
            var schedule = await _context.DefenseSchedules
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == item.ScheduleId &&
                    !s.IsDeleted);

            if (schedule == null)
            {
                return BadRequest("Defense schedule does not exist.");
            }

            var student = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == item.StudentId &&
                    u.Role == "Student" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (student == null)
            {
                return BadRequest("Student does not exist or is inactive.");
            }

            var alreadyAdded = await _context.DefenseScheduleStudents
                .AnyAsync(s =>
                    s.ScheduleId == item.ScheduleId &&
                    s.StudentId == item.StudentId);

            if (alreadyAdded)
            {
                return BadRequest("Student is already assigned to this schedule.");
            }

            var ruleError = await ValidateStudentRulesAsync(schedule, item.StudentId, null);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            item.Schedule = null!;
            item.Student = null!;

            _context.DefenseScheduleStudents.Add(item);
            await _context.SaveChangesAsync();

            return Ok(item);
        }

        // PUT: api/DefenseScheduleStudent/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id, DefenseScheduleStudent item)
        {
            if (id != item.DefenseScheduleStudentId)
            {
                return BadRequest();
            }

            var existingItem = await _context.DefenseScheduleStudents
                .FirstOrDefaultAsync(s =>
                    s.DefenseScheduleStudentId == id);

            if (existingItem == null)
            {
                return NotFound();
            }

            var hasScores = await _context.DefenseScores
                .AnyAsync(sc =>
                    sc.ScheduleId == existingItem.ScheduleId &&
                    sc.StudentId == existingItem.StudentId);

            if (hasScores)
            {
                return BadRequest("Cannot change this assignment because the student already has scores.");
            }

            var schedule = await _context.DefenseSchedules
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == item.ScheduleId &&
                    !s.IsDeleted);

            if (schedule == null)
            {
                return BadRequest("Defense schedule does not exist.");
            }

            var student = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == item.StudentId &&
                    u.Role == "Student" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (student == null)
            {
                return BadRequest("Student does not exist or is inactive.");
            }

            var alreadyAdded = await _context.DefenseScheduleStudents
                .AnyAsync(s =>
                    s.ScheduleId == item.ScheduleId &&
                    s.StudentId == item.StudentId &&
                    s.DefenseScheduleStudentId != id);

            if (alreadyAdded)
            {
                return BadRequest("Student is already assigned to this schedule.");
            }

            var ruleError = await ValidateStudentRulesAsync(schedule, item.StudentId, id);

            if (ruleError != null)
            {
                return BadRequest(ruleError);
            }

            existingItem.ScheduleId = item.ScheduleId;
            existingItem.StudentId = item.StudentId;

            await _context.SaveChangesAsync();

            return Ok(existingItem);
        }

        // DELETE: api/DefenseScheduleStudent/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.DefenseScheduleStudents
                .Include(s => s.Schedule)
                .FirstOrDefaultAsync(s =>
                    s.DefenseScheduleStudentId == id);

            if (item == null)
            {
                return NotFound();
            }

            if (item.Schedule != null && item.Schedule.IsResultLocked)
            {
                return BadRequest("Results are locked.");
            }

            var hasScores = await _context.DefenseScores
                .AnyAsync(sc =>
                    sc.ScheduleId == item.ScheduleId &&
                    sc.StudentId == item.StudentId);

            if (hasScores)
            {
                return BadRequest("Cannot remove a student who already has scores.");
            }

            _context.DefenseScheduleStudents.Remove(item);
            await _context.SaveChangesAsync();

            return Ok();
        }

        // ================= Kiểm tra nghiệp vụ =================

        // BR-DEF-09: sinh viên phải thuộc nhóm đã được duyệt đề tài của lịch;
        // mỗi sinh viên chỉ có 1 lịch bảo vệ còn hiệu lực
        private async Task<string?> ValidateStudentRulesAsync(
            DefenseSchedule schedule, int studentId, int? excludeId)
        {
            if (schedule.IsResultLocked || schedule.Status == DefenseRules.ScheduleCancelled)
            {
                return "Schedule is locked or cancelled.";
            }

            var isApproved = await _context.TopicRegistrations
                .AnyAsync(r =>
                    r.TopicId == schedule.TopicId &&
                    r.StudentId == studentId &&
                    r.Status == DefenseRules.RegistrationApproved);

            if (!isApproved)
            {
                return "Student does not have an approved registration for this topic.";
            }

            var alreadyScheduled = await _context.DefenseScheduleStudents
                .AnyAsync(s =>
                    s.StudentId == studentId &&
                    (excludeId == null || s.DefenseScheduleStudentId != excludeId) &&
                    s.Schedule != null &&
                    !s.Schedule.IsDeleted &&
                    s.Schedule.Status != DefenseRules.ScheduleCancelled);

            if (alreadyScheduled)
            {
                return "Student is already assigned to another defense schedule.";
            }

            return null;
        }
    }
}
