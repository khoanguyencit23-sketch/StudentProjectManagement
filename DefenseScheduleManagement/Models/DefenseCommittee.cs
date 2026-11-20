
using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.Models
{
    public class DefenseCommittee
    {
        [Key]
        public int CommitteeId { get; set; }

        [Required]
        [StringLength(150)]
        public string? Name { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime? CreatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation Properties
        public ICollection<CommitteeMember> Members { get; set; }
            = new List<CommitteeMember>();

        // Mỗi nhóm có 1 hội đồng; nhiều nhóm có thể dùng chung 1 hội đồng (do Admin sắp xếp)
        public ICollection<DefenseSchedule> DefenseSchedules { get; set; }
            = new List<DefenseSchedule>();
    }
}
