
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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

            _context.CommitteeMembers.Remove(member);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
