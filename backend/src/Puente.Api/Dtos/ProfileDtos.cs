using System.ComponentModel.DataAnnotations;
using Puente.Api.Common.Validation;
using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed record NamedItemDto(Guid Id, string Name);

public sealed record CommuneDto(Guid Id, string Name, string Region);

public sealed record InstitutionDto(Guid Id, string Name, InstitutionType Type, IReadOnlyList<string> Domains);

public sealed record TagDto(Guid Id, string Text, TagTargetRole TargetRole, TagType Type);

public sealed record AvailabilityItemDto(
    int DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);

public sealed class UpdateAvailabilityRequest
{
    [MaxLength(30)]
    public List<AvailabilityItemDto> Items { get; set; } = [];
}

public sealed class UpdateStudentRequest
{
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

    [MaxLength(1200), NoContactInfo]
    public string? Biography { get; set; }

    [MaxLength(3)]
    public List<Guid> CategoryIds { get; set; } = [];

    [MaxLength(3)]
    public List<Guid> LanguageIds { get; set; } = [];
}

public sealed record StudentMeDto(
    Guid UserId,
    string Email,
    string? Phone,
    string FirstName,
    string LastName,
    Guid InstitutionId,
    string Institution,
    Guid CareerId,
    string Career,
    Guid? CommuneId,
    string? Commune,
    string? CertificateFolio,
    string? Biography,
    Guid? PhotoFileId,
    Guid? CertificateFileId,
    DateTime? StudentVerifiedAt,
    IReadOnlyList<NamedItemDto> Categories,
    IReadOnlyList<NamedItemDto> Languages,
    IReadOnlyList<AvailabilityItemDto> Availabilities,
    ReputationDto Reputation,
    bool IsFlagged,
    string? FlagReason,
    DateTime CreatedAt);

public sealed record StudentPublicDto(
    Guid Id,
    string FirstName,
    string LastNameInitial,
    string? Commune,
    string Institution,
    string Career,
    IReadOnlyList<NamedItemDto> Categories,
    IReadOnlyList<NamedItemDto> Languages,
    IReadOnlyList<AvailabilityItemDto> Availabilities,
    ReputationDto Reputation,
    bool RecentlyActive,
    bool IsStudentVerified,
    Guid? ConnectionId,
    Guid? PhotoFileId);

public sealed class UpdateEmployerRequest
{
    [Required, ChileanPhone]
    public string Phone { get; set; } = string.Empty;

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
}

public sealed record EmployerMeDto(
    Guid UserId,
    string Email,
    string? Phone,
    EmployerType Type,
    string Rut,
    string? BusinessName,
    string? LegalName,
    string? FirstName,
    string? LastName,
    Guid? CommuneId,
    string? Commune,
    ReputationDto Reputation,
    bool IsFlagged,
    string? FlagReason,
    DateTime CreatedAt);

public sealed record EmployerMinimalDto(
    Guid Id,
    EmployerType Type,
    string DisplayName,
    string? Commune,
    ReputationDto Reputation,
    DateTime CreatedAt);

public sealed record StudentSearchQuery
{
    public string? Query { get; set; }
    public Guid? InstitutionId { get; set; }
    public Guid? CareerId { get; set; }
    public Guid? CommuneId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? LanguageId { get; set; }
    public int? DayOfWeek { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class ConfirmStudentVerificationRequest
{
    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener exactamente 6 dígitos.")]
    public string Code { get; set; } = string.Empty;
}

public sealed record StudentPrivateContactDto(
    string FullName,
    string Email,
    string? Phone,
    string? Biography,
    Guid? PhotoFileId,
    Guid? CertificateFileId,
    string? CertificateFolio);

