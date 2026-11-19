namespace StudentProjectManagement.DTOs.Topics;

public sealed class LecturerOptionDto
{
    public Guid Id { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? Department { get; init; }
}
