
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    public class DefenseSchedule
    {
        [Key]
        public int ScheduleId { get; set; }

        // Foreign Keys
        public int TopicId { get; set; }

        public int DefenseDayId { get; set; }

        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        [StringLength(200)]
        public string? Location { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        // 0 = Scheduled, 1 = Completed, 2 = Cancelled
        public int? Status { get; set; }

        public DateTime? CreatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation Properties
        [ValidateNever]
        public Topic? Topic { get; set; }

        [ValidateNever]
        public DefenseDay? DefenseDay { get; set; }

        [ValidateNever]
        public ICollection<DefenseScheduleStudent> Students { get; set; }
            = new List<DefenseScheduleStudent>();
    }
}
