using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.DTOs.Common;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Topics;
using StudentProjectManagement.Models;
using StudentProjectManagement.Data;

namespace StudentProjectManagement.Services;

public sealed class TopicService : ITopicService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationService? _notificationService;

    public TopicService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        INotificationService? notificationService = null)
    {
        _context = context;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<TopicDto>> GetTopicsAsync(
        TopicFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories.Where(tc => tc.Category.IsActive)).ThenInclude(tc => tc.Category)
            .AsNoTracking()
            .AsQueryable();

        // Public topic catalogue only contains approved/published topics, never proposal drafts.
        query = query.Where(t => !t.IsStudentProposal &&
            (t.Status == TopicStatus.Published || t.Status == TopicStatus.OpenForRegistration));

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            query = query.Where(t => t.Title.Contains(keyword) || t.Description.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(request.Major))
        {
            var major = request.Major.Trim();
            query = query.Where(t => t.Major == major);
        }

        if (!string.IsNullOrWhiteSpace(request.Domain))
        {
            var domain = request.Domain.Trim();
            query = query.Where(t => t.Domain == domain);
        }

        if (request.SupervisorId.HasValue)
        {
            query = query.Where(t => t.SupervisorId == request.SupervisorId.Value);
        }

        // BR-TOP-09: OR filter; a topic matches when it has at least one selected category.
        if (request.CategoryIds is { Count: > 0 })
        {
            var categoryIds = request.CategoryIds.Distinct().ToList();
            query = query.Where(t => t.TopicCategories.Any(tc => categoryIds.Contains(tc.CategoryId)));
        }

        if (request.OnlyAvailable == true)
        {
            query = query.Where(t => (t.Status == TopicStatus.Published || t.Status == TopicStatus.OpenForRegistration) && t.CurrentSlots < t.MaxSlots);
        }

        var isAsc = string.Equals(request.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.Trim().ToLowerInvariant() switch
        {
            "title" => isAsc ? query.OrderBy(t => t.Title) : query.OrderByDescending(t => t.Title),
            "currentslots" => isAsc ? query.OrderBy(t => t.CurrentSlots) : query.OrderByDescending(t => t.CurrentSlots),
            "maxslots" => isAsc ? query.OrderBy(t => t.MaxSlots) : query.OrderByDescending(t => t.MaxSlots),
            _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var items = await query
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TopicDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<IReadOnlyCollection<TopicDto>> GetMySupervisedTopicsAsync(
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;
        var role = _currentUserService.Role;
        if (!currentUserId.HasValue ||
            !string.Equals(role, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Only an authenticated Lecturer can view their supervised topics.");
        }

        // Unlike the public topic catalogue, this list must also include Assigned/Closed topics:
        // Supervisors continue managing milestones and project progress after registration closes.
        var topics = await _context.Topics
            .Where(topic => topic.SupervisorId == currentUserId.Value &&
                (topic.Status == TopicStatus.OpenForRegistration ||
                 topic.Status == TopicStatus.Assigned ||
                 topic.Status == TopicStatus.Closed ||
                 topic.Status == TopicStatus.Published))
            .Include(topic => topic.Supervisor)
            .Include(topic => topic.ProposedByStudent)
            .Include(topic => topic.ProposedByLecturer)
            .Include(topic => topic.TopicCategories.Where(topicCategory => topicCategory.Category.IsActive))
                .ThenInclude(topicCategory => topicCategory.Category)
            .AsNoTracking()
            .OrderBy(topic => topic.Title)
            .ToListAsync(cancellationToken);

        return topics.Select(MapToDto).ToList();
    }

    public async Task<TopicDto> GetTopicByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{id}' was not found.");
        }

        var currentUserId = _currentUserService.UserId;
        var role = _currentUserService.Role;
        var isAdmin = string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase);
        var isProposalOwner = currentUserId.HasValue &&
            ((topic.IsStudentProposal &&
                (topic.ProposedByGroupId.HasValue
                    ? await _context.GroupMembers.AnyAsync(m =>
                        m.GroupId == topic.ProposedByGroupId.Value && m.StudentId == currentUserId.Value, cancellationToken)
                    : topic.ProposedByStudentId == currentUserId)) ||
             (topic.IsLecturerProposal && topic.ProposedByLecturerId == currentUserId));
        // Student proposals remain private to the proposing group, including after approval.
        var canReadPublished = !topic.IsStudentProposal &&
            (topic.Status is TopicStatus.Published or TopicStatus.OpenForRegistration or TopicStatus.Assigned);
        if (!isAdmin && !isProposalOwner &&
            !(string.Equals(role, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase) && topic.SupervisorId == currentUserId) &&
            !canReadPublished)
            throw new UnauthorizedAccessException("You do not have permission to view this topic or proposal.");

        return MapToDto(topic);
    }

    public async Task<TopicDto> CreateTopicAsync(
        CreateTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;
        if (currentUserId is null)
            throw new UnauthorizedAccessException("User is not authenticated.");
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only an administrator can create an official topic.");
        if (request.SupervisorId.HasValue)
            await EnsureActiveLecturerAsync(request.SupervisorId.Value, cancellationToken);
        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);

        var topic = new Topic
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Major = request.Major.Trim(),
            Domain = request.Domain.Trim(),
            MaxSlots = request.MaxSlots,
            CurrentSlots = 0,
            Status = TopicStatus.Published,
            SupervisorId = request.SupervisorId
        };

        _context.Topics.Add(topic);
        await _context.SaveChangesAsync(cancellationToken);
        await AttachCategoriesAsync(topic.Id, request.CategoryIds, cancellationToken);
        await _context.Entry(topic).Reference(t => t.Supervisor).LoadAsync(cancellationToken);
        await _context.Entry(topic).Collection(t => t.TopicCategories).Query()
            .Include(tc => tc.Category).LoadAsync(cancellationToken);
        return MapToDto(topic);
    }

    public async Task<TopicDto> UpdateTopicAsync(
        Guid id,
        UpdateTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{id}' was not found.");
        }

        if (topic.IsStudentProposal || topic.IsLecturerProposal)
        {
            throw new InvalidOperationException("Topic proposals must be changed through the proposal review and revision workflow.");
        }

        var isAdmin = string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase);
        if (!isAdmin)
            throw new UnauthorizedAccessException("Only an administrator can update an official topic.");
        if (request.MaxSlots < topic.CurrentSlots)
        {
            throw new ArgumentException($"MaxSlots ({request.MaxSlots}) cannot be less than CurrentSlots ({topic.CurrentSlots}).");
        }

        // Validate before changing Topic fields or removing existing links.
        if (request.CategoryIds is not null)
        {
            await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);
        }
        else if (!topic.TopicCategories.Any(tc => tc.Category?.IsActive == true))
        {
            throw new InvalidOperationException("The topic must keep at least one active category.");
        }

        topic.Title = request.Title.Trim();
        topic.Description = request.Description.Trim();
        topic.Major = request.Major.Trim();
        topic.Domain = request.Domain.Trim();
        topic.MaxSlots = request.MaxSlots;
        if (request.SupervisorId.HasValue)
        {
            if (!isAdmin)
                throw new UnauthorizedAccessException("Only an administrator can reassign a topic supervisor.");
            await EnsureActiveLecturerAsync(request.SupervisorId.Value, cancellationToken);
            topic.SupervisorId = request.SupervisorId.Value;
        }

        if (request.Status.HasValue)
        {
            if (request.Status.Value is TopicStatus.Published or TopicStatus.OpenForRegistration or TopicStatus.Closed or TopicStatus.Archived)
            {
                topic.Status = request.Status.Value;
            }
        }

        if (topic.Status != TopicStatus.Closed)
        {
            if (topic.CurrentSlots >= topic.MaxSlots)
            {
                topic.Status = TopicStatus.Assigned;
            }
            else if (topic.Status == TopicStatus.Assigned && topic.CurrentSlots < topic.MaxSlots)
            {
                topic.Status = TopicStatus.OpenForRegistration;
            }
        }

        if (request.CategoryIds is not null)
        {
            _context.TopicCategories.RemoveRange(topic.TopicCategories);
            await _context.SaveChangesAsync(cancellationToken);
            await AttachCategoriesAsync(topic.Id, request.CategoryIds, cancellationToken);
        }
        else
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        var updatedTopic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .FirstAsync(t => t.Id == id, cancellationToken);
        return MapToDto(updatedTopic);
    }

    public async Task DeleteTopicAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{id}' was not found.");
        }

        if (topic.IsStudentProposal || topic.IsLecturerProposal)
        {
            throw new InvalidOperationException("Topic proposals cannot be deleted directly; use the proposal review workflow.");
        }

        var isAdmin = string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase);
        if (!isAdmin)
            throw new UnauthorizedAccessException("Only an administrator can delete or archive an official topic.");

        if (topic.CurrentSlots > 0 || await _context.TopicRegistrations.AnyAsync(r => r.TopicId == id, cancellationToken))
        {
            throw new InvalidOperationException("Cannot delete a topic that has registrations. Archive it instead.");
        }

        _context.Topics.Remove(topic);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<TopicRegistrationDto> ApplyTopicAsync(
        Guid topicId,
        ApplyTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid studentId)
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        var membership = await _context.GroupMembers
            .Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.StudentId == studentId, cancellationToken);
        if (membership is null)
            throw new InvalidOperationException("Create or join a student group before registering for a topic.");
        if (membership.Group?.LeaderId != studentId)
            throw new UnauthorizedAccessException("Only the group leader can register the group for a topic.");
        var groupId = membership.GroupId;
        var settings = await _context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
        var minimumMembers = settings?.MinMembers ?? 2;
        var maximumMembers = settings?.MaxMembers ?? 4;
        var confirmedMemberCount = await _context.GroupMembers.CountAsync(m => m.GroupId == groupId, cancellationToken);
        if (confirmedMemberCount < minimumMembers)
            throw new InvalidOperationException($"A group must have at least {minimumMembers} confirmed members before registering a topic.");
        if (confirmedMemberCount > maximumMembers)
            throw new InvalidOperationException($"A group cannot contain more than {maximumMembers} confirmed members.");

        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");
        }

        if (topic.Status is not (TopicStatus.Published or TopicStatus.OpenForRegistration) || topic.CurrentSlots >= topic.MaxSlots)
        {
            throw new InvalidOperationException("Topic is not open or available for registration.");
        }

        var groupMemberIds = await _context.GroupMembers
            .Where(m => m.GroupId == groupId)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken);
        var hasApproved = await _context.TopicRegistrations.AnyAsync(r =>
            r.Status == RegistrationStatus.Approved &&
            (r.GroupId == groupId || (r.GroupId == null && groupMemberIds.Contains(r.StudentId))), cancellationToken);

        if (hasApproved)
        {
            throw new InvalidOperationException("Student already has an approved topic registration in the system.");
        }

        var hasPendingForGroup = await _context.TopicRegistrations.AnyAsync(r =>
            r.Status == RegistrationStatus.Pending &&
            (r.GroupId == groupId || (r.GroupId == null && groupMemberIds.Contains(r.StudentId))), cancellationToken);

        if (hasPendingForGroup)
            throw new InvalidOperationException("This group already has a pending topic registration.");

        topic.SupervisorId = null;

        var registration = new TopicRegistration
        {
            TopicId = topicId,
            StudentId = studentId,
            GroupId = groupId,
            ProposalUrl = request.ProposalUrl.Trim(),
            Status = RegistrationStatus.Pending
        };

        _context.TopicRegistrations.Add(registration);
        _notificationService?.QueueForUsers(
            groupMemberIds.Where(id => id != studentId),
            "Topic application submitted",
            $"Your group submitted an application for the topic {topic.Title}.",
            "Topic",
            "/student/applications",
            "TopicRegistration",
            registration.Id);
        await _context.SaveChangesAsync(cancellationToken);

        await _context.Entry(registration)
            .Reference(r => r.Topic)
            .LoadAsync(cancellationToken);

        await _context.Entry(registration)
            .Reference(r => r.Student)
            .LoadAsync(cancellationToken);

        return MapRegistrationToDto(registration);
    }

    public async Task<TopicRegistrationDto> ProposeTopicAsync(
        ProposeTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid studentId)
            throw new UnauthorizedAccessException("User is not authenticated.");

        var membership = await _context.GroupMembers.Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.StudentId == studentId, cancellationToken);
        if (membership is null)
            throw new InvalidOperationException("Create or join a student group before proposing a topic.");
        if (membership.Group?.LeaderId != studentId)
            throw new UnauthorizedAccessException("Only the group leader can submit a student topic proposal.");

        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);
        await EnsureActiveLecturerAsync(request.SupervisorId, cancellationToken);

        var settings = await _context.SystemSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
        var minimumMembers = settings?.MinMembers ?? 2;
        var maximumMembers = settings?.MaxMembers ?? 4;
        var proposalMemberCount = await _context.GroupMembers.CountAsync(m => m.GroupId == membership.GroupId, cancellationToken);
        if (proposalMemberCount < minimumMembers || proposalMemberCount > maximumMembers)
            throw new InvalidOperationException($"A student proposal requires between {minimumMembers} and {maximumMembers} confirmed group members.");

        var groupMemberIds = await _context.GroupMembers
            .Where(m => m.GroupId == membership.GroupId)
            .Select(m => m.StudentId)
            .ToListAsync(cancellationToken);
        var hasApproved = await _context.TopicRegistrations.AnyAsync(r =>
            r.Status == RegistrationStatus.Approved &&
            (r.GroupId == membership.GroupId || (r.GroupId == null && groupMemberIds.Contains(r.StudentId))), cancellationToken);
        if (hasApproved)
            throw new InvalidOperationException("This group already has an approved topic registration.");
        var hasPendingRegistration = await _context.TopicRegistrations.AnyAsync(r =>
            r.Status == RegistrationStatus.Pending &&
            (r.GroupId == membership.GroupId || (r.GroupId == null && groupMemberIds.Contains(r.StudentId))), cancellationToken);
        if (hasPendingRegistration)
            throw new InvalidOperationException("This group already has a pending topic registration.");

        var hasPendingProposal = await _context.Topics.AnyAsync(t =>
            t.ProposedByGroupId == membership.GroupId && t.IsStudentProposal &&
            (t.Status == TopicStatus.PendingApproval || t.Status == TopicStatus.RevisionRequested), cancellationToken);
        if (hasPendingProposal)
            throw new InvalidOperationException("This group already has a proposal awaiting review or revision.");

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var topic = new Topic
            {
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Major = request.Major.Trim(),
                Domain = request.Domain.Trim(),
                SupervisorId = request.SupervisorId,
                ProposedByStudentId = studentId,
                ProposedByGroupId = membership.GroupId,
                ProposalUrl = request.ProposalUrl.Trim(),
                IsStudentProposal = true,
                Status = TopicStatus.PendingApproval,
                MaxSlots = 1,
                CurrentSlots = 0
            };
            _context.Topics.Add(topic);
            await _context.SaveChangesAsync(cancellationToken);
            await AttachCategoriesAsync(topic.Id, request.CategoryIds, cancellationToken);

            var registration = new TopicRegistration
            {
                TopicId = topic.Id,
                StudentId = studentId,
                GroupId = membership.GroupId,
                ProposalUrl = request.ProposalUrl.Trim(),
                Status = RegistrationStatus.Pending
            };
            _context.TopicRegistrations.Add(registration);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            registration.Topic = topic;
            registration.Student = await _context.Users.FirstAsync(u => u.Id == studentId, cancellationToken);
            registration.Group = membership.Group;
            return MapRegistrationToDto(registration);
        });
    }

    public async Task<TopicDto> ProposeLecturerTopicAsync(
        ProposeLecturerTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid lecturerId ||
            !string.Equals(_currentUserService.Role, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only lecturers can submit lecturer proposals.");

        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);
        var topic = new Topic
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Major = request.Major.Trim(),
            Domain = request.Domain.Trim(),
            SupervisorId = lecturerId,
            ProposedByLecturerId = lecturerId,
            IsLecturerProposal = true,
            ProposalUrl = request.ProposalUrl.Trim(),
            Status = TopicStatus.PendingApproval,
            MaxSlots = request.MaxSlots,
            CurrentSlots = 0
        };
        _context.Topics.Add(topic);
        await _context.SaveChangesAsync(cancellationToken);
        await AttachCategoriesAsync(topic.Id, request.CategoryIds, cancellationToken);
        topic.Supervisor = await _context.Users.FirstAsync(u => u.Id == lecturerId, cancellationToken);
        await _context.Entry(topic).Collection(t => t.TopicCategories).Query()
            .Include(tc => tc.Category).LoadAsync(cancellationToken);
        return MapToDto(topic);
    }

    public async Task<IReadOnlyCollection<TopicDto>> GetMyStudentProposalsAsync(CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid studentId ||
            !string.Equals(_currentUserService.Role, nameof(UserRole.Student), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only students can view their group's proposals.");

        var groupId = await _context.GroupMembers
            .Where(m => m.StudentId == studentId && m.Role == GroupMemberRole.Leader)
            .Select(m => (Guid?)m.GroupId)
            .FirstOrDefaultAsync(cancellationToken);
        if (!groupId.HasValue)
            return Array.Empty<TopicDto>();

        var topics = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .Where(t => t.IsStudentProposal && t.ProposedByGroupId == groupId.Value)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        return topics.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyCollection<TopicDto>> GetMyLecturerProposalsAsync(CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid lecturerId ||
            !string.Equals(_currentUserService.Role, nameof(UserRole.Lecturer), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only lecturers can view their own proposals.");

        var topics = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .Where(t => t.IsLecturerProposal && t.ProposedByLecturerId == lecturerId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        return topics.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyCollection<TopicDto>> GetPendingProposalsAsync(CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only administrators can review topic proposals.");
        var topics = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .Where(t => (t.IsStudentProposal || t.IsLecturerProposal) &&
                (t.Status == TopicStatus.PendingApproval || t.Status == TopicStatus.RevisionRequested))
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        return topics.Select(MapToDto).ToList();
    }

    public async Task<TopicDto> ReviewTopicProposalAsync(
        Guid topicId,
        ReviewTopicProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only administrators can review topic proposals.");
        var topic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);
        if (topic is null)
            throw new KeyNotFoundException("Topic proposal was not found.");
        if (!topic.IsStudentProposal && !topic.IsLecturerProposal)
            throw new InvalidOperationException("Only student or lecturer proposals can be reviewed here.");
        if (topic.Status is not (TopicStatus.PendingApproval or TopicStatus.RevisionRequested))
            throw new InvalidOperationException("This proposal is not waiting for review.");

        var registration = topic.IsStudentProposal
            ? await _context.TopicRegistrations.FirstOrDefaultAsync(r => r.TopicId == topicId, cancellationToken)
            : null;
        topic.ProposalReviewNotes = request.ReviewNotes?.Trim();
        if (request.Action == TopicProposalReviewAction.RequestRevision)
        {
            if (string.IsNullOrWhiteSpace(topic.ProposalReviewNotes))
                throw new ArgumentException("ReviewNotes is required when requesting a revision.");
            topic.Status = TopicStatus.RevisionRequested;
            if (registration is not null)
                registration.ReviewNotes = topic.ProposalReviewNotes;
        }
        else if (request.Action == TopicProposalReviewAction.Reject)
        {
            if (string.IsNullOrWhiteSpace(topic.ProposalReviewNotes))
                throw new ArgumentException("ReviewNotes is required when rejecting a proposal.");
            topic.Status = TopicStatus.Rejected;
            if (registration is not null)
            {
                registration.Status = RegistrationStatus.Rejected;
                registration.ReviewNotes = topic.ProposalReviewNotes;
            }
        }
        else if (request.Action == TopicProposalReviewAction.Approve)
        {
            if (topic.IsStudentProposal)
            {
                if (registration is null || topic.ProposedByGroupId is null)
                    throw new InvalidOperationException("The student proposal is missing its group registration.");
                if (request.SupervisorId is not Guid selectedSupervisorId || selectedSupervisorId == Guid.Empty)
                    throw new ArgumentException("Admin must select a Supervisor before approving a student proposal.");
                await EnsureActiveLecturerAsync(selectedSupervisorId, cancellationToken);
                topic.SupervisorId = selectedSupervisorId;
                var proposingGroup = await _context.StudentGroups.FirstOrDefaultAsync(
                    g => g.Id == topic.ProposedByGroupId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("The proposing student group no longer exists.");
                if (proposingGroup.IsLocked && registration.Status != RegistrationStatus.Approved)
                    throw new InvalidOperationException("The proposing group is already locked by another approved registration.");
                var currentMemberCount = await _context.GroupMembers.CountAsync(
                    m => m.GroupId == topic.ProposedByGroupId.Value, cancellationToken);
                var settings = await _context.SystemSettings.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
                var minimumMembers = settings?.MinMembers ?? 2;
                var maximumMembers = settings?.MaxMembers ?? 4;
                if (currentMemberCount < minimumMembers || currentMemberCount > maximumMembers)
                    throw new InvalidOperationException($"The proposing group must contain between {minimumMembers} and {maximumMembers} confirmed members.");
                registration.GroupId = topic.ProposedByGroupId.Value;
                if (registration.Status != RegistrationStatus.Approved)
                {
                    var groupMemberIds = await _context.GroupMembers
                        .Where(m => m.GroupId == topic.ProposedByGroupId.Value)
                        .Select(m => m.StudentId)
                        .ToListAsync(cancellationToken);
                    var anotherApprovedRegistration = await _context.TopicRegistrations.AnyAsync(r =>
                        r.Id != registration.Id && r.Status == RegistrationStatus.Approved &&
                        (r.GroupId == topic.ProposedByGroupId.Value ||
                         (r.GroupId == null && groupMemberIds.Contains(r.StudentId))), cancellationToken);
                    if (anotherApprovedRegistration)
                        throw new InvalidOperationException("This group or one of its members already has another approved topic registration.");

                    registration.Status = RegistrationStatus.Approved;
                    registration.ReviewNotes = topic.ProposalReviewNotes;
                    topic.CurrentSlots = 1;
                    topic.Status = TopicStatus.Assigned;
                    proposingGroup.IsLocked = true;
                    var otherPending = await _context.TopicRegistrations.Where(r =>
                        r.Id != registration.Id && r.Status == RegistrationStatus.Pending &&
                        (r.GroupId == topic.ProposedByGroupId ||
                         (r.GroupId == null && groupMemberIds.Contains(r.StudentId)))).ToListAsync(cancellationToken);
                    foreach (var other in otherPending)
                    {
                        other.Status = RegistrationStatus.Rejected;
                        other.ReviewNotes = "System: Automatically rejected because the group's proposal was approved.";
                    }
                }
            }
            else
            {
                topic.Status = TopicStatus.Published;
            }
        }
        else
        {
            throw new ArgumentException("Unsupported proposal review action.");
        }

        if (topic.IsStudentProposal)
        {
            var recipientIds = topic.ProposedByGroupId.HasValue
                ? await _context.GroupMembers
                    .Where(member => member.GroupId == topic.ProposedByGroupId.Value)
                    .Select(member => member.StudentId)
                    .ToListAsync(cancellationToken)
                : topic.ProposedByStudentId.HasValue
                    ? new List<Guid> { topic.ProposedByStudentId.Value }
                    : new List<Guid>();

            var decision = request.Action switch
            {
                TopicProposalReviewAction.Approve => "approved",
                TopicProposalReviewAction.Reject => "rejected",
                TopicProposalReviewAction.RequestRevision => "requires revision",
                _ => "updated"
            };
            _notificationService?.QueueForUsers(
                recipientIds,
                $"Student topic proposal {decision}",
                $"Your proposal '{topic.Title}' {decision}." +
                (string.IsNullOrWhiteSpace(topic.ProposalReviewNotes) ? string.Empty : $" Review note: {topic.ProposalReviewNotes}"),
                "Topic",
                "/student/applications",
                "Topic",
                topic.Id);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return MapToDto(topic);
    }

    public async Task<TopicDto> ReviseTopicProposalAsync(
        Guid topicId,
        ReviseTopicProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;
        if (currentUserId is null)
            throw new UnauthorizedAccessException("User is not authenticated.");
        var topic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);
        if (topic is null)
            throw new KeyNotFoundException("Topic proposal was not found.");
        if (topic.Status is not (TopicStatus.RevisionRequested or TopicStatus.Rejected))
            throw new InvalidOperationException("Only rejected or revision-requested proposals can be edited and resubmitted.");

        var isOwner = topic.IsStudentProposal
            ? topic.ProposedByGroupId.HasValue && await _context.GroupMembers.AnyAsync(m =>
                m.GroupId == topic.ProposedByGroupId.Value && m.StudentId == currentUserId.Value &&
                m.Role == GroupMemberRole.Leader, cancellationToken)
            : topic.IsLecturerProposal && topic.ProposedByLecturerId == currentUserId;
        if (!isOwner)
            throw new UnauthorizedAccessException("Only the proposal owner can submit revisions.");

        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);
        topic.Title = request.Title.Trim();
        topic.Description = request.Description.Trim();
        topic.Major = request.Major.Trim();
        topic.Domain = request.Domain.Trim();
        topic.ProposalUrl = request.ProposalUrl.Trim();
        topic.ProposalReviewNotes = null;
        topic.Status = TopicStatus.PendingApproval;

        var registration = topic.IsStudentProposal
            ? await _context.TopicRegistrations.FirstOrDefaultAsync(r => r.TopicId == topicId, cancellationToken)
            : null;
        if (registration is not null)
        {
            registration.ProposalUrl = topic.ProposalUrl;
            registration.ReviewNotes = null;
            registration.Status = RegistrationStatus.Pending;
        }
        _context.TopicCategories.RemoveRange(topic.TopicCategories);
        await _context.SaveChangesAsync(cancellationToken);
        await AttachCategoriesAsync(topicId, request.CategoryIds, cancellationToken);
        var revisedTopic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.ProposedByLecturer)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .FirstAsync(t => t.Id == topicId, cancellationToken);
        return MapToDto(revisedTopic);
    }

    public async Task<IReadOnlyCollection<LecturerOptionDto>> GetLecturersAsync(
        CancellationToken cancellationToken = default)
    {
        var lecturerRoleName = nameof(UserRole.Lecturer);
        var lecturers = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == lecturerRoleName) &&
                u.AccountStatus == AccountStatus.Active && u.ApprovalStatus == ApprovalStatus.Approved && !u.IsDeleted)
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        return lecturers.Select(u => new LecturerOptionDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            Department = u.Department
        }).ToList();
    }

    public async Task<IReadOnlyCollection<TopicRegistrationDto>> GetTopicRegistrationsAsync(
        Guid topicId,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");
        }

        var currentUserId = _currentUserService.UserId;
        var isAdmin = string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
        var isTopicSupervisor = topic.SupervisorId == currentUserId;
        var assignedRegistrationIds = currentUserId.HasValue
            ? await _context.DefenseSlots
                .Where(s => s.TopicRegistration != null && s.TopicRegistration.TopicId == topicId &&
                    s.Status.ToUpper() != "CANCELLED" &&
                    s.Committee!.Members.Any(m => m.LecturerId == currentUserId.Value))
                .Select(s => s.TopicRegistrationId).ToListAsync(cancellationToken)
            : new List<Guid>();
        var isAssignedCommitteeMember = assignedRegistrationIds.Count > 0;
        if (!isAdmin && !isTopicSupervisor && !isAssignedCommitteeMember)
            throw new UnauthorizedAccessException("Only Admin, the topic supervisor or an assigned defense committee member can view registrations for this topic.");

        var registrationQuery = _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .Include(r => r.SupervisorAssignments).ThenInclude(a => a.Lecturer)
            .Where(r => r.TopicId == topicId);
        // Examiners only need the approved registration(s) they are assigned to defend.
        // Admin and the actual topic supervisor retain the wider review/management view.
        if (!isAdmin && !isTopicSupervisor)
            registrationQuery = registrationQuery.Where(r => assignedRegistrationIds.Contains(r.Id) && r.Status == RegistrationStatus.Approved);

        var registrations = await registrationQuery
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return registrations.Select(MapRegistrationToDto).ToList();
    }

    public async Task<IReadOnlyCollection<TopicRegistrationDto>> GetMyApplicationsAsync(
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid studentId)
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        var groupId = await _context.GroupMembers.Where(m => m.StudentId == studentId)
            .Select(m => (Guid?)m.GroupId).FirstOrDefaultAsync(cancellationToken);
        var registrations = await _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .Include(r => r.SupervisorAssignments).ThenInclude(a => a.Lecturer)
            .Where(r => r.StudentId == studentId || (groupId.HasValue && r.GroupId == groupId.Value))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return registrations.Select(MapRegistrationToDto).ToList();
    }

    public async Task<IReadOnlyCollection<TopicRegistrationDto>> GetAllApplicationsAsync(
        CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId;
        var isAdmin = string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);

        var query = _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .Include(r => r.SupervisorAssignments).ThenInclude(a => a.Lecturer)
            .AsNoTracking()
            // Student proposals and unpublished Lecturer Proposals use the dedicated
            // Proposals & Categories workflow. Published Lecturer Proposals stay here.
            .Where(r => r.Topic != null && !r.Topic.IsStudentProposal &&
                (!r.Topic.IsLecturerProposal ||
                 r.Topic.Status == TopicStatus.Published ||
                 r.Topic.Status == TopicStatus.OpenForRegistration ||
                 r.Topic.Status == TopicStatus.Assigned ||
                 r.Topic.Status == TopicStatus.Closed))
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(r => r.SupervisorAssignments.Any(a =>
                a.LecturerId == currentUserId && a.Status == SupervisorAssignmentStatus.Accepted));
        }

        var registrations = await query.OrderByDescending(r => r.CreatedAt).ToListAsync(cancellationToken);
        return registrations.Select(MapRegistrationToDto).ToList();
    }

    public async Task<TopicRegistrationDto> ReviewRegistrationAsync(
        Guid topicId,
        Guid registrationId,
        ReviewRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");
        }

        var isAdmin = string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);

        if (!isAdmin)
        {
            throw new UnauthorizedAccessException("Only an administrator can approve or reject topic registrations.");
        }
        if (topic.RequiresProposalReviewWorkflowForRegistration())
            throw new InvalidOperationException("Student proposals and unpublished lecturer proposals must be processed through the administrator proposal review workflow.");
        if (request.Status == RegistrationStatus.Rejected && string.IsNullOrWhiteSpace(request.ReviewNotes))
            throw new ArgumentException("A rejection reason is required.");

        var registration = await _context.TopicRegistrations
            .Include(r => r.Student)
            .Include(r => r.Topic)
            .Include(r => r.Group).ThenInclude(g => g!.Members).ThenInclude(m => m.Student)
            .Include(r => r.SupervisorAssignments).ThenInclude(a => a.Lecturer)
            .FirstOrDefaultAsync(r => r.Id == registrationId && r.TopicId == topicId, cancellationToken);

        if (registration is null)
        {
            throw new KeyNotFoundException($"Registration with ID '{registrationId}' was not found for this topic.");
        }

        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var oldStatus = registration.Status;
            var activeAssignments = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
                .ToList();
            if (activeAssignments.Any(x => x.Status == SupervisorAssignmentStatus.Accepted) &&
                request.Status != RegistrationStatus.Approved)
                throw new InvalidOperationException("An accepted Supervisor assignment is final; this registration can no longer be changed.");
            if (request.Status != RegistrationStatus.Approved)
            {
                foreach (var pendingAssignment in activeAssignments.Where(x => x.Status == SupervisorAssignmentStatus.PendingAcceptance))
                    pendingAssignment.Status = SupervisorAssignmentStatus.Cancelled;
            }
            registration.ReviewNotes = request.ReviewNotes?.Trim();

            if (request.Status == RegistrationStatus.Approved)
            {
                if (oldStatus != RegistrationStatus.Approved)
                {
                    // Legacy registrations may have been created for an individual before
                    // the group-based workflow was introduced. Resolve the current group
                    // membership as well so a late approval cannot give the same team two topics.
                    var effectiveGroupId = registration.GroupId ?? await _context.GroupMembers
                        .Where(m => m.StudentId == registration.StudentId)
                        .Select(m => (Guid?)m.GroupId)
                        .FirstOrDefaultAsync(cancellationToken);
                    var relatedStudentIds = effectiveGroupId.HasValue
                        ? await _context.GroupMembers.Where(m => m.GroupId == effectiveGroupId.Value)
                            .Select(m => m.StudentId).ToListAsync(cancellationToken)
                        : new List<Guid> { registration.StudentId };
                    if (effectiveGroupId.HasValue)
                        registration.GroupId = effectiveGroupId.Value;

                    var anotherApprovedRegistration = await _context.TopicRegistrations.AnyAsync(r =>
                        r.Id != registration.Id && r.Status == RegistrationStatus.Approved &&
                        ((effectiveGroupId.HasValue && r.GroupId == effectiveGroupId.Value) ||
                         (r.GroupId == null && relatedStudentIds.Contains(r.StudentId))), cancellationToken);
                    if (anotherApprovedRegistration)
                        throw new InvalidOperationException("This group or one of its members already has an approved topic registration.");

                    if (effectiveGroupId.HasValue)
                    {
                        var confirmedMemberCount = await _context.GroupMembers
                            .CountAsync(m => m.GroupId == effectiveGroupId.Value, cancellationToken);
                        var settings = await _context.SystemSettings.AsNoTracking()
                            .FirstOrDefaultAsync(x => x.Id == SystemSetting.SingletonId, cancellationToken);
                        var minimumMembers = settings?.MinMembers ?? 2;
                        var maximumMembers = settings?.MaxMembers ?? 4;
                        if (confirmedMemberCount < minimumMembers || confirmedMemberCount > maximumMembers)
                            throw new InvalidOperationException($"A group must contain between {minimumMembers} and {maximumMembers} confirmed members before its topic registration can be approved.");
                    }

                    var topicAlreadyAssigned = await _context.TopicRegistrations.AnyAsync(r =>
                        r.Id != registration.Id && r.TopicId == topicId && r.Status == RegistrationStatus.Approved,
                        cancellationToken);
                    if (topicAlreadyAssigned)
                        throw new InvalidOperationException("This official topic has already been assigned to another group.");

                    if (topic.CurrentSlots >= topic.MaxSlots)
                    {
                        throw new InvalidOperationException("Cannot approve registration because topic slots are already full.");
                    }

                    topic.CurrentSlots += 1;
                    topic.SupervisorId = null;
                    // Topic Management v1.2: Admin approval reserves the registration but
                    // does not close the Topic or lock the group. Those transitions happen
                    // only after the assigned Lecturer accepts the Supervisor assignment.
                    // The Supervisor Assignment / Accept workflow must complete that step.
                    registration.Status = RegistrationStatus.Approved;

                    var otherPendingRegistrations = await _context.TopicRegistrations
                        .Where(r => r.Id != registration.Id && r.TopicId == topicId &&
                            r.Status == RegistrationStatus.Pending)
                        .ToListAsync(cancellationToken);

                    foreach (var other in otherPendingRegistrations)
                    {
                        other.Status = RegistrationStatus.Rejected;
                        other.ReviewNotes = "System: Automatically rejected because another topic application for this group or member was approved.";
                    }
                }
            }
            else if (request.Status == RegistrationStatus.Rejected)
            {
                if (oldStatus == RegistrationStatus.Approved)
                {
                    topic.CurrentSlots = Math.Max(0, topic.CurrentSlots - 1);
                    // Registration review does not change the topic publication state; only release the reserved slot.
                    if (registration.GroupId.HasValue)
                    {
                        var previouslyApprovedGroup = await _context.StudentGroups.FirstOrDefaultAsync(
                            g => g.Id == registration.GroupId.Value, cancellationToken);
                        if (previouslyApprovedGroup is not null) previouslyApprovedGroup.IsLocked = false;
                    }
                }

                registration.Status = RegistrationStatus.Rejected;
            }
            else
            {
                if (oldStatus == RegistrationStatus.Approved)
                {
                    topic.CurrentSlots = Math.Max(0, topic.CurrentSlots - 1);
                    // Registration review does not change the topic publication state; only release the reserved slot.
                    if (registration.GroupId.HasValue)
                    {
                        var previouslyApprovedGroup = await _context.StudentGroups.FirstOrDefaultAsync(
                            g => g.Id == registration.GroupId.Value, cancellationToken);
                        if (previouslyApprovedGroup is not null) previouslyApprovedGroup.IsLocked = false;
                    }
                }

                registration.Status = RegistrationStatus.Pending;
            }

            if (oldStatus != registration.Status)
            {
                var notificationRecipients = registration.GroupId.HasValue
                    ? await _context.GroupMembers
                        .Where(member => member.GroupId == registration.GroupId.Value)
                        .Select(member => member.StudentId)
                        .ToListAsync(cancellationToken)
                    : new List<Guid> { registration.StudentId };

                if (!notificationRecipients.Contains(registration.StudentId))
                    notificationRecipients.Add(registration.StudentId);

                var statusText = registration.Status.ToString();
                _notificationService?.QueueForUsers(
                    notificationRecipients,
                    $"Topic application {statusText.ToLowerInvariant()}",
                    $"Your application for the topic {topic.Title} is now {statusText}." +
                    (string.IsNullOrWhiteSpace(registration.ReviewNotes) ? string.Empty : $" Review note: {registration.ReviewNotes}"),
                    "Topic",
                    "/student/applications",
                    "TopicRegistration",
                    registration.Id);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapRegistrationToDto(registration);
        });
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, IsActive = c.IsActive })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only administrators can manage categories.");
        return await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, IsActive = c.IsActive })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only administrators can create categories.");
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.");
        if (await _context.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower(), cancellationToken))
            throw new InvalidOperationException("A category with this name already exists.");
        var category = new Category { Name = name, IsActive = true };
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategoryDto { Id = category.Id, Name = category.Name, IsActive = category.IsActive };
    }

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_currentUserService.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only administrators can update categories.");
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            throw new KeyNotFoundException("Category was not found.");
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.");
        if (await _context.Categories.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower(), cancellationToken))
            throw new InvalidOperationException("A category with this name already exists.");
        if (!request.IsActive && category.IsActive)
        {
            var topicsLosingLastCategory = await _context.TopicCategories
                .Where(tc => tc.CategoryId == id)
                .Select(tc => tc.TopicId)
                .Where(topicId => !_context.TopicCategories.Any(other => other.TopicId == topicId &&
                    other.CategoryId != id && other.Category.IsActive))
                .Distinct().ToListAsync(cancellationToken);
            if (topicsLosingLastCategory.Count > 0)
                throw new InvalidOperationException("This category cannot be deactivated because it is the last active category of one or more topics.");
        }
        category.Name = name;
        category.IsActive = request.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        return new CategoryDto { Id = category.Id, Name = category.Name, IsActive = category.IsActive };
    }

    private async Task ValidateCategoryIdsAsync(
        IReadOnlyCollection<Guid>? categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds is null || categoryIds.Count == 0)
            throw new ArgumentException("Each topic must have at least one active category.");

        var distinctIds = categoryIds.Distinct().ToList();
        if (distinctIds.Count != categoryIds.Count)
        {
            throw new ArgumentException("CategoryIds must not contain duplicates.");
        }

        var validCount = await _context.Categories.CountAsync(
            category => distinctIds.Contains(category.Id) && category.IsActive,
            cancellationToken);

        if (validCount != distinctIds.Count)
        {
            throw new ArgumentException("One or more selected categories do not exist or are inactive.");
        }
    }

    private async Task EnsureActiveLecturerAsync(Guid lecturerId, CancellationToken cancellationToken)
    {
        var isLecturer = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AnyAsync(u => u.Id == lecturerId && !u.IsDeleted && u.AccountStatus == AccountStatus.Active &&
                u.UserRoles.Any(ur => ur.Role.Name == nameof(UserRole.Lecturer)), cancellationToken);
        if (!isLecturer)
            throw new ArgumentException("SupervisorId must reference an active lecturer account.");
    }

    private async Task AttachCategoriesAsync(
        Guid topicId,
        IReadOnlyCollection<Guid>? categoryIds,
        CancellationToken cancellationToken)
    {
        await ValidateCategoryIdsAsync(categoryIds, cancellationToken);

        if (categoryIds is null || categoryIds.Count == 0)
        {
            return;
        }

        _context.TopicCategories.AddRange(categoryIds.Select(categoryId => new TopicCategory
        {
            TopicId = topicId,
            CategoryId = categoryId
        }));
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static TopicDto MapToDto(Topic topic)
    {
        return new TopicDto
        {
            Id = topic.Id,
            Title = topic.Title,
            Description = topic.Description,
            Major = topic.Major,
            Domain = topic.Domain,
            MaxSlots = topic.MaxSlots,
            CurrentSlots = topic.CurrentSlots,
            Status = topic.Status,
            SupervisorId = topic.SupervisorId,
            SupervisorName = topic.Supervisor?.FullName ?? string.Empty,
            IsStudentProposal = topic.IsStudentProposal,
            IsLecturerProposal = topic.IsLecturerProposal,
            ProposedByLecturerId = topic.ProposedByLecturerId,
            ProposedByLecturerName = topic.ProposedByLecturer?.FullName,
            ProposedByGroupId = topic.ProposedByGroupId,
            ProposalUrl = topic.ProposalUrl,
            ProposalReviewNotes = topic.ProposalReviewNotes,
            ProposedByStudentId = topic.ProposedByStudentId,
            ProposedByStudentName = topic.ProposedByStudent?.FullName,
            Categories = topic.TopicCategories.Select(tc => new CategoryDto { Id = tc.CategoryId, Name = tc.Category?.Name ?? string.Empty, IsActive = tc.Category?.IsActive ?? false })
                .OrderBy(c => c.Name).ToList(),
            CreatedAt = topic.CreatedAt,
            UpdatedAt = topic.UpdatedAt
        };
    }

    private static TopicRegistrationDto MapRegistrationToDto(TopicRegistration registration)
    {
        return new TopicRegistrationDto
        {
            Id = registration.Id,
            TopicId = registration.TopicId,
            TopicTitle = registration.Topic?.Title ?? string.Empty,
            StudentId = registration.StudentId,
            GroupId = registration.GroupId,
            GroupName = registration.Group?.Name,
            GroupLeaderId = registration.Group?.LeaderId,
            StudentMembers = registration.Group?.Members.Select(m => new TopicRegistrationMemberDto
            {
                StudentId = m.StudentId,
                FullName = m.Student?.FullName ?? string.Empty,
                Email = m.Student?.Email ?? string.Empty
            }).OrderBy(m => m.FullName).ToList() ?? new List<TopicRegistrationMemberDto>(),
            StudentName = registration.Student?.FullName ?? string.Empty,
            StudentEmail = registration.Student?.Email ?? string.Empty,
            ProposalUrl = registration.ProposalUrl,
            IsStudentProposal = registration.Topic?.IsStudentProposal ?? false,
            Status = registration.Status,
            ReviewNotes = registration.ReviewNotes,
            CreatedAt = registration.CreatedAt,
            UpdatedAt = registration.UpdatedAt,
            AssignedSupervisorId = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
                .OrderByDescending(x => x.AssignedAt).Select(x => (Guid?)x.LecturerId).FirstOrDefault(),
            AssignedSupervisorName = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
                .OrderByDescending(x => x.AssignedAt).Select(x => x.Lecturer != null ? x.Lecturer.FullName : null).FirstOrDefault(),
            SupervisorAssignmentStatus = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
                .OrderByDescending(x => x.AssignedAt).Select(x => (SupervisorAssignmentStatus?)x.Status).FirstOrDefault(),
            SupervisorAssignedAt = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status != SupervisorAssignmentStatus.Cancelled)
                .OrderByDescending(x => x.AssignedAt).Select(x => (DateTimeOffset?)x.AssignedAt).FirstOrDefault(),
            SupervisorAcceptedAt = registration.SupervisorAssignments
                .Where(x => !x.IsDeleted && x.Status == SupervisorAssignmentStatus.Accepted)
                .OrderByDescending(x => x.AssignedAt).Select(x => x.AcceptedAt).FirstOrDefault()
        };
    }
}
