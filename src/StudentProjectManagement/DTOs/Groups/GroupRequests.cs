using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Groups;

public sealed class CreateStudentGroupRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}

public sealed class InviteGroupMemberRequest
{
    public Guid? StudentId { get; set; }

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }
}

public sealed class TransferGroupLeadershipRequest
{
    [Required]
    public Guid StudentId { get; set; }
}
