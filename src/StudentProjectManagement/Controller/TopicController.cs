using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Topics;

namespace StudentProjectManagement.Controller;

[Authorize(Policy = "ApprovedAccount")]
public sealed class TopicController : BaseApiController
{
    private readonly ITopicService _topicService;

    public TopicController(
        ICurrentUserService currentUserService,
        ILogger<TopicController> logger,
        ITopicService topicService) : base(currentUserService, logger)
    {
        _topicService = topicService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTopics(
        [FromQuery] TopicFilterRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetTopicsAsync(request, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTopicById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetTopicByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateTopicRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.CreateTopicAsync(request, cancellationToken),
            "Topic created successfully.",
            created: true);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateTopicRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.UpdateTopicAsync(id, request, cancellationToken),
            "Topic updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.DeleteTopicAsync(id, cancellationToken),
            "Topic deleted successfully.");
    }

    [HttpPost("{id:guid}/registrations")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Apply(
        Guid id,
        [FromBody] ApplyTopicRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ApplyTopicAsync(id, request, cancellationToken),
            "Topic registration submitted successfully.",
            created: true);
    }

    [HttpPost("propose")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Propose(
        [FromBody] ProposeTopicRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ProposeTopicAsync(request, cancellationToken),
            "Student topic proposal submitted successfully.",
            created: true);
    }

    [HttpGet("supervisors")]
    public async Task<IActionResult> GetSupervisors(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetLecturersAsync(cancellationToken));
    }

    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetCategoriesAsync(cancellationToken));
    }

    [HttpGet("categories/manage")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetManageCategories(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetManageCategoriesAsync(cancellationToken));
    }

    [HttpPost("categories")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.CreateCategoryAsync(request.Name, cancellationToken),
            "Category created successfully.",
            created: true);
    }

    [HttpPatch("categories/{id:guid}/active")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetCategoryActive(
        Guid id,
        [FromBody] SetCategoryActiveRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.SetCategoryActiveAsync(id, request.IsActive, cancellationToken),
            "Category status updated successfully.");
    }

    [HttpGet("my-applications")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyApplications(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetMyApplicationsAsync(cancellationToken));
    }

    [HttpGet("applications")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> GetAllApplications(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetAllApplicationsAsync(cancellationToken));
    }

    [HttpGet("{id:guid}/registrations")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> GetRegistrations(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetTopicRegistrationsAsync(id, cancellationToken));
    }

    [HttpPut("{topicId:guid}/registrations/{registrationId:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReviewRegistration(
        Guid topicId,
        Guid registrationId,
        [FromBody] ReviewRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ReviewRegistrationAsync(topicId, registrationId, request, cancellationToken),
            "Registration reviewed successfully.");
    }
}
