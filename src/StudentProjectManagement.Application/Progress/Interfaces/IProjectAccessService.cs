using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Application.Progress.Interfaces;

public enum ProjectRole
{
    None = 0,
    Member = 1,
    Leader = 2,
    Supervisor = 3,
    Admin = 4
}

/// <summary>
/// Quyền của người dùng hiện tại trong MỘT dự án cụ thể. Phân quyền dựa trên ProjectId và quan hệ
/// thành viên (không chỉ dựa vào Role) theo mục 6 của tài liệu nghiệp vụ.
/// </summary>
public sealed record ProjectAccess(
    Guid ProjectId,
    string TopicTitle,
    TopicStatus TopicStatus,
    Guid SupervisorId,
    Guid? UserId,
    ProjectRole Role,
    Guid? GroupLeaderId,
    IReadOnlyCollection<Guid> MemberIds)
{
    public bool CanView => Role != ProjectRole.None;

    /// <summary>Supervisor của dự án (hoặc Admin) – quản lý Milestone, Task, review, feedback.</summary>
    public bool CanManage => Role is ProjectRole.Supervisor or ProjectRole.Admin;

    public bool IsLeader => Role == ProjectRole.Leader;

    public bool IsMember => Role is ProjectRole.Member or ProjectRole.Leader;

    /// <summary>Group Leader, Supervisor, Admin được xem chi tiết từng thành viên và từng Task.</summary>
    public bool CanSeeDetail => Role is ProjectRole.Leader or ProjectRole.Supervisor or ProjectRole.Admin;

    /// <summary>EX-PRO-09: dự án đã đóng/chưa vận hành chuyển sang chỉ đọc.</summary>
    public bool IsWritable => TopicStatus is TopicStatus.OpenForRegistration or TopicStatus.Assigned;

    public void EnsureWritable()
    {
        if (!IsWritable)
        {
            throw new InvalidOperationException(
                $"The project is read-only because its status is '{TopicStatus}'. Progress can no longer be created or updated.");
        }
    }
}

public interface IProjectAccessService
{
    /// <summary>Tính quyền của người dùng hiện tại; ném KeyNotFoundException nếu dự án không tồn tại.</summary>
    Task<ProjectAccess> GetAccessAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Ném UnauthorizedAccessException nếu không thuộc dự án.</summary>
    Task<ProjectAccess> EnsureCanViewAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Ném UnauthorizedAccessException nếu không phải Supervisor của dự án (hoặc Admin).</summary>
    Task<ProjectAccess> EnsureCanManageAsync(Guid projectId, CancellationToken cancellationToken = default);
}
