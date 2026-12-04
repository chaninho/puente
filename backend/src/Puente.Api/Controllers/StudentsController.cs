using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/students")]
[Authorize]
public sealed class StudentsController(
    IProfileService profiles,
    IProposalService proposals,
    IFileService files,
    IStudentVerificationService verification,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<StudentMeDto>> GetMe(CancellationToken cancellationToken)
        => Ok(await profiles.GetStudentMeAsync(currentUser.RequireUserId(), cancellationToken));

    [HttpPut("me")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<StudentMeDto>> UpdateMe(
        UpdateStudentRequest request,
        CancellationToken cancellationToken)
        => Ok(await profiles.UpdateStudentAsync(currentUser.RequireUserId(), request, cancellationToken));

    [HttpPut("me/availability")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<IActionResult> UpdateAvailability(
        UpdateAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        await profiles.UpdateAvailabilityAsync(currentUser.RequireUserId(), request, cancellationToken);
        return NoContent();
    }

    [HttpGet("me/proposals")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<ActionResult<IReadOnlyList<ProposalDto>>> GetMyProposals(CancellationToken cancellationToken)
        => Ok(await proposals.GetMineAsync(currentUser.RequireUserId(), RoleNames.Estudiante, cancellationToken));

    [HttpGet]
    public async Task<ActionResult<PagedResult<StudentPublicDto>>> Search(
        [FromQuery] StudentSearchQuery query,
        CancellationToken cancellationToken)
        => Ok(await profiles.SearchStudentsAsync(query, currentUser.UserId, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentPublicDto>> GetPublic(Guid id, CancellationToken cancellationToken)
        => Ok(await profiles.GetStudentPublicAsync(id, currentUser.UserId, cancellationToken));

    [HttpPost("{id:guid}/interest")]
    [Authorize(Policy = PolicyNames.Empleador)]
    public async Task<ActionResult<ProposalDto>> ExpressInterest(
        Guid id,
        InterestRequest request,
        CancellationToken cancellationToken)
    {
        var proposal = await proposals.ExpressInterestAsync(
            currentUser.RequireUserId(), id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, proposal);
    }

    [HttpPost("me/verification")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<IActionResult> RequestStudentVerification(CancellationToken cancellationToken)
    {
        var demoCode = await verification.RequestAsync(currentUser.RequireUserId(), cancellationToken);
        return Accepted(new { demoCode });
    }

    [HttpPost("me/verification/confirm")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    public async Task<IActionResult> ConfirmStudentVerification(
        ConfirmStudentVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await verification.ConfirmAsync(currentUser.RequireUserId(), request.Code, cancellationToken);
        return NoContent();
    }

    [HttpPost("me/certificate")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    [RequestSizeLimit(FileLimits.CertificateRequestMaxBytes)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FileDto>> UploadCertificate(IFormFile? file, CancellationToken cancellationToken)
        => Ok(await UploadAsync(FileKind.Certificado, file, cancellationToken));

    [HttpPost("me/photo")]
    [Authorize(Policy = PolicyNames.Estudiante)]
    [RequestSizeLimit(FileLimits.PhotoRequestMaxBytes)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FileDto>> UploadPhoto(IFormFile? file, CancellationToken cancellationToken)
        => Ok(await UploadAsync(FileKind.Foto, file, cancellationToken));

    private async Task<FileDto> UploadAsync(FileKind kind, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationAppException("Selecciona un archivo.",
                new Dictionary<string, string[]> { ["file"] = ["Selecciona un archivo."] });
        }

        await using var stream = file.OpenReadStream();
        return await files.UploadAsync(
            currentUser.RequireUserId(),
            kind,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            cancellationToken);
    }
}
