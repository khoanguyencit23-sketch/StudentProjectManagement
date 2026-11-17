using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StudentProjectManagement.Application.Grading.DTOs;

public class CriteriaDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double MaxScore { get; set; }
    public double Weight { get; set; }
}

public class GradeResultDto
{
    public Guid GradeId { get; set; }
    public Guid StudentId { get; set; }
    public double TotalScore { get; set; }
    public string LetterGrade { get; set; } = string.Empty;
    public bool IsPassed { get; set; }
    public string? Feedback { get; set; }
    public List<GradeDetailDto> Details { get; set; } = new();
}

public class GradeDetailDto
{
    public string CriteriaName { get; set; } = string.Empty;
    public double Score { get; set; }
}
