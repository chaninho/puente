using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = PolicyNames.Administrador)]
public sealed class AdminController(
    IAdminService admin,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("settings")]
    public async Task<ActionResult<SettingsDto>> GetSettings(CancellationToken cancellationToken)
        => Ok(await admin.GetSettingsAsync(cancellationToken));

    [HttpPut("settings")]
    public async Task<ActionResult<SettingsDto>> UpdateSettings(
        UpdateSettingsRequest request,
        CancellationToken cancellationToken)
        => Ok(await admin.UpdateSettingsAsync(request, cancellationToken));

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats(CancellationToken cancellationToken)
        => Ok(await admin.GetStatsAsync(cancellationToken));

    [HttpGet("flagged-accounts")]
    public async Task<ActionResult<IReadOnlyList<FlaggedAccountDto>>> GetFlagged(CancellationToken cancellationToken)
        => Ok(await admin.GetFlaggedAsync(cancellationToken));

    [HttpPost("flagged-accounts/{id:guid}/review")]
    public async Task<IActionResult> ReviewFlagged(
        Guid id,
        ReviewFlaggedAccountRequest request,
        CancellationToken cancellationToken)
    {
        await admin.ReviewFlaggedAsync(currentUser.RequireUserId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("catalogs/{name}")]
    public async Task<ActionResult<object>> GetCatalog(
        string name,
        [FromQuery] TagTargetRole? targetRole,
        CancellationToken cancellationToken)
        => Ok(await admin.GetCatalogAsync(name, targetRole, cancellationToken));

    [HttpPost("catalogs/{name}")]
    public async Task<IActionResult> CreateCatalogItem(
        string name,
        CatalogUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var id = await admin.CreateCatalogItemAsync(name, request, cancellationToken);
        return Created($"/api/v1/admin/catalogs/{name}/{id}", new { id });
    }

    [HttpPut("catalogs/{name}/{id:guid}")]
    public async Task<IActionResult> UpdateCatalogItem(
        string name,
        Guid id,
        CatalogUpsertRequest request,
        CancellationToken cancellationToken)
    {
        await admin.UpdateCatalogItemAsync(name, id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("catalogs/{name}/{id:guid}")]
    public async Task<IActionResult> DeleteCatalogItem(
        string name,
        Guid id,
        CancellationToken cancellationToken)
    {
        await admin.DeleteCatalogItemAsync(name, id, cancellationToken);
        return NoContent();
    }
}
