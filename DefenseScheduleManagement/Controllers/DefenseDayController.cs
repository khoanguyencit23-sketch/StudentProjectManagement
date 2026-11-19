
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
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
                .OrderBy(d => d.DefenseDate)
                .ToListAsync();

            return Ok(defenseDays);
        }

        // GET: api/DefenseDay/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var defenseDay = await _context.DefenseDays
                .Include(d => d.DefenseSchedules.Where(s => !s.IsDeleted))
                    .ThenInclude(s => s.Committee)
                .FirstOrDefaultAsync(d => d.DefenseDayId == id);

            if (defenseDay == null)
            {
                return NotFound();
            }

            return Ok(defenseDay);
        }

        // POST: api/DefenseDay
        // BR-DEF-07: chỉ Admin tạo; phải có ngày + phòng; 1 ngày chỉ dùng 1 phòng
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create(DefenseDay defenseDay)
        {
            if (string.IsNullOrWhiteSpace(defenseDay.Room))
            {
                return BadRequest("Room is required.");
            }

            defenseDay.DefenseDate = defenseDay.DefenseDate.Date;

            var dateExists = await _context.DefenseDays
                .AnyAsync(d => d.DefenseDate == defenseDay.DefenseDate);

            if (dateExists)
            {
                return BadRequest("A defense day already exists on this date. Each day uses only one room.");
            }

            defenseDay.DefenseSchedules = new List<DefenseSchedule>();

            _context.DefenseDays.Add(defenseDay);
            await _context.SaveChangesAsync();

            return Ok(defenseDay);
        }

        // PUT: api/DefenseDay/5
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, DefenseDay defenseDay)
        {
            if (id != defenseDay.DefenseDayId)
            {
                return BadRequest();
            }

            var existingDefenseDay = await _context.DefenseDays
                .Include(d => d.DefenseSchedules)
                .FirstOrDefaultAsync(d => d.DefenseDayId == id);

            if (existingDefenseDay == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(defenseDay.Room))
            {
                return BadRequest("Room is required.");
            }

            var newDate = defenseDay.DefenseDate.Date;
            var activeSchedules = existingDefenseDay.DefenseSchedules
                .Where(s => !s.IsDeleted)
                .ToList();

            if (newDate != existingDefenseDay.DefenseDate.Date)
            {
                var dateExists = await _context.DefenseDays
                    .AnyAsync(d => d.DefenseDate == newDate && d.DefenseDayId != id);

                if (dateExists)
                {
                    return BadRequest("A defense day already exists on this date.");
                }

                // Giờ của các lịch gắn với ngày cũ -> không cho đổi ngày
                if (activeSchedules.Any())
                {
                    return BadRequest("Cannot change the date because this day already has schedules.");
                }
            }

            existingDefenseDay.DefenseDate = newDate;
            existingDefenseDay.Room = defenseDay.Room;

            // BR-DEF-08: cả ngày dùng chung 1 phòng -> cập nhật phòng cho các lịch
            foreach (var schedule in activeSchedules)
            {
                schedule.Location = defenseDay.Room;
            }

            await _context.SaveChangesAsync();

            return Ok(existingDefenseDay);
        }

        // DELETE: api/DefenseDay/5
        [Authorize(Roles = "Admin")]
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
                .AnyAsync(s => s.DefenseDayId == id && !s.IsDeleted);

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
