namespace StudentProjectManagement.Domain.Enums;

/// <summary>Overdue không phải trạng thái lưu trữ; hệ thống tính khi quá Deadline và chưa Completed.</summary>
public enum ProjectTaskStatus
{
    ToDo = 0,
    InProgress = 1,
    SubmittedForReview = 2,
    RevisionRequired = 3,
    Completed = 4,
    Blocked = 5
}
