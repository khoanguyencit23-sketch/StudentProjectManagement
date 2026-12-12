using Microsoft.EntityFrameworkCore;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Notifications;

public sealed class NotificationServiceTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, currentUserService);
    }

    [Fact]
    public async Task GetMineAsync_ShouldOnlyReturnNotificationsForCurrentUser()
    {
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(studentId);
        await using var db = CreateDbContext(currentUser.Object);

        db.Users.AddRange(
            new User { Id = studentId, FullName = "Student", Email = "student@eiu.edu.vn" },
            new User { Id = otherStudentId, FullName = "Other", Email = "other@eiu.edu.vn" });
        db.Notifications.AddRange(
            new Notification { RecipientUserId = studentId, Title = "For me", Message = "Mine", Category = "Group" },
            new Notification { RecipientUserId = otherStudentId, Title = "For other", Message = "Not mine", Category = "Group" },
            new Notification { RecipientUserId = studentId, Title = "Deleted", Message = "Hidden", Category = "System", IsDeleted = true });
        await db.SaveChangesAsync();

        var service = new NotificationService(db, currentUser.Object);
        var inbox = await service.GetMineAsync();

        var item = Assert.Single(inbox.Items);
        Assert.Equal("For me", item.Title);
        Assert.Equal(1, inbox.TotalCount);
        Assert.Equal(1, inbox.UnreadCount);
    }

    [Fact]
    public async Task MarkAsReadAsync_ShouldRejectNotificationOwnedByAnotherUser()
    {
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(studentId);
        await using var db = CreateDbContext(currentUser.Object);
        db.Users.AddRange(
            new User { Id = studentId, FullName = "Student", Email = "student@eiu.edu.vn" },
            new User { Id = otherStudentId, FullName = "Other", Email = "other@eiu.edu.vn" });
        var otherNotification = new Notification
        {
            RecipientUserId = otherStudentId,
            Title = "Private",
            Message = "Other user's notification",
            Category = "System"
        };
        db.Notifications.Add(otherNotification);
        await db.SaveChangesAsync();

        var service = new NotificationService(db, currentUser.Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.MarkAsReadAsync(otherNotification.Id));
        Assert.False((await db.Notifications.SingleAsync()).IsRead);
    }

    [Fact]
    public async Task MarkAllAsReadAsync_ShouldOnlyMarkCurrentUsersNotifications()
    {
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns(studentId);
        await using var db = CreateDbContext(currentUser.Object);
        db.Users.AddRange(
            new User { Id = studentId, FullName = "Student", Email = "student@eiu.edu.vn" },
            new User { Id = otherStudentId, FullName = "Other", Email = "other@eiu.edu.vn" });
        db.Notifications.AddRange(
            new Notification { RecipientUserId = studentId, Title = "One", Message = "One", Category = "System" },
            new Notification { RecipientUserId = studentId, Title = "Two", Message = "Two", Category = "System" },
            new Notification { RecipientUserId = otherStudentId, Title = "Other", Message = "Other", Category = "System" });
        await db.SaveChangesAsync();

        var service = new NotificationService(db, currentUser.Object);
        var affectedCount = await service.MarkAllAsReadAsync();

        Assert.Equal(2, affectedCount);
        Assert.All(await db.Notifications.Where(x => x.RecipientUserId == studentId).ToListAsync(), x => Assert.True(x.IsRead));
        Assert.False((await db.Notifications.SingleAsync(x => x.RecipientUserId == otherStudentId)).IsRead);
    }
}
