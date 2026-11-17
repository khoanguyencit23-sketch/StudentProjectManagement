using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using StudentProjectManagement.Application.Grading.DTOs;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Infrastructure.Grading;
using StudentProjectManagement.Infrastructure.Persistence;
using Xunit;

namespace StudentProjectManagement.UnitTests.Grading;

public class GradingServiceTests
{
    [Fact]
    public async Task SubmitGradeAsync_ShouldCalculateTotalScoreCorrectly_WhenValidRequestProvided()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var mockCurrentUserService = new Mock<StudentProjectManagement.Application.Common.Interfaces.ICurrentUserService>();
        mockCurrentUserService.Setup(x => x.UserId).Returns(Guid.NewGuid());

        using var context = new ApplicationDbContext(options, mockCurrentUserService.Object);
        var gradingService = new GradingService(context);

        var request = new SubmitGradeRequest
        {
            TopicId = Guid.NewGuid(),
            StudentId = Guid.NewGuid(),
            Feedback = "Good job!",
            Details = new List<GradeDetailRequest>
    {
        new() { CriteriaId = Guid.NewGuid(), Score = 45 },
        new() { CriteriaId = Guid.NewGuid(), Score = 40 }
    }
        };

        var gradeId = await gradingService.SubmitGradeAsync(request, Guid.NewGuid(), CancellationToken.None);

       
        var savedGrade = await context.Grades.Include(g => g.GradeDetails).FirstOrDefaultAsync(g => g.Id == gradeId);

        Assert.NotNull(savedGrade);
        Assert.Equal(85, savedGrade!.TotalScore);
        Assert.Equal("A", savedGrade.LetterGrade);
        Assert.True(savedGrade.IsPassed);
    }
}
