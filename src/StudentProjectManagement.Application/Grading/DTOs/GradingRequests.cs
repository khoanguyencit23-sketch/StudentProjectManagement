using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.Application.Grading.DTOs;

public class CreateCriteriaRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, Range(0, 10)]
    public double MaxScore { get; set; }

    [Required, Range(0, 100)]
    public double Weight { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class SubmitGradeRequest
{
    [Required]
    public Guid TopicId { get; set; }

    [Required]
    public Guid StudentId { get; set; }

    [MaxLength(1000)]
    public string? Feedback { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Require atleast 1 citeria.")]
    public List<GradeDetailRequest> Details { get; set; } = new();
}

public class GradeDetailRequest
{
    [Required]
    public Guid CriteriaId { get; set; }

    [Required, Range(0, 10)]
    public double Score { get; set; }
}
