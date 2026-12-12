using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Grading;

public sealed class GradingBusinessRuleTests
{
    private sealed record Seed(
        Guid SupervisorId,
        Guid ChairmanId,
        Guid ReviewerId,
        Guid StudentId,
        Guid OtherStudentId,
        Guid TopicId,
        Guid RegistrationId,
        Guid CommitteeId,
        Guid CriteriaId);

    private static ICurrentUserService MockUser(Guid id, string role)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(x => x.UserId).Returns(id);
        mock.Setup(x => x.Role).Returns(role);
        mock.Setup(x => x.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUser);
    }

    private static async Task<Seed> SeedAsync(ApplicationDbContext db)
    {
        var supervisorId = Guid.NewGuid();
        var chairmanId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = supervisorId, FullName = "Supervisor One", Email = "supervisor@example.test", PasswordHash = "hash" },
            new User { Id = chairmanId, FullName = "Chairman One", Email = "chairman@example.test", PasswordHash = "hash" },
            new User { Id = reviewerId, FullName = "Reviewer One", Email = "reviewer@example.test", PasswordHash = "hash" },
            new User { Id = studentId, FullName = "Student One", Email = "student@example.test", PasswordHash = "hash" },
            new User { Id = otherStudentId, FullName = "Student Two", Email = "student2@example.test", PasswordHash = "hash" });

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            Title = "AI Capstone",
            Description = "AI project",
            Major = "Computer Science",
            Domain = "Artificial Intelligence",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = supervisorId
        };
        db.Topics.Add(topic);

        var group = new StudentGroup { Id = Guid.NewGuid(), Name = "Group Alpha", LeaderId = studentId };
        var registration = new TopicRegistration
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            StudentId = studentId,
            GroupId = group.Id,
            Group = group,
            Status = RegistrationStatus.Approved,
            ProposalUrl = "https://example.test/proposal"
        };
        group.TopicRegistrations.Add(registration);
        group.Members.Add(new GroupMember { Id = Guid.NewGuid(), GroupId = group.Id, StudentId = studentId, Role = GroupMemberRole.Leader });
        group.Members.Add(new GroupMember { Id = Guid.NewGuid(), GroupId = group.Id, StudentId = otherStudentId, Role = GroupMemberRole.Member });
        db.StudentGroups.Add(group);
        db.GroupMembers.AddRange(group.Members);
        db.TopicRegistrations.Add(registration);

        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(),
            Name = "Final Defense Committee",
            DefenseDate = DateTimeOffset.UtcNow.AddDays(7),
            Location = "Hall A"
        };
        db.DefenseCommittees.Add(committee);
        db.CommitteeMembers.AddRange(
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = chairmanId, MemberRole = "Chairman" },
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = reviewerId, MemberRole = "Reviewer" },
            new CommitteeMember { Id = Guid.NewGuid(), CommitteeId = committee.Id, LecturerId = supervisorId, MemberRole = "Supervisor" });
        var slot = new DefenseSlot
        {
            Id = Guid.NewGuid(),
            CommitteeId = committee.Id,
            TopicRegistrationId = registration.Id,
            ScheduledTime = DateTimeOffset.UtcNow.AddDays(7),
            EndTime = DateTimeOffset.UtcNow.AddDays(7).AddMinutes(20),
            Room = "A101",
            Status = "Scheduled"
        };
        db.DefenseSlots.Add(slot);
        db.StudentDefenseResults.AddRange(
            new StudentDefenseResult { Id = Guid.NewGuid(), DefenseSlotId = slot.Id, TopicRegistrationId = registration.Id, StudentId = studentId, AttendanceStatus = "Present" },
            new StudentDefenseResult { Id = Guid.NewGuid(), DefenseSlotId = slot.Id, TopicRegistrationId = registration.Id, StudentId = otherStudentId, AttendanceStatus = "Present" });

        var criteria = new EvaluationCriteria
        {
            Id = Guid.NewGuid(),
            Name = "Implementation",
            Description = "Code quality and implementation",
            MaxScore = 10,
            Weight = 100
        };
        db.EvaluationCriteria.Add(criteria);
        await db.SaveChangesAsync();

        return new Seed(
            supervisorId,
            chairmanId,
            reviewerId,
            studentId,
            otherStudentId,
            topic.Id,
            registration.Id,
            committee.Id,
            criteria.Id);
    }

    private static CreateGradeRequest ManualRequest(Guid registrationId, double score) => new()
    {
        TopicRegistrationId = registrationId,
        ManualTotalScore = score,
        Comment = "Evaluation comment"
    };

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectManualScoreOutsideZeroToHundred()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(ManualRequest(seed.RegistrationId, 100.01)));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(ManualRequest(seed.RegistrationId, -0.1)));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectNegativeDetailScore()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = -1 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectDuplicateEvaluationCriteriaInOneGrade()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = 8 },
                    new() { CriteriaId = seed.CriteriaId, Score = 9 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldDeriveChairmanAndReviewerFromCommitteeAssignments()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);

        var chairmanService = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var chairman = await chairmanService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 8.5));

        var reviewerService = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));
        var reviewer = await reviewerService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 9.5));

        Assert.Equal("Chairman", chairman.EvaluationType);
        Assert.Equal("Reviewer", reviewer.EvaluationType);
        Assert.Equal(seed.ChairmanId, chairman.GradedBy);
        Assert.Equal(seed.ReviewerId, reviewer.GradedBy);
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldRemainIncompleteUntilAllThreeGradesAreLocked()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var adminId = Guid.NewGuid();
        var adminService = new GradingService(db, MockUser(adminId, "Admin"));

        var supervisorService = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var supervisor = await supervisorService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 9));

        var chairmanService = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var chairman = await chairmanService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 8));

        await supervisorService.LockGradeAsync(supervisor.Id);
        await chairmanService.LockGradeAsync(chairman.Id);

        var incomplete = await adminService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.False(incomplete.IsComplete);
        Assert.Null(incomplete.FinalScore);
        Assert.Equal(9, incomplete.SupervisorScore);
        Assert.Equal(8, incomplete.ChairmanScore);
        Assert.Null(incomplete.ReviewerScore);

        var reviewerService = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));
        var reviewer = await reviewerService.CreateGradeAsync(ManualRequest(seed.RegistrationId, 10));
        await reviewerService.LockGradeAsync(reviewer.Id);

        var complete = await adminService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.True(complete.IsComplete);
        Assert.Equal(9, complete.FinalScore);
    }

    [Fact]
    public async Task GetGradeByRegistrationAsync_ShouldDenyStudentAccessToEvaluatorLevelDetails()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 8.5));

        var student = new GradingService(db, MockUser(seed.StudentId, "Student"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            student.GetGradeByRegistrationAsync(seed.RegistrationId));
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldAllowStudentToViewOwnCompletedFinalResult()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var admin = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));

        var supervisor = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var chairman = new GradingService(db, MockUser(seed.ChairmanId, "Lecturer"));
        var reviewer = new GradingService(db, MockUser(seed.ReviewerId, "Lecturer"));

        var supervisorGrade = await supervisor.CreateGradeAsync(ManualRequest(seed.RegistrationId, 8));
        var chairmanGrade = await chairman.CreateGradeAsync(ManualRequest(seed.RegistrationId, 9));
        var reviewerGrade = await reviewer.CreateGradeAsync(ManualRequest(seed.RegistrationId, 10));
        await supervisor.LockGradeAsync(supervisorGrade.Id);
        await chairman.LockGradeAsync(chairmanGrade.Id);
        await reviewer.LockGradeAsync(reviewerGrade.Id);
        await admin.LockFinalResultAsync(seed.RegistrationId, seed.StudentId);

        var student = new GradingService(db, MockUser(seed.StudentId, "Student"));
        var result = await student.GetFinalGradeByRegistrationAsync(seed.RegistrationId);

        Assert.True(result.IsComplete);
        Assert.Equal(9d, result.FinalScore);
    }

    [Fact]
    public async Task GroupMembers_ShouldReceiveIndependentThreeRoleFinalScores()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var admin = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));
        var graders = new[]
        {
            (Id: seed.SupervisorId, Role: "Supervisor", Score: 80d),
            (Id: seed.ChairmanId, Role: "Chairman", Score: 70d),
            (Id: seed.ReviewerId, Role: "Reviewer", Score: 60d)
        };

        foreach (var grader in graders)
        {
            var leaderService = new GradingService(db, MockUser(grader.Id, "Lecturer"));
            var leaderGrade = await leaderService.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                StudentId = seed.StudentId,
                ManualTotalScore = grader.Score
            });
            await leaderService.LockGradeAsync(leaderGrade.Id);

            var memberService = new GradingService(db, MockUser(grader.Id, "Lecturer"));
            var memberGrade = await memberService.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                StudentId = seed.OtherStudentId,
                ManualTotalScore = grader.Score - 10
            });
            await memberService.LockGradeAsync(memberGrade.Id);
        }

        var summaries = await admin.GetFinalGradesByRegistrationAsync(seed.RegistrationId);
        Assert.Equal(2, summaries.Count);
        Assert.Equal(70d, summaries.Single(s => s.StudentId == seed.StudentId).FinalScore);
        Assert.Equal(60d, summaries.Single(s => s.StudentId == seed.OtherStudentId).FinalScore);

        var studentService = new GradingService(db, MockUser(seed.OtherStudentId, "Student"));
        var unpublished = await studentService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.Null(unpublished.FinalScore);
        Assert.False(unpublished.IsComplete);
        Assert.Equal("Pending", unpublished.ResultStatus);
        await admin.LockFinalResultAsync(seed.RegistrationId, seed.OtherStudentId);
        var published = await studentService.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.Equal(60d, published.FinalScore);
        Assert.Equal("Pass", published.ResultStatus);
    }

    [Fact]
    public async Task FinalResult_ShouldFailAtFortyAndPassOnlyAboveForty()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var admin = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));
        foreach (var (evaluatorId, score) in new[]
        {
            (seed.SupervisorId, 40d), (seed.ChairmanId, 40d), (seed.ReviewerId, 40d)
        })
        {
            var evaluator = new GradingService(db, MockUser(evaluatorId, "Lecturer"));
            var grade = await evaluator.CreateGradeAsync(ManualRequest(seed.RegistrationId, score));
            await evaluator.LockGradeAsync(grade.Id);
        }
        var final = await admin.LockFinalResultAsync(seed.RegistrationId, seed.StudentId);
        Assert.Equal(40d, final.FinalScore);
        Assert.Equal("Fail", final.ResultStatus);
    }

    [Fact]
    public async Task GetFinalGradeByRegistrationAsync_ShouldDenyStudentWhoDoesNotOwnRegistration()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var otherStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = otherStudentId,
            FullName = "Other Student",
            Email = "other-student@example.test",
            PasswordHash = "hash"
        });
        await db.SaveChangesAsync();

        var service = new GradingService(db, MockUser(otherStudentId, "Student"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetFinalGradeByRegistrationAsync(seed.RegistrationId));
    }

    [Fact]
    public async Task UpdateGradeAsync_ShouldPreserveExistingDetails_WhenReplacementScoreIsInvalid()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var supervisorService = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        var grade = await supervisorService.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Details = new List<GradeDetailRequest>
            {
                new() { CriteriaId = seed.CriteriaId, Score = 8.5, Comment = "Original detail" }
            }
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            supervisorService.UpdateGradeAsync(grade.Id, new UpdateGradeRequest
            {
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = seed.CriteriaId, Score = -2, Comment = "Invalid replacement" }
                }
            }));

        var persistedDetails = await db.GradeDetails.AsNoTracking()
            .Where(x => x.GradeId == grade.Id)
            .ToListAsync();
        Assert.Single(persistedDetails);
        Assert.Equal(8.5, persistedDetails[0].Score);
        Assert.Equal("Original detail", persistedDetails[0].Comment);
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldRejectUnknownEvaluationCriteria()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                Details = new List<GradeDetailRequest>
                {
                    new() { CriteriaId = Guid.NewGuid(), Score = 5 }
                }
            }));

        Assert.Empty(await db.Grades.ToListAsync());
    }

    [Fact]
    public async Task CreateGradeAsync_ShouldCalculateWeightedScoreUsingServerCriteriaWeights()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var firstCriteria = await db.EvaluationCriteria.SingleAsync(x => x.Id == seed.CriteriaId);
        firstCriteria.Weight = 60;
        var secondCriteria = new EvaluationCriteria
        {
            Name = "Documentation",
            Description = "Report quality",
            MaxScore = 20,
            Weight = 40
        };
        db.EvaluationCriteria.Add(secondCriteria);
        await db.SaveChangesAsync();

        var service = new GradingService(db, MockUser(seed.SupervisorId, "Lecturer"));
        var result = await service.CreateGradeAsync(new CreateGradeRequest
        {
            TopicRegistrationId = seed.RegistrationId,
            Details = new List<GradeDetailRequest>
            {
                new() { CriteriaId = seed.CriteriaId, Score = 8 },
                new() { CriteriaId = secondCriteria.Id, Score = 10 }
            }
        });

        Assert.Equal(68d, result.TotalScore);
        Assert.Equal(2, result.Details.Count);
    }

    [Fact]
    public async Task CreateEvaluationCriteriaAsync_ShouldRejectInvalidMaxScoreOrWeight()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var adminService = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            adminService.CreateCriteriaAsync(new CreateEvaluationCriteriaRequest
            {
                Name = "Invalid max score",
                MaxScore = 0,
                Weight = 50
            }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            adminService.CreateCriteriaAsync(new CreateEvaluationCriteriaRequest
            {
                Name = "Invalid weight",
                MaxScore = 10,
                Weight = 0
            }));

        Assert.Empty(await db.EvaluationCriteria.ToListAsync());
    }
    [Fact]
    public async Task FrozenDefenseRoster_ShouldRemainGradeableAfterStudentLeavesGroup()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db);
        var removedMember = await db.GroupMembers.SingleAsync(m => m.StudentId == seed.OtherStudentId);
        removedMember.IsDeleted = true;
        await db.SaveChangesAsync();

        foreach (var evaluatorId in new[] { seed.SupervisorId, seed.ChairmanId, seed.ReviewerId })
        {
            var evaluator = new GradingService(db, MockUser(evaluatorId, "Lecturer"));
            var grade = await evaluator.CreateGradeAsync(new CreateGradeRequest
            {
                TopicRegistrationId = seed.RegistrationId,
                StudentId = seed.OtherStudentId,
                ManualTotalScore = 75
            });
            await evaluator.LockGradeAsync(grade.Id);
        }

        var admin = new GradingService(db, MockUser(Guid.NewGuid(), "Admin"));
        var final = await admin.LockFinalResultAsync(seed.RegistrationId, seed.OtherStudentId);
        Assert.Equal(75d, final.FinalScore);
        Assert.True(final.IsFinalLocked);

        var formerMember = new GradingService(db, MockUser(seed.OtherStudentId, "Student"));
        var published = await formerMember.GetFinalGradeByRegistrationAsync(seed.RegistrationId);
        Assert.Equal(75d, published.FinalScore);
        Assert.Equal("Pass", published.ResultStatus);
    }

}
