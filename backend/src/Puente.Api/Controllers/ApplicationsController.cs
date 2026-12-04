using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/applications")]
[Authorize]
public sealed class ApplicationsController(
    IApplicationService applications,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<IReadOnlyList<ApplicationSummaryDto>>> GetMine(CancellationToken cancellationToken)
        => Ok(await applications.GetMineAsync(currentUser.RequireUserId(), cancellationToken));

    [HttpPost("{id:guid}/select")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<ApplicationSelectionResultDto>> Select(Guid id, CancellationToken cancellationToken)
        => Ok(await applications.SelectAsync(currentUser.RequireUserId(), id, cancellationToken));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<ApplicationSummaryDto>> Reject(Guid id, CancellationToken cancellationToken)
        => Ok(await applications.RejectAsync(currentUser.RequireUserId(), id, cancellationToken));
}
