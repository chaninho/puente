using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/connections")]
[Authorize]
public sealed class ConnectionsController(
    IConnectionService connections,
    IGateService gate,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("gate")]
    public async Task<ActionResult<GateStatusDto>> GetGate(CancellationToken cancellationToken)
        => Ok(await gate.GetStatusAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            cancellationToken));

    [HttpGet]
    public async Task<ActionResult<PagedResult<ConnectionListItemDto>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await connections.GetMineAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            page,
            pageSize,
            cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConnectionDetailDto>> GetDetail(Guid id, CancellationToken cancellationToken)
        => Ok(await connections.GetDetailAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken));

    [HttpPost("{id:guid}/contacted")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<ConnectionDetailDto>> SetContacted(
        Guid id,
        ContactedRequest request,
        CancellationToken cancellationToken)
        => Ok(await connections.SetContactedAsync(
            currentUser.RequireUserId(), id, request.Contacted, cancellationToken));

    [HttpPost("{id:guid}/agreement")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<ConnectionDetailDto>> SetAgreement(
        Guid id,
        AgreementRequest request,
        CancellationToken cancellationToken)
        => Ok(await connections.SetAgreementAsync(
            currentUser.RequireUserId(), id, request.Agreement, cancellationToken));

    [HttpPut("{id:guid}/rating")]
    public async Task<ActionResult<ConnectionDetailDto>> Rate(
        Guid id,
        RatingRequest request,
        CancellationToken cancellationToken)
        => Ok(await connections.RateAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            id,
            request,
            cancellationToken));
}
