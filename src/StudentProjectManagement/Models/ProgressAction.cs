namespace StudentProjectManagement.Domain.Enums;

public enum ProgressAction
{
    MilestoneCreated = 0,
    MilestoneUpdated = 1,
    MilestoneDeadlineChanged = 2,
    MilestoneCompleted = 3,
    TaskCreated = 10,
    TaskUpdated = 11,
    TaskReassigned = 12,
    TaskDeadlineChanged = 13,
    TaskProgressUpdated = 14,
    TaskBlocked = 15,
    TaskSubmittedForReview = 16,
    TaskCompleted = 17,
    TaskRevisionRequested = 18,
    FeedbackAdded = 20
}
