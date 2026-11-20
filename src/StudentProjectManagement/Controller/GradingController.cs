using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.DTOs.Grading;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class GradingController : BaseApiController
{
    private readonly IGradingService _gradingService;

    public GradingController(
        ICurrentUserService currentUserService,
        ILogger<GradingController> logger,
        IGradingService gradingService) : base(currentUserService, logger)
    {
        _gradingService = gradingService;
    }

    [HttpGet("criteria")]
    public async Task<IActionResult> GetCriteria(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _gradingService.GetCriteriaAsync(cancellationToken));
    }

    [HttpPost("criteria")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> CreateCriteria(
        [FromBody] CreateEvaluationCriteriaRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.CreateCriteriaAsync(request, cancellationToken),
            "Evaluation criteria created successfully.",
            created: true);
    }

    [HttpPut("criteria/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> UpdateCriteria(
        Guid id,
        [FromBody] CreateEvaluationCriteriaRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.UpdateCriteriaAsync(id, request, cancellationToken),
            "Evaluation criteria updated successfully.");
    }

    [HttpDelete("criteria/{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> DeleteCriteria(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.DeleteCriteriaAsync(id, cancellationToken),
            "Evaluation criteria deleted successfully.");
    }

    [HttpGet("registrations/{registrationId:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> GetGradeByRegistration(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _gradingService.GetGradeByRegistrationAsync(registrationId, cancellationToken));
    }

    [HttpGet("registrations/{registrationId:guid}/final")]
    public async Task<IActionResult> GetFinalGradeByRegistration(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _gradingService.GetFinalGradeByRegistrationAsync(registrationId, cancellationToken));
    }

    [HttpGet("topics/{topicId:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> GetGradesByTopic(
        Guid topicId,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _gradingService.GetGradesByTopicAsync(topicId, cancellationToken));
    }

    [HttpGet("topics/{topicId:guid}/my")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> GetMyGradesByTopic(Guid topicId, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _gradingService.GetMyGradesByTopicAsync(topicId, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> CreateGrade(
        [FromBody] CreateGradeRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.CreateGradeAsync(request, cancellationToken),
            "Grade created successfully.",
            created: true);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> UpdateGrade(
        Guid id,
        [FromBody] UpdateGradeRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.UpdateGradeAsync(id, request, cancellationToken),
            "Grade updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> DeleteGrade(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.DeleteGradeAsync(id, cancellationToken),
            "Grade deleted successfully.");
    }

    [HttpPut("{id:guid}/lock")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> LockGrade(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _gradingService.LockGradeAsync(id, cancellationToken),
            "Grade locked successfully.");
    }
}
