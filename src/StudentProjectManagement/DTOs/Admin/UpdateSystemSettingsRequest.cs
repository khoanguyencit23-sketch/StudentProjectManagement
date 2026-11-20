using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.DTOs.Admin;

public sealed class UpdateSystemSettingsRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string SystemName { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 2)]
    public string University { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string ContactEmail { get; init; } = string.Empty;

    [Required, RegularExpression(@"^\d{4}-\d{4}$")]
    public string AcademicYear { get; init; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 2)]
    public string Semester { get; init; } = string.Empty;

    public DateOnly RegistrationStart { get; init; }
    public DateOnly RegistrationEnd { get; init; }

    [Range(1, 10)]
    public int MinMembers { get; init; }

    [Range(1, 10)]
    public int MaxMembers { get; init; }

    public DateOnly ProposalDeadline { get; init; }
    public DateOnly FinalReportDeadline { get; init; }

    public bool EmailNotifications { get; init; }
    public bool ApplicationNotifications { get; init; }
    public bool DeadlineReminders { get; init; }
    public bool SystemAnnouncements { get; init; }
}
