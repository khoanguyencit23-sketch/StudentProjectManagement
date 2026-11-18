using Microsoft.EntityFrameworkCore;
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

        var grades = await _context.Grades.AsNoTracking().ToListAsync(cancellationToken);
        var gradedTopics = grades.Count;
        var averageGrade = gradedTopics > 0 ? grades.Average(g => g.TotalScore) : 0;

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
            .Include(g => g.TopicRegistration)
            .AsNoTracking()
            .Where(g => approvedRegistrationIds.Contains(g.TopicRegistrationId))
            .ToListAsync(cancellationToken);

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

            var topicGrades = grades.Where(g =>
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
                AverageGrade = topicGrades.Count > 0
                    ? Math.Round(topicGrades.Average(g => g.TotalScore), 2)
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
}
