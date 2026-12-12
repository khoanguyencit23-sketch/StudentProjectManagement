namespace StudentProjectManagement.Models;

/// <summary>Persisted report artifact and audit metadata for later retrieval by Admin.</summary>
public sealed class ReportExportHistory : BaseEntity
{
    public Guid GeneratedByUserId { get; set; }
    public User? GeneratedByUser { get; set; }

    public string Format { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FiltersJson { get; set; } = "{}";
    public byte[] FileContent { get; set; } = Array.Empty<byte>();
}
