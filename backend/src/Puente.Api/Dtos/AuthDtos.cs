using System.ComponentModel.DataAnnotations;
using Puente.Api.Common.Validation;
using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed class RegisterStudentRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, PersonName]
    public string FirstName { get; set; } = string.Empty;

    [Required, PersonName]
    public string LastName { get; set; } = string.Empty;

    [Required, ChileanPhone]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public Guid InstitutionId { get; set; }

    [Required]
    public Guid CareerId { get; set; }

    public Guid? CommuneId { get; set; }

    [MaxLength(120), NoContactInfo]
    public string? CertificateFolio { get; set; }

    [MustBeTrue(ErrorMessage = "Debes declarar que eres mayor de edad.")]
    public bool AdultDeclaration { get; set; }

    [MustBeTrue(ErrorMessage = "Debes aceptar los términos y la política de privacidad.")]
    public bool AcceptTerms { get; set; }
}

public sealed class RegisterEmployerRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, ChileanPhone]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public EmployerType Type { get; set; }

    [Required, ChileanRut]
    public string Rut { get; set; } = string.Empty;

    [PersonName]
    public string? FirstName { get; set; }

    [PersonName]
    public string? LastName { get; set; }

    [MaxLength(200), NoContactInfo]
    public string? BusinessName { get; set; }

    [MaxLength(200), NoContactInfo]
    public string? LegalName { get; set; }

    public Guid? CommuneId { get; set; }

    [MustBeTrue(ErrorMessage = "Debes declarar que eres mayor de edad.")]
    public bool AdultDeclaration { get; set; }

    [MustBeTrue(ErrorMessage = "Debes aceptar los términos y la política de privacidad.")]
    public bool AcceptTerms { get; set; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Password { get; set; } = string.Empty;
}

public sealed class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed class LogoutRequest
{
    public string? RefreshToken { get; set; }
}

public sealed class ForgotPasswordRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;
}

public sealed class VerifyEmailRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener exactamente 6 dígitos.")]
    public string Code { get; set; } = string.Empty;
}

public sealed class ResendVerificationRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener exactamente 6 dígitos.")]
    public string Code { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    UserSummaryDto User);

/// <summary>
/// Respuesta del registro cuando el correo debe verificarse antes de iniciar sesión.
/// </summary>
public sealed record EmailVerificationChallengeDto(
    string Email,
    int ExpiresInSeconds,
    int ResendCooldownSeconds)
{
    public bool RequiresEmailVerification => true;
}

/// <summary>
/// Resultado interno del registro: sesión inmediata o desafío de verificación.
/// </summary>
public sealed record RegistrationResult(
    AuthResponse? Session,
    EmailVerificationChallengeDto? Verification);

public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string? Phone,
    string FirstName,
    string LastName,
    string FullName,
    string Role,
    AccountStatus Status,
    bool IsFlagged,
    bool HasStudentProfile,
    bool HasEmployerProfile,
    EmployerType? EmployerType,
    string? EmployerDisplayName,
    string? SuspensionMessage,
    bool EmailConfirmed);
