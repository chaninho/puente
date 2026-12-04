using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Data.Entities;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/catalogs")]
[AllowAnonymous]
public sealed class CatalogsController(ICatalogService catalogs) : ControllerBase
{
    [HttpGet("{name}")]
    public async Task<ActionResult<object>> Get(
        string name,
        [FromQuery] TagTargetRole? targetRole,
        CancellationToken cancellationToken)
        => Ok(await catalogs.GetByNameAsync(name, targetRole, cancellationToken));
}
