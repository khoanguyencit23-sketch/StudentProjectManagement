using System.IO.Compression;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Statistics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Statistics;

public sealed class StatisticsServiceTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns((Guid?)null);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, currentUser.Object);
    }

    private static User CreateUser(Guid id, string prefix = "Test User") => new()
    {
        Id = id,
        FullName = $"{prefix} {id:N}",
        Email = $"{id:N}@example.test",
        NormalizedEmail = $"{id:N}@EXAMPLE.TEST"
    };

    [Fact]
    public async Task GetAdminTopicSummariesAsync_CountsCompletedMilestonesFromMilestoneStatus()
    {
        await using var db = CreateDbContext();
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "Capstone Analytics",
            Description = "Test topic",
            Major = "IT",
            Domain = "Data",
            MaxSlots = 4,
            SupervisorId = supervisorId,
            Status = TopicStatus.Assigned
        };
        var completedMilestone = new Milestone
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            Title = "Proposal",
            Type = MilestoneType.Proposal,
            Status = MilestoneProgressStatus.Completed,
            Deadline = DateTimeOffset.UtcNow.AddDays(-1)
        };
        var inProgressMilestone = new Milestone
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            Title = "Final Report",
            Type = MilestoneType.Final,
            Status = MilestoneProgressStatus.InProgress,
            Deadline = DateTimeOffset.UtcNow.AddDays(5)
        };
        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/proposal"
        };

        db.Users.AddRange(CreateUser(supervisorId, "Supervisor"), CreateUser(studentId, "Student"));
        db.Topics.Add(topic);
        db.Milestones.AddRange(completedMilestone, inProgressMilestone);
        db.TopicRegistrations.Add(registration);
        // An approved submission does not itself complete its milestone.
        db.Submissions.Add(new Submission
        {
            MilestoneId = inProgressMilestone.Id,
            StudentId = studentId,
            SubmissionUrl = "https://example.test/submission",
            Status = SubmissionStatus.Approved
        });
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetAdminTopicSummariesAsync(new StatisticsFilterRequest());
        var summary = Assert.Single(result);

        Assert.Equal(2, summary.MilestoneCount);
        Assert.Equal(1, summary.CompletedMilestones);
        Assert.Equal(1, summary.ApprovedRegistrations);
        Assert.Equal(1, summary.StudentCount);
    }

    [Fact]
    public async Task GetLecturerTopicSummariesAsync_ReturnsOnlyTopicsSupervisedByCurrentLecturer()
    {
        await using var db = CreateDbContext();
        var lecturerId = Guid.NewGuid();
        var otherLecturerId = Guid.NewGuid();
        db.Users.AddRange(CreateUser(lecturerId, "Lecturer"), CreateUser(otherLecturerId, "Lecturer"));
        db.Topics.AddRange(
            new Topic
            {
                Id = Guid.NewGuid(), Title = "My Topic", Description = "Mine", Major = "IT", Domain = "AI",
                MaxSlots = 4, SupervisorId = lecturerId, Status = TopicStatus.Assigned
            },
            new Topic
            {
                Id = Guid.NewGuid(), Title = "Other Topic", Description = "Other", Major = "IT", Domain = "AI",
                MaxSlots = 4, SupervisorId = otherLecturerId, Status = TopicStatus.Assigned
            });
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetLecturerTopicSummariesAsync(lecturerId, new StatisticsFilterRequest());

        var summary = Assert.Single(result);
        Assert.Equal("My Topic", summary.TopicTitle);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetLecturerTopicSummariesAsync(
            lecturerId,
            new StatisticsFilterRequest { SupervisorId = otherLecturerId }));
    }

    [Fact]
    public async Task GetStudentDashboardStatsAsync_ReturnsOnlyTheCurrentStudentsPublishedResults()
    {
        await using var db = CreateDbContext();
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var topic = new Topic
        {
            Id = Guid.NewGuid(), Title = "Student dashboard topic", Description = "Test", Major = "IT", Domain = "AI",
            MaxSlots = 4, SupervisorId = Guid.NewGuid(), Status = TopicStatus.Assigned
        };
        var ownRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = studentId,
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/own"
        };
        var otherRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = otherStudentId,
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/other"
        };
        var supervisorId = topic.SupervisorId!.Value;
        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(), Name = "Test Committee", DefenseDate = DateTimeOffset.UtcNow
        };
        var ownSlot = new DefenseSlot
        {
            Id = Guid.NewGuid(), CommitteeId = committee.Id, TopicRegistrationId = ownRegistration.Id,
            ScheduledTime = DateTimeOffset.UtcNow, EndTime = DateTimeOffset.UtcNow.AddMinutes(20), Status = "Completed"
        };
        var otherSlot = new DefenseSlot
        {
            Id = Guid.NewGuid(), CommitteeId = committee.Id, TopicRegistrationId = otherRegistration.Id,
            ScheduledTime = DateTimeOffset.UtcNow.AddHours(1), EndTime = DateTimeOffset.UtcNow.AddHours(1).AddMinutes(20), Status = "Completed"
        };
        db.Users.AddRange(CreateUser(studentId, "Student"), CreateUser(otherStudentId, "Student"), CreateUser(supervisorId, "Supervisor"));
        db.Topics.Add(topic);
        db.TopicRegistrations.AddRange(ownRegistration, otherRegistration);
        db.DefenseCommittees.Add(committee);
        db.DefenseSlots.AddRange(ownSlot, otherSlot);
        db.StudentDefenseResults.AddRange(
            new StudentDefenseResult
            {
                Id = Guid.NewGuid(), DefenseSlotId = ownSlot.Id, TopicRegistrationId = ownRegistration.Id, StudentId = studentId,
                AttendanceStatus = "Present", ResultStatus = "Pass", FinalScore = 78,
                IsFinalLocked = true
            },
            new StudentDefenseResult
            {
                Id = Guid.NewGuid(), DefenseSlotId = otherSlot.Id, TopicRegistrationId = otherRegistration.Id, StudentId = otherStudentId,
                AttendanceStatus = "Present", ResultStatus = "Fail", FinalScore = 22,
                IsFinalLocked = true
            });
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetStudentDashboardStatsAsync(studentId);

        Assert.Equal(1, result.TotalApplications);
        Assert.Equal(1, result.ApprovedProjects);
        Assert.Equal(1, result.PublishedResults);
        Assert.Equal(78d, result.AverageGrade!.Value);
        Assert.Equal("Pass", result.LatestResultStatus);
        Assert.Equal(78d, result.LatestFinalScore!.Value);
    }

    [Fact]
    public async Task CreateAcademicPeriodAsync_RejectsOverlappingDateRanges()
    {
        await using var db = CreateDbContext();
        var service = new StatisticsService(db, TimeProvider.System);
        var actorId = Guid.NewGuid();

        await service.CreateAcademicPeriodAsync(new SaveAcademicPeriodRequest
        {
            AcademicYear = "2026-2027",
            Semester = "Fall 2026",
            StartDate = new DateOnly(2026, 8, 1),
            EndDate = new DateOnly(2026, 12, 31),
            IsActive = true
        }, actorId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAcademicPeriodAsync(new SaveAcademicPeriodRequest
        {
            AcademicYear = "2026-2027",
            Semester = "Spring 2027",
            StartDate = new DateOnly(2026, 12, 15),
            EndDate = new DateOnly(2027, 5, 31),
            IsActive = false
        }, actorId));
    }

    [Fact]
    public async Task GetAdminTopicSummariesAsync_AppliesDefenseDateToRegistrationCounts()
    {
        await using var db = CreateDbContext();
        var topic = new Topic
        {
            Id = Guid.NewGuid(), Title = "Defense-filtered topic", Description = "Test", Major = "IT", Domain = "AI",
            MaxSlots = 4, SupervisorId = Guid.NewGuid(), Status = TopicStatus.Assigned
        };
        var insideRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = Guid.NewGuid(),
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/inside"
        };
        var outsideRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = Guid.NewGuid(),
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/outside"
        };
        var committee = new DefenseCommittee { Id = Guid.NewGuid(), Name = "Date filter committee", DefenseDate = DateTimeOffset.UtcNow };
        db.Users.AddRange(CreateUser(topic.SupervisorId!.Value, "Supervisor"), CreateUser(insideRegistration.StudentId, "Student"), CreateUser(outsideRegistration.StudentId, "Student"));
        db.Topics.Add(topic);
        db.TopicRegistrations.AddRange(insideRegistration, outsideRegistration);
        db.DefenseCommittees.Add(committee);
        db.DefenseSlots.AddRange(
            new DefenseSlot
            {
                Id = Guid.NewGuid(), CommitteeId = committee.Id, TopicRegistrationId = insideRegistration.Id,
                ScheduledTime = new DateTimeOffset(2026, 11, 21, 9, 0, 0, TimeSpan.FromHours(7)),
                EndTime = new DateTimeOffset(2026, 11, 21, 9, 20, 0, TimeSpan.FromHours(7))
            },
            new DefenseSlot
            {
                Id = Guid.NewGuid(), CommitteeId = committee.Id, TopicRegistrationId = outsideRegistration.Id,
                ScheduledTime = new DateTimeOffset(2026, 11, 22, 9, 0, 0, TimeSpan.FromHours(7)),
                EndTime = new DateTimeOffset(2026, 11, 22, 9, 20, 0, TimeSpan.FromHours(7))
            });
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetAdminTopicSummariesAsync(new StatisticsFilterRequest
        {
            DefenseDateFrom = new DateOnly(2026, 11, 21),
            DefenseDateTo = new DateOnly(2026, 11, 21)
        });

        var summary = Assert.Single(result);
        Assert.Equal(1, summary.ApprovedRegistrations);
        Assert.Equal(1, summary.StudentCount);
    }

    [Fact]
    public async Task GetAdminTopicSummariesAsync_AcademicPeriodUsesInclusiveVietnamCalendarDates()
    {
        await using var db = CreateDbContext();
        var period = new AcademicPeriod
        {
            Id = Guid.NewGuid(), AcademicYear = "2026-2027", Semester = "Fall 2026",
            StartDate = new DateOnly(2026, 11, 21), EndDate = new DateOnly(2026, 11, 21), IsActive = true
        };
        var topic = new Topic
        {
            Id = Guid.NewGuid(), Title = "Academic period topic", Description = "Test", Major = "IT", Domain = "AI",
            MaxSlots = 4, SupervisorId = Guid.NewGuid(), Status = TopicStatus.Assigned,
            CreatedAt = new DateTimeOffset(2026, 11, 20, 16, 0, 0, TimeSpan.Zero)
        };
        var startsAtVietnamMidnight = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = Guid.NewGuid(),
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/inside",
            CreatedAt = new DateTimeOffset(2026, 11, 20, 17, 0, 0, TimeSpan.Zero)
        };
        var startsNextVietnamDay = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = topic.Id, StudentId = Guid.NewGuid(),
            Status = RegistrationStatus.Approved, ProposalUrl = "https://example.test/outside",
            CreatedAt = new DateTimeOffset(2026, 11, 21, 17, 0, 0, TimeSpan.Zero)
        };
        db.Users.AddRange(CreateUser(topic.SupervisorId!.Value, "Supervisor"), CreateUser(startsAtVietnamMidnight.StudentId, "Student"), CreateUser(startsNextVietnamDay.StudentId, "Student"));
        db.AcademicPeriods.Add(period);
        db.Topics.Add(topic);
        db.TopicRegistrations.AddRange(startsAtVietnamMidnight, startsNextVietnamDay);
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetAdminTopicSummariesAsync(new StatisticsFilterRequest
        {
            AcademicYear = "2026-2027",
            Semester = "Fall 2026"
        });

        var summary = Assert.Single(result);
        Assert.Equal(1, summary.ApprovedRegistrations);
        Assert.Equal(1, summary.StudentCount);
    }

    [Fact]
    public async Task CreateAcademicPeriodAsync_AllowsOnlyOneActivePeriod()
    {
        await using var db = CreateDbContext();
        var service = new StatisticsService(db, TimeProvider.System);
        var actorId = Guid.NewGuid();

        await service.CreateAcademicPeriodAsync(new SaveAcademicPeriodRequest
        {
            AcademicYear = "2026-2027", Semester = "Fall 2026",
            StartDate = new DateOnly(2026, 8, 1), EndDate = new DateOnly(2026, 12, 31), IsActive = true
        }, actorId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAcademicPeriodAsync(new SaveAcademicPeriodRequest
        {
            AcademicYear = "2026-2027", Semester = "Spring 2027",
            StartDate = new DateOnly(2027, 1, 1), EndDate = new DateOnly(2027, 5, 31), IsActive = true
        }, actorId));
    }

    [Fact]
    public async Task GenerateAdminReportAsync_CreatesValidExcelWorkbookAndStoresDownloadHistory()
    {
        await using var db = CreateDbContext();
        var service = new StatisticsService(db, TimeProvider.System);
        var actorId = Guid.NewGuid();
        db.Users.Add(CreateUser(actorId, "Report Admin"));
        await db.SaveChangesAsync();

        var report = await service.GenerateAdminReportAsync("xlsx", new StatisticsFilterRequest(), actorId);

        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", report.ContentType);
        Assert.EndsWith(".xlsx", report.FileName, StringComparison.OrdinalIgnoreCase);
        using var stream = new MemoryStream(report.Content);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var contentTypesEntry = archive.GetEntry("[Content_Types].xml");
        Assert.NotNull(contentTypesEntry);
        using var contentTypesStream = contentTypesEntry!.Open();
        var contentTypes = XDocument.Load(contentTypesStream);
        XNamespace contentTypesNs = "http://schemas.openxmlformats.org/package/2006/content-types";
        Assert.Equal(contentTypesNs + "Types", contentTypes.Root!.Name);
        // One override describes the workbook plus one for each of its three worksheets.
        Assert.Equal(4, contentTypes.Root.Elements(contentTypesNs + "Override").Count());

        var workbookEntry = archive.GetEntry("xl/workbook.xml");
        Assert.NotNull(workbookEntry);
        using var workbookStream = workbookEntry!.Open();
        var workbook = XDocument.Load(workbookStream);
        XNamespace spreadsheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Equal(3, workbook.Root!.Element(spreadsheetNs + "sheets")!.Elements(spreadsheetNs + "sheet").Count());

        var history = Assert.Single(await service.GetReportHistoryAsync());
        var downloaded = await service.GetReportExportAsync(history.Id);
        Assert.Equal(report.FileName, downloaded.FileName);
        Assert.Equal(report.Content, downloaded.Content);
    }

}
