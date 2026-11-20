using System.Data;
using System.Text.Json;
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

    public TopicService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<PagedResult<TopicDto>> GetTopicsAsync(
        TopicFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .AsNoTracking()
            .AsQueryable();

        // Mặc định lọc bỏ các đề tài do sinh viên đề xuất khỏi danh sách đề tài công khai
        query = query.Where(t => !t.IsStudentProposal);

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
            query = query.Where(t => t.TopicCategories.Any(tc => categoryIds.Contains(tc.CategoryId) && tc.Category != null && tc.Category.IsActive));
        }

        if (request.OnlyAvailable == true)
        {
            query = query.Where(t => t.Status == TopicStatus.OpenForRegistration && t.CurrentSlots < t.MaxSlots);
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

    public async Task<TopicDto> GetTopicByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var topic = await _context.Topics
            .Include(t => t.Supervisor)
            .Include(t => t.ProposedByStudent)
            .Include(t => t.TopicCategories).ThenInclude(tc => tc.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{id}' was not found.");
        }

        if (topic.IsStudentProposal &&
            !string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            if (_currentUserService.UserId is not Guid viewerId)
                throw new UnauthorizedAccessException("Authentication is required to view this proposal.");

            var isProposerOrSupervisor =
                topic.ProposedByStudentId == viewerId || topic.SupervisorId == viewerId;
            var isAttachedStudent = await _context.TopicRegistrations.AnyAsync(
                r => r.TopicId == topic.Id && r.StudentId == viewerId,
                cancellationToken);

            if (!isProposerOrSupervisor && !isAttachedStudent)
                throw new UnauthorizedAccessException("This student-proposed topic is private.");
        }

        return MapToDto(topic);
    }

    public async Task<TopicDto> CreateTopicAsync(
        CreateTopicRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_currentUserService.UserId is not Guid currentUserId ||
            !string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Only Admin may create official topics.");
        }
        if (request.SupervisorId == Guid.Empty)
            throw new ArgumentException("An approved Lecturer must be selected as the topic Supervisor.");

        await EnsureEligibleSupervisorAsync(request.SupervisorId, cancellationToken);

        // Validate category references before creating the Topic so invalid requests
        // cannot leave an orphan Topic row behind.
        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);

        var topic = new Topic
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Major = request.Major.Trim(),
            Domain = request.Domain.Trim(),
            MaxSlots = request.MaxSlots,
            CurrentSlots = 0,
            Status = TopicStatus.OpenForRegistration,
            SupervisorId = request.SupervisorId
        };

        _context.Topics.Add(topic);
        await _context.SaveChangesAsync(cancellationToken);
        await AttachCategoriesAsync(topic.Id, request.CategoryIds, cancellationToken);

        await _context.Entry(topic)
            .Reference(t => t.Supervisor)
            .LoadAsync(cancellationToken);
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

        var isAdmin = string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
        if (!isAdmin)
            throw new UnauthorizedAccessException("Only Admin may update official topics.");

        if (request.MaxSlots < topic.CurrentSlots)
        {
            throw new ArgumentException($"MaxSlots ({request.MaxSlots}) cannot be less than CurrentSlots ({topic.CurrentSlots}).");
        }

        // Validate before changing Topic fields or removing existing links.
        if (request.CategoryIds is not null)
        {
            await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);
        }

        topic.Title = request.Title.Trim();
        topic.Description = request.Description.Trim();
        topic.Major = request.Major.Trim();
        topic.Domain = request.Domain.Trim();
        topic.MaxSlots = request.MaxSlots;

        if (request.SupervisorId.HasValue && request.SupervisorId.Value != topic.SupervisorId)
        {
            await EnsureEligibleSupervisorAsync(request.SupervisorId.Value, cancellationToken);
            topic.SupervisorId = request.SupervisorId.Value;
        }

        if (request.Status.HasValue)
        {
            if (request.Status.Value is TopicStatus.OpenForRegistration or TopicStatus.Closed)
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

        await _context.Entry(topic).Collection(t => t.TopicCategories).Query()
            .Include(tc => tc.Category).LoadAsync(cancellationToken);
        return MapToDto(topic);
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

        var isAdmin = string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase);
        if (!isAdmin)
            throw new UnauthorizedAccessException("Only Admin may delete official topics.");

        var hasRegistrations = await _context.TopicRegistrations
            .AnyAsync(r => r.TopicId == id, cancellationToken);
        var hasDefenseSlots = await _context.DefenseSlots
            .AnyAsync(s => s.TopicRegistration != null && s.TopicRegistration.TopicId == id, cancellationToken);

        if (topic.CurrentSlots > 0 || hasRegistrations || hasDefenseSlots)
            throw new InvalidOperationException("A topic with registrations or defense history cannot be physically deleted. Close or archive it instead.");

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

        var topic = await _context.Topics
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);

        if (topic is null)
        {
            throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");
        }

        if (topic.Status != TopicStatus.OpenForRegistration || topic.CurrentSlots >= topic.MaxSlots)
        {
            throw new InvalidOperationException("Topic is not open or available for registration.");
        }

        var hasApproved = await _context.TopicRegistrations
            .AnyAsync(r => r.StudentId == studentId && r.Status == RegistrationStatus.Approved, cancellationToken);

        if (hasApproved)
        {
            throw new InvalidOperationException("Student already has an approved topic registration in the system.");
        }

        var hasPendingForThisTopic = await _context.TopicRegistrations
            .AnyAsync(r => r.TopicId == topicId && r.StudentId == studentId && r.Status == RegistrationStatus.Pending, cancellationToken);

        if (hasPendingForThisTopic)
        {
            throw new InvalidOperationException("Student already has a pending registration for this topic.");
        }

        var registration = new TopicRegistration
        {
            TopicId = topicId,
            StudentId = studentId,
            ProposalUrl = request.ProposalUrl.Trim(),
            Status = RegistrationStatus.Pending
        };

        _context.TopicRegistrations.Add(registration);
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
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        // Validate before creating either the proposed Topic or its registration.
        await ValidateCategoryIdsAsync(request.CategoryIds, cancellationToken);

        var hasApproved = await _context.TopicRegistrations
            .AnyAsync(r => r.StudentId == studentId && r.Status == RegistrationStatus.Approved, cancellationToken);

        if (hasApproved)
        {
            throw new InvalidOperationException("Student already has an approved topic registration in the system.");
        }

        var supervisorExists = await _context.Users
            .AnyAsync(u => u.Id == request.SupervisorId, cancellationToken);

        if (!supervisorExists)
        {
            throw new KeyNotFoundException($"Supervisor with ID '{request.SupervisorId}' was not found.");
        }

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
                ProposalUrl = request.ProposalUrl.Trim(),
                Status = RegistrationStatus.Pending
            };

            _context.TopicRegistrations.Add(registration);
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            await _context.Entry(registration)
                .Reference(r => r.Topic)
                .LoadAsync(cancellationToken);

            await _context.Entry(registration)
                .Reference(r => r.Student)
                .LoadAsync(cancellationToken);

            return MapRegistrationToDto(registration);
        });
    }

    public async Task<IReadOnlyCollection<LecturerOptionDto>> GetLecturersAsync(
        CancellationToken cancellationToken = default)
    {
        var lecturerRoleName = nameof(UserRole.Lecturer);
        var lecturers = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == lecturerRoleName) &&
                        u.AccountStatus == AccountStatus.Active &&
                        u.ApprovalStatus == ApprovalStatus.Approved &&
                        u.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                        !u.IsDeleted)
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

        var isAssignedCommitteeMember = currentUserId is Guid lecturerId &&
            await _context.DefenseSlots.AnyAsync(
                slot => slot.TopicRegistration != null &&
                        slot.TopicRegistration.TopicId == topicId &&
                        slot.Committee != null &&
                        slot.Committee.Members.Any(member => member.LecturerId == lecturerId &&
                            (member.MemberRole == "Chairman" || member.MemberRole == "Reviewer")),
                cancellationToken);

        if (!isAdmin && topic.SupervisorId != currentUserId && !isAssignedCommitteeMember)
        {
            throw new UnauthorizedAccessException("Only the topic supervisor, assigned Chairman/Reviewer or an administrator can view registrations for this topic.");
        }

        var registrations = await _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .Where(r => r.TopicId == topicId)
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

        var registrations = await _context.TopicRegistrations
            .Include(r => r.Topic)
            .Include(r => r.Student)
            .Where(r => r.StudentId == studentId)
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
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(r => r.Topic != null && r.Topic.SupervisorId == currentUserId);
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
        var actorId = _currentUserService.UserId
            ?? throw new UnauthorizedAccessException("An authenticated administrator is required.");
        if (!string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only Admin may approve or reject a topic registration.");

        if (!Enum.IsDefined(request.Status))
            throw new ArgumentException("Registration status is invalid.");
        if (request.Status == RegistrationStatus.Rejected &&
            string.IsNullOrWhiteSpace(request.ReviewNotes))
            throw new ArgumentException("A rejection reason is required.");

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            // Re-read both rows after entering the serializable transaction so a concurrent
            // approval cannot rely on an earlier stale topic capacity/status check.
            var topic = await _context.Topics
                .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken)
                ?? throw new KeyNotFoundException($"Topic with ID '{topicId}' was not found.");

            var registration = await _context.TopicRegistrations
                .Include(r => r.Student)
                .Include(r => r.Topic)
                .FirstOrDefaultAsync(r => r.Id == registrationId && r.TopicId == topicId, cancellationToken)
                ?? throw new KeyNotFoundException($"Registration with ID '{registrationId}' was not found for this topic.");

            var oldStatus = registration.Status;
            var oldTopicStatus = topic.Status;
            var oldCurrentSlots = topic.CurrentSlots;
            registration.ReviewNotes = request.ReviewNotes?.Trim();

            if (request.Status == RegistrationStatus.Approved)
            {
                if (oldStatus != RegistrationStatus.Approved)
                {
                    if (topic.Status is not (TopicStatus.OpenForRegistration or TopicStatus.PendingApproval) ||
                        topic.CurrentSlots >= topic.MaxSlots)
                    {
                        throw new InvalidOperationException("Cannot approve registration because the topic is not open or has no remaining capacity.");
                    }

                    topic.CurrentSlots += 1;
                    if (!topic.IsStudentProposal && topic.CurrentSlots >= topic.MaxSlots)
                        topic.Status = TopicStatus.Assigned;

                    registration.Status = RegistrationStatus.Approved;

                    var otherPendingRegistrations = await _context.TopicRegistrations
                        .Where(r => r.StudentId == registration.StudentId &&
                                    r.Id != registration.Id &&
                                    r.Status == RegistrationStatus.Pending)
                        .ToListAsync(cancellationToken);

                    foreach (var other in otherPendingRegistrations)
                    {
                        var previousStatus = other.Status;
                        other.Status = RegistrationStatus.Rejected;
                        other.ReviewNotes = "System: Automatically rejected because another topic application was approved.";
                        _context.AuditLogs.Add(new AuditLog
                        {
                            ActorUserId = actorId,
                            Action = "TOPIC_REGISTRATION_AUTO_REJECTED",
                            EntityName = "TopicRegistration",
                            EntityId = other.Id,
                            BeforeData = JsonSerializer.Serialize(new { Status = previousStatus.ToString() }),
                            AfterData = JsonSerializer.Serialize(new
                            {
                                Status = other.Status.ToString(),
                                Reason = other.ReviewNotes,
                                ApprovedRegistrationId = registration.Id
                            })
                        });
                    }
                }
            }
            else if (request.Status == RegistrationStatus.Rejected)
            {
                if (oldStatus == RegistrationStatus.Approved)
                {
                    topic.CurrentSlots = Math.Max(0, topic.CurrentSlots - 1);
                    if (topic.Status == TopicStatus.Assigned && topic.CurrentSlots < topic.MaxSlots)
                        topic.Status = topic.IsStudentProposal ? TopicStatus.PendingApproval : TopicStatus.OpenForRegistration;
                }

                registration.Status = RegistrationStatus.Rejected;
            }
            else
            {
                if (oldStatus == RegistrationStatus.Approved)
                {
                    topic.CurrentSlots = Math.Max(0, topic.CurrentSlots - 1);
                    if (topic.Status == TopicStatus.Assigned && topic.CurrentSlots < topic.MaxSlots)
                        topic.Status = topic.IsStudentProposal ? TopicStatus.PendingApproval : TopicStatus.OpenForRegistration;
                }

                registration.Status = RegistrationStatus.Pending;
            }

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = request.Status switch
                {
                    RegistrationStatus.Approved => "TOPIC_REGISTRATION_APPROVED",
                    RegistrationStatus.Rejected => "TOPIC_REGISTRATION_REJECTED",
                    _ => "TOPIC_REGISTRATION_RETURNED_TO_PENDING"
                },
                EntityName = "TopicRegistration",
                EntityId = registration.Id,
                BeforeData = JsonSerializer.Serialize(new
                {
                    RegistrationStatus = oldStatus.ToString(),
                    TopicStatus = oldTopicStatus.ToString(),
                    CurrentSlots = oldCurrentSlots
                }),
                AfterData = JsonSerializer.Serialize(new
                {
                    RegistrationStatus = registration.Status.ToString(),
                    TopicStatus = topic.Status.ToString(),
                    topic.CurrentSlots,
                    Reason = registration.ReviewNotes
                })
            });

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapRegistrationToDto(registration);
        });
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, IsActive = c.IsActive })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetManageCategoriesAsync(CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        return await _context.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, IsActive = c.IsActive })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> CreateCategoryAsync(string name, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 100)
            throw new ArgumentException("Category name must contain 1-100 characters.");

        if (await _context.Categories.AnyAsync(c => c.Name == normalizedName, cancellationToken))
            throw new InvalidOperationException("A category with this name already exists.");

        var category = new Category { Name = normalizedName, IsActive = true };
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategoryDto { Id = category.Id, Name = category.Name, IsActive = category.IsActive };
    }

    public async Task<CategoryDto> SetCategoryActiveAsync(Guid categoryId, bool isActive, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Category not found.");

        if (category.IsActive != isActive)
        {
            category.IsActive = isActive;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new CategoryDto { Id = category.Id, Name = category.Name, IsActive = category.IsActive };
    }

    private void EnsureAdmin()
    {
        if (!string.Equals(_currentUserService.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only Admin may manage categories.");
    }

    private async Task EnsureEligibleSupervisorAsync(Guid supervisorId, CancellationToken cancellationToken)
    {
        var lecturerRole = nameof(UserRole.Lecturer);
        var eligible = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AnyAsync(u => u.Id == supervisorId &&
                           u.AccountStatus == AccountStatus.Active &&
                           u.ApprovalStatus == ApprovalStatus.Approved &&
                           u.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                           u.UserRoles.Any(ur => ur.Role.Name == lecturerRole),
                      cancellationToken);

        if (!eligible)
            throw new ArgumentException("The selected Supervisor must be an active, approved and email-verified Lecturer.");
    }

    private async Task ValidateCategoryIdsAsync(
        IReadOnlyCollection<Guid>? categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds is null || categoryIds.Count == 0)
            throw new ArgumentException("Every topic and proposal must have at least one active category.");

        var distinctIds = categoryIds.Distinct().ToList();
        if (distinctIds.Count != categoryIds.Count)
        {
            throw new ArgumentException("CategoryIds must not contain duplicates.");
        }

        var validCount = await _context.Categories.CountAsync(
            category => distinctIds.Contains(category.Id) && category.IsActive,
            cancellationToken);

        if (validCount != distinctIds.Count)
            throw new ArgumentException("All selected categories must exist and be Active.");
    }

    private async Task AttachCategoriesAsync(
        Guid topicId,
        IReadOnlyCollection<Guid>? categoryIds,
        CancellationToken cancellationToken)
    {
        await ValidateCategoryIdsAsync(categoryIds, cancellationToken);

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
            StudentName = registration.Student?.FullName ?? string.Empty,
            StudentEmail = registration.Student?.Email ?? string.Empty,
            ProposalUrl = registration.ProposalUrl,
            IsStudentProposal = registration.Topic?.IsStudentProposal ?? false,
            Status = registration.Status,
            ReviewNotes = registration.ReviewNotes,
            CreatedAt = registration.CreatedAt,
            UpdatedAt = registration.UpdatedAt
        };
    }
}
