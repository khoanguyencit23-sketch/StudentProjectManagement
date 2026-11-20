using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.Models
{
    public class Topic
    {
        [Key]
        public int TopicId { get; set; }

        [StringLength(250)]
        public string? Title { get; set; }

        public string? Description { get; set; }

        public int? SupervisorId { get; set; }
        
        public int? Status { get; set; }

        public bool IsDeleted { get; set; } = false;

        public User? Supervisor { get; set; }

        public ICollection<DefenseSchedule> DefenseSchedules { get; set; }
            = new List<DefenseSchedule>();
    }
}