using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Topics;

public sealed class AssignSupervisorRequest
{
    [Required]
    public Guid LecturerId { get; set; }
}
