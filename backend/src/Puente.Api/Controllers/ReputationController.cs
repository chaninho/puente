using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class ReputationController(IReputationService reputation) : ControllerBase
{
    [HttpGet("{id:guid}/reputation")]
    public async Task<ActionResult<ReputationDto>> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await reputation.GetReputationAsync(id, cancellationToken));
}
