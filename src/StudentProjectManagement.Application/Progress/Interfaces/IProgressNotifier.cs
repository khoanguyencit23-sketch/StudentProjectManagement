namespace StudentProjectManagement.Application.Progress.Interfaces;

public sealed record ProgressNotification(
    Guid ProjectId,
    IReadOnlyCollection<Guid> RecipientIds,
    string Type,
    string Message);

/// <summary>
/// Điểm mở rộng cho mục 8 (Notification Rules). Bản mặc định chỉ ghi log;
/// có thể thay bằng thông báo trong hệ thống hoặc email mà không đổi nghiệp vụ.
/// </summary>
public interface IProgressNotifier
{
    Task NotifyAsync(ProgressNotification notification, CancellationToken cancellationToken = default);
}
