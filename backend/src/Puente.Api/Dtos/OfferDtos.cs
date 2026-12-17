using System.ComponentModel.DataAnnotations;
using Puente.Api.Common.Validation;
using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed class OfferAvailabilityItemRequest
{
    [Range(1, 7, ErrorMessage = "El día debe estar entre 1 (lunes) y 7 (domingo).")]
    public int DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class CreateOfferRequest
{
    [Required, MinLength(5), MaxLength(180), NoContactInfo]
    public string Title { get; set; } = string.Empty;

    [Required]
    public OfferType Type { get; set; }

    [Required, MinLength(20), MaxLength(4000), NoContactInfo]
    [RegularExpression(@"^[^\d]*$", ErrorMessage = "La descripción no puede contener números.")]
    public string Description { get; set; } = string.Empty;

    [Required, MinLength(1), MaxLength(3)]
    public List<Guid> CategoryIds { get; set; } = [];

    [MaxLength(3)]
    public List<Guid> CareerIds { get; set; } = [];

    [Required]
    public Guid CommuneId { get; set; }

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    [MaxLength(120)]
    public string? ApproximateDuration { get; set; }

    [Range(1, 366, ErrorMessage = "La cantidad de días debe estar entre 1 y 366.")]
    public int? WorkDaysCount { get; set; }

    public bool IsIndefinite { get; set; }
    public bool IsScheduleFlexible { get; set; }

    [Range(0, 99999999, ErrorMessage = "El monto no puede superar $99.999.999.")]
    public decimal? Amount { get; set; }

    public PaymentUnit? PaymentUnit { get; set; }
    public bool IsNegotiable { get; set; }

    [MaxLength(20)]
    public List<OfferAvailabilityItemRequest> Availabilities { get; set; } = [];
}

public sealed class UpdateOfferRequest : CreateOfferRequest
{
}

public sealed record OfferListItemDto(
    Guid Id,
    string Title,
    OfferType Type,
    string Description,
    IReadOnlyList<NamedItemDto> Categories,
    IReadOnlyList<NamedItemDto> Careers,
    NamedItemDto Commune,
    EmployerMinimalDto Employer,
    decimal? Amount,
    PaymentUnit? PaymentUnit,
    bool IsNegotiable,
    bool IsIndefinite,
    bool IsScheduleFlexible,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? ApproximateDuration,
    int? WorkDaysCount,
    OfferStatus Status,
    DateTime CreatedAt,
    int ApplicationCount,
    bool HasApplied,
    ApplicationStatus? MyApplicationStatus,
    bool? AvailabilityMatch);

public sealed record OfferDetailDto(
    Guid Id,
    string Title,
    OfferType Type,
    string Description,
    IReadOnlyList<NamedItemDto> Categories,
    IReadOnlyList<NamedItemDto> Careers,
    NamedItemDto Commune,
    EmployerMinimalDto Employer,
    decimal? Amount,
    PaymentUnit? PaymentUnit,
    bool IsNegotiable,
    bool IsIndefinite,
    bool IsScheduleFlexible,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? ApproximateDuration,
    int? WorkDaysCount,
    OfferStatus Status,
    DateTime CreatedAt,
    IReadOnlyList<AvailabilityItemDto> Availabilities,
    int ApplicationCount,
    bool HasApplied,
    ApplicationStatus? MyApplicationStatus,
    bool IsOwner,
    bool CanApply,
    bool? AvailabilityMatch);

public sealed record ApplicationDto(
    Guid Id,
    Guid OfferId,
    string OfferTitle,
    StudentPublicDto Student,
    ApplicationStatus Status,
    DateTime CreatedAt,
    Guid? ProposalId);

public sealed record ApplicationSelectionResultDto(Guid ConnectionId, Guid OfferId);

public sealed record ApplicationSummaryDto(
    Guid Id,
    Guid OfferId,
    string OfferTitle,
    OfferStatus OfferStatus,
    ApplicationStatus Status,
    DateTime CreatedAt,
    Guid? ProposalId);

public sealed record OfferSearchQuery
{
    public string? Query { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? CommuneId { get; set; }
    public OfferType? Type { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public string? Days { get; set; }
    public bool MatchCareer { get; set; }
    public bool MatchSkills { get; set; }
    public bool MatchSchedule { get; set; }
    public bool MatchRegion { get; set; }
    public bool OnlyOpen { get; set; } = true;
    public OfferStatus? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
