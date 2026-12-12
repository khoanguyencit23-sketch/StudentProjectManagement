using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.University;

public sealed class UpsertUniversityRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;

    [Required, MinLength(1)]
    public List<string> EmailDomains { get; init; } = [];
}
