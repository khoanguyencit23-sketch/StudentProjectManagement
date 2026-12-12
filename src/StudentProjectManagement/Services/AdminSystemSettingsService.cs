using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class AdminSystemSettingsService : IAdminSystemSettingsService
{
    private readonly ApplicationDbContext _db;

    public AdminSystemSettingsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<SystemSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _db.SystemSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);

        return Map(settings ?? new SystemSetting { Id = SystemSetting.SingletonId });
    }

    public async Task<SystemSettingsDto> UpdateAsync(
        UpdateSystemSettingsRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        Validate(request);

        var settings = await _db.SystemSettings
            .SingleOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);

        var isNew = settings is null;
        settings ??= new SystemSetting { Id = SystemSetting.SingletonId };
        var before = isNew ? null : Map(settings);

        settings.SystemName = request.SystemName.Trim();
        // Version 1 is fixed to EIU. Ignore client-supplied institution changes.
        settings.UniversityName = InstitutionalEmailPolicy.UniversityName;
        settings.ContactEmail = request.ContactEmail.Trim();
        settings.AcademicYear = request.AcademicYear.Trim();
        settings.Semester = request.Semester.Trim();
        settings.RegistrationStartDate = request.RegistrationStart;
        settings.RegistrationEndDate = request.RegistrationEnd;
        settings.MinMembers = request.MinMembers;
        settings.MaxMembers = request.MaxMembers;
        settings.ProposalDeadline = request.ProposalDeadline;
        settings.FinalReportDeadline = request.FinalReportDeadline;
        settings.EmailNotifications = request.EmailNotifications;
        settings.ApplicationNotifications = request.ApplicationNotifications;
        settings.DeadlineReminders = request.DeadlineReminders;
        settings.SystemAnnouncements = request.SystemAnnouncements;

        if (isNew)
            _db.SystemSettings.Add(settings);

        _db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = "SYSTEM_SETTINGS_UPDATED",
            EntityName = "SystemSettings",
            EntityId = settings.Id,
            BeforeData = before is null ? null : JsonSerializer.Serialize(before),
            AfterData = JsonSerializer.Serialize(Map(settings))
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Map(settings);
    }

    private static void Validate(UpdateSystemSettingsRequest request)
    {
        if (!new EmailAddressAttribute().IsValid(request.ContactEmail))
            throw new ArgumentException("Contact email must be a valid email address.", nameof(request.ContactEmail));

        if (request.RegistrationStart == default || request.RegistrationEnd == default ||
            request.ProposalDeadline == default || request.FinalReportDeadline == default)
            throw new ArgumentException("All academic and project dates must be provided.");

        if (request.RegistrationEnd < request.RegistrationStart)
            throw new ArgumentException("Registration end date must be on or after the registration start date.");

        if (request.MinMembers < 1 || request.MaxMembers > 10 || request.MaxMembers < request.MinMembers)
            throw new ArgumentException("Team size must be between 1 and 10, and the maximum must be greater than or equal to the minimum.");

        if (!System.Text.RegularExpressions.Regex.IsMatch(request.AcademicYear, @"^\d{4}-\d{4}$"))
            throw new ArgumentException("Academic year must use the YYYY-YYYY format.", nameof(request.AcademicYear));
    }

    private static SystemSettingsDto Map(SystemSetting settings) => new()
    {
        SystemName = settings.SystemName,
        University = InstitutionalEmailPolicy.UniversityName,
        ContactEmail = settings.ContactEmail,
        AcademicYear = settings.AcademicYear,
        Semester = settings.Semester,
        RegistrationStart = settings.RegistrationStartDate,
        RegistrationEnd = settings.RegistrationEndDate,
        MinMembers = settings.MinMembers,
        MaxMembers = settings.MaxMembers,
        ProposalDeadline = settings.ProposalDeadline,
        FinalReportDeadline = settings.FinalReportDeadline,
        EmailNotifications = settings.EmailNotifications,
        ApplicationNotifications = settings.ApplicationNotifications,
        DeadlineReminders = settings.DeadlineReminders,
        SystemAnnouncements = settings.SystemAnnouncements
    };
}
