using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Topics.DTOs;
using StudentProjectManagement.Application.Topics.Interfaces;

namespace StudentProjectManagement.API.Controllers;

[Authorize]
public sealed class TopicController : BaseApiController
{
    private readonly ITopicService _topicService;

    public TopicController(
        ICurrentUserService currentUserService,
        ITopicService topicService) : base(currentUserService)
    {
        _topicService = topicService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTopics(
        [FromQuery] TopicFilterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.GetTopicsAsync(request, cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTopicById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.GetTopicByIdAsync(id, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateTopicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.CreateTopicAsync(request, cancellationToken);
        return CreatedResponse(result, "Topic created successfully.");
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateTopicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.UpdateTopicAsync(id, request, cancellationToken);
        return OkResponse(result, "Topic updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _topicService.DeleteTopicAsync(id, cancellationToken);
        return OkResponse<object?>(null, "Topic deleted successfully.");
    }

    [HttpPost("{id:guid}/registrations")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Apply(
        Guid id,
        [FromBody] ApplyTopicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.ApplyTopicAsync(id, request, cancellationToken);
        return CreatedResponse(result, "Topic registration submitted successfully.");
    }

    [HttpGet("{id:guid}/registrations")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> GetRegistrations(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.GetTopicRegistrationsAsync(id, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("{topicId:guid}/registrations/{registrationId:guid}/status")]
    [Authorize(Roles = "Lecturer,Admin")]
    public async Task<IActionResult> ReviewRegistration(
        Guid topicId,
        Guid registrationId,
        [FromBody] ReviewRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.ReviewRegistrationAsync(topicId, registrationId, request, cancellationToken);
        return OkResponse(result, "Registration reviewed successfully.");
    }
}
