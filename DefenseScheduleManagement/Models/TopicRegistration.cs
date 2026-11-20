
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    public class TopicRegistration
    {
        [Key]
        public int RegistrationId { get; set; }

        public int? TopicId { get; set; }

        public int? StudentId { get; set; }

        // 0 = Pending, 1 = Approved, 2 = Rejected
        public int? Status { get; set; }

        [ValidateNever]
        public Topic? Topic { get; set; }

        [ValidateNever]
        public User? Student { get; set; }
    }
}
