using Puente.Api.Data.Entities;
using Puente.Api.Dtos;

namespace Puente.Api.Services;

public static class ProposalMapper
{
    public static ProposalDto Map(Proposal proposal, ReputationDto studentReputation, ReputationDto employerReputation)
        => new(
            proposal.Id,
            proposal.Origin,
            proposal.OfferId,
            proposal.Offer?.Title,
            Mappers.ToPublic(proposal.Student, studentReputation),
            Mappers.ToMinimal(proposal.Employer, employerReputation),
            proposal.Status,
            proposal.EstimatedContactTime,
            proposal.CreatedAt,
            proposal.RespondedAt);
}
