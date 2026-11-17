using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.Models
{
    // TẠM: bản đầy đủ do bạn cùng nhóm làm. Khi merge thì xóa file này.
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [StringLength(200)]
        public string? Fullname { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        public string? Password { get; set; }

        // Admin / Lecturer / Student
        [StringLength(20)]
        public string? Role { get; set; }

        public bool? IsActive { get; set; }

        public bool? IsDeleted { get; set; }
    }
}