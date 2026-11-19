
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    public class DefenseScheduleStudent
    {
        [Key]
        public int DefenseScheduleStudentId { get; set; }

        public int ScheduleId { get; set; }

        public int StudentId { get; set; }

        [ValidateNever]
        public DefenseSchedule? Schedule { get; set; }

        [ValidateNever]
        public User? Student { get; set; }
    }
}
