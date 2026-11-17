using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentProjectManagement.Application.Statistics.Interfaces;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Statistics;

public class StatisticService : IStatisticService
{
    private readonly ApplicationDbContext _context;

    public StatisticService(ApplicationDbContext context)
    {
        _context = context;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<object> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var totalTopics = await _context.Set<Domain.Entities.Topic>().CountAsync(cancellationToken);
        var totalGrades = await _context.Grades.CountAsync(cancellationToken);

        var passedProjects = await _context.Grades.AsNoTracking().ToListAsync(cancellationToken);
        var passCount = passedProjects.Count(g => g.IsPassed);
        var failCount = totalGrades - passCount; // Đã sửa lỗi thiếu dấu trừ

        return new
        {
            TotalTopics = totalTopics,
            TotalGraded = totalGrades,
            Passed = passCount,
            Failed = failCount,
            PassRate = totalGrades > 0 ? Math.Round((double)passCount / totalGrades * 100, 2) : 0 // Đã sửa lỗi thiếu dấu nhân
        };
    }

    public async Task<object> GetStudentResultsAsync(CancellationToken cancellationToken = default)
    {
        var grades = await _context.Grades
            .AsNoTracking()
            .Include(g => g.Student)
            .Include(g => g.Topic)
            .ToListAsync(cancellationToken);

        return grades.Select(g => new
        {
            GradeId = g.Id,
            StudentId = g.StudentId,
            StudentName = g.Student.FullName,
            TopicName = g.Topic.Title,
            TotalScore = g.TotalScore,
            LetterGrade = g.LetterGrade,
            IsPassed = g.IsPassed,
            GradedAt = g.CreatedAt
        }).OrderByDescending(x => x.TotalScore).ToList();
    }

    public async Task<byte[]> GenerateStudentGradeReportPdfAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .Include(g => g.Student)
            .Include(g => g.Topic)
            .Include(g => g.Evaluator)
            .Include(g => g.GradeDetails).ThenInclude(gd => gd.Criteria)
            .FirstOrDefaultAsync(g => g.StudentId == studentId, cancellationToken);

        if (grade == null) throw new KeyNotFoundException("Cannot find this student's result.");

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                page.Header().Text("STUDENT GRADE REPORT").SemiBold().FontSize(20).FontColor(Colors.Blue.Darken2);

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(x =>
                {
                    x.Spacing(10);
                    x.Item().Text($"Student: {grade.Student.FullName} ({grade.Student.Email})");
                    x.Item().Text($"Evaluator: {grade.Evaluator.FullName}");
                    x.Item().Text($"Topic: {grade.Topic.Title}");
                    x.Item().Text(text =>
                    {
                        text.Span("Total Score: ").SemiBold();
                        text.Span($"{grade.TotalScore}/10 ({grade.LetterGrade}) - {(grade.IsPassed ? "PASSED" : "FAILED")}")
                            .Bold().FontColor(grade.IsPassed ? Colors.Green.Medium : Colors.Red.Medium);
                    });

                    x.Item().Text($"Feedback: {grade.Feedback ?? "None"}");
                    x.Item().PaddingTop(15).Text("GRADE DETAILS:").SemiBold();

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
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Criteria.Name);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(2).Text(detail.Score.ToString());
                        }
                    });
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
}
