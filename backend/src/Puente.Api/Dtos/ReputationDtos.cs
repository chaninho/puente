using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed record TagCountDto(Guid TagId, string Text, TagType Type, int Count);

public sealed record ReputationDto(
    decimal? Average,
    int Count,
    IReadOnlyList<TagCountDto> Tags,
    int NegativeTagCount,
    bool IsRestricted,
    string? RestrictionMessage)
{
    public static ReputationDto Empty { get; } = new(null, 0, [], 0, false, null);
}

public sealed class RatingRequest
{
    public int? Score { get; set; }
    public Guid? TagId { get; set; }
}
