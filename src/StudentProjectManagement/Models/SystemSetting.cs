namespace StudentProjectManagement.Models;

/// <summary>
/// The single persisted CPMS configuration record. Its fixed key prevents
/// multiple competing system-wide settings documents from being created.
/// </summary>
public sealed class SystemSetting : BaseEntity
{
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public string SystemName { get; set; } = "Capstone Project Management System";
    public string UniversityName { get; set; } = "Eastern International University";
    public string ContactEmail { get; set; } = "cpms@eiu.edu.vn";

    public string AcademicYear { get; set; } = "2026-2027";
    public string Semester { get; set; } = "Fall 2026";
    public DateOnly RegistrationStartDate { get; set; } = new(2026, 11, 20);
    public DateOnly RegistrationEndDate { get; set; } = new(2026, 12, 20);

    public int MinMembers { get; set; } = 2;
    public int MaxMembers { get; set; } = 4;
    public DateOnly ProposalDeadline { get; set; } = new(2026, 12, 25);
    public DateOnly FinalReportDeadline { get; set; } = new(2027, 5, 30);

    public bool EmailNotifications { get; set; } = true;
    public bool ApplicationNotifications { get; set; } = true;
    public bool DeadlineReminders { get; set; } = true;
    public bool SystemAnnouncements { get; set; }
}
