using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/proposals")]
[Authorize]
public sealed class ProposalsController(
    IProposalService proposals,
    IConnectionService connections,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProposalDto>>> GetMine(CancellationToken cancellationToken)
        => Ok(await proposals.GetMineAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            cancellationToken));

    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<ConnectionDetailDto>> Accept(Guid id, CancellationToken cancellationToken)
        => Ok(await connections.AcceptProposalAsync(currentUser.RequireUserId(), id, cancellationToken));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        await proposals.RejectAsync(currentUser.RequireUserId(), id, cancellationToken);
        return NoContent();
    }
}
