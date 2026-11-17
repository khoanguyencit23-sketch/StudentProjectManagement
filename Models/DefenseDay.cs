
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    public class DefenseDay
    {
        [Key]
        public int DefenseDayId { get; set; }

        public DateTime DefenseDate { get; set; }

        // Foreign Key
        public int CommitteeId { get; set; }

        // Navigation Properties
        [ValidateNever]
        public DefenseCommittee? Committee { get; set; }

        public ICollection<DefenseSchedule> DefenseSchedules { get; set; }
            = new List<DefenseSchedule>();
    }
}
