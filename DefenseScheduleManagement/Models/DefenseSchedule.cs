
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

        // BR-DEF-01, BR-DEF-09: mỗi nhóm có 1 hội đồng riêng để chấm
        public int? CommitteeId { get; set; }

        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        // Tự lấy theo phòng của ngày bảo vệ (BR-DEF-08)
        [StringLength(200)]
        public string? Location { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        // 0 = Scheduled, 1 = Completed, 2 = Cancelled
        public int? Status { get; set; }

        // Công bố lịch
        public bool IsPublished { get; set; } = false;

        public DateTime? PublishedDate { get; set; }

        // BR-EVA-09: Admin khóa kết quả
        public bool IsResultLocked { get; set; } = false;

        public DateTime? LockedDate { get; set; }

        public DateTime? CreatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Navigation Properties
        [ValidateNever]
        public Topic? Topic { get; set; }

        [ValidateNever]
        public DefenseDay? DefenseDay { get; set; }

        [ValidateNever]
        public DefenseCommittee? Committee { get; set; }

        [ValidateNever]
        public ICollection<DefenseScheduleStudent> Students { get; set; }
            = new List<DefenseScheduleStudent>();

        [ValidateNever]
        public ICollection<DefenseScore> Scores { get; set; }
            = new List<DefenseScore>();
    }
}
