using StudentProjectManagement.Application.Common;
using StudentProjectManagement.Application.Topics.DTOs;

namespace StudentProjectManagement.Application.Topics.Interfaces;

public interface ITopicService
{
    Task<PagedResult<TopicDto>> GetTopicsAsync(TopicFilterRequest request, CancellationToken cancellationToken = default);

    Task<TopicDto> GetTopicByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TopicDto> CreateTopicAsync(CreateTopicRequest request, CancellationToken cancellationToken = default);

    Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request, CancellationToken cancellationToken = default);

    Task DeleteTopicAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TopicRegistrationDto> ApplyTopicAsync(Guid topicId, ApplyTopicRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicRegistrationDto>> GetTopicRegistrationsAsync(Guid topicId, CancellationToken cancellationToken = default);

    Task<TopicRegistrationDto> ReviewRegistrationAsync(Guid topicId, Guid registrationId, ReviewRegistrationRequest request, CancellationToken cancellationToken = default);
}
