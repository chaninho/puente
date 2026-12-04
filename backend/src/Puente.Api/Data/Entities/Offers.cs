namespace Puente.Api.Data.Entities;

public class Offer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EmployerId { get; set; }
    public EmployerProfile Employer { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public OfferType Type { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid CommuneId { get; set; }
    public Commune Commune { get; set; } = null!;

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? ApproximateDuration { get; set; }
    public int? WorkDaysCount { get; set; }
    public bool IsIndefinite { get; set; }
    public bool IsScheduleFlexible { get; set; }

    public decimal? Amount { get; set; }
    public PaymentUnit? PaymentUnit { get; set; }
    public bool IsNegotiable { get; set; }

    public OfferStatus Status { get; set; } = OfferStatus.Abierta;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<OfferAvailability> Availabilities { get; set; } = new List<OfferAvailability>();
    public ICollection<OfferCategory> Categories { get; set; } = new List<OfferCategory>();
    public ICollection<OfferCareer> Careers { get; set; } = new List<OfferCareer>();
    public ICollection<OfferApplication> Applications { get; set; } = new List<OfferApplication>();
    public ICollection<Proposal> Proposals { get; set; } = new List<Proposal>();
    public ICollection<Connection> Connections { get; set; } = new List<Connection>();
}

public class OfferCategory
{
    public Guid OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}

public class OfferCareer
{
    public Guid OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public Guid CareerId { get; set; }
    public Career Career { get; set; } = null!;
}

public class OfferAvailability
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    /// <summary>1 = lunes, 7 = domingo.</summary>
    public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class OfferApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pendiente;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Guid? ProposalId { get; set; }
    public Proposal? Proposal { get; set; }
}
