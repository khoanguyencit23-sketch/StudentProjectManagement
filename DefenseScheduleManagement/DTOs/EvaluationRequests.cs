using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.DTOs
{
    // Giảng viên nhập / sửa điểm: 1 điểm duy nhất (thang 100), không theo tiêu chí
    public class ScoreRequest
    {
        [Required(ErrorMessage = "Score is required.")]
        [Range(0, 100, ErrorMessage = "Score must be between 0 and 100.")]
        public decimal? Score { get; set; }

        [StringLength(2000)]
        public string? Comment { get; set; }
    }

    // BR-DEF-14: Admin thay giảng viên vắng mặt bằng giảng viên khác (giữ nguyên vai trò)
    public class ReplaceLecturerRequest
    {
        [Required(ErrorMessage = "LecturerId is required.")]
        public int? LecturerId { get; set; }
    }
}
