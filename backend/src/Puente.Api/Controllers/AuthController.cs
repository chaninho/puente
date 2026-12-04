using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IAuthService auth, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("register/student")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterStudent(
        RegisterStudentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await auth.RegisterStudentAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Session ?? (object)result.Verification!);
    }

    [HttpPost("register/employer")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterEmployer(
        RegisterEmployerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await auth.RegisterEmployerAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Session ?? (object)result.Verification!);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await auth.LoginAsync(request, ip, cancellationToken));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await auth.RefreshAsync(request.RefreshToken, ip, cancellationToken));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        await auth.LogoutAsync(request.RefreshToken, ip, cancellationToken);
        return NoContent();
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> VerifyEmail(
        VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await auth.VerifyEmailAsync(request, ip, cancellationToken));
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendVerification(
        ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await auth.ResendVerificationAsync(request.Email, cancellationToken);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var demoCode = await auth.ForgotPasswordAsync(request.Email, cancellationToken);
        return Accepted(new { demoCode });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("demo/restore")]
    [AllowAnonymous]
    public async Task<IActionResult> RestoreDemoAccounts(CancellationToken cancellationToken)
    {
        var restored = await auth.RestoreDemoAccountsAsync(cancellationToken);
        return restored ? NoContent() : NotFound();
    }

    [HttpGet("me")]
    [Authorize(Policy = Common.PolicyNames.Autenticado)]
    public async Task<ActionResult<UserSummaryDto>> Me(CancellationToken cancellationToken)
        => Ok(await auth.GetMeAsync(currentUser.RequireUserId(), cancellationToken));
}
