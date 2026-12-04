namespace Puente.Api.Data.Entities;

public class Rating
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConnectionId { get; set; }
    public Connection Connection { get; set; } = null!;

    public Guid EvaluatorId { get; set; }
    public ApplicationUser Evaluator { get; set; } = null!;

    public Guid EvaluatedId { get; set; }
    public ApplicationUser Evaluated { get; set; } = null!;

    public TagTargetRole EvaluatorRole { get; set; }
    public int? Score { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Etiqueta única que un usuario entrega a otro. Un usuario puede acumular
/// etiquetas de distintos evaluadores, pero solo una de cada uno.
/// </summary>
public class AssignedTag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EvaluatorId { get; set; }
    public ApplicationUser Evaluator { get; set; } = null!;

    public Guid EvaluatedId { get; set; }
    public ApplicationUser Evaluated { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    public Guid? SourceConnectionId { get; set; }
    public Connection? SourceConnection { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Penalty
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public PenaltyType Type { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndsAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
