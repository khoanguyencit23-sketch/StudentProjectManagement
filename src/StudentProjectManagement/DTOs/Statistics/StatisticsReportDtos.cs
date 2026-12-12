namespace StudentProjectManagement.DTOs.Statistics;

public sealed class StudentDashboardStatsDto
{
    public int TotalApplications { get; init; }
    public int ApprovedProjects { get; init; }
    public int TotalMilestones { get; init; }
    public int CompletedMilestones { get; init; }
    public int OverdueMilestones { get; init; }
    public int UpcomingMilestones { get; init; }
    public int TotalSubmissions { get; init; }
    public int PendingSubmissions { get; init; }
    public int PublishedResults { get; init; }
    public double? AverageGrade { get; init; }
    public string? LatestResultStatus { get; init; }
    public double? LatestFinalScore { get; init; }
    public DateTimeOffset? LatestDefenseDate { get; init; }
    public string? CurrentProjectTitle { get; init; }
}

public sealed class ReportExportHistoryDto
{
    public Guid Id { get; init; }
    public string Format { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; init; }
    public string GeneratedByName { get; init; } = string.Empty;
    public string FilterSummary { get; init; } = string.Empty;
}

public sealed class ReportFileDto
{
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "application/octet-stream";
    public byte[] Content { get; init; } = Array.Empty<byte>();
}
