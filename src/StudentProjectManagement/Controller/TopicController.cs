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

    [HttpGet("my-supervised")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> GetMySupervisedTopics(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetMySupervisedTopicsAsync(cancellationToken));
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

    [HttpPost("lecturer-proposals")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> ProposeAsLecturer(
        [FromBody] ProposeLecturerTopicRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ProposeLecturerTopicAsync(request, cancellationToken),
            "Lecturer topic proposal submitted successfully.", created: true);
    }

    [HttpGet("proposals/student/mine")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyStudentProposals(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetMyStudentProposalsAsync(cancellationToken));
    }

    [HttpGet("proposals/mine")]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> GetMyLecturerProposals(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetMyLecturerProposalsAsync(cancellationToken));
    }

    [HttpGet("proposals/pending")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetPendingProposals(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetPendingProposalsAsync(cancellationToken));
    }

    [HttpPut("proposals/{id:guid}/review")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReviewProposal(
        Guid id,
        [FromBody] ReviewTopicProposalRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ReviewTopicProposalAsync(id, request, cancellationToken),
            "Topic proposal reviewed successfully.");
    }

    [HttpPut("proposals/{id:guid}/revision")]
    [Authorize(Roles = "Student,Lecturer")]
    public async Task<IActionResult> ReviseProposal(
        Guid id,
        [FromBody] ReviseTopicProposalRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () => _topicService.ReviseTopicProposalAsync(id, request, cancellationToken),
            "Topic proposal revision submitted successfully.");
    }

    [HttpGet("categories/manage")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllCategories(CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.GetAllCategoriesAsync(cancellationToken));
    }

    [HttpPost("categories")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.CreateCategoryAsync(request, cancellationToken),
            "Category created successfully.", created: true);
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCategory(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => _topicService.UpdateCategoryAsync(id, request, cancellationToken),
            "Category updated successfully.");
    }

}
