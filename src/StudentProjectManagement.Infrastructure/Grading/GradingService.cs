using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Grading.DTOs;
using StudentProjectManagement.Application.Grading.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.Infrastructure.Grading;

public class GradingService : IGradingService
{
    private readonly ApplicationDbContext _context;

    public GradingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> CreateCriteriaAsync(CreateCriteriaRequest request, CancellationToken cancellationToken = default)
    {
        var criteria = new EvaluationCriteria
        {
            Name = request.Name,
            MaxScore = request.MaxScore,
            Weight = request.Weight,
            Description = request.Description
        };
        _context.EvaluationCriteria.Add(criteria);
        await _context.SaveChangesAsync(cancellationToken);
        return criteria.Id;
    }

    public async Task<List<CriteriaDto>> GetAllCriteriaAsync(CancellationToken cancellationToken = default)
    {
        return await _context.EvaluationCriteria
            .AsNoTracking()
            .Select(c => new CriteriaDto
            {
                Id = c.Id,
                Name = c.Name,
                MaxScore = c.MaxScore,
                Weight = c.Weight
            }).ToListAsync(cancellationToken);
    }

    public async Task<Guid> SubmitGradeAsync(SubmitGradeRequest request, Guid evaluatorId, CancellationToken cancellationToken = default)
    {
        var exists = await _context.Grades.AnyAsync(g => g.StudentId == request.StudentId && g.TopicId == request.TopicId, cancellationToken);
        if (exists) throw new InvalidOperationException("This student was graded for this work.");

        var totalScore = request.Details.Sum(d => d.Score);

        var grade = new Grade
        {
            TopicId = request.TopicId,
            StudentId = request.StudentId,
            EvaluatorId = evaluatorId,
            TotalScore = totalScore,
            Feedback = request.Feedback,
            GradeDetails = request.Details.Select(d => new GradeDetail
            {
                CriteriaId = d.CriteriaId,
                Score = d.Score
            }).ToList()
        };

        _context.Grades.Add(grade);
        await _context.SaveChangesAsync(cancellationToken);
        return grade.Id;
    }

    public async Task<GradeResultDto?> GetStudentGradeAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var grade = await _context.Grades
            .AsNoTracking()
            .Include(g => g.GradeDetails)
                .ThenInclude(gd => gd.Criteria)
            .FirstOrDefaultAsync(g => g.StudentId == studentId, cancellationToken);

        if (grade == null) return null;

        return new GradeResultDto
        {
            GradeId = grade.Id,
            StudentId = grade.StudentId,
            TotalScore = grade.TotalScore,
            LetterGrade = grade.LetterGrade,
            IsPassed = grade.IsPassed,
            Feedback = grade.Feedback,
            Details = grade.GradeDetails.Select(d => new GradeDetailDto
            {
                CriteriaName = d.Criteria.Name,
                Score = d.Score
            }).ToList()
        };
    }
}
