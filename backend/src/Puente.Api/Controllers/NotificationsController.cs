using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(
    INotificationService notifications,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationsResponse>> GetMine(
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
        => Ok(await notifications.GetMineAsync(currentUser.RequireUserId(), take, cancellationToken));

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await notifications.MarkReadAsync(currentUser.RequireUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await notifications.MarkAllReadAsync(currentUser.RequireUserId(), cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        await notifications.ClearAsync(currentUser.RequireUserId(), cancellationToken);
        return NoContent();
    }
}
