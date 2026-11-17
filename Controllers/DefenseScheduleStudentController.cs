
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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
                .FirstOrDefaultAsync(s =>
                    s.DefenseScheduleStudentId == id);

            if (item == null)
            {
                return NotFound();
            }

            _context.DefenseScheduleStudents.Remove(item);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
