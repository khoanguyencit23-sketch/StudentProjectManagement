namespace StudentProjectManagement.Domain.Enums;

/// <summary>
/// Trạng thái bài nộp milestone.
/// Pending (chờ giảng viên đánh giá) → Approved | Rejected.
/// Rejected → Pending khi sinh viên nộp lại trước deadline.
/// </summary>
public enum SubmissionStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
