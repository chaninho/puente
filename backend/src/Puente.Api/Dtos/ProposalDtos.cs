using System.ComponentModel.DataAnnotations;
using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed class InterestRequest
{
    public Guid? OfferId { get; set; }

    [MaxLength(120)]
    public string? EstimatedContactTime { get; set; }
}

public sealed record ProposalDto(
    Guid Id,
    ProposalOrigin Origin,
    Guid? OfferId,
    string? OfferTitle,
    StudentPublicDto Student,
    EmployerMinimalDto Employer,
    ProposalStatus Status,
    string? EstimatedContactTime,
    DateTime CreatedAt,
    DateTime? RespondedAt);
