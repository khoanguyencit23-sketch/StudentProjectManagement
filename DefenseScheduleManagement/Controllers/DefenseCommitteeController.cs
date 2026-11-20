
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    // BR-DEF-02: Admin là người thành lập hội đồng
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class DefenseCommitteeController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseCommitteeController(DefenseDBContext context)
        {
            _context = context;
        }

        // GET: api/DefenseCommittee
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var committees = await _context.DefenseCommittees
                .Where(c => !c.IsDeleted)
                .Include(c => c.Members)
                    .ThenInclude(m => m.Lecturer)
                .ToListAsync();

            return Ok(committees);
        }

        // GET: api/DefenseCommittee/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var committee = await _context.DefenseCommittees
                .Include(c => c.Members)
                    .ThenInclude(m => m.Lecturer)
                .FirstOrDefaultAsync(c => c.CommitteeId == id && !c.IsDeleted);

            if (committee == null)
            {
                return NotFound();
            }

            return Ok(committee);
        }

        // POST: api/DefenseCommittee
        [HttpPost]
        public async Task<IActionResult> Create(DefenseCommittee committee)
        {
            committee.CreatedDate = DateTime.Now;
            committee.IsDeleted = false;

            // Thành viên thêm qua api/CommitteeMember để được kiểm tra BR-DEF-01, 03, 06
            committee.Members = new List<CommitteeMember>();
            committee.DefenseSchedules = new List<DefenseSchedule>();

            _context.DefenseCommittees.Add(committee);
            await _context.SaveChangesAsync();

            return Ok(committee);
        }

        // PUT: api/DefenseCommittee/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, DefenseCommittee committee)
        {
            if (id != committee.CommitteeId)
            {
                return BadRequest();
            }

            var existingCommittee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c => c.CommitteeId == id && !c.IsDeleted);

            if (existingCommittee == null)
            {
                return NotFound();
            }

            existingCommittee.Name = committee.Name;
            existingCommittee.Description = committee.Description;

            await _context.SaveChangesAsync();

            return Ok(existingCommittee);
        }

        // DELETE: api/DefenseCommittee/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var committee = await _context.DefenseCommittees
                .FirstOrDefaultAsync(c => c.CommitteeId == id && !c.IsDeleted);

            if (committee == null)
            {
                return NotFound();
            }

            var isAssigned = await _context.DefenseSchedules
                .AnyAsync(s => s.CommitteeId == id && !s.IsDeleted);

            if (isAssigned)
            {
                return BadRequest("Cannot delete this committee because it is assigned to a defense schedule.");
            }

            committee.IsDeleted = true;

            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
