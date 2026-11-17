using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using StudentProjectManagement.Domain.Common;

namespace StudentProjectManagement.Domain.Entities;

public class EvaluationCriteria : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public double MaxScore { get; set; }
    public double Weight { get; set; }
    public string? Description { get; set; }
}
