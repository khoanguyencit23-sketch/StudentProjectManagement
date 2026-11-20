using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Groups;

public sealed class CreateStudentGroupRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;
}

public sealed class InviteGroupMemberRequest
{
    [Required]
    public Guid StudentId { get; set; }
}

public sealed class RespondToGroupInvitationRequest
{
    public bool Accept { get; set; }
}
