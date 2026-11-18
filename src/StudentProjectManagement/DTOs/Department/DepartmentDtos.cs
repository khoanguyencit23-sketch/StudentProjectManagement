namespace StudentProjectManagement.DTOs.Department;

public sealed class DepartmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Head { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Students { get; set; }
    public int Lecturers { get; set; }
    public int Projects { get; set; }
    public string Status { get; set; } = "Active";
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class CreateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Head { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Head { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
