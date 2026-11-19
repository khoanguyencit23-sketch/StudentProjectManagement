namespace StudentProjectManagement.Models;

public sealed class UniversityEmailDomain : BaseEntity
{
    public Guid UniversityId { get; set; }

    public string Domain { get; set; } = string.Empty;

    /// <summary>Lowercase and trimmed domain used for exact matching and uniqueness.</summary>
    public string NormalizedDomain { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public University University { get; set; } = null!;
}
