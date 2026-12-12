using StudentProjectManagement.DTOs.Common;
using StudentProjectManagement.DTOs.Topics;

namespace StudentProjectManagement.Services.Interfaces;

public interface ITopicService
{
    Task<PagedResult<TopicDto>> GetTopicsAsync(TopicFilterRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicDto>> GetMySupervisedTopicsAsync(CancellationToken cancellationToken = default);

    Task<TopicDto> GetTopicByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TopicDto> CreateTopicAsync(CreateTopicRequest request, CancellationToken cancellationToken = default);

    Task<TopicDto> UpdateTopicAsync(Guid id, UpdateTopicRequest request, CancellationToken cancellationToken = default);

    Task DeleteTopicAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TopicRegistrationDto> ApplyTopicAsync(Guid topicId, ApplyTopicRequest request, CancellationToken cancellationToken = default);

    Task<TopicRegistrationDto> ProposeTopicAsync(ProposeTopicRequest request, CancellationToken cancellationToken = default);

    Task<TopicDto> ProposeLecturerTopicAsync(ProposeLecturerTopicRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicDto>> GetMyStudentProposalsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicDto>> GetMyLecturerProposalsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicDto>> GetPendingProposalsAsync(CancellationToken cancellationToken = default);

    Task<TopicDto> ReviewTopicProposalAsync(Guid topicId, ReviewTopicProposalRequest request, CancellationToken cancellationToken = default);

    Task<TopicDto> ReviseTopicProposalAsync(Guid topicId, ReviseTopicProposalRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<LecturerOptionDto>> GetLecturersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicRegistrationDto>> GetTopicRegistrationsAsync(Guid topicId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicRegistrationDto>> GetMyApplicationsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TopicRegistrationDto>> GetAllApplicationsAsync(CancellationToken cancellationToken = default);

    Task<TopicRegistrationDto> ReviewRegistrationAsync(Guid topicId, Guid registrationId, ReviewRegistrationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
}
