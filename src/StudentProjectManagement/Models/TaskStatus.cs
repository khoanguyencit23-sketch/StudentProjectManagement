namespace StudentProjectManagement.Models;

/// <summary>Trạng thái nghiệp vụ của Task. Overdue là cờ cảnh báo tính toán, không phải trạng thái lưu DB.</summary>
public enum TaskStatus
{
    ToDo = 0,
    InProgress = 1,
    Completed = 2,
    Uncomplete = 3,
    Blocked = 4
}
