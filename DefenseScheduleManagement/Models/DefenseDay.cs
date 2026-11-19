
using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.Models
{
    public class DefenseDay
    {
        [Key]
        public int DefenseDayId { get; set; }

        public DateTime DefenseDate { get; set; }

        // BR-DEF-07, BR-DEF-08: mỗi ngày bảo vệ dùng đúng 1 phòng
        [StringLength(100)]
        public string? Room { get; set; }

        // Navigation Properties
        // Trong 1 ngày có nhiều hội đồng -> hội đồng gắn với từng lịch (DefenseSchedule.CommitteeId)
        public ICollection<DefenseSchedule> DefenseSchedules { get; set; }
            = new List<DefenseSchedule>();
    }
}
