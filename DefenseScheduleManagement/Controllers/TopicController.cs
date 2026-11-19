
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TopicController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public TopicController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/Topic
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var topics = await _context.Topics
                .Where(t => !t.IsDeleted)
                .Include(t => t.Supervisor)
                .ToListAsync();

            return Ok(topics);
        }

        // GET: api/Topic/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var topic = await _context.Topics
                .Where(t => !t.IsDeleted)
                .Include(t => t.Supervisor)
                .FirstOrDefaultAsync(t => t.TopicId == id);

            if (topic == null)
            {
                return NotFound();
            }

            return Ok(topic);
        }

        // POST: api/Topic
        [HttpPost]
        public async Task<IActionResult> Create(Topic topic)
        {
            if (topic.SupervisorId.HasValue)
            {
                var supervisor = await _context.Users
                    .FirstOrDefaultAsync(u =>
                        u.UserId == topic.SupervisorId &&
                        u.Role == "Lecturer" &&
                        u.IsActive == true &&
                        u.IsDeleted != true);

                if (supervisor == null)
                {
                    return BadRequest("Supervisor does not exist or is inactive.");
                }
            }

            topic.Supervisor = null;
            topic.IsDeleted = false;

            _context.Topics.Add(topic);
            await _context.SaveChangesAsync();

            return Ok(topic);
        }

        // PUT: api/Topic/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Topic topic)
        {
            if (id != topic.TopicId)
            {
                return BadRequest();
            }

            var existingTopic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == id && !t.IsDeleted);

            if (existingTopic == null)
            {
                return NotFound();
            }

            if (topic.SupervisorId.HasValue)
            {
                var supervisor = await _context.Users
                    .FirstOrDefaultAsync(u =>
                        u.UserId == topic.SupervisorId &&
                        u.Role == "Lecturer" &&
                        u.IsActive == true &&
                        u.IsDeleted != true);

                if (supervisor == null)
                {
                    return BadRequest("Supervisor does not exist or is inactive.");
                }
            }

            existingTopic.Title = topic.Title;
            existingTopic.Description = topic.Description;
            existingTopic.SupervisorId = topic.SupervisorId;
            existingTopic.Status = topic.Status;

            await _context.SaveChangesAsync();

            return Ok(existingTopic);
        }

        // DELETE: api/Topic/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var topic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == id && !t.IsDeleted);

            if (topic == null)
            {
                return NotFound();
            }

            var hasSchedule = await _context.DefenseSchedules
                .AnyAsync(s =>
                    s.TopicId == id && !s.IsDeleted);

            if (hasSchedule)
            {
                return BadRequest("Cannot delete topic because it has defense schedules.");
            }

            topic.IsDeleted = true;

            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
