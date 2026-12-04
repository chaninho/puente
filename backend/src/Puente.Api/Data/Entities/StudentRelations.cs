namespace Puente.Api.Data.Entities;

public class StudentAvailability
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    /// <summary>1 = lunes, 7 = domingo.</summary>
    public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class StudentCategory
{
    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}

public class StudentLanguage
{
    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;
    public Guid LanguageId { get; set; }
    public Language Language { get; set; } = null!;
}
