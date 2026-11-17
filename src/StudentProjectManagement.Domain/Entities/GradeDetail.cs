using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using StudentProjectManagement.Domain.Common;

namespace StudentProjectManagement.Domain.Entities;

public class GradeDetail : BaseEntity
{
    public Guid GradeId { get; set; }
    public Grade Grade { get; set; } = null!;

    public Guid CriteriaId { get; set; }
    public EvaluationCriteria Criteria { get; set; } = null!;

    public double Score { get; set; }
}
