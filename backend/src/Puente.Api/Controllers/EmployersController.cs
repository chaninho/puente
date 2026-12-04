using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/employers")]
[Authorize]
public sealed class EmployersController(
    IProfileService profiles,
    IOfferService offers,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<EmployerMeDto>> GetMe(CancellationToken cancellationToken)
        => Ok(await profiles.GetEmployerMeAsync(currentUser.RequireUserId(), cancellationToken));

    [HttpPut("me")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<EmployerMeDto>> UpdateMe(
        UpdateEmployerRequest request,
        CancellationToken cancellationToken)
        => Ok(await profiles.UpdateEmployerAsync(currentUser.RequireUserId(), request, cancellationToken));

    [HttpGet("me/offers")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<PagedResult<OfferListItemDto>>> GetMyOffers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await offers.GetMineAsync(currentUser.RequireUserId(), page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployerMinimalDto>> GetMinimal(Guid id, CancellationToken cancellationToken)
        => Ok(await profiles.GetEmployerMinimalAsync(id, cancellationToken));
}
