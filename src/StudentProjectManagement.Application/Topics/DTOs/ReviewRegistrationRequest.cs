using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Topics.DTOs;

public sealed class ReviewRegistrationRequest
{
    [Required(ErrorMessage = "Status is required.")]
    public RegistrationStatus Status { get; set; }

    [MaxLength(1000, ErrorMessage = "ReviewNotes must not exceed 1000 characters.")]
    public string? ReviewNotes { get; set; }
}
