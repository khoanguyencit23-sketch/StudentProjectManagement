using System.ComponentModel.DataAnnotations;

namespace DefenseScheduleManagement.DTOs
{
    // TẠM: phần Auth đầy đủ do bạn cùng nhóm làm. Khi merge thì dùng bản của nhóm.
    public class RegisterRequest
    {
        [Required(ErrorMessage = "Fullname is required.")]
        [StringLength(200)]
        public string? Fullname { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        public string? Password { get; set; }
    }

    public class LoginRequest
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        public string? Password { get; set; }
    }

    // Admin tạo tài khoản Lecturer / Admin / Student
    public class CreateUserRequest
    {
        [Required(ErrorMessage = "Fullname is required.")]
        [StringLength(200)]
        public string? Fullname { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Role is required.")]
        [RegularExpression("^(Admin|Lecturer|Student)$", ErrorMessage = "Role must be Admin, Lecturer or Student.")]
        public string? Role { get; set; }
    }
}
