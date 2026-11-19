
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DefenseScheduleManagement.Models
{
    // BR-EVA-02, BR-EVA-03: mỗi giảng viên trong hội đồng nhập trực tiếp 1 điểm (thang 100)
    // cho từng sinh viên, không chấm theo tiêu chí.
    // 1 dòng = 1 giảng viên chấm 1 sinh viên trong 1 phiên bảo vệ.
    public class DefenseScore
    {
        [Key]
        public int ScoreId { get; set; }

        // Foreign Keys
        public int ScheduleId { get; set; }

        public int? StudentId { get; set; }

        public int? LecturerId { get; set; }

        // Vai trò của giảng viên trong hội đồng lúc chấm (Chairman / Reviewer / Supervisor)
        [StringLength(20)]
        public string? CommitteeRole { get; set; }

        [Range(0, 100)]
        [Column(TypeName = "decimal(5,2)")]
        public decimal? Score { get; set; }

        [StringLength(2000)]
        public string? Comment { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        // Navigation Properties
        [ValidateNever]
        public DefenseSchedule? Schedule { get; set; }

        [ValidateNever]
        public User? Student { get; set; }

        [ValidateNever]
        public User? Lecturer { get; set; }
    }
}
