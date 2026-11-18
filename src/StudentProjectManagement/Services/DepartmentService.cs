using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Department;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.Services;

public sealed class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _context;

    public DepartmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        // Kiểm tra và seed các khoa ban đầu nếu bảng còn trống
        var count = await _context.Departments.CountAsync(cancellationToken);
        if (count == 0)
        {
            var seedDepartments = new List<Department>
            {
                new() { Name = "Computer Science", Code = "CS", HeadLecturerName = "Dr. Nguyen Van B", Description = "Faculty of Computer Science and Software Engineering", IsActive = true },
                new() { Name = "Information Technology", Code = "IT", HeadLecturerName = "Dr. Tran Van C", Description = "Faculty of Information Technology and Networks", IsActive = true },
                new() { Name = "Business Administration", Code = "BA", HeadLecturerName = "Dr. Le Thi N", Description = "Faculty of Business Administration and Management", IsActive = true },
                new() { Name = "Electrical Engineering", Code = "EE", HeadLecturerName = "Dr. Pham Van K", Description = "Faculty of Electrical and Electronics Engineering", IsActive = true }
            };
            _context.Departments.AddRange(seedDepartments);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var departments = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        // Lấy dữ liệu người dùng và đề tài để tổng hợp thống kê
        var users = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var topics = await _context.Topics
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var studentRole = nameof(UserRole.Student);
        var lecturerRole = nameof(UserRole.Lecturer);

        return departments.Select(d =>
        {
            var studentsCount = users.Count(u =>
                u.UserRoles.Any(ur => ur.Role.Name == studentRole) &&
                (string.Equals(u.Department, d.Name, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(u.Department, d.Code, StringComparison.OrdinalIgnoreCase)));

            var lecturersCount = users.Count(u =>
                u.UserRoles.Any(ur => ur.Role.Name == lecturerRole) &&
                (string.Equals(u.Department, d.Name, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(u.Department, d.Code, StringComparison.OrdinalIgnoreCase)));

            var projectsCount = topics.Count(t =>
                string.Equals(t.Major, d.Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.Major, d.Code, StringComparison.OrdinalIgnoreCase));

            return new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Code = d.Code,
                Head = d.HeadLecturerName ?? "—",
                Description = d.Description,
                Students = studentsCount,
                Lecturers = lecturersCount,
                Projects = projectsCount,
                Status = d.IsActive ? "Active" : "Inactive",
                CreatedAt = d.CreatedAt
            };
        }).ToList();
    }

    public async Task<DepartmentDto> GetDepartmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var d = await _context.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Department with ID '{id}' was not found.");

        return new DepartmentDto
        {
            Id = d.Id,
            Name = d.Name,
            Code = d.Code,
            Head = d.HeadLecturerName ?? "—",
            Description = d.Description,
            Status = d.IsActive ? "Active" : "Inactive",
            CreatedAt = d.CreatedAt
        };
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Departments
            .AnyAsync(d => d.Code.ToLower() == request.Code.Trim().ToLower(), cancellationToken);
        if (existing)
            throw new InvalidOperationException($"A department with code '{request.Code.Trim()}' already exists.");

        var dept = new Department
        {
            Name = request.Name.Trim(),
            Code = request.Code.Trim().ToUpperInvariant(),
            HeadLecturerName = request.Head?.Trim(),
            Description = request.Description?.Trim(),
            IsActive = request.IsActive
        };

        _context.Departments.Add(dept);
        await _context.SaveChangesAsync(cancellationToken);

        return new DepartmentDto
        {
            Id = dept.Id,
            Name = dept.Name,
            Code = dept.Code,
            Head = dept.HeadLecturerName ?? "—",
            Description = dept.Description,
            Status = dept.IsActive ? "Active" : "Inactive",
            CreatedAt = dept.CreatedAt
        };
    }

    public async Task<DepartmentDto> UpdateDepartmentAsync(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var dept = await _context.Departments
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Department with ID '{id}' was not found.");

        dept.Name = request.Name.Trim();
        dept.Code = request.Code.Trim().ToUpperInvariant();
        dept.HeadLecturerName = request.Head?.Trim();
        dept.Description = request.Description?.Trim();
        dept.IsActive = request.IsActive;

        await _context.SaveChangesAsync(cancellationToken);

        return new DepartmentDto
        {
            Id = dept.Id,
            Name = dept.Name,
            Code = dept.Code,
            Head = dept.HeadLecturerName ?? "—",
            Description = dept.Description,
            Status = dept.IsActive ? "Active" : "Inactive",
            CreatedAt = dept.CreatedAt
        };
    }

    public async Task DeleteDepartmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dept = await _context.Departments
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Department with ID '{id}' was not found.");

        _context.Departments.Remove(dept);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
