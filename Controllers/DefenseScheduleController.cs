
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DefenseScheduleController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseScheduleController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/DefenseSchedule
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var schedules = await _context.DefenseSchedules
                .Where(s => !s.IsDeleted)
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                    .ThenInclude(d => d.Committee)
                .Include(s => s.Students)
                    .ThenInclude(ss => ss.Student)
                .ToListAsync();

            return Ok(schedules);
        }

        // GET: api/DefenseSchedule/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var schedule = await _context.DefenseSchedules
                .Where(s => s.ScheduleId == id && !s.IsDeleted)
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                    .ThenInclude(d => d.Committee)
                .Include(s => s.Students)
                    .ThenInclude(ss => ss.Student)
                .FirstOrDefaultAsync();

            if (schedule == null)
            {
                return NotFound();
            }

            return Ok(schedule);
        }

        // POST: api/DefenseSchedule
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
                .Include(d => d.Committee)
                .FirstOrDefaultAsync(d =>
                    d.DefenseDayId == schedule.DefenseDayId &&
                    !d.Committee.IsDeleted);

            if (defenseDay == null)
            {
                return BadRequest("Defense day does not exist or its committee is deleted.");
            }

            schedule.CreatedDate = DateTime.Now;
            schedule.IsDeleted = false;

            _context.DefenseSchedules.Add(schedule);
            await _context.SaveChangesAsync();

            return Ok(schedule);
        }

        // PUT: api/DefenseSchedule/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, DefenseSchedule schedule)
        {
            if (id != schedule.ScheduleId)
            {
                return BadRequest();
            }

            var existingSchedule = await _context.DefenseSchedules
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == id &&
                    !s.IsDeleted);

            if (existingSchedule == null)
            {
                return NotFound();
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
                .Include(d => d.Committee)
                .FirstOrDefaultAsync(d =>
                    d.DefenseDayId == schedule.DefenseDayId &&
                    !d.Committee.IsDeleted);

            if (defenseDay == null)
            {
                return BadRequest("Defense day does not exist or its committee is deleted.");
            }

            existingSchedule.TopicId = schedule.TopicId;
            existingSchedule.DefenseDayId = schedule.DefenseDayId;
            existingSchedule.StartTime = schedule.StartTime;
            existingSchedule.EndTime = schedule.EndTime;
            existingSchedule.Location = schedule.Location;
            existingSchedule.Notes = schedule.Notes;
            existingSchedule.Status = schedule.Status;

            await _context.SaveChangesAsync();

            return Ok(existingSchedule);
        }

        // DELETE: api/DefenseSchedule/5
        [HttpDelete("{id}")]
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

            schedule.IsDeleted = true;

            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
