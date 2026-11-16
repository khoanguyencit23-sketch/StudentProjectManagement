using StudentProjectManagement.Application.Milestones.DTOs;

namespace StudentProjectManagement.Application.Milestones.Interfaces;

public interface IMilestoneService
{
    Task<IReadOnlyCollection<MilestoneDto>> GetMilestonesAsync(Guid? topicId, CancellationToken cancellationToken = default);

    Task<MilestoneDto> GetMilestoneByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MilestoneDto> CreateMilestoneAsync(CreateMilestoneRequest request, CancellationToken cancellationToken = default);

    Task<MilestoneDto> UpdateMilestoneAsync(Guid id, UpdateMilestoneRequest request, CancellationToken cancellationToken = default);

    Task DeleteMilestoneAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TopicProgressDto> GetTopicProgressAsync(Guid topicId, CancellationToken cancellationToken = default);
}
