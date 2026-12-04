using Microsoft.AspNetCore.Identity;

namespace Puente.Api.Data.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public AccountStatus Status { get; set; } = AccountStatus.Activa;
    public DateTime? SuspendedUntil { get; set; }
    public string? SuspiciousReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public StudentProfile? StudentProfile { get; set; }
    public EmployerProfile? EmployerProfile { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<EmailVerificationCode> EmailVerificationCodes { get; set; } = new List<EmailVerificationCode>();
    public ICollection<PasswordResetCode> PasswordResetCodes { get; set; } = new List<PasswordResetCode>();
    public ICollection<StudentVerificationCode> StudentVerificationCodes { get; set; } = new List<StudentVerificationCode>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<Penalty> Penalties { get; set; } = new List<Penalty>();

    public string FullName => $"{FirstName} {LastName}".Trim();
}
