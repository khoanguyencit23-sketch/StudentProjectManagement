using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using StudentProjectManagement.Domain.Common;

namespace StudentProjectManagement.Domain.Entities;

public class Grade : BaseEntity
{
    public Guid TopicId { get; set; }
    public Topic Topic { get; set; } = null!;
    public Guid StudentId { get; set; }
    public User Student { get; set; } = null!;
    public Guid EvaluatorId { get; set; }
    public User Evaluator { get; set; } = null!;
    public double TotalScore { get; set; }
    public string? Feedback { get; set; }

    public ICollection<GradeDetail> GradeDetails { get; set; } = new List<GradeDetail>();

    public string LetterGrade => TotalScore switch
    {
        >= 85 => "A",
        >= 70 => "B",
        >= 55 => "C",
        >= 50 => "D",
        _ => "F"
    };
    public bool IsPassed => TotalScore >= 50;
}
