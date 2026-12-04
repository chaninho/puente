namespace Puente.Api.Data.Entities;

/// <summary>
/// Saldo de cupos de un estudiante (equivalente a CUPO_SALDO).
/// El prototipo no lo limita: el servicio activo es un no-op.
/// </summary>
public class QuotaBalance
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public int Balance { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Consumo de un cupo. La restricción única por conexión evita descontar dos veces.
/// </summary>
public class QuotaConsumption
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid? ConnectionId { get; set; }
    public Connection? Connection { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Inactiva;
    public string Provider { get; set; } = "Stripe";
    public string? ExternalCustomerId { get; set; }
    public string? ExternalSubscriptionId { get; set; }
    public DateTime? CurrentPeriodStart { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Evento recibido desde el proveedor de pagos. Sirve para idempotencia cuando se active Stripe.
/// </summary>
public class BillingEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Provider { get; set; } = "Stripe";
    public string ExternalEventId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public BillingEventStatus Status { get; set; } = BillingEventStatus.Pendiente;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
