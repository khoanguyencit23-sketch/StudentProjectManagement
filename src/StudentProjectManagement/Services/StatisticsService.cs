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

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();

        var totalTopics = await _context.Topics.CountAsync(cancellationToken);
        var openTopics = await _context.Topics.CountAsync(t => t.Status == TopicStatus.OpenForRegistration, cancellationToken);
        var assignedTopics = await _context.Topics.CountAsync(t => t.Status == TopicStatus.Assigned, cancellationToken);

        var studentRoleName = nameof(UserRole.Student);
        var lecturerRoleName = nameof(UserRole.Lecturer);

        var totalStudents = await _context.UserRoles
            .Include(ur => ur.Role)
            .CountAsync(ur => ur.Role.Name == studentRoleName, cancellationToken);

        var totalLecturers = await _context.UserRoles
            .Include(ur => ur.Role)
            .CountAsync(ur => ur.Role.Name == lecturerRoleName, cancellationToken);

        var pendingRegistrations = await _context.TopicRegistrations
            .CountAsync(r => r.Status == RegistrationStatus.Pending, cancellationToken);

        var totalMilestones = await _context.Milestones.CountAsync(cancellationToken);
        var overdueMilestones = await _context.Milestones
            .CountAsync(m => m.Deadline < now, cancellationToken);

        var totalSubmissions = await _context.Submissions.CountAsync(cancellationToken);
        var pendingSubmissions = await _context.Submissions
            .CountAsync(s => s.Status == SubmissionStatus.Pending, cancellationToken);

        var lockedGrades = await _context.Grades
            .Include(g => g.TopicRegistration).ThenInclude(r => r!.Topic)
            .AsNoTracking()
            .Where(g => g.IsLocked)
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

    public async Task<IReadOnlyCollection<TopicSummaryDto>> GetTopicSummariesAsync(
        CancellationToken cancellationToken = default)
    {
        var topics = await _context.Topics
            .Include(t => t.Supervisor)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var topicIds = topics.Select(t => t.Id).ToList();

        var milestones = await _context.Milestones
            .AsNoTracking()
            .Where(m => topicIds.Contains(m.TopicId))
            .ToListAsync(cancellationToken);

        var topicRegistrations = await _context.TopicRegistrations
            .AsNoTracking()
            .Where(r => topicIds.Contains(r.TopicId) && r.Status == RegistrationStatus.Approved)
            .Select(r => new { r.Id, r.TopicId })
            .ToListAsync(cancellationToken);

        var approvedRegistrationIds = topicRegistrations.Select(r => r.Id).ToList();

        var approvedSubmissions = await _context.Submissions
            .AsNoTracking()
            .Where(s => s.Status == SubmissionStatus.Approved &&
                milestones.Select(m => m.Id).Contains(s.MilestoneId))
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
            var completedCount = approvedSubmissions.Count(s =>
                topicMilestones.Select(m => m.Id).Contains(s.MilestoneId));

            // Chỉ tính điểm của các sinh viên thuộc ĐÚNG topic này
            var currentTopicRegistrationIds = topicRegistrations
                .Where(r => r.TopicId == topic.Id)
                .Select(r => r.Id)
                .ToHashSet();

            var topicFinalGrades = completeFinalGrades.Where(g =>
                currentTopicRegistrationIds.Contains(g.TopicRegistrationId)).ToList();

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
                AverageGrade = topicFinalGrades.Count > 0
                    ? Math.Round(topicFinalGrades.Average(g => g.FinalScore), 2)
                    : null
            };
        }).ToList();
    }

    public async Task<byte[]> GeneratePdfReportAsync(CancellationToken cancellationToken = default)
    {
        var stats = await GetDashboardStatsAsync(cancellationToken);
        var topicSummaries = await GetTopicSummariesAsync(cancellationToken);

        var committees = await _context.DefenseCommittees
            .Include(c => c.Members).ThenInclude(m => m.Lecturer)
            .Include(c => c.Slots).ThenInclude(s => s.TopicRegistration)!.ThenInclude(r => r!.Topic)
            .AsNoTracking()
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
            Slots = c.Slots.Select(s => new DTOs.Defense.DefenseSlotDto
            {
                Id = s.Id,
                ScheduledTime = s.ScheduledTime,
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
                            text.Span($"{finalGrade.FinalScore:0.00}/10").Bold();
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
