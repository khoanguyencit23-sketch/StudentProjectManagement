namespace StudentProjectManagement.DTOs.University;

public sealed class UniversityOptionDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public IReadOnlyList<string> EmailDomains { get; init; } = Array.Empty<string>();
}
