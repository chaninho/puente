namespace Puente.Api.Data.Entities;

public class Proposal
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? OfferId { get; set; }
    public Offer? Offer { get; set; }

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid EmployerId { get; set; }
    public EmployerProfile Employer { get; set; } = null!;

    public ProposalOrigin Origin { get; set; }
    public ProposalStatus Status { get; set; } = ProposalStatus.Pendiente;
    public string? EstimatedContactTime { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }

    public OfferApplication? Application { get; set; }
    public Connection? Connection { get; set; }
}

public class Connection
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProposalId { get; set; }
    public Proposal Proposal { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid EmployerId { get; set; }
    public EmployerProfile Employer { get; set; } = null!;

    public Guid? OfferId { get; set; }
    public Offer? Offer { get; set; }

    public ConnectionModality Modality { get; set; }
    public ConnectionStatus Status { get; set; } = ConnectionStatus.EnCurso;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime AcceptedAt { get; set; } = DateTime.UtcNow;

    public bool? StudentContacted { get; set; }
    public DateTime? StudentRespondedAt { get; set; }

    public bool? EmployerAgreement { get; set; }
    public DateTime? EmployerRespondedAt { get; set; }

    public DateTime? RatingAvailableAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string? CloseReason { get; set; }

    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
