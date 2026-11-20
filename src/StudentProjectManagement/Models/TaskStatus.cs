namespace StudentProjectManagement.Models;

public enum TaskStatus
{
    ToDo = 0,
    InProgress = 1,
    SubmittedForReview = 2,
    RevisionRequired = 3,
    Completed = 4,
    Blocked = 5,
    Overdue = 6, // Derived for API display; never persisted as a task state.
    Uncomplete = 7
}
