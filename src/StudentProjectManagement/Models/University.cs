namespace StudentProjectManagement.Models;

public sealed class University : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<UniversityEmailDomain> EmailDomains { get; set; } =
        new List<UniversityEmailDomain>();

    public ICollection<User> Users { get; set; } = new List<User>();
}
