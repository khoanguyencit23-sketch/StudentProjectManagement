using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.Topics;

public sealed class TopicCategoryBusinessRuleTests
{
    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUserService);
    }

    private static async Task AddApprovedLecturerAsync(ApplicationDbContext db, Guid lecturerId)
    {
        var role = new Role { Name = nameof(UserRole.Lecturer) };
        var lecturer = new User
        {
            Id = lecturerId,
            FullName = "Lecturer",
            Email = "lecturer@example.test"
        };
        lecturer.UserRoles.Add(new UserRoleAssignment
        {
            UserId = lecturerId,
            RoleId = role.Id,
            User = lecturer,
            Role = role
        });
        db.Roles.Add(role);
        db.Users.Add(lecturer);
        await db.SaveChangesAsync();
    }

    private static Topic CreateTopic(Guid supervisorId, string title = "Test topic")
    {
        return new Topic
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = "Topic description",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 3,
            CurrentSlots = 0,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = supervisorId
        };
    }

    [Fact]
    public async Task CreateTopicAsync_ShouldAttachMultipleCategories_WhenAllIdsAreValid()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");

        await using var db = CreateDbContext(user.Object);
        await AddApprovedLecturerAsync(db, lecturerId);

        var web = new Category { Name = "Web Development" };
        var ai = new Category { Name = "Artificial Intelligence" };
        db.Categories.AddRange(web, ai);
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var result = await service.CreateTopicAsync(new CreateTopicRequest
        {
            Title = "AI Web Platform",
            Description = "A topic with multiple categories.",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 3,
            SupervisorId = lecturerId,
            CategoryIds = new List<Guid> { web.Id, ai.Id }
        });

        Assert.Equal(2, result.Categories.Count);
        Assert.Contains(result.Categories, x => x.Id == web.Id);
        Assert.Contains(result.Categories, x => x.Id == ai.Id);
        Assert.Equal(2, await db.TopicCategories.CountAsync(x => x.TopicId == result.Id));
    }

    [Fact]
    public async Task CreateTopicAsync_ShouldRejectUnknownCategory_WithoutCreatingTopic()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");

        await using var db = CreateDbContext(user.Object);
        await AddApprovedLecturerAsync(db, lecturerId);
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var request = new CreateTopicRequest
        {
            Title = "Invalid category topic",
            Description = "Should not be saved.",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 3,
            SupervisorId = lecturerId,
            CategoryIds = new List<Guid> { Guid.NewGuid() }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateTopicAsync(request));

        Assert.Empty(await db.Topics.ToListAsync());
        Assert.Empty(await db.TopicCategories.ToListAsync());
    }

    [Fact]
    public async Task CreateTopicAsync_ShouldRejectDuplicateCategoryIds_WithoutCreatingTopic()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");

        await using var db = CreateDbContext(user.Object);
        await AddApprovedLecturerAsync(db, lecturerId);
        var category = new Category { Name = "Web Development" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var request = new CreateTopicRequest
        {
            Title = "Duplicate categories",
            Description = "Should not be saved.",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 3,
            SupervisorId = lecturerId,
            CategoryIds = new List<Guid> { category.Id, category.Id }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateTopicAsync(request));

        Assert.Empty(await db.Topics.ToListAsync());
        Assert.Empty(await db.TopicCategories.ToListAsync());
    }

    [Fact]
    public async Task UpdateTopicAsync_ShouldPreserveTopicAndExistingCategories_WhenNewCategoryIsInvalid()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");

        await using var db = CreateDbContext(user.Object);
        db.Users.Add(new User
        {
            Id = lecturerId,
            FullName = "Lecturer One",
            Email = "lecturer@example.test"
        });
        var category = new Category { Name = "Web Development" };
        var topic = CreateTopic(lecturerId, "Original title");
        db.Categories.Add(category);
        db.Topics.Add(topic);
        db.TopicCategories.Add(new TopicCategory
        {
            TopicId = topic.Id,
            CategoryId = category.Id
        });
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var request = new UpdateTopicRequest
        {
            Title = "Changed title must not persist",
            Description = "New description",
            Major = "Computer Science",
            Domain = "Software Engineering",
            MaxSlots = 3,
            CategoryIds = new List<Guid> { Guid.NewGuid() }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateTopicAsync(topic.Id, request));

        var persistedTopic = await db.Topics.AsNoTracking().SingleAsync(x => x.Id == topic.Id);
        var persistedLinks = await db.TopicCategories.AsNoTracking()
            .Where(x => x.TopicId == topic.Id)
            .ToListAsync();

        Assert.Equal("Original title", persistedTopic.Title);
        Assert.Single(persistedLinks);
        Assert.Equal(category.Id, persistedLinks[0].CategoryId);
    }

    [Fact]
    public async Task UpdateTopicAsync_ShouldRejectEmptyCategoryList_AndPreserveExistingCategory()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");

        await using var db = CreateDbContext(user.Object);
        db.Users.Add(new User
        {
            Id = lecturerId,
            FullName = "Lecturer One",
            Email = "lecturer@example.test"
        });
        var category = new Category { Name = "Web Development" };
        var topic = CreateTopic(lecturerId);
        db.Categories.Add(category);
        db.Topics.Add(topic);
        db.TopicCategories.Add(new TopicCategory
        {
            TopicId = topic.Id,
            CategoryId = category.Id
        });
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateTopicAsync(topic.Id, new UpdateTopicRequest
            {
                Title = topic.Title,
                Description = topic.Description,
                Major = topic.Major,
                Domain = topic.Domain,
                MaxSlots = topic.MaxSlots,
                CategoryIds = new List<Guid>()
            }));

        var preservedLinks = await db.TopicCategories.Where(x => x.TopicId == topic.Id).ToListAsync();
        Assert.Single(preservedLinks);
        Assert.Equal(category.Id, preservedLinks[0].CategoryId);
    }

    [Fact]
    public async Task UpdateCategoryStatusAsync_ShouldDeactivateCategoryAndWriteAudit()
    {
        var adminId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(adminId);
        user.Setup(x => x.Role).Returns("Admin");
        await using var db = CreateDbContext(user.Object);
        var category = new Category { Name = "AI" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        await service.UpdateCategoryStatusAsync(category.Id, false);

        Assert.False((await db.Categories.AsNoTracking().SingleAsync(x => x.Id == category.Id)).IsActive);
        Assert.Empty(await service.GetCategoriesAsync());
        Assert.Equal(1, await db.AuditLogs.CountAsync(x => x.EntityId == category.Id && x.Action == "CATEGORY_DEACTIVATED"));
    }

    [Fact]
    public async Task UpdateCategoryStatusAsync_ShouldRejectDeactivatingLastActiveCategoryOnTopic()
    {
        var adminId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(adminId);
        user.Setup(x => x.Role).Returns("Admin");
        await using var db = CreateDbContext(user.Object);
        var category = new Category { Name = "Only Category" };
        var topic = CreateTopic(Guid.NewGuid());
        db.Categories.Add(category);
        db.Topics.Add(topic);
        db.TopicCategories.Add(new TopicCategory { TopicId = topic.Id, CategoryId = category.Id });
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateCategoryStatusAsync(category.Id, false));

        Assert.True((await db.Categories.AsNoTracking().SingleAsync(x => x.Id == category.Id)).IsActive);
        Assert.Empty(await db.AuditLogs.ToListAsync());
    }
    [Fact]
    public async Task UpdateCategoryStatusAsync_ShouldRejectNonAdmin()
    {
        var lecturerId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(lecturerId);
        user.Setup(x => x.Role).Returns("Lecturer");
        await using var db = CreateDbContext(user.Object);
        var category = new Category { Name = "AI" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateCategoryStatusAsync(category.Id, false));
        Assert.True((await db.Categories.AsNoTracking().SingleAsync(x => x.Id == category.Id)).IsActive);
    }

    [Fact]
    public async Task GetTopicsAsync_ShouldUseOrMatching_WhenMultipleCategoryIdsAreSelected()
    {
        var user = new Mock<ICurrentUserService>();
        await using var db = CreateDbContext(user.Object);

        var web = new Category { Name = "Web Development" };
        var ai = new Category { Name = "Artificial Intelligence" };
        var unused = new Category { Name = "Cybersecurity" };
        db.Categories.AddRange(web, ai, unused);

        var supervisorId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = supervisorId,
            FullName = "Supervisor One",
            Email = "supervisor@example.test"
        });
        var webTopic = CreateTopic(supervisorId, "Web topic");
        var aiTopic = CreateTopic(supervisorId, "AI topic");
        var unrelatedTopic = CreateTopic(supervisorId, "Unrelated topic");
        db.Topics.AddRange(webTopic, aiTopic, unrelatedTopic);
        db.TopicCategories.AddRange(
            new TopicCategory { TopicId = webTopic.Id, CategoryId = web.Id },
            new TopicCategory { TopicId = aiTopic.Id, CategoryId = ai.Id },
            new TopicCategory { TopicId = unrelatedTopic.Id, CategoryId = unused.Id });
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var result = await service.GetTopicsAsync(new TopicFilterRequest
        {
            CategoryIds = new List<Guid> { web.Id, ai.Id },
            PageIndex = 1,
            PageSize = 100
        });

        Assert.Equal(2, result.TotalCount);
        Assert.Contains(result.Items, x => x.Id == webTopic.Id);
        Assert.Contains(result.Items, x => x.Id == aiTopic.Id);
        Assert.DoesNotContain(result.Items, x => x.Id == unrelatedTopic.Id);
    }

    [Fact]
    public async Task ProposeTopicAsync_ShouldRejectUnknownCategory_WithoutCreatingTopicOrRegistration()
    {
        var studentId = Guid.NewGuid();
        var supervisorId = Guid.NewGuid();
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns(studentId);
        user.Setup(x => x.Role).Returns("Student");

        await using var db = CreateDbContext(user.Object);
        db.Users.AddRange(
            new User { Id = studentId, FullName = "Student One", Email = "student@example.test" },
            new User { Id = supervisorId, FullName = "Lecturer One", Email = "lecturer@example.test" });
        await db.SaveChangesAsync();

        var service = new TopicService(db, user.Object);
        var request = new ProposeTopicRequest
        {
            Title = "Student proposal",
            Description = "Proposal description",
            Major = "Computer Science",
            Domain = "Software Engineering",
            SupervisorId = supervisorId,
            ProposalUrl = "https://example.test/proposal",
            CategoryIds = new List<Guid> { Guid.NewGuid() }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.ProposeTopicAsync(request));

        Assert.Empty(await db.Topics.ToListAsync());
        Assert.Empty(await db.TopicRegistrations.ToListAsync());
    }
}
