using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Defense;
using StudentProjectManagement.DTOs.Statistics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Helpers;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class StatisticsService : IStatisticsService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public StatisticsService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    public async Task<DashboardStatsDto> GetAdminDashboardStatsAsync(
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await BuildSnapshotAsync(filter, supervisorScopeId: null, cancellationToken);
        return snapshot.Stats;
    }

    public async Task<IReadOnlyCollection<TopicSummaryDto>> GetAdminTopicSummariesAsync(
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await BuildSnapshotAsync(filter, supervisorScopeId: null, cancellationToken);
        return snapshot.Topics;
    }

    public async Task<DashboardStatsDto> GetLecturerDashboardStatsAsync(
        Guid lecturerId,
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.SupervisorId.HasValue && filter.SupervisorId.Value != lecturerId)
            throw new UnauthorizedAccessException("Lecturers can only view statistics for topics they supervise.");

        var snapshot = await BuildSnapshotAsync(filter, lecturerId, cancellationToken);
        snapshot.Stats.TotalLecturers = 1;
        return snapshot.Stats;
    }

    public async Task<IReadOnlyCollection<TopicSummaryDto>> GetLecturerTopicSummariesAsync(
        Guid lecturerId,
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.SupervisorId.HasValue && filter.SupervisorId.Value != lecturerId)
            throw new UnauthorizedAccessException("Lecturers can only view statistics for topics they supervise.");

        var snapshot = await BuildSnapshotAsync(filter, lecturerId, cancellationToken);
        return snapshot.Topics;
    }

    public async Task<StudentDashboardStatsDto> GetStudentDashboardStatsAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var groupIds = await _context.GroupMembers
            .AsNoTracking()
            .Where(m => !m.IsDeleted && m.StudentId == studentId)
            .Select(m => m.GroupId)
            .ToListAsync(cancellationToken);

        var leaderGroupIds = await _context.StudentGroups
            .AsNoTracking()
            .Where(g => !g.IsDeleted && g.LeaderId == studentId)
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);

        groupIds = groupIds.Concat(leaderGroupIds).Distinct().ToList();

        // A student must retain access to their own historical records even after leaving a group.
        var historicalRegistrationIds = await _context.StudentDefenseResults
            .AsNoTracking()
            .Where(r => !r.IsDeleted && r.StudentId == studentId)
            .Select(r => r.TopicRegistrationId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var registrations = await _context.TopicRegistrations
            .AsNoTracking()
            .Include(r => r.Topic)
            .Where(r => !r.IsDeleted &&
                (r.StudentId == studentId ||
                 (r.GroupId.HasValue && groupIds.Contains(r.GroupId.Value)) ||
                 historicalRegistrationIds.Contains(r.Id)))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        var approvedRegistrations = registrations
            .Where(r => r.Status == RegistrationStatus.Approved)
            .ToList();
        var topicIds = approvedRegistrations.Select(r => r.TopicId).Distinct().ToList();
        var milestones = await _context.Milestones
            .AsNoTracking()
            .Where(m => !m.IsDeleted && topicIds.Contains(m.TopicId))
            .ToListAsync(cancellationToken);

        var submissions = await _context.Submissions
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.StudentId == studentId &&
                _context.Milestones.Any(m => m.Id == s.MilestoneId && topicIds.Contains(m.TopicId)))
            .ToListAsync(cancellationToken);

        var publishedResults = await _context.StudentDefenseResults
            .AsNoTracking()
            .Include(r => r.DefenseSlot)
            .Include(r => r.TopicRegistration).ThenInclude(r => r!.Topic)
            .Where(r => !r.IsDeleted && r.StudentId == studentId && r.IsFinalLocked)
            .OrderByDescending(r => r.DefenseSlot!.ScheduledTime)
            .ToListAsync(cancellationToken);

        var latest = publishedResults.FirstOrDefault();
        var scores = publishedResults.Where(r => r.FinalScore.HasValue).Select(r => r.FinalScore!.Value).ToList();
        var currentProject = approvedRegistrations.FirstOrDefault()?.Topic?.Title;

        return new StudentDashboardStatsDto
        {
            TotalApplications = registrations.Count,
            ApprovedProjects = approvedRegistrations.Count,
            TotalMilestones = milestones.Count,
            CompletedMilestones = milestones.Count(m => m.Status == MilestoneProgressStatus.Completed),
            OverdueMilestones = milestones.Count(m => m.Status != MilestoneProgressStatus.Completed && m.Deadline < now),
            UpcomingMilestones = milestones.Count(m => m.Status != MilestoneProgressStatus.Completed && m.Deadline >= now),
            TotalSubmissions = submissions.Count,
            PendingSubmissions = submissions.Count(s => s.Status == SubmissionStatus.Pending),
            PublishedResults = publishedResults.Count,
            AverageGrade = scores.Count > 0 ? Math.Round(scores.Average(), 2) : null,
            LatestResultStatus = latest?.ResultStatus,
            LatestFinalScore = latest?.FinalScore,
            LatestDefenseDate = latest?.DefenseSlot?.ScheduledTime,
            CurrentProjectTitle = currentProject
        };
    }

    public async Task<ReportFileDto> GenerateAdminReportAsync(
        string format,
        StatisticsFilterRequest filter,
        Guid generatedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (generatedByUserId == Guid.Empty)
            throw new UnauthorizedAccessException("A signed-in Admin account is required to generate a report.");

        var normalizedFormat = format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("pdf" or "xlsx" or "csv"))
            throw new ArgumentException("Supported report formats are pdf, xlsx and csv.", nameof(format));

        var snapshot = await BuildSnapshotAsync(filter, supervisorScopeId: null, cancellationToken);
        byte[] content;
        string extension;
        string contentType;

        switch (normalizedFormat)
        {
            case "pdf":
                content = PdfDocumentBuilder.BuildReport(snapshot.Stats, snapshot.Topics, snapshot.Committees, FormatFilters(filter));
                extension = "pdf";
                contentType = "application/pdf";
                break;
            case "xlsx":
                content = BuildExcelReport(snapshot, filter);
                extension = "xlsx";
                contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                break;
            default:
                content = BuildCsvReport(snapshot, filter);
                extension = "csv";
                contentType = "text/csv; charset=utf-8";
                break;
        }

        if (content.LongLength > 20 * 1024 * 1024)
            throw new InvalidOperationException("The generated report exceeds the 20 MB storage limit. Narrow the filters and export again.");

        var fileName = $"CPMS_Statistics_{_timeProvider.GetUtcNow():yyyyMMdd_HHmmss}.{extension}";
        var history = new ReportExportHistory
        {
            GeneratedByUserId = generatedByUserId,
            Format = normalizedFormat.ToUpperInvariant(),
            FileName = fileName,
            ContentType = contentType,
            FiltersJson = JsonSerializer.Serialize(filter),
            FileContent = content
        };

        _context.ReportExportHistories.Add(history);
        await _context.SaveChangesAsync(cancellationToken);

        return new ReportFileDto { FileName = fileName, ContentType = contentType, Content = content };
    }

    public async Task<byte[]> GenerateStudentGradeReportPdfAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var publishedResults = await _context.StudentDefenseResults
            .AsNoTracking()
            .Include(r => r.DefenseSlot)
            .Include(r => r.TopicRegistration).ThenInclude(r => r!.Topic)
            .Where(r => !r.IsDeleted && r.StudentId == studentId && r.IsFinalLocked)
            .OrderByDescending(r => r.DefenseSlot!.ScheduledTime)
            .ToListAsync(cancellationToken);

        var publishedRegistrationIds = publishedResults.Select(r => r.TopicRegistrationId).Distinct().ToList();
        if (publishedRegistrationIds.Count == 0)
            throw new KeyNotFoundException("Cannot find this student's published final result.");

        var grades = await _context.Grades
            .AsNoTracking()
            .Include(g => g.Details).ThenInclude(d => d.Criteria)
            .Include(g => g.StudentUser)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .Where(g => !g.IsDeleted && g.IsLocked && g.StudentId == studentId &&
                publishedRegistrationIds.Contains(g.TopicRegistrationId))
            .OrderBy(g => g.TopicRegistrationId).ThenBy(g => g.EvaluationType)
            .ToListAsync(cancellationToken);

        var firstGrade = grades.FirstOrDefault();
        var student = firstGrade?.StudentUser ?? firstGrade?.TopicRegistration?.Student ??
            await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == studentId, cancellationToken);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial", "Lato"));

                page.Header().Text("STUDENT GRADE REPORT").SemiBold().FontSize(20).FontColor(Colors.Blue.Darken2);
                page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(9);
                    column.Item().Text($"Student: {student?.FullName ?? "N/A"} ({student?.Email ?? "N/A"})");

                    foreach (var result in publishedResults)
                    {
                        var topicName = result.TopicRegistration?.Topic?.Title ?? result.TopicRegistrationId.ToString();
                        column.Item().PaddingTop(8).Text($"Topic: {topicName}").SemiBold();
                        column.Item().Text($"Final result: {result.ResultStatus} | Attendance: {result.AttendanceStatus} | Score: {(result.FinalScore.HasValue ? result.FinalScore.Value.ToString("0.00", CultureInfo.InvariantCulture) : "N/A")}/100").Bold();
                        var matchingGrades = grades.Where(g => g.TopicRegistrationId == result.TopicRegistrationId).ToList();
                        foreach (var grade in matchingGrades)
                        {
                            column.Item().Text($"{grade.EvaluationType} - {grade.Grader?.FullName ?? "N/A"}: {grade.TotalScore:0.00}/100").SemiBold();
                            if (!string.IsNullOrWhiteSpace(grade.Comment))
                                column.Item().Text($"Feedback: {grade.Comment}");
                            if (grade.Details.Count > 0)
                            {
                                column.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns => { columns.RelativeColumn(3); columns.RelativeColumn(1); });
                                    table.Header(header =>
                                    {
                                        header.Cell().BorderBottom(1).Padding(2).Text("Criteria").SemiBold();
                                        header.Cell().BorderBottom(1).Padding(2).Text("Score").SemiBold();
                                    });
                                    foreach (var detail in grade.Details)
                                    {
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Criteria?.Name ?? "Criteria");
                                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Score.ToString("0.##", CultureInfo.InvariantCulture));
                                    }
                                });
                            }
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page "); text.CurrentPageNumber(); text.Span(" / "); text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    public async Task<IReadOnlyCollection<ReportExportHistoryDto>> GetReportHistoryAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _context.ReportExportHistories
            .AsNoTracking()
            .Where(h => !h.IsDeleted)
            .OrderByDescending(h => h.CreatedAt)
            .Take(100)
            .Select(h => new
            {
                h.Id,
                h.Format,
                h.FileName,
                h.ContentType,
                GeneratedAt = h.CreatedAt,
                GeneratedByName = h.GeneratedByUser == null ? "Unknown" : h.GeneratedByUser.FullName,
                h.FiltersJson
            })
            .ToListAsync(cancellationToken);

        return rows.Select(h => new ReportExportHistoryDto
        {
            Id = h.Id,
            Format = h.Format,
            FileName = h.FileName,
            ContentType = h.ContentType,
            GeneratedAt = h.GeneratedAt,
            GeneratedByName = h.GeneratedByName,
            FilterSummary = FormatFilters(DeserializeFilters(h.FiltersJson))
        }).ToList();
    }

    public async Task<ReportFileDto> GetReportExportAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        var history = await _context.ReportExportHistories
            .AsNoTracking()
            .Where(h => !h.IsDeleted && h.Id == reportId)
            .Select(h => new ReportFileDto
            {
                FileName = h.FileName,
                ContentType = h.ContentType,
                Content = h.FileContent
            })
            .SingleOrDefaultAsync(cancellationToken);

        return history ?? throw new KeyNotFoundException("The requested report export was not found.");
    }

    public async Task<IReadOnlyCollection<AcademicPeriodDto>> GetAcademicPeriodsAsync(
        CancellationToken cancellationToken = default)
    {
        var periods = await _context.AcademicPeriods.AsNoTracking()
            .Where(p => !p.IsDeleted)
            .OrderByDescending(p => p.AcademicYear).ThenBy(p => p.StartDate)
            .ToListAsync(cancellationToken);
        return periods.Select(MapAcademicPeriod).ToList();
    }

    public async Task<AcademicPeriodDto> CreateAcademicPeriodAsync(
        SaveAcademicPeriodRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateAcademicPeriod(request);
        var conflict = await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted &&
            p.AcademicYear == request.AcademicYear.Trim() && p.Semester == request.Semester.Trim(), cancellationToken);
        if (conflict)
            throw new InvalidOperationException("A period with the same academic year and semester already exists.");
        if (request.IsActive && await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted && p.IsActive, cancellationToken))
            throw new InvalidOperationException("Deactivate the current active academic period before activating another period.");
        var overlaps = await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted &&
            p.StartDate <= request.EndDate && p.EndDate >= request.StartDate, cancellationToken);
        if (overlaps)
            throw new InvalidOperationException("Academic reporting periods cannot overlap.");

        var period = new AcademicPeriod();
        ApplyAcademicPeriod(period, request);
        period.CreatedBy = actorUserId;
        _context.AcademicPeriods.Add(period);
        await _context.SaveChangesAsync(cancellationToken);
        return MapAcademicPeriod(period);
    }

    public async Task<AcademicPeriodDto> UpdateAcademicPeriodAsync(
        Guid id,
        SaveAcademicPeriodRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateAcademicPeriod(request);
        var period = await _context.AcademicPeriods.SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken)
            ?? throw new KeyNotFoundException("Academic period was not found.");

        var duplicate = await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted && p.Id != id &&
            p.AcademicYear == request.AcademicYear.Trim() && p.Semester == request.Semester.Trim(), cancellationToken);
        if (duplicate)
            throw new InvalidOperationException("A period with the same academic year and semester already exists.");
        if (request.IsActive && await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted && p.Id != id && p.IsActive, cancellationToken))
            throw new InvalidOperationException("Deactivate the current active academic period before activating another period.");
        var overlaps = await _context.AcademicPeriods.AnyAsync(p => !p.IsDeleted && p.Id != id &&
            p.StartDate <= request.EndDate && p.EndDate >= request.StartDate, cancellationToken);
        if (overlaps)
            throw new InvalidOperationException("Academic reporting periods cannot overlap.");

        ApplyAcademicPeriod(period, request);
        period.UpdatedBy = actorUserId;
        await _context.SaveChangesAsync(cancellationToken);
        return MapAcademicPeriod(period);
    }

    public async Task DeleteAcademicPeriodAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var period = await _context.AcademicPeriods.SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken)
            ?? throw new KeyNotFoundException("Academic period was not found.");
        period.IsDeleted = true;
        period.UpdatedBy = actorUserId;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<ReportSnapshot> BuildSnapshotAsync(
        StatisticsFilterRequest filter,
        Guid? supervisorScopeId,
        CancellationToken cancellationToken)
    {
        ValidateFilter(filter);
        var (periodStart, periodEnd) = await ResolvePeriodRangeAsync(filter, cancellationToken);

        IQueryable<Topic> topicsQuery = _context.Topics.AsNoTracking().Where(t => !t.IsDeleted);
        if (supervisorScopeId.HasValue)
            topicsQuery = topicsQuery.Where(t => t.SupervisorId == supervisorScopeId.Value);
        else if (filter.SupervisorId.HasValue)
            topicsQuery = topicsQuery.Where(t => t.SupervisorId == filter.SupervisorId.Value);
        if (filter.TopicId.HasValue)
            topicsQuery = topicsQuery.Where(t => t.Id == filter.TopicId.Value);
        if (periodStart.HasValue && periodEnd.HasValue)
        {
            var start = periodStart.Value;
            var end = periodEnd.Value;
            topicsQuery = topicsQuery.Where(t =>
                (t.CreatedAt >= start && t.CreatedAt < end) ||
                _context.TopicRegistrations.Any(r => !r.IsDeleted && r.TopicId == t.Id && r.CreatedAt >= start && r.CreatedAt < end));
        }
        if (filter.DefenseDateFrom.HasValue || filter.DefenseDateTo.HasValue)
        {
            var defenseFrom = filter.DefenseDateFrom.HasValue ? ToUtcStart(filter.DefenseDateFrom.Value) : (DateTimeOffset?)null;
            var defenseTo = filter.DefenseDateTo.HasValue ? ToUtcStart(filter.DefenseDateTo.Value.AddDays(1)) : (DateTimeOffset?)null;
            topicsQuery = topicsQuery.Where(t => _context.TopicRegistrations.Any(r => !r.IsDeleted && r.TopicId == t.Id &&
                _context.DefenseSlots.Any(slot => !slot.IsDeleted && slot.TopicRegistrationId == r.Id &&
                    (!defenseFrom.HasValue || slot.ScheduledTime >= defenseFrom.Value) &&
                    (!defenseTo.HasValue || slot.ScheduledTime < defenseTo.Value))));
        }

        var topics = await topicsQuery.Include(t => t.Supervisor).ToListAsync(cancellationToken);
        var topicIds = topics.Select(t => t.Id).ToList();

        var registrationsQuery = _context.TopicRegistrations.AsNoTracking()
            .Where(r => !r.IsDeleted && topicIds.Contains(r.TopicId));
        if (periodStart.HasValue && periodEnd.HasValue)
            registrationsQuery = registrationsQuery.Where(r => r.CreatedAt >= periodStart.Value && r.CreatedAt < periodEnd.Value);
        if (filter.DefenseDateFrom.HasValue || filter.DefenseDateTo.HasValue)
        {
            var defenseFrom = filter.DefenseDateFrom.HasValue ? ToUtcStart(filter.DefenseDateFrom.Value) : (DateTimeOffset?)null;
            var defenseTo = filter.DefenseDateTo.HasValue ? ToUtcStart(filter.DefenseDateTo.Value.AddDays(1)) : (DateTimeOffset?)null;
            registrationsQuery = registrationsQuery.Where(r => _context.DefenseSlots.Any(slot =>
                !slot.IsDeleted && slot.TopicRegistrationId == r.Id &&
                (!defenseFrom.HasValue || slot.ScheduledTime >= defenseFrom.Value) &&
                (!defenseTo.HasValue || slot.ScheduledTime < defenseTo.Value)));
        }

        var registrations = await registrationsQuery
            .Select(r => new RegistrationSummary(r.Id, r.TopicId, r.StudentId, r.GroupId, r.Status))
            .ToListAsync(cancellationToken);
        var approvedRegistrations = registrations.Where(r => r.Status == RegistrationStatus.Approved).ToList();
        var approvedRegistrationIds = approvedRegistrations.Select(r => r.Id).ToList();

        var milestones = await _context.Milestones.AsNoTracking()
            .Where(m => !m.IsDeleted && topicIds.Contains(m.TopicId))
            .ToListAsync(cancellationToken);
        var milestoneIds = milestones.Select(m => m.Id).ToList();
        var submissions = await _context.Submissions.AsNoTracking()
            .Where(s => !s.IsDeleted && milestoneIds.Contains(s.MilestoneId))
            .ToListAsync(cancellationToken);

        var publishedQuery = _context.StudentDefenseResults.AsNoTracking()
            .Include(r => r.Student)
            .Include(r => r.TopicRegistration).ThenInclude(r => r!.Topic).ThenInclude(t => t!.Supervisor)
            .Include(r => r.DefenseSlot)
            .Where(r => !r.IsDeleted && r.IsFinalLocked && approvedRegistrationIds.Contains(r.TopicRegistrationId));
        if (filter.DefenseDateFrom.HasValue)
        {
            var from = ToUtcStart(filter.DefenseDateFrom.Value);
            publishedQuery = publishedQuery.Where(r => r.DefenseSlot != null && r.DefenseSlot.ScheduledTime >= from);
        }
        if (filter.DefenseDateTo.HasValue)
        {
            var toExclusive = ToUtcStart(filter.DefenseDateTo.Value.AddDays(1));
            publishedQuery = publishedQuery.Where(r => r.DefenseSlot != null && r.DefenseSlot.ScheduledTime < toExclusive);
        }
        var publishedResults = await publishedQuery.ToListAsync(cancellationToken);

        var groupIds = approvedRegistrations.Where(r => r.GroupId.HasValue).Select(r => r.GroupId!.Value).Distinct().ToList();
        var groupMembers = await _context.GroupMembers.AsNoTracking()
            .Where(m => !m.IsDeleted && groupIds.Contains(m.GroupId))
            .Select(m => new { m.GroupId, m.StudentId })
            .ToListAsync(cancellationToken);
        var groupLeaders = await _context.StudentGroups.AsNoTracking()
            .Where(g => !g.IsDeleted && groupIds.Contains(g.Id))
            .Select(g => new { GroupId = g.Id, StudentId = g.LeaderId })
            .ToListAsync(cancellationToken);

        var studentIds = approvedRegistrations.Where(r => !r.GroupId.HasValue).Select(r => r.StudentId)
            .Concat(groupMembers.Select(m => m.StudentId))
            .Concat(groupLeaders.Select(g => g.StudentId))
            .Concat(publishedResults.Select(r => r.StudentId))
            .Distinct()
            .ToList();

        var now = _timeProvider.GetUtcNow();
        var activeStudentCount = await _context.UserRoles.AsNoTracking()
            .CountAsync(ur => ur.Role.Name == nameof(UserRole.Student) &&
                ur.User.AccountStatus == AccountStatus.Active && ur.User.ApprovalStatus == ApprovalStatus.Approved, cancellationToken);
        var activeLecturerCount = await _context.UserRoles.AsNoTracking()
            .CountAsync(ur => ur.Role.Name == nameof(UserRole.Lecturer) &&
                ur.User.AccountStatus == AccountStatus.Active && ur.User.ApprovalStatus == ApprovalStatus.Approved, cancellationToken);

        var completedMilestones = milestones.Count(m => m.Status == MilestoneProgressStatus.Completed);
        var topicRegistrationLookup = approvedRegistrations.ToDictionary(r => r.Id);
        var topicSummaries = topics.Select(topic =>
        {
            var topicRegistrations = approvedRegistrations.Where(r => r.TopicId == topic.Id).ToList();
            var registeredGroupIds = topicRegistrations.Where(r => r.GroupId.HasValue).Select(r => r.GroupId!.Value).ToHashSet();
            var topicResults = publishedResults.Where(r => topicRegistrationLookup.TryGetValue(r.TopicRegistrationId, out var registration) && registration.TopicId == topic.Id).ToList();
            var registeredStudentIds = topicRegistrations.Where(r => !r.GroupId.HasValue).Select(r => r.StudentId)
                .Concat(groupMembers.Where(m => registeredGroupIds.Contains(m.GroupId)).Select(m => m.StudentId))
                .Concat(groupLeaders.Where(g => registeredGroupIds.Contains(g.GroupId)).Select(g => g.StudentId))
                .Concat(topicResults.Select(r => r.StudentId))
                .Distinct().ToHashSet();
            var topicMilestones = milestones.Where(m => m.TopicId == topic.Id).ToList();

            return new TopicSummaryDto
            {
                TopicId = topic.Id,
                TopicTitle = topic.Title,
                SupervisorId = topic.SupervisorId,
                SupervisorName = topic.Supervisor?.FullName ?? string.Empty,
                CurrentSlots = topic.CurrentSlots,
                MaxSlots = topic.MaxSlots,
                Status = topic.Status.ToString(),
                MilestoneCount = topicMilestones.Count,
                CompletedMilestones = topicMilestones.Count(m => m.Status == MilestoneProgressStatus.Completed),
                ApprovedRegistrations = topicRegistrations.Count,
                GroupRegistrations = topicRegistrations.Count(r => r.GroupId.HasValue),
                StudentCount = registeredStudentIds.Count,
                PublishedResults = topicResults.Count,
                AverageGrade = topicResults.Where(r => r.FinalScore.HasValue).Any()
                    ? Math.Round(topicResults.Where(r => r.FinalScore.HasValue).Average(r => r.FinalScore!.Value), 2)
                    : null
            };
        }).ToList();

        var totalMilestones = milestones.Count;
        var hasScopedFilters = supervisorScopeId.HasValue || filter.SupervisorId.HasValue || filter.TopicId.HasValue ||
            !string.IsNullOrWhiteSpace(filter.AcademicYear) || !string.IsNullOrWhiteSpace(filter.Semester) ||
            filter.DefenseDateFrom.HasValue || filter.DefenseDateTo.HasValue;
        var totalStudents = hasScopedFilters ? studentIds.Count : activeStudentCount;
        var totalLecturers = supervisorScopeId.HasValue
            ? 1
            : hasScopedFilters
                ? topics.Where(t => t.SupervisorId.HasValue).Select(t => t.SupervisorId!.Value).Distinct().Count()
                : activeLecturerCount;
        var average = publishedResults.Where(r => r.FinalScore.HasValue).Select(r => r.FinalScore!.Value).ToList();

        var stats = new DashboardStatsDto
        {
            TotalTopics = topics.Count,
            OpenTopics = topics.Count(t => t.Status == TopicStatus.OpenForRegistration),
            AssignedTopics = topics.Count(t => t.Status == TopicStatus.Assigned),
            TotalStudents = totalStudents,
            TotalLecturers = totalLecturers,
            PendingRegistrations = registrations.Count(r => r.Status == RegistrationStatus.Pending),
            TotalMilestones = totalMilestones,
            CompletedMilestones = completedMilestones,
            OverdueMilestones = milestones.Count(m => m.Status != MilestoneProgressStatus.Completed && m.Deadline < now),
            TotalSubmissions = submissions.Count,
            PendingSubmissions = submissions.Count(s => s.Status == SubmissionStatus.Pending),
            GradedTopics = publishedResults.Where(r => r.TopicRegistration?.TopicId != null)
                .Select(r => r.TopicRegistration!.TopicId).Distinct().Count(),
            PublishedResults = publishedResults.Count,
            AbsentStudents = publishedResults.Count(r => string.Equals(r.AttendanceStatus, "Absent", StringComparison.OrdinalIgnoreCase)),
            AverageGrade = average.Count > 0 ? Math.Round(average.Average(), 2) : 0,
            TotalGroups = approvedRegistrations.Where(r => r.GroupId.HasValue).Select(r => r.GroupId!.Value).Distinct().Count()
        };

        var registrationIds = approvedRegistrationIds;
        var committees = new List<DefenseCommitteeDto>();
        if (registrationIds.Count > 0)
        {
            var committeeEntities = await _context.DefenseCommittees.AsNoTracking()
                .Include(c => c.Members).ThenInclude(m => m.Lecturer)
                .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration).ThenInclude(r => r!.Topic)
                .Where(c => !c.IsDeleted && c.Slots.Any(s => !s.IsDeleted && registrationIds.Contains(s.TopicRegistrationId)))
                .OrderByDescending(c => c.DefenseDate)
                .ToListAsync(cancellationToken);

            committees = committeeEntities.Select(c => new DefenseCommitteeDto
            {
                Id = c.Id,
                Name = c.Name,
                DefenseDate = c.DefenseDate,
                Location = c.Location,
                Note = c.Note,
                Slots = c.Slots.Where(s => !s.IsDeleted && registrationIds.Contains(s.TopicRegistrationId))
                    .Where(s => !filter.DefenseDateFrom.HasValue || s.ScheduledTime >= ToUtcStart(filter.DefenseDateFrom.Value))
                    .Where(s => !filter.DefenseDateTo.HasValue || s.ScheduledTime < ToUtcStart(filter.DefenseDateTo.Value.AddDays(1)))
                    .Select(s => new DefenseSlotDto
                    {
                        Id = s.Id,
                        ScheduledTime = s.ScheduledTime,
                        Room = s.Room,
                        Status = s.Status,
                        TopicTitle = s.TopicRegistration?.Topic?.Title ?? string.Empty
                    }).ToList()
            }).Where(c => c.Slots.Count > 0).ToList();
        }

        var resultRows = publishedResults.Select(r => new PublishedResultRow
        {
            StudentName = r.Student?.FullName ?? string.Empty,
            StudentEmail = r.Student?.Email ?? string.Empty,
            TopicTitle = r.TopicRegistration?.Topic?.Title ?? string.Empty,
            SupervisorName = r.TopicRegistration?.Topic?.Supervisor?.FullName ?? string.Empty,
            DefenseDate = r.DefenseSlot?.ScheduledTime,
            AttendanceStatus = r.AttendanceStatus,
            FinalScore = r.FinalScore,
            ResultStatus = r.ResultStatus
        }).OrderBy(r => r.TopicTitle).ThenBy(r => r.StudentName).ToList();

        return new ReportSnapshot(stats, topicSummaries, committees, resultRows, FormatFilters(filter));
    }

    private async Task<(DateTimeOffset? Start, DateTimeOffset? End)> ResolvePeriodRangeAsync(
        StatisticsFilterRequest filter,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.AcademicYear) && string.IsNullOrWhiteSpace(filter.Semester))
            return (null, null);

        IQueryable<AcademicPeriod> query = _context.AcademicPeriods.AsNoTracking().Where(p => !p.IsDeleted);
        if (!string.IsNullOrWhiteSpace(filter.AcademicYear))
            query = query.Where(p => p.AcademicYear == filter.AcademicYear.Trim());
        if (!string.IsNullOrWhiteSpace(filter.Semester))
            query = query.Where(p => p.Semester == filter.Semester.Trim());

        var periods = await query.ToListAsync(cancellationToken);
        if (periods.Count == 0)
            throw new ArgumentException("No configured academic period matches the selected academic year and semester.");

        var start = periods.Min(p => p.StartDate);
        var end = periods.Max(p => p.EndDate);
        return (ToUtcStart(start), ToUtcStart(end.AddDays(1)));
    }

    private static void ValidateFilter(StatisticsFilterRequest filter)
    {
        if (filter.DefenseDateFrom.HasValue && filter.DefenseDateTo.HasValue && filter.DefenseDateFrom.Value > filter.DefenseDateTo.Value)
            throw new ArgumentException("Defense date start must be on or before defense date end.");
        if (!string.IsNullOrWhiteSpace(filter.Semester) && string.IsNullOrWhiteSpace(filter.AcademicYear))
            throw new ArgumentException("Select an academic year when filtering by semester.");
    }

    private static void ValidateAcademicPeriod(SaveAcademicPeriodRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AcademicYear) ||
            !System.Text.RegularExpressions.Regex.IsMatch(request.AcademicYear.Trim(), @"^\d{4}-\d{4}$"))
            throw new ArgumentException("Academic year must use the YYYY-YYYY format.");
        var years = request.AcademicYear.Split('-');
        if (!int.TryParse(years[0], out var startYear) || !int.TryParse(years[1], out var endYear) || endYear != startYear + 1)
            throw new ArgumentException("Academic year must contain consecutive years, for example 2026-2027.");
        if (string.IsNullOrWhiteSpace(request.Semester) || request.Semester.Trim().Length > 40)
            throw new ArgumentException("Semester is required and must be at most 40 characters.");
        if (request.StartDate == default || request.EndDate == default || request.EndDate < request.StartDate)
            throw new ArgumentException("Academic period dates must be valid and the end date cannot precede the start date.");
    }

    private static void ApplyAcademicPeriod(AcademicPeriod period, SaveAcademicPeriodRequest request)
    {
        period.AcademicYear = request.AcademicYear.Trim();
        period.Semester = request.Semester.Trim();
        period.StartDate = request.StartDate;
        period.EndDate = request.EndDate;
        period.IsActive = request.IsActive;
    }

    private static AcademicPeriodDto MapAcademicPeriod(AcademicPeriod period) => new()
    {
        Id = period.Id,
        AcademicYear = period.AcademicYear,
        Semester = period.Semester,
        StartDate = period.StartDate,
        EndDate = period.EndDate,
        IsActive = period.IsActive
    };

    private static DateTimeOffset ToUtcStart(DateOnly date) =>
        new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();

    private static string FormatFilters(StatisticsFilterRequest filter)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter.AcademicYear)) parts.Add($"Academic year: {filter.AcademicYear}");
        if (!string.IsNullOrWhiteSpace(filter.Semester)) parts.Add($"Semester: {filter.Semester}");
        if (filter.DefenseDateFrom.HasValue || filter.DefenseDateTo.HasValue)
            parts.Add($"Defense date: {filter.DefenseDateFrom?.ToString("yyyy-MM-dd") ?? "Any"} to {filter.DefenseDateTo?.ToString("yyyy-MM-dd") ?? "Any"}");
        if (filter.SupervisorId.HasValue) parts.Add($"Supervisor: {filter.SupervisorId.Value}");
        if (filter.TopicId.HasValue) parts.Add($"Topic: {filter.TopicId.Value}");
        return parts.Count == 0 ? "All records" : string.Join("; ", parts);
    }

    private static StatisticsFilterRequest DeserializeFilters(string json)
    {
        try { return JsonSerializer.Deserialize<StatisticsFilterRequest>(json) ?? new StatisticsFilterRequest(); }
        catch (JsonException) { return new StatisticsFilterRequest(); }
    }

    private static byte[] BuildCsvReport(ReportSnapshot snapshot, StatisticsFilterRequest filter)
    {
        var builder = new StringBuilder();
        builder.AppendLine("CPMS STATISTICS AND REPORTING");
        builder.AppendLine(CsvRow("Generated UTC", DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Filters", FormatFilters(filter)));
        builder.AppendLine();
        builder.AppendLine("Metric,Value");
        builder.AppendLine(CsvRow("Topics", snapshot.Stats.TotalTopics.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Students", snapshot.Stats.TotalStudents.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Lecturers", snapshot.Stats.TotalLecturers.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Groups", snapshot.Stats.TotalGroups.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Pending registrations", snapshot.Stats.PendingRegistrations.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Milestones", snapshot.Stats.TotalMilestones.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Completed milestones", snapshot.Stats.CompletedMilestones.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Overdue milestones", snapshot.Stats.OverdueMilestones.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Submissions", snapshot.Stats.TotalSubmissions.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Pending submissions", snapshot.Stats.PendingSubmissions.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Published student results", snapshot.Stats.PublishedResults.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Absent students", snapshot.Stats.AbsentStudents.ToString(CultureInfo.InvariantCulture)));
        builder.AppendLine(CsvRow("Average final score / 100", snapshot.Stats.PublishedResults > 0
            ? snapshot.Stats.AverageGrade.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty));
        builder.AppendLine();
        builder.AppendLine("TOPIC SUMMARIES");
        builder.AppendLine(CsvRow("Topic", "Supervisor", "Status", "Slots", "Registrations", "Groups", "Students", "Completed milestones", "Total milestones", "Published results", "Average score / 100"));
        foreach (var topic in snapshot.Topics)
            builder.AppendLine(CsvRow(topic.TopicTitle, topic.SupervisorName, topic.Status,
                $"{topic.CurrentSlots}/{topic.MaxSlots}", topic.ApprovedRegistrations.ToString(CultureInfo.InvariantCulture),
                topic.GroupRegistrations.ToString(CultureInfo.InvariantCulture), topic.StudentCount.ToString(CultureInfo.InvariantCulture),
                topic.CompletedMilestones.ToString(CultureInfo.InvariantCulture), topic.MilestoneCount.ToString(CultureInfo.InvariantCulture),
                topic.PublishedResults.ToString(CultureInfo.InvariantCulture), topic.AverageGrade?.ToString("0.00", CultureInfo.InvariantCulture) ?? ""));
        builder.AppendLine();
        builder.AppendLine("PUBLISHED STUDENT RESULTS");
        builder.AppendLine(CsvRow("Student", "Email", "Topic", "Supervisor", "Defense date", "Attendance", "Final score / 100", "Result"));
        foreach (var result in snapshot.Results)
            builder.AppendLine(CsvRow(result.StudentName, result.StudentEmail, result.TopicTitle, result.SupervisorName,
                result.DefenseDate?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "",
                result.AttendanceStatus, result.FinalScore?.ToString("0.00", CultureInfo.InvariantCulture) ?? "", result.ResultStatus));

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    private static string CsvRow(params string[] values) => string.Join(",", values.Select(value =>
    {
        var safeValue = value ?? string.Empty;
        var firstMeaningfulCharacter = safeValue.TrimStart(' ', '\t', '\r', '\n').FirstOrDefault();
        if (firstMeaningfulCharacter is '=' or '+' or '-' or '@') safeValue = "'" + safeValue;
        return $"\"{safeValue.Replace("\"", "\"\"")}\"";
    }));

    private static byte[] BuildExcelReport(ReportSnapshot snapshot, StatisticsFilterRequest filter)
    {
        var summaryRows = new List<string[]>
        {
            new[] { "CPMS STATISTICS AND REPORTING" },
            new[] { "Filters", FormatFilters(filter) },
            new[] { "Metric", "Value" },
            new[] { "Topics", snapshot.Stats.TotalTopics.ToString(CultureInfo.InvariantCulture) },
            new[] { "Students", snapshot.Stats.TotalStudents.ToString(CultureInfo.InvariantCulture) },
            new[] { "Lecturers", snapshot.Stats.TotalLecturers.ToString(CultureInfo.InvariantCulture) },
            new[] { "Groups", snapshot.Stats.TotalGroups.ToString(CultureInfo.InvariantCulture) },
            new[] { "Pending registrations", snapshot.Stats.PendingRegistrations.ToString(CultureInfo.InvariantCulture) },
            new[] { "Total milestones", snapshot.Stats.TotalMilestones.ToString(CultureInfo.InvariantCulture) },
            new[] { "Completed milestones", snapshot.Stats.CompletedMilestones.ToString(CultureInfo.InvariantCulture) },
            new[] { "Overdue milestones", snapshot.Stats.OverdueMilestones.ToString(CultureInfo.InvariantCulture) },
            new[] { "Submissions", snapshot.Stats.TotalSubmissions.ToString(CultureInfo.InvariantCulture) },
            new[] { "Pending submissions", snapshot.Stats.PendingSubmissions.ToString(CultureInfo.InvariantCulture) },
            new[] { "Published student results", snapshot.Stats.PublishedResults.ToString(CultureInfo.InvariantCulture) },
            new[] { "Absent students", snapshot.Stats.AbsentStudents.ToString(CultureInfo.InvariantCulture) },
            new[] { "Average final score / 100", snapshot.Stats.PublishedResults > 0
                ? snapshot.Stats.AverageGrade.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty }
        };
        var topicRows = new List<string[]> { new[] { "Topic", "Supervisor", "Status", "Current slots", "Maximum slots", "Approved registrations", "Group registrations", "Students", "Completed milestones", "Total milestones", "Published results", "Average score / 100" } };
        topicRows.AddRange(snapshot.Topics.Select(t => new[]
        {
            t.TopicTitle, t.SupervisorName, t.Status, t.CurrentSlots.ToString(CultureInfo.InvariantCulture),
            t.MaxSlots.ToString(CultureInfo.InvariantCulture), t.ApprovedRegistrations.ToString(CultureInfo.InvariantCulture),
            t.GroupRegistrations.ToString(CultureInfo.InvariantCulture), t.StudentCount.ToString(CultureInfo.InvariantCulture),
            t.CompletedMilestones.ToString(CultureInfo.InvariantCulture), t.MilestoneCount.ToString(CultureInfo.InvariantCulture),
            t.PublishedResults.ToString(CultureInfo.InvariantCulture), t.AverageGrade?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty
        }));
        var resultRows = new List<string[]> { new[] { "Student", "Email", "Topic", "Supervisor", "Defense date", "Attendance", "Final score / 100", "Result" } };
        resultRows.AddRange(snapshot.Results.Select(r => new[]
        {
            r.StudentName, r.StudentEmail, r.TopicTitle, r.SupervisorName,
            r.DefenseDate?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty,
            r.AttendanceStatus, r.FinalScore?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty, r.ResultStatus
        }));

        return XlsxBuilder.Build(new[]
        {
            new XlsxSheet("Overview", summaryRows),
            new XlsxSheet("Topics", topicRows),
            new XlsxSheet("Student Results", resultRows)
        });
    }

    private sealed record XlsxSheet(string Name, IReadOnlyList<string[]> Rows);

    private static class XlsxBuilder
    {
        private const string SpreadsheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string RelationshipNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        public static byte[] Build(IReadOnlyList<XlsxSheet> sheets)
        {
            using var memory = new MemoryStream();
            using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
            {
                WriteTextEntry(archive, "[Content_Types].xml", writer =>
                {
                    const string contentTypesNs = "http://schemas.openxmlformats.org/package/2006/content-types";
                    writer.WriteStartElement("Types", contentTypesNs);
                    writer.WriteStartElement("Default", contentTypesNs); writer.WriteAttributeString("Extension", "rels"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml"); writer.WriteEndElement();
                    writer.WriteStartElement("Default", contentTypesNs); writer.WriteAttributeString("Extension", "xml"); writer.WriteAttributeString("ContentType", "application/xml"); writer.WriteEndElement();
                    writer.WriteStartElement("Override", contentTypesNs); writer.WriteAttributeString("PartName", "/xl/workbook.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"); writer.WriteEndElement();
                    for (var i = 0; i < sheets.Count; i++)
                    {
                        writer.WriteStartElement("Override", contentTypesNs); writer.WriteAttributeString("PartName", $"/xl/worksheets/sheet{i + 1}.xml"); writer.WriteAttributeString("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"); writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                });
                WriteTextEntry(archive, "_rels/.rels", writer =>
                {
                    const string packageRelationshipsNs = "http://schemas.openxmlformats.org/package/2006/relationships";
                    writer.WriteStartElement("Relationships", packageRelationshipsNs);
                    writer.WriteStartElement("Relationship", packageRelationshipsNs); writer.WriteAttributeString("Id", "rId1"); writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"); writer.WriteAttributeString("Target", "xl/workbook.xml"); writer.WriteEndElement();
                    writer.WriteEndElement();
                });
                WriteTextEntry(archive, "xl/workbook.xml", writer =>
                {
                    writer.WriteStartElement("workbook", SpreadsheetNs);
                    writer.WriteAttributeString("xmlns", "r", null, RelationshipNs);
                    writer.WriteStartElement("sheets", SpreadsheetNs);
                    for (var i = 0; i < sheets.Count; i++)
                    {
                        writer.WriteStartElement("sheet", SpreadsheetNs);
                        writer.WriteAttributeString("name", sheets[i].Name);
                        writer.WriteAttributeString("sheetId", (i + 1).ToString(CultureInfo.InvariantCulture));
                        writer.WriteAttributeString("r", "id", RelationshipNs, $"rId{i + 1}");
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndElement();
                });
                WriteTextEntry(archive, "xl/_rels/workbook.xml.rels", writer =>
                {
                    const string packageRelationshipsNs = "http://schemas.openxmlformats.org/package/2006/relationships";
                    writer.WriteStartElement("Relationships", packageRelationshipsNs);
                    for (var i = 0; i < sheets.Count; i++)
                    {
                        writer.WriteStartElement("Relationship", packageRelationshipsNs);
                        writer.WriteAttributeString("Id", $"rId{i + 1}");
                        writer.WriteAttributeString("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet");
                        writer.WriteAttributeString("Target", $"worksheets/sheet{i + 1}.xml");
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                });
                for (var i = 0; i < sheets.Count; i++)
                {
                    var rows = sheets[i].Rows;
                    WriteTextEntry(archive, $"xl/worksheets/sheet{i + 1}.xml", writer =>
                    {
                        writer.WriteStartElement("worksheet", SpreadsheetNs);
                        writer.WriteStartElement("sheetData", SpreadsheetNs);
                        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                        {
                            writer.WriteStartElement("row", SpreadsheetNs);
                            writer.WriteAttributeString("r", (rowIndex + 1).ToString(CultureInfo.InvariantCulture));
                            var row = rows[rowIndex];
                            for (var colIndex = 0; colIndex < row.Length; colIndex++)
                            {
                                var value = row[colIndex] ?? string.Empty;
                                writer.WriteStartElement("c", SpreadsheetNs);
                                writer.WriteAttributeString("r", ColumnName(colIndex + 1) + (rowIndex + 1).ToString(CultureInfo.InvariantCulture));
                                writer.WriteAttributeString("t", "inlineStr");
                                writer.WriteStartElement("is", SpreadsheetNs);
                                writer.WriteStartElement("t", SpreadsheetNs);
                                if (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1])))
                                    writer.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                                writer.WriteString(value);
                                writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
                            }
                            writer.WriteEndElement();
                        }
                        writer.WriteEndElement(); writer.WriteEndElement();
                    });
                }
            }
            return memory.ToArray();
        }

        private static void WriteTextEntry(ZipArchive archive, string path, Action<XmlWriter> write)
        {
            var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
            using var stream = entry.Open();
            using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false, CloseOutput = false });
            write(writer);
        }

        private static string ColumnName(int column)
        {
            var result = string.Empty;
            while (column > 0)
            {
                var remainder = (column - 1) % 26;
                result = (char)('A' + remainder) + result;
                column = (column - 1) / 26;
            }
            return result;
        }
    }

    private sealed record RegistrationSummary(Guid Id, Guid TopicId, Guid StudentId, Guid? GroupId, RegistrationStatus Status);
    private sealed record ReportSnapshot(
        DashboardStatsDto Stats,
        IReadOnlyCollection<TopicSummaryDto> Topics,
        IReadOnlyCollection<DefenseCommitteeDto> Committees,
        IReadOnlyCollection<PublishedResultRow> Results,
        string FilterSummary);

    private sealed class PublishedResultRow
    {
        public string StudentName { get; init; } = string.Empty;
        public string StudentEmail { get; init; } = string.Empty;
        public string TopicTitle { get; init; } = string.Empty;
        public string SupervisorName { get; init; } = string.Empty;
        public DateTimeOffset? DefenseDate { get; init; }
        public string AttendanceStatus { get; init; } = string.Empty;
        public double? FinalScore { get; init; }
        public string ResultStatus { get; init; } = string.Empty;
    }
}
