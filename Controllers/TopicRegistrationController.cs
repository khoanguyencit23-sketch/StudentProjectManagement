
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TopicRegistrationController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public TopicRegistrationController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/TopicRegistration
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var registrations = await _context.TopicRegistrations
                .Include(r => r.Topic)
                .Include(r => r.Student)
                .ToListAsync();

            return Ok(registrations);
        }

        // GET: api/TopicRegistration/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var registration = await _context.TopicRegistrations
                .Include(r => r.Topic)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.RegistrationId == id);

            if (registration == null)
            {
                return NotFound();
            }

            return Ok(registration);
        }

        // POST: api/TopicRegistration
        [HttpPost]
        public async Task<IActionResult> Create(TopicRegistration registration)
        {
            var topic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == registration.TopicId &&
                    !t.IsDeleted);

            if (topic == null)
            {
                return BadRequest("Topic does not exist.");
            }

            var student = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == registration.StudentId &&
                    u.Role == "Student" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (student == null)
            {
                return BadRequest("Student does not exist or is inactive.");
            }

            var alreadyRegistered = await _context.TopicRegistrations
                .AnyAsync(r =>
                    r.TopicId == registration.TopicId &&
                    r.StudentId == registration.StudentId);

            if (alreadyRegistered)
            {
                return BadRequest("Student has already registered for this topic.");
            }

            registration.Topic = null;
            registration.Student = null;

            if (registration.Status == null)
            {
                registration.Status = 0;
            }

            _context.TopicRegistrations.Add(registration);
            await _context.SaveChangesAsync();

            return Ok(registration);
        }

        // PUT: api/TopicRegistration/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, TopicRegistration registration)
        {
            if (id != registration.RegistrationId)
            {
                return BadRequest();
            }

            var existingRegistration = await _context.TopicRegistrations
                .FirstOrDefaultAsync(r => r.RegistrationId == id);

            if (existingRegistration == null)
            {
                return NotFound();
            }

            var topic = await _context.Topics
                .FirstOrDefaultAsync(t =>
                    t.TopicId == registration.TopicId &&
                    !t.IsDeleted);

            if (topic == null)
            {
                return BadRequest("Topic does not exist.");
            }

            var student = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == registration.StudentId &&
                    u.Role == "Student" &&
                    u.IsActive == true &&
                    u.IsDeleted != true);

            if (student == null)
            {
                return BadRequest("Student does not exist or is inactive.");
            }

            var alreadyRegistered = await _context.TopicRegistrations
                .AnyAsync(r =>
                    r.TopicId == registration.TopicId &&
                    r.StudentId == registration.StudentId &&
                    r.RegistrationId != id);

            if (alreadyRegistered)
            {
                return BadRequest("Student has already registered for this topic.");
            }

            existingRegistration.TopicId = registration.TopicId;
            existingRegistration.StudentId = registration.StudentId;
            existingRegistration.Status = registration.Status;

            await _context.SaveChangesAsync();

            return Ok(existingRegistration);
        }

        // DELETE: api/TopicRegistration/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var registration = await _context.TopicRegistrations
                .FirstOrDefaultAsync(r => r.RegistrationId == id);

            if (registration == null)
            {
                return NotFound();
            }

            _context.TopicRegistrations.Remove(registration);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
