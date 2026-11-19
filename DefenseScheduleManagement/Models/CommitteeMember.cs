
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    public class CommitteeMember
    {
        [Key]
        public int CommitteeMemberId { get; set; }

        // Foreign Keys
        public int CommitteeId { get; set; }

        public int LecturerId { get; set; }

        // Chairman / Reviewer / Supervisor (BR-DEF-01)
        [StringLength(20)]
        public string? Role { get; set; }

        // Navigation Properties
        [ValidateNever]
        public DefenseCommittee? Committee { get; set; }

        [ValidateNever]
        public User? Lecturer { get; set; }
    }
}
