using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;

public sealed class Submission : BaseEntity
{
    public Guid MilestoneId { get; set; }

    public Guid StudentId { get; set; }

    /// <summary>Chỉ lưu đường dẫn URL (Google Drive, GitHub, ...), không lưu file.</summary>
    public string SubmissionUrl { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;

    public string? ReviewNotes { get; set; }

    public Guid? ReviewedBy { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public Milestone? Milestone { get; set; }

    public User? Student { get; set; }
}
