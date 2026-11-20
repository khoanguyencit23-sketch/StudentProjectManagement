<<<<<<< HEAD
namespace StudentProjectManagement.Models;
=======
<<<<<<< HEAD:src/StudentProjectManagement/Models/TaskFeedback.cs
namespace StudentProjectManagement.Models;
=======
using StudentProjectManagement.Domain.Common;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.Domain.Entities;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Domain/Entities/TaskFeedback.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306

public sealed class TaskFeedback : BaseEntity
{
    public Guid TaskId { get; set; }
<<<<<<< HEAD
    public Guid AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public ProjectTask? Task { get; set; }
=======
<<<<<<< HEAD:src/StudentProjectManagement/Models/TaskFeedback.cs
    public Guid AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public ProjectTask? Task { get; set; }
=======

    public Guid AuthorId { get; set; }

    public FeedbackKind Kind { get; set; } = FeedbackKind.Comment;

    public string Content { get; set; } = string.Empty;

    public ProjectTask? Task { get; set; }

    public User? Author { get; set; }
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Domain/Entities/TaskFeedback.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
}
