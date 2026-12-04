namespace Puente.Api.Data.Entities;

/// <summary>
/// Código enviado al correo institucional para verificar la condición de estudiante.
/// Solo se guarda el hash, nunca el código en claro.
/// </summary>
public class StudentVerificationCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ConsumedAt { get; set; }
    public int Attempts { get; set; }
}
