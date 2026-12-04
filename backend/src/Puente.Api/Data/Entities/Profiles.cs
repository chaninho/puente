namespace Puente.Api.Data.Entities;

public class StudentProfile
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid InstitutionId { get; set; }
    public Institution Institution { get; set; } = null!;

    public Guid CareerId { get; set; }
    public Career Career { get; set; } = null!;

    public Guid? CommuneId { get; set; }
    public Commune? Commune { get; set; }

    public Guid? PhotoFileId { get; set; }
    public StoredFile? PhotoFile { get; set; }

    public Guid? CertificateFileId { get; set; }
    public StoredFile? CertificateFile { get; set; }

    public string? CertificateFolio { get; set; }
    public string? Biography { get; set; }
    public DateTime? StudentVerifiedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<StudentAvailability> Availabilities { get; set; } = new List<StudentAvailability>();
    public ICollection<StudentCategory> Categories { get; set; } = new List<StudentCategory>();
    public ICollection<StudentLanguage> Languages { get; set; } = new List<StudentLanguage>();
    public ICollection<OfferApplication> Applications { get; set; } = new List<OfferApplication>();
    public ICollection<Proposal> Proposals { get; set; } = new List<Proposal>();
    public ICollection<Connection> Connections { get; set; } = new List<Connection>();
    public QuotaBalance? QuotaBalance { get; set; }
    public Subscription? Subscription { get; set; }
    public ICollection<QuotaConsumption> QuotaConsumptions { get; set; } = new List<QuotaConsumption>();
}

public class EmployerProfile
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public EmployerType Type { get; set; }
    public string Rut { get; set; } = string.Empty;
    public string? BusinessName { get; set; }
    public string? LegalName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public Guid? CommuneId { get; set; }
    public Commune? Commune { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Offer> Offers { get; set; } = new List<Offer>();
    public ICollection<Proposal> Proposals { get; set; } = new List<Proposal>();
    public ICollection<Connection> Connections { get; set; } = new List<Connection>();
}
