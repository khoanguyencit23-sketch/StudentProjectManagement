using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;
using Xunit;

namespace StudentProjectManagement.UnitTests.Grading;

/// <summary>
/// Bộ Unit Test bổ sung cho chức năng khóa điểm (GradingService.LockGradeAsync).
/// </summary>
public sealed class GradingServiceLockTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task<Guid> SeedGradeAsync(ApplicationDbContext context)
    {
        var graderId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        var registrationId = Guid.NewGuid();
        var gradeId = Guid.NewGuid();

        context.Users.AddRange(
            new User
            {
                Id = graderId,
                FullName = "Lecturer Grader",
                Email = "grader@spm.local",
                NormalizedEmail = "GRADER@SPM.LOCAL",
                PasswordHash = "hash",
                IsActive = true
            },
            new User
            {
                Id = studentId,
                FullName = "Student Graded",
                Email = "student@spm.local",
                NormalizedEmail = "STUDENT@SPM.LOCAL",
                PasswordHash = "hash",
                IsActive = true
            });

        context.Topics.Add(new Topic
        {
            Id = topicId,
            Title = "Capstone Project",
            Description = "Description",
            Major = "SE",
            Domain = "Backend",
            MaxSlots = 1,
            CurrentSlots = 1,
            Status = TopicStatus.Assigned,
            SupervisorId = graderId
        });

        context.TopicRegistrations.Add(new TopicRegistration
        {
            Id = registrationId,
            TopicId = topicId,
            StudentId = studentId,
            Status = RegistrationStatus.Approved
        });

        context.Grades.Add(new Grade
        {
            Id = gradeId,
            TopicRegistrationId = registrationId,
            GradedBy = graderId,
            EvaluationType = "Supervisor",
            IsLocked = false,
            TotalScore = 8.5
        });

        await context.SaveChangesAsync();
        return gradeId;
    }

    /// <summary>
    /// Trường hợp 1 (Hợp lệ - Khóa điểm): Người dùng có vai trò Admin gọi LockGradeAsync cho bản ghi điểm tồn tại.
    /// Kỳ vọng: Cập nhật IsLocked = true trong DB và trả về GradeDto có IsLocked = true.
    /// </summary>
    [Fact]
    public async Task LockGradeAsync_ShouldLockGrade_WhenCallerIsAdmin()
    {
        // Arrange
        var adminId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(adminId);
        mockUser.Setup(x => x.Role).Returns("Admin");

        await using var context = CreateDbContext(mockUser.Object);
        var gradeId = await SeedGradeAsync(context);

        var service = new GradingService(context, mockUser.Object);

        // Act
        var result = await service.LockGradeAsync(gradeId);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsLocked);

        var savedGrade = await context.Grades.FirstAsync(g => g.Id == gradeId);
        Assert.True(savedGrade.IsLocked);
    }

    /// <summary>
    /// Trường hợp 2 (Lỗi phân quyền - Khóa điểm): Người dùng không phải Admin (ví dụ Lecturer) gọi LockGradeAsync.
    /// Kỳ vọng: Ném UnauthorizedAccessException và giữ nguyên IsLocked = false.
    /// </summary>
    [Fact]
    public async Task LockGradeAsync_ShouldThrowUnauthorizedAccessException_WhenCallerIsNotAdmin()
    {
        // Arrange
        var lecturerId = Guid.NewGuid();
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(x => x.UserId).Returns(lecturerId);
        mockUser.Setup(x => x.Role).Returns("Lecturer");

        await using var context = CreateDbContext(mockUser.Object);
        var gradeId = await SeedGradeAsync(context);

        var service = new GradingService(context, mockUser.Object);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LockGradeAsync(gradeId));

        var savedGrade = await context.Grades.FirstAsync(g => g.Id == gradeId);
        Assert.False(savedGrade.IsLocked);
    }
}
