using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;
using Xunit;

namespace StudentProjectManagement.UnitTests.Grading;

/// <summary>
/// Bộ Unit Test cho chức năng chấm điểm và quản lý điểm (GradingService).
/// </summary>
public sealed class GradingServiceTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task<(Guid topicId, Guid registrationId, Guid criteria1Id, Guid criteria2Id)> SeedGradingDataAsync(
        ApplicationDbContext context,
        Guid supervisorId,
        Guid studentId)
    {
        var topicId = Guid.NewGuid();
        var registrationId = Guid.NewGuid();
        var criteria1Id = Guid.NewGuid();
        var criteria2Id = Guid.NewGuid();

        context.Users.AddRange(
            new User
            {
                Id = supervisorId,
                FullName = "Supervisor Lecturer",
                Email = "supervisor@spm.local",
                NormalizedEmail = "SUPERVISOR@SPM.LOCAL",
                PasswordHash = "hash",
                IsActive = true
            },
            new User
            {
                Id = studentId,
                FullName = "Student One",
                Email = "student1@spm.local",
                NormalizedEmail = "STUDENT1@SPM.LOCAL",
                PasswordHash = "hash",
                IsActive = true
            });

        context.Topics.Add(new Topic
        {
            Id = topicId,
            Title = "Thesis Management System",
            Description = "Platform for thesis workflow",
            Major = "SE",
            Domain = "Web",
            MaxSlots = 2,
            CurrentSlots = 1,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = supervisorId
        });

        context.TopicRegistrations.Add(new TopicRegistration
        {
            Id = registrationId,
            TopicId = topicId,
            StudentId = studentId,
            Status = RegistrationStatus.Approved
        });

        context.EvaluationCriteria.AddRange(
            new EvaluationCriteria
            {
                Id = criteria1Id,
                Name = "Implementation",
                Description = "Code quality & features",
                MaxScore = 10,
                Weight = 60
            },
            new EvaluationCriteria
            {
                Id = criteria2Id,
                Name = "Presentation",
                Description = "Defense presentation",
                MaxScore = 20,
                Weight = 40
            });

        await context.SaveChangesAsync();
        return (topicId, registrationId, criteria1Id, criteria2Id);
    }

    /// <summary>
    /// Trường hợp 1 (Hợp lệ): GVHD chấm điểm theo các tiêu chí có trọng số hợp lệ.
    /// Kỳ vọng: Tính đúng TotalScore (7.8), xếp loại "B", IsPassed = true và lưu Grade vào DB.
    /// </summary>
    [Fact]
    public async Task CreateGradeAsync_ShouldCalculateWeightedScore_WhenCriteriaScoresAreValid()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(supervisorId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var (_, registrationId, criteria1Id, criteria2Id) = await SeedGradingDataAsync(context, supervisorId, studentId);

        var service = new GradingService(context, mockUser.Object);
        var request = new CreateGradeRequest
        {
            TopicRegistrationId = registrationId,
            Comment = "Solid work",
            Details =
            [
                new GradeDetailRequest { CriteriaId = criteria1Id, Score = 8, Comment = "Good code" },
                new GradeDetailRequest { CriteriaId = criteria2Id, Score = 15, Comment = "Clear demo" }
            ]
        };

        // Act
        var result = await service.CreateGradeAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(7.8, result.TotalScore);
        Assert.Equal("B", result.LetterGrade);
        Assert.True(result.IsPassed);
        Assert.Equal(2, result.Details.Count);
        Assert.Equal(1, await context.Grades.CountAsync());
    }

    /// <summary>
    /// Trường hợp 2 (Lỗi): Điểm của một tiêu chí vượt quá MaxScore cho phép.
    /// Kỳ vọng: Ném ArgumentException và không lưu điểm.
    /// </summary>
    [Fact]
    public async Task CreateGradeAsync_ShouldThrowArgumentException_WhenScoreExceedsMaxScore()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(supervisorId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var (_, registrationId, criteria1Id, _) = await SeedGradingDataAsync(context, supervisorId, studentId);

        var service = new GradingService(context, mockUser.Object);
        var request = new CreateGradeRequest
        {
            TopicRegistrationId = registrationId,
            Details =
            [
                new GradeDetailRequest { CriteriaId = criteria1Id, Score = 15 }
            ]
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateGradeAsync(request));
        Assert.Equal(0, await context.Grades.CountAsync());
    }

    /// <summary>
    /// Trường hợp 3 (Lỗi): Cùng một người chấm đã có bản ghi điểm cho registration này nhưng lại tạo mới.
    /// Kỳ vọng: Ném InvalidOperationException.
    /// </summary>
    [Fact]
    public async Task CreateGradeAsync_ShouldThrowInvalidOperationException_WhenDuplicateGradeBySameEvaluator()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(supervisorId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var (_, registrationId, _, _) = await SeedGradingDataAsync(context, supervisorId, studentId);

        context.Grades.Add(new Grade
        {
            Id = Guid.NewGuid(),
            TopicRegistrationId = registrationId,
            GradedBy = supervisorId,
            EvaluationType = "Supervisor",
            TotalScore = 8.0
        });
        await context.SaveChangesAsync();

        var service = new GradingService(context, mockUser.Object);
        var request = new CreateGradeRequest
        {
            TopicRegistrationId = registrationId,
            ManualTotalScore = 9.0
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateGradeAsync(request));
    }

    /// <summary>
    /// Trường hợp 4 (Lỗi phân quyền): Giảng viên khác không phải GVHD và không thuộc hội đồng chấm điểm.
    /// Kỳ vọng: Ném UnauthorizedAccessException.
    /// </summary>
    [Fact]
    public async Task CreateGradeAsync_ShouldThrowUnauthorizedAccessException_WhenLecturerIsNotAuthorized()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var otherLecturerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(otherLecturerId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var (_, registrationId, _, _) = await SeedGradingDataAsync(context, supervisorId, studentId);

        var service = new GradingService(context, mockUser.Object);
        var request = new CreateGradeRequest
        {
            TopicRegistrationId = registrationId,
            ManualTotalScore = 8.5
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateGradeAsync(request));
    }

    /// <summary>
    /// Trường hợp 5 (Lỗi khóa dữ liệu): Cố gắng cập nhật điểm đã ở trạng thái IsLocked = true.
    /// Kỳ vọng: Ném InvalidOperationException và giữ nguyên điểm cũ.
    /// </summary>
    [Fact]
    public async Task UpdateGradeAsync_ShouldThrowInvalidOperationException_WhenGradeIsLocked()
    {
        // Arrange
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(supervisorId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var (_, registrationId, _, _) = await SeedGradingDataAsync(context, supervisorId, studentId);

        var gradeId = Guid.NewGuid();
        context.Grades.Add(new Grade
        {
            Id = gradeId,
            TopicRegistrationId = registrationId,
            GradedBy = supervisorId,
            EvaluationType = "Supervisor",
            IsLocked = true,
            TotalScore = 7.0
        });
        await context.SaveChangesAsync();

        var service = new GradingService(context, mockUser.Object);
        var updateRequest = new UpdateGradeRequest
        {
            ManualTotalScore = 9.5
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateGradeAsync(gradeId, updateRequest));
        var gradeInDb = await context.Grades.FirstAsync(g => g.Id == gradeId);
        Assert.Equal(7.0, gradeInDb.TotalScore);
    }
}
