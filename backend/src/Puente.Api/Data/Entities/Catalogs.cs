namespace Puente.Api.Data.Entities;

public class Institution
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public InstitutionType Type { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InstitutionalDomain> Domains { get; set; } = new List<InstitutionalDomain>();
    public ICollection<StudentProfile> Students { get; set; } = new List<StudentProfile>();
}

public class InstitutionalDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;
    public string Domain { get; set; } = string.Empty;
}

public class Commune
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class Career
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<StudentProfile> Students { get; set; } = new List<StudentProfile>();
    public ICollection<OfferCareer> OfferCareers { get; set; } = new List<OfferCareer>();
}

public class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<OfferCategory> OfferCategories { get; set; } = new List<OfferCategory>();
    public ICollection<StudentCategory> Students { get; set; } = new List<StudentCategory>();
}

public class Language
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<StudentLanguage> Students { get; set; } = new List<StudentLanguage>();
}

public class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = string.Empty;
    public TagTargetRole TargetRole { get; set; }
    public TagType Type { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<AssignedTag> Assignments { get; set; } = new List<AssignedTag>();
}
