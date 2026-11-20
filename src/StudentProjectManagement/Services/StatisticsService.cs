using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Statistics;
using StudentProjectManagement.Models;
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

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null)
    {
        var now = _timeProvider.GetUtcNow();
        var topicIds = await FilteredTopicQuery(filter).Select(t => t.Id).ToListAsync(cancellationToken);
        var scopedTopics = _context.Topics.Where(t => topicIds.Contains(t.Id));

        var totalTopics = topicIds.Count;
        var openTopics = await scopedTopics.CountAsync(t => t.Status == TopicStatus.OpenForRegistration, cancellationToken);
        var assignedTopics = await scopedTopics.CountAsync(t => t.Status == TopicStatus.Assigned, cancellationToken);

        int totalStudents;
        int totalLecturers;
        if (filter?.HasAnyFilter == true)
        {
            totalStudents = await _context.TopicRegistrations
                .Where(r => topicIds.Contains(r.TopicId) && r.Status == RegistrationStatus.Approved)
                .Select(r => r.StudentId).Distinct().CountAsync(cancellationToken);
            totalLecturers = await scopedTopics.Select(t => t.SupervisorId).Distinct().CountAsync(cancellationToken);
        }
        else
        {
            var studentRoleName = nameof(UserRole.Student);
            var lecturerRoleName = nameof(UserRole.Lecturer);
            totalStudents = await _context.UserRoles.Include(ur => ur.Role)
                .CountAsync(ur => ur.Role.Name == studentRoleName, cancellationToken);
            totalLecturers = await _context.UserRoles.Include(ur => ur.Role)
                .CountAsync(ur => ur.Role.Name == lecturerRoleName, cancellationToken);
        }

        var pendingRegistrations = await _context.TopicRegistrations
            .CountAsync(r => topicIds.Contains(r.TopicId) && r.Status == RegistrationStatus.Pending, cancellationToken);
        var milestoneIds = _context.Milestones.Where(m => topicIds.Contains(m.TopicId)).Select(m => m.Id);
        var totalMilestones = await _context.Milestones.CountAsync(m => topicIds.Contains(m.TopicId), cancellationToken);
        var overdueMilestones = await _context.Milestones.CountAsync(m => topicIds.Contains(m.TopicId) && m.Deadline < now, cancellationToken);
        var totalSubmissions = await _context.Submissions.CountAsync(s => milestoneIds.Contains(s.MilestoneId), cancellationToken);
        var pendingSubmissions = await _context.Submissions.CountAsync(s => milestoneIds.Contains(s.MilestoneId) && s.Status == SubmissionStatus.Pending, cancellationToken);

        var lockedGrades = await _context.Grades
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .Where(g => g.IsLocked && g.TopicRegistration != null && topicIds.Contains(g.TopicRegistration.TopicId))
            .ToListAsync(cancellationToken);
        var finalGrades = BuildCompleteFinalGrades(lockedGrades);
        var gradedTopics = finalGrades.Count;
        var averageGrade = gradedTopics > 0 ? finalGrades.Average(g => g.FinalScore) : 0;

        return new DashboardStatsDto
        {
            TotalTopics = totalTopics,
            OpenTopics = openTopics,
            AssignedTopics = assignedTopics,
            TotalStudents = totalStudents,
            TotalLecturers = totalLecturers,
            PendingRegistrations = pendingRegistrations,
            TotalMilestones = totalMilestones,
            OverdueMilestones = overdueMilestones,
            TotalSubmissions = totalSubmissions,
            PendingSubmissions = pendingSubmissions,
            GradedTopics = gradedTopics,
            AverageGrade = Math.Round(averageGrade, 2)
        };
    }
    public async Task<IReadOnlyCollection<TopicSummaryDto>> GetTopicSummariesAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null)
    {
        var topics = await FilteredTopicQuery(filter).ToListAsync(cancellationToken);
        var topicIds = topics.Select(t => t.Id).ToList();

        var milestones = await _context.Milestones.AsNoTracking()
            .Where(m => topicIds.Contains(m.TopicId)).ToListAsync(cancellationToken);
        var topicRegistrations = await _context.TopicRegistrations.AsNoTracking()
            .Where(r => topicIds.Contains(r.TopicId) && r.Status == RegistrationStatus.Approved)
            .Select(r => new { r.Id, r.TopicId }).ToListAsync(cancellationToken);
        var approvedRegistrationIds = topicRegistrations.Select(r => r.Id).ToList();
        var milestoneIds = milestones.Select(m => m.Id).ToList();
        var approvedSubmissions = await _context.Submissions.AsNoTracking()
            .Where(s => s.Status == SubmissionStatus.Approved && milestoneIds.Contains(s.MilestoneId))
            .ToListAsync(cancellationToken);
        var grades = await _context.Grades
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .Where(g => approvedRegistrationIds.Contains(g.TopicRegistrationId) && g.IsLocked)
            .ToListAsync(cancellationToken);
        var completeFinalGrades = BuildCompleteFinalGrades(grades);

        return topics.Select(topic =>
        {
            var topicMilestones = milestones.Where(m => m.TopicId == topic.Id).ToList();
            var topicMilestoneIds = topicMilestones.Select(m => m.Id).ToHashSet();
            var completedCount = approvedSubmissions.Count(s => topicMilestoneIds.Contains(s.MilestoneId));
            var registrationIdsForTopic = topicRegistrations.Where(r => r.TopicId == topic.Id).Select(r => r.Id).ToHashSet();
            var topicFinalGrades = completeFinalGrades.Where(g => registrationIdsForTopic.Contains(g.TopicRegistrationId)).ToList();
            return new TopicSummaryDto
            {
                TopicId = topic.Id,
                TopicTitle = topic.Title,
                SupervisorName = topic.Supervisor?.FullName ?? string.Empty,
                CurrentSlots = topic.CurrentSlots,
                MaxSlots = topic.MaxSlots,
                Status = topic.Status.ToString(),
                MilestoneCount = topicMilestones.Count,
                CompletedMilestones = completedCount,
                AverageGrade = topicFinalGrades.Count > 0 ? Math.Round(topicFinalGrades.Average(g => g.FinalScore), 2) : null
            };
        }).ToList();
    }
    public async Task<byte[]> GeneratePdfReportAsync(CancellationToken cancellationToken = default, StatisticsFilterRequest? filter = null)
    {
        var stats = await GetDashboardStatsAsync(cancellationToken, filter);
        var topicSummaries = await GetTopicSummariesAsync(cancellationToken, filter);
        var topicIds = await FilteredTopicQuery(filter).Select(t => t.Id).ToListAsync(cancellationToken);

        var committees = await _context.DefenseCommittees
            .Include(c => c.Members).ThenInclude(m => m.Lecturer)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .Where(c => c.Slots.Any(s => s.TopicRegistration != null && topicIds.Contains(s.TopicRegistration.TopicId)))
            .OrderByDescending(c => c.DefenseDate)
            .ToListAsync(cancellationToken);

        var committeeDtos = committees.Select(c => new DTOs.Defense.DefenseCommitteeDto
        {
            Id = c.Id,
            Name = c.Name,
            DefenseDate = c.DefenseDate,
            AcademicYear = c.AcademicYear,
            Semester = c.Semester,
            Location = c.Location,
            Note = c.Note,
            Slots = c.Slots.Where(s => s.TopicRegistration != null && topicIds.Contains(s.TopicRegistration.TopicId)).Select(s => new DTOs.Defense.DefenseSlotDto
            {
                Id = s.Id,
                ScheduledTime = s.ScheduledTime,
                EndTime = s.EndTime ?? s.ScheduledTime.AddMinutes(20),
                Room = s.Room,
                Status = s.Status,
                TopicTitle = s.TopicRegistration?.Topic?.Title ?? string.Empty
            }).ToList()
        }).ToList();

        return Helpers.PdfDocumentBuilder.BuildReport(stats, topicSummaries, committeeDtos);
    }
    public async Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var grades = await _context.Grades
            .Include(g => g.Details).ThenInclude(gd => gd.Criteria)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Student)
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .Include(g => g.Grader)
            .AsNoTracking()
            .Where(g => g.IsLocked && g.TopicRegistration != null && g.TopicRegistration.StudentId == studentId)
            .OrderBy(g => g.EvaluationType)
            .ToListAsync(cancellationToken);

        if (grades.Count == 0)
            throw new KeyNotFoundException("Cannot find this student's locked result.");

        var firstGrade = grades[0];
        var completeFinalGrades = BuildCompleteFinalGrades(grades);
        var finalGrade = completeFinalGrades.FirstOrDefault();

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial", "Lato"));

                page.Header().Text("STUDENT GRADE REPORT").SemiBold().FontSize(20).FontColor(Colors.Blue.Darken2);

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(x =>
                {
                    x.Spacing(10);
                    x.Item().Text($"Student: {firstGrade.Student?.FullName ?? "N/A"} ({firstGrade.Student?.Email ?? "N/A"})");
                    x.Item().Text($"Topic: {firstGrade.Topic?.Title ?? "N/A"}");

                    if (finalGrade != null)
                    {
                        x.Item().Text(text =>
                        {
                            text.Span("Final score (average of Chairman, Reviewer, Supervisor): ").SemiBold();
                            text.Span($"{finalGrade.FinalScore:0.00}/100").Bold();
                            text.Span(finalGrade.FinalScore > 40 ? " — PASS" : " — FAIL").SemiBold();
                        });
                    }
                    else
                    {
                        x.Item().Text("Final score: Not available - all three locked evaluations are required.").Italic();
                    }

                    foreach (var grade in grades)
                    {
                        x.Item().PaddingTop(12).Text($"{grade.EvaluationType} - {grade.Evaluator?.FullName ?? "N/A"}: {grade.TotalScore:0.00}/10").SemiBold();
                        if (!string.IsNullOrWhiteSpace(grade.Comment))
                            x.Item().Text($"Feedback: {grade.Comment}");

                        if (grade.GradeDetails.Count > 0)
                        {
                            x.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(1);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().BorderBottom(1).Padding(2).Text("Criteria").SemiBold();
                                    header.Cell().BorderBottom(1).Padding(2).Text("Score").SemiBold();
                                });

                                foreach (var detail in grade.GradeDetails)
                                {
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Criteria?.Name ?? "Criteria");
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Score.ToString("0.##"));
                                }
                            });
                        }
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private IQueryable<Topic> FilteredTopicQuery(StatisticsFilterRequest? filter)
    {
        var query = _context.Topics.Include(t => t.Supervisor).AsNoTracking().AsQueryable();
        if (filter is null || !filter.HasAnyFilter) return query;

        if (filter.TopicId.HasValue) query = query.Where(t => t.Id == filter.TopicId.Value);
        if (filter.SupervisorId.HasValue) query = query.Where(t => t.SupervisorId == filter.SupervisorId.Value);
        if (filter.CategoryId.HasValue) query = query.Where(t => t.TopicCategories.Any(tc => tc.CategoryId == filter.CategoryId.Value));

        var hasDefenseFilter = !string.IsNullOrWhiteSpace(filter.AcademicYear) ||
            !string.IsNullOrWhiteSpace(filter.Semester) || filter.DefenseDate.HasValue;
        if (hasDefenseFilter)
        {
            var slots = _context.DefenseSlots.Where(s => s.Status != "Cancelled" && s.Status != "cancelled" && s.Committee != null && s.TopicRegistration != null);
            if (!string.IsNullOrWhiteSpace(filter.AcademicYear))
                slots = slots.Where(s => s.Committee!.AcademicYear == filter.AcademicYear);
            if (!string.IsNullOrWhiteSpace(filter.Semester))
                slots = slots.Where(s => s.Committee!.Semester == filter.Semester);
            if (filter.DefenseDate.HasValue)
                slots = slots.Where(s => s.Committee!.DefenseDate.Date == filter.DefenseDate.Value.Date);
            var scheduledTopicIds = slots.Select(s => s.TopicRegistration!.TopicId);
            query = query.Where(t => scheduledTopicIds.Contains(t.Id));
        }

        return query;
    }
    private static List<CompleteFinalGrade> BuildCompleteFinalGrades(IReadOnlyCollection<Grade> lockedGrades)
    {
        return lockedGrades
            .Where(g => g.IsLocked && g.TopicRegistration?.Topic != null)
            .GroupBy(g => g.TopicRegistrationId)
            .Select(group =>
            {
                var topic = group.First().TopicRegistration!.Topic!;
                var supervisor = group.FirstOrDefault(g =>
                    g.GradedBy == topic.SupervisorId &&
                    string.Equals(g.EvaluationType, "Supervisor", StringComparison.OrdinalIgnoreCase));
                var chairman = group.FirstOrDefault(g =>
                    string.Equals(g.EvaluationType, "Chairman", StringComparison.OrdinalIgnoreCase));
                var reviewer = group.FirstOrDefault(g =>
                    string.Equals(g.EvaluationType, "Reviewer", StringComparison.OrdinalIgnoreCase));

                if (supervisor == null || chairman == null || reviewer == null)
                    return null;

                return new CompleteFinalGrade(
                    group.Key,
                    Math.Round((supervisor.TotalScore + chairman.TotalScore + reviewer.TotalScore) / 3d, 2));
            })
            .Where(g => g != null)
            .Select(g => g!)
            .ToList();
    }

    private sealed record CompleteFinalGrade(Guid TopicRegistrationId, double FinalScore);

}
