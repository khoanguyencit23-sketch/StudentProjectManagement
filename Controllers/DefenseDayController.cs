
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DefenseDayController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseDayController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/DefenseDay
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var defenseDays = await _context.DefenseDays
                .Include(d => d.Committee)
                .ToListAsync();

            return Ok(defenseDays);
        }

        // GET: api/DefenseDay/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var defenseDay = await _context.DefenseDays
                .Include(d => d.Committee)
                .FirstOrDefaultAsync(d => d.DefenseDayId == id);

            if (defenseDay == null)
            {
                return NotFound();
            }

            return Ok(defenseDay);
        }

        // POST: api/DefenseDay
        [HttpPost]
        public async Task<IActionResult> Create(DefenseDay defenseDay)
        {
            var committee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c =>
                    c.CommitteeId == defenseDay.CommitteeId &&
                    !c.IsDeleted);

            if (committee == null)
            {
                return BadRequest("Committee does not exist.");
            }

            _context.DefenseDays.Add(defenseDay);
            await _context.SaveChangesAsync();

            return Ok(defenseDay);
        }

        // PUT: api/DefenseDay/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, DefenseDay defenseDay)
        {
            if (id != defenseDay.DefenseDayId)
            {
                return BadRequest();
            }

            var existingDefenseDay = await _context.DefenseDays
                .FirstOrDefaultAsync(d => d.DefenseDayId == id);

            if (existingDefenseDay == null)
            {
                return NotFound();
            }

            var committee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c =>
                    c.CommitteeId == defenseDay.CommitteeId &&
                    !c.IsDeleted);

            if (committee == null)
            {
                return BadRequest("Committee does not exist.");
            }

            existingDefenseDay.DefenseDate = defenseDay.DefenseDate;
            existingDefenseDay.CommitteeId = defenseDay.CommitteeId;

            await _context.SaveChangesAsync();

            return Ok(existingDefenseDay);
        }

        // DELETE: api/DefenseDay/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var defenseDay = await _context.DefenseDays
                .FirstOrDefaultAsync(d => d.DefenseDayId == id);

            if (defenseDay == null)
            {
                return NotFound();
            }

            var hasSchedules = await _context.DefenseSchedules
                .AnyAsync(s => s.DefenseDayId == id);

            if (hasSchedules)
            {
                return BadRequest(
                    "Cannot delete this defense day because it has schedules.");
            }

            _context.DefenseDays.Remove(defenseDay);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
