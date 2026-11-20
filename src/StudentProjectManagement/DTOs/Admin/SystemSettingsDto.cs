namespace StudentProjectManagement.DTOs.Admin;

public sealed class SystemSettingsDto
{
    public string SystemName { get; init; } = string.Empty;
    public string University { get; init; } = string.Empty;
    public string ContactEmail { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public string Semester { get; init; } = string.Empty;
    public DateOnly RegistrationStart { get; init; }
    public DateOnly RegistrationEnd { get; init; }
    public int MinMembers { get; init; }
    public int MaxMembers { get; init; }
    public DateOnly ProposalDeadline { get; init; }
    public DateOnly FinalReportDeadline { get; init; }
    public bool EmailNotifications { get; init; }
    public bool ApplicationNotifications { get; init; }
    public bool DeadlineReminders { get; init; }
    public bool SystemAnnouncements { get; init; }
}
