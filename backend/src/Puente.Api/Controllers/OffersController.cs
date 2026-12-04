using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/offers")]
public sealed class OffersController(
    IOfferService offers,
    IApplicationService applications,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<OfferListItemDto>>> Search(
        [FromQuery] OfferSearchQuery query,
        CancellationToken cancellationToken)
        => Ok(await offers.SearchAsync(
            query,
            currentUser.UserId,
            currentUser.IsInRole(RoleNames.Estudiante),
            cancellationToken));

    [HttpGet("mine")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<PagedResult<OfferListItemDto>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await offers.GetMineAsync(currentUser.RequireUserId(), page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<OfferDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await offers.GetByIdAsync(
            id,
            currentUser.UserId,
            currentUser.IsInRole(RoleNames.Estudiante),
            cancellationToken));

    [HttpPost]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<OfferDetailDto>> Create(
        CreateOfferRequest request,
        CancellationToken cancellationToken)
    {
        var offer = await offers.CreateAsync(currentUser.RequireUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = offer.Id }, offer);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<OfferDetailDto>> Update(
        Guid id,
        UpdateOfferRequest request,
        CancellationToken cancellationToken)
        => Ok(await offers.UpdateAsync(currentUser.RequireUserId(), id, request, cancellationToken));

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<OfferDetailDto>> Close(Guid id, CancellationToken cancellationToken)
        => Ok(await offers.CloseAsync(currentUser.RequireUserId(), id, cancellationToken));

    [HttpPost("{id:guid}/applications")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<ApplicationSummaryDto>> Apply(Guid id, CancellationToken cancellationToken)
    {
        var application = await applications.ApplyAsync(currentUser.RequireUserId(), id, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, application);
    }

    [HttpGet("{id:guid}/applications")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<IReadOnlyList<ApplicationDto>>> GetApplications(
        Guid id,
        CancellationToken cancellationToken)
        => Ok(await applications.GetForOfferAsync(currentUser.RequireUserId(), id, cancellationToken));
}
