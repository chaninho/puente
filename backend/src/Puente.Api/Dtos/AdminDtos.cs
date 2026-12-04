using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed record SettingsDto(IReadOnlyDictionary<string, string> Values);

public sealed record AdminCatalogItemDto(
    Guid Id,
    string Name,
    string? Region = null,
    string? Type = null,
    IReadOnlyList<string>? Domains = null,
    TagTargetRole? TargetRole = null);

public sealed class UpdateSettingsRequest
{
    public Dictionary<string, string> Values { get; set; } = [];
}

public sealed class CatalogUpsertRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public InstitutionType? InstitutionType { get; set; }
    public TagTargetRole? TargetRole { get; set; }
    public TagType? TagType { get; set; }
    public string? Region { get; set; }
    public List<string>? Domains { get; set; }
}

public sealed record FlaggedAccountDto(
    Guid ReviewId,
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    EmployerType? EmployerType,
    string Reason,
    ReviewStatus Status,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    string? Notes);

public sealed class ReviewFlaggedAccountRequest
{
    public ReviewStatus Status { get; set; }
    public string? Notes { get; set; }
}

public sealed record AdminStatsDto(
    int TotalUsers,
    int Students,
    int Employers,
    int OpenOffers,
    int ActiveConnections,
    int PendingReviews);
