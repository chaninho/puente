using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed class ContactedRequest
{
    public bool Contacted { get; set; }
}

public sealed class AgreementRequest
{
    public bool Agreement { get; set; }
}

public sealed record MyRatingDto(
    int? Score,
    Guid? TagId,
    string? TagText,
    TagType? TagType,
    DateTime? UpdatedAt);

public sealed record ConnectionPermissionsDto(
    bool CanRespondContact,
    bool CanConfirmAgreement,
    bool CanRate,
    bool CanAcceptNewConnection,
    bool CanPublishOffer,
    string? GateMessage);

public sealed record ConnectionListItemDto(
    Guid Id,
    ConnectionStatus Status,
    ConnectionModality Modality,
    Guid? OfferId,
    string? OfferTitle,
    StudentPublicDto Student,
    EmployerMinimalDto Employer,
    DateTime CreatedAt,
    DateTime AcceptedAt,
    DateTime? RatingAvailableAt,
    bool BothRated,
    MyRatingDto? MyRating,
    string CounterpartDisplayName,
    string CounterpartInitials,
    DateTime? DeadlineAt,
    string? LastEvent);

public sealed record ConnectionDetailDto(
    Guid Id,
    ConnectionStatus Status,
    ConnectionModality Modality,
    Guid? OfferId,
    string? OfferTitle,
    string? EstimatedContactTime,
    StudentPublicDto Student,
    EmployerMinimalDto Employer,
    DateTime CreatedAt,
    DateTime AcceptedAt,
    DateTime? ContactResponseAvailableAt,
    bool? StudentContacted,
    DateTime? StudentRespondedAt,
    bool? EmployerAgreement,
    DateTime? EmployerRespondedAt,
    DateTime? RatingAvailableAt,
    DateTime? FinishedAt,
    string? CloseReason,
    DateTime? DeadlineAt,
    StudentPrivateContactDto? StudentContact,
    MyRatingDto? MyRating,
    MyRatingDto? CounterpartRating,
    ConnectionPermissionsDto Permissions);
