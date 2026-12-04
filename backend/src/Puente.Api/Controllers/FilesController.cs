using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/files")]
[Authorize]
public sealed class FilesController(IFileService files, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var (stream, contentType, fileName) = await files.DownloadAsync(
            currentUser.RequireUserId(),
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);

        return new FileStreamResult(stream, contentType)
        {
            FileDownloadName = fileName,
            EnableRangeProcessing = true,
        };
    }
}
