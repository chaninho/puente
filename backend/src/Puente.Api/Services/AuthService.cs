using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Puente.Api.Common;
using Puente.Api.Common.Validation;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Options;
using Puente.Api.Repositories;
using Puente.Api.Seed;

namespace Puente.Api.Services;

public interface IAuthService
{
    Task<RegistrationResult> RegisterStudentAsync(RegisterStudentRequest request, CancellationToken cancellationToken = default);
    Task<RegistrationResult> RegisterEmployerAsync(RegisterEmployerRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? refreshToken, string? ip, CancellationToken cancellationToken = default);
    Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request, string? ip, CancellationToken cancellationToken = default);
    Task ResendVerificationAsync(string email, CancellationToken cancellationToken = default);
    Task<string?> ForgotPasswordAsync(string email, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<bool> RestoreDemoAccountsAsync(CancellationToken cancellationToken = default);
    Task<UserSummaryDto> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    IRepository<StudentProfile> students,
    IRepository<EmployerProfile> employers,
    IRepository<Institution> institutions,
    IRepository<Career> careers,
    IRepository<Commune> communes,
    IRepository<RefreshToken> refreshTokens,
    IRepository<EmailVerificationCode> verificationCodes,
    IRepository<PasswordResetCode> passwordResetCodes,
    IRepository<AccountReview> reviews,
    IUnitOfWork unitOfWork,
    ITokenService tokenService,
    IEmailSender emailSender,
    IConfigurationService configuration,
    IOptions<JwtOptions> jwtOptions,
    IOptions<EmailOptions> emailOptions,
    IOptions<SeedOptions> seedOptions,
    SeedService demoSeeder,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;
    private readonly EmailOptions _email = emailOptions.Value;
    private readonly SeedOptions _seed = seedOptions.Value;

    public async Task<RegistrationResult> RegisterStudentAsync(
        RegisterStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var institution = await institutions.Query()
            .Include(i => i.Domains)
            .FirstOrDefaultAsync(i => i.Id == request.InstitutionId && i.IsActive, cancellationToken)
            ?? throw new ValidationAppException("La institución seleccionada no existe o está inactiva.",
                new Dictionary<string, string[]> { ["InstitutionId"] = ["Selecciona una institución válida."] });

        var domain = email.Split('@').LastOrDefault() ?? string.Empty;
        var domainAllowed = institution.Domains.Any(d =>
            string.Equals(d.Domain.TrimStart('@').Trim(), domain, StringComparison.OrdinalIgnoreCase));

        if (!domainAllowed)
        {
            throw new ValidationAppException(
                $"El correo debe pertenecer a un dominio institucional de {institution.Name}.",
                new Dictionary<string, string[]>
                {
                    ["Email"] = [$"Usa un correo @{institution.Domains.FirstOrDefault()?.Domain ?? "institucional"}."],
                });
        }

        var careerExists = await careers.QueryNoTracking()
            .AnyAsync(c => c.Id == request.CareerId && c.IsActive, cancellationToken);
        if (!careerExists)
        {
            throw new ValidationAppException("La carrera seleccionada no existe.",
                new Dictionary<string, string[]> { ["CareerId"] = ["Selecciona una carrera válida."] });
        }

        if (request.CommuneId is { } communeId)
        {
            var communeExists = await communes.QueryNoTracking()
                .AnyAsync(c => c.Id == communeId, cancellationToken);
            if (!communeExists)
            {
                throw new ValidationAppException("La comuna seleccionada no existe.",
                    new Dictionary<string, string[]> { ["CommuneId"] = ["Selecciona una comuna válida."] });
            }
        }

        await EnsureEmailAvailableAsync(email, cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = !_email.VerificationRequired,
            PhoneNumber = ChileanPhoneAttribute.Normalize(request.Phone),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded) throw ToValidation(created);

        try
        {
            var role = await userManager.AddToRoleAsync(user, RoleNames.Estudiante);
            if (!role.Succeeded) throw ToValidation(role);

            await students.AddAsync(new StudentProfile
            {
                UserId = user.Id,
                InstitutionId = request.InstitutionId,
                CareerId = request.CareerId,
                CommuneId = request.CommuneId,
                CertificateFolio = request.CertificateFolio?.Trim(),
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await userManager.DeleteAsync(user);
            throw;
        }

        await MarkSuspiciousIfNeededAsync(user, request.FirstName, request.LastName, cancellationToken);

        if (_email.VerificationRequired)
        {
            var challenge = await CreateVerificationChallengeAsync(user, cancellationToken);
            logger.LogInformation("Estudiante registrado {UserId} ({Email}) pendiente de verificación", user.Id, email);
            return new RegistrationResult(null, challenge);
        }

        logger.LogInformation("Estudiante registrado {UserId} ({Email})", user.Id, email);
        return new RegistrationResult(await IssueAsync(user, RoleNames.Estudiante, null, cancellationToken), null);
    }

    public async Task<RegistrationResult> RegisterEmployerAsync(
        RegisterEmployerRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (request.Type == EmployerType.PersonaNatural
            && (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName)))
        {
            throw new ValidationAppException("Como persona natural debes indicar nombres y apellidos.",
                new Dictionary<string, string[]>
                {
                    ["FirstName"] = ["Ingresa tus nombres."],
                    ["LastName"] = ["Ingresa tus apellidos."],
                });
        }

        if (request.Type == EmployerType.Empresa && string.IsNullOrWhiteSpace(request.BusinessName))
        {
            throw new ValidationAppException("Como empresa debes indicar el nombre de la empresa.",
                new Dictionary<string, string[]> { ["BusinessName"] = ["Ingresa el nombre de la empresa."] });
        }

        if (request.CommuneId is { } communeId)
        {
            var communeExists = await communes.QueryNoTracking()
                .AnyAsync(c => c.Id == communeId, cancellationToken);
            if (!communeExists)
            {
                throw new ValidationAppException("La comuna seleccionada no existe.",
                    new Dictionary<string, string[]> { ["CommuneId"] = ["Selecciona una comuna válida."] });
            }
        }

        var normalizedRut = RutValidator.Normalize(request.Rut);
        var rutInUse = await employers.QueryNoTracking()
            .AnyAsync(e => e.Rut == normalizedRut, cancellationToken);
        if (rutInUse)
        {
            throw new ValidationAppException("El RUT ya está registrado.",
                new Dictionary<string, string[]> { ["Rut"] = ["Este RUT ya tiene una cuenta."] });
        }

        await EnsureEmailAvailableAsync(email, cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = !_email.VerificationRequired,
            PhoneNumber = ChileanPhoneAttribute.Normalize(request.Phone),
            FirstName = (request.FirstName ?? (request.BusinessName ?? "Empleador")).Trim(),
            LastName = (request.LastName ?? string.Empty).Trim(),
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded) throw ToValidation(created);

        try
        {
            var role = await userManager.AddToRoleAsync(user, RoleNames.Empleador);
            if (!role.Succeeded) throw ToValidation(role);

            await employers.AddAsync(new EmployerProfile
            {
                UserId = user.Id,
                Type = request.Type,
                Rut = normalizedRut,
                FirstName = request.FirstName?.Trim(),
                LastName = request.LastName?.Trim(),
                BusinessName = request.BusinessName?.Trim(),
                LegalName = request.LegalName?.Trim(),
                CommuneId = request.CommuneId,
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await userManager.DeleteAsync(user);
            throw;
        }

        var suspiciousName = $"{request.FirstName} {request.LastName} {request.BusinessName}";
        await MarkSuspiciousIfNeededAsync(user, suspiciousName, string.Empty, cancellationToken);

        if (_email.VerificationRequired)
        {
            var challenge = await CreateVerificationChallengeAsync(user, cancellationToken);
            logger.LogInformation("Empleador registrado {UserId} ({Email}) pendiente de verificación", user.Id, email);
            return new RegistrationResult(null, challenge);
        }

        logger.LogInformation("Empleador registrado {UserId} ({Email})", user.Id, email);
        return new RegistrationResult(await IssueAsync(user, RoleNames.Empleador, null, cancellationToken), null);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ip,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            logger.LogWarning("Intento de inicio de sesión con correo inexistente {Email} desde {Ip}", email, ip);
            throw new UnauthorizedException("Correo o contraseña incorrectos.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            logger.LogWarning("Inicio de sesión rechazado por bloqueo temporal {UserId} desde {Ip}", user.Id, ip);
            throw new UnauthorizedException("La cuenta está bloqueada temporalmente por intentos fallidos. Intenta más tarde.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            logger.LogWarning("Contraseña incorrecta para {UserId} desde {Ip}", user.Id, ip);
            throw new UnauthorizedException("Correo o contraseña incorrectos.");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await EnsureCanLoginAsync(user, cancellationToken);

        var role = await GetPrimaryRoleAsync(user);
        logger.LogInformation("Inicio de sesión correcto {UserId} rol {Role}", user.Id, role);
        return await IssueAsync(user, role, ip, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(
        string refreshToken,
        string? ip,
        CancellationToken cancellationToken = default)
    {
        var hash = tokenService.HashRefreshToken(refreshToken);
        var stored = await refreshTokens.Query()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken)
            ?? throw new UnauthorizedException("La sesión expiró. Inicia sesión nuevamente.");

        var user = await userManager.FindByIdAsync(stored.UserId.ToString())
                   ?? throw new UnauthorizedException("La sesión expiró. Inicia sesión nuevamente.");

        if (stored.RevokedAt is not null)
        {
            // Reutilización de un refresh token: se revocan todas las sesiones del usuario.
            var active = await refreshTokens.Query()
                .Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in active)
            {
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedByIp = ip;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogWarning("Reutilización de refresh token detectada para {UserId} desde {Ip}", user.Id, ip);
            throw new UnauthorizedException("La sesión expiró. Inicia sesión nuevamente.");
        }

        if (stored.ExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedException("La sesión expiró. Inicia sesión nuevamente.");
        }

        await EnsureCanLoginAsync(user, cancellationToken);
        var role = await GetPrimaryRoleAsync(user);

        var newToken = tokenService.CreateRefreshToken();
        var newHash = tokenService.HashRefreshToken(newToken);

        stored.RevokedAt = DateTime.UtcNow;
        stored.RevokedByIp = ip;
        stored.ReplacedByTokenHash = newHash;

        await refreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ip,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var summary = await BuildSummaryAsync(user, role, cancellationToken);
        var (accessToken, expiresAt) = tokenService.CreateAccessToken(user, role);
        var expiresIn = (int)Math.Max(0, (expiresAt - DateTime.UtcNow).TotalSeconds);

        return new AuthResponse(accessToken, newToken, expiresIn, summary);
    }

    public async Task LogoutAsync(string? refreshToken, string? ip, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        var hash = tokenService.HashRefreshToken(refreshToken);
        var stored = await refreshTokens.Query()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.RevokedAt is not null) return;

        stored.RevokedAt = DateTime.UtcNow;
        stored.RevokedByIp = ip;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthResponse> VerifyEmailAsync(
        VerifyEmailRequest request,
        string? ip,
        CancellationToken cancellationToken = default)
    {
        var normalized = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalized)
                   ?? throw InvalidVerificationCode();

        if (user.EmailConfirmed)
        {
            throw new ValidationAppException("El correo ya está verificado. Puedes iniciar sesión.");
        }

        var code = request.Code.Trim();
        var active = await verificationCodes.Query()
            .Where(c => c.UserId == user.Id && c.ConsumedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (active is null || active.ExpiresAt <= DateTime.UtcNow)
        {
            throw InvalidVerificationCode();
        }

        if (active.Attempts >= _email.CodeMaxAttempts)
        {
            throw new ValidationAppException("Demasiados intentos. Solicita un código nuevo.");
        }

        if (!FixedTimeEquals(active.CodeHash, HashCode(code)))
        {
            active.Attempts++;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw InvalidVerificationCode();
        }

        var student = await students.Query()
            .Include(s => s.Institution)
            .ThenInclude(i => i.Domains)
            .FirstOrDefaultAsync(s => s.UserId == user.Id, cancellationToken);

        if (student is not null)
        {
            var domain = normalized.Split('@').LastOrDefault() ?? string.Empty;
            var domainAllowed = student.Institution.Domains.Any(d =>
                string.Equals(d.Domain.TrimStart('@').Trim(), domain, StringComparison.OrdinalIgnoreCase));

            if (!domainAllowed)
            {
                throw new ValidationAppException(
                    $"El correo debe pertenecer a un dominio institucional de {student.Institution.Name}.");
            }
        }

        var now = DateTime.UtcNow;
        await ConsumeActiveCodesAsync(user.Id, now, cancellationToken);

        user.EmailConfirmed = true;
        user.UpdatedAt = now;
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded) throw ToValidation(updated);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var role = await GetPrimaryRoleAsync(user);
        logger.LogInformation("Correo verificado {UserId} ({Email})", user.Id, normalized);
        return await IssueAsync(user, role, ip, cancellationToken);
    }

    public async Task ResendVerificationAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalized);

        if (user is null || user.EmailConfirmed)
        {
            logger.LogInformation("Reenvío de verificación solicitado para {Email} sin acción", normalized);
            return;
        }

        var newest = await verificationCodes.Query()
            .Where(c => c.UserId == user.Id && c.ConsumedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (newest is not null
            && newest.CreatedAt.AddSeconds(_email.ResendCooldownSeconds) > DateTime.UtcNow)
        {
            logger.LogInformation("Reenvío de verificación en cooldown para {UserId}", user.Id);
            return;
        }

        await CreateVerificationChallengeAsync(user, cancellationToken);
        logger.LogInformation("Código de verificación reenviado a {UserId}", user.Id);
    }

    public async Task<string?> ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalized);

        if (user is null)
        {
            logger.LogInformation("Recuperación solicitada para correo inexistente {Email}", normalized);
            return null;
        }

        var newest = await passwordResetCodes.Query()
            .Where(c => c.UserId == user.Id)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (newest is not null
            && newest.CreatedAt.AddSeconds(_email.ResendCooldownSeconds) > DateTime.UtcNow)
        {
            logger.LogInformation("Solicitud de recuperación en cooldown para {UserId}", user.Id);
            return null;
        }

        var code = await CreatePasswordResetCodeAsync(user, cancellationToken);
        logger.LogInformation("Código de recuperación enviado a {UserId}", user.Id);

        return _email.DemoMode ? code : null;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalized = request.Email.Trim().ToLowerInvariant();
        var genericError = new ValidationAppException(
            "El código no es válido o expiró. Solicita uno nuevo.");

        var user = await userManager.FindByEmailAsync(normalized);
        if (user is null) throw genericError;

        var now = DateTime.UtcNow;
        var active = await passwordResetCodes.Query()
            .Where(c => c.UserId == user.Id && c.ConsumedAt == null && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (active is null) throw genericError;

        if (active.Attempts >= _email.CodeMaxAttempts)
        {
            throw new ValidationAppException("Demasiados intentos. Solicita un código nuevo.");
        }

        if (!FixedTimeEquals(active.CodeHash, HashCode(request.Code)))
        {
            active.Attempts++;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw genericError;
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);
        if (!result.Succeeded) throw ToValidation(result);

        if (!user.EmailConfirmed)
        {
            // El código solo se envía por correo, así que completar el flujo confirma la cuenta.
            user.EmailConfirmed = true;
            user.UpdatedAt = DateTime.UtcNow;
            var updated = await userManager.UpdateAsync(user);
            if (!updated.Succeeded) throw ToValidation(updated);
        }

        await ConsumeActivePasswordResetCodesAsync(user.Id, DateTime.UtcNow, cancellationToken);

        var activeTokens = await refreshTokens.Query()
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Contraseña restablecida para {UserId}", user.Id);
    }

    public async Task<bool> RestoreDemoAccountsAsync(CancellationToken cancellationToken = default)
    {
        if (!_email.DemoMode) return false;

        var accounts = new (string Email, string Password)[]
        {
            ("admin@puente.cl", _seed.AdminPassword),
            ("estudiante@udec.cl", _seed.DemoPassword),
            ("estudiante2@ubiobio.cl", _seed.DemoPassword),
            ("empleador@cafebiobio.cl", _seed.DemoPassword),
            ("rodrigo@puente.cl", _seed.DemoPassword),
        };

        foreach (var (email, password) in accounts)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null) continue;

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var result = await userManager.ResetPasswordAsync(user, token, password);
            if (!result.Succeeded)
            {
                logger.LogError(
                    "No se pudo restaurar la contraseña demo de {Email}: {Errors}",
                    email,
                    string.Join(", ", result.Errors.Select(error => error.Description)));
                continue;
            }

            user.EmailConfirmed = true;
            user.Status = AccountStatus.Activa;
            user.SuspendedUntil = null;
            user.AccessFailedCount = 0;
            user.LockoutEnd = null;
            user.UpdatedAt = DateTime.UtcNow;

            var updated = await userManager.UpdateAsync(user);
            if (!updated.Succeeded)
            {
                logger.LogError(
                    "No se pudo actualizar la cuenta demo {Email}: {Errors}",
                    email,
                    string.Join(", ", updated.Errors.Select(error => error.Description)));
            }

            var activeTokens = await refreshTokens.Query()
                .Where(token => token.UserId == user.Id && token.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var activeToken in activeTokens)
            {
                activeToken.RevokedAt = DateTime.UtcNow;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await demoSeeder.RestoreDemoConnectionsAsync(cancellationToken);

        logger.LogWarning("Cuentas y conexiones demo restauradas a su estado inicial.");
        return true;
    }

    public async Task<UserSummaryDto> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new UnauthorizedException();
        var role = await GetPrimaryRoleAsync(user);
        return await BuildSummaryAsync(user, role, cancellationToken);
    }

    private async Task<AuthResponse> IssueAsync(
        ApplicationUser user,
        string role,
        string? ip,
        CancellationToken cancellationToken)
    {
        var refresh = tokenService.CreateRefreshToken();
        await refreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenService.HashRefreshToken(refresh),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ip,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var summary = await BuildSummaryAsync(user, role, cancellationToken);
        var (access, expiresAt) = tokenService.CreateAccessToken(user, role);
        var expiresIn = (int)Math.Max(0, (expiresAt - DateTime.UtcNow).TotalSeconds);

        return new AuthResponse(access, refresh, expiresIn, summary);
    }

    private async Task<UserSummaryDto> BuildSummaryAsync(
        ApplicationUser user,
        string role,
        CancellationToken cancellationToken)
    {
        var student = await students.QueryNoTracking()
            .AnyAsync(s => s.UserId == user.Id, cancellationToken);

        var employer = await employers.QueryNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == user.Id, cancellationToken);

        var suspensionMessage = user.Status switch
        {
            AccountStatus.Suspendida when user.SuspendedUntil is { } until =>
                $"Cuenta suspendida hasta el {until.ToLocalTime():dd-MM-yyyy}.",
            AccountStatus.Suspendida => "Cuenta suspendida temporalmente.",
            AccountStatus.Bloqueada => "Cuenta bloqueada por acumulación de etiquetas negativas.",
            _ => null,
        };

        return new UserSummaryDto(
            user.Id,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            user.FirstName,
            user.LastName,
            user.FullName,
            role,
            user.Status,
            user.SuspiciousReason is not null,
            student,
            employer is not null,
            employer?.Type,
            employer is null ? null : Mappers.DisplayName(employer),
            suspensionMessage,
            user.EmailConfirmed);
    }

    private async Task EnsureCanLoginAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (user.Status == AccountStatus.Bloqueada)
        {
            throw new ForbiddenException("Tu cuenta está bloqueada. Contacta al equipo de Puente.");
        }

        if (user.Status == AccountStatus.Suspendida)
        {
            if (user.SuspendedUntil is { } until && until <= DateTime.UtcNow)
            {
                user.Status = AccountStatus.Activa;
                user.SuspendedUntil = null;
                await userManager.UpdateAsync(user);
                return;
            }

            var untilText = user.SuspendedUntil is { } value
                ? $" hasta el {value.ToLocalTime():dd-MM-yyyy}"
                : string.Empty;
            throw new ForbiddenException($"Tu cuenta está suspendida{untilText}.");
        }

        if (_email.VerificationRequired && !user.EmailConfirmed)
        {
            throw new ForbiddenException(
                "Tu correo aún no está verificado. Revisa el código que enviamos o solicita uno nuevo.",
                "email_not_verified");
        }
    }

    private async Task EnsureEmailAvailableAsync(string email, CancellationToken cancellationToken)
    {
        var exists = await userManager.FindByEmailAsync(email);
        if (exists is not null)
        {
            throw new ValidationAppException("El correo ya está registrado.",
                new Dictionary<string, string[]> { ["Email"] = ["Este correo ya tiene una cuenta."] });
        }
    }

    private async Task<string> GetPrimaryRoleAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return roles.FirstOrDefault() ?? string.Empty;
    }

    private async Task MarkSuspiciousIfNeededAsync(
        ApplicationUser user,
        string firstName,
        string lastName,
        CancellationToken cancellationToken)
    {
        var reason = await DetectSuspicionAsync(firstName, lastName, cancellationToken);
        if (reason is null) return;

        user.SuspiciousReason = reason;
        await userManager.UpdateAsync(user);

        await reviews.AddAsync(new AccountReview
        {
            UserId = user.Id,
            Reason = reason,
            Status = ReviewStatus.Pendiente,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogWarning("Cuenta marcada para revisión {UserId}: {Reason}", user.Id, reason);
    }

    private async Task<string?> DetectSuspicionAsync(
        string firstName,
        string lastName,
        CancellationToken cancellationToken)
    {
        var rawWords = await configuration.GetStringAsync(
            ConfigKeys.CuentaSospechosaPalabras,
            "test,prueba,asdf,admin,xxxx",
            cancellationToken);

        var reservedWords = rawWords.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return SuspiciousNameDetector.Detect(firstName, lastName, reservedWords);
    }

    private async Task<EmailVerificationChallengeDto> CreateVerificationChallengeAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await ConsumeActiveCodesAsync(user.Id, now, cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var expiresAt = now.AddMinutes(_email.CodeExpiryMinutes);

        await verificationCodes.AddAsync(new EmailVerificationCode
        {
            UserId = user.Id,
            CodeHash = HashCode(code),
            CreatedAt = now,
            ExpiresAt = expiresAt,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendVerificationCodeAsync(
                user.Email ?? string.Empty,
                code,
                _email.CodeExpiryMinutes,
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "No se pudo enviar el código de verificación a {UserId}", user.Id);
        }

        return new EmailVerificationChallengeDto(
            user.Email ?? string.Empty,
            (int)Math.Max(0, (expiresAt - now).TotalSeconds),
            _email.ResendCooldownSeconds);
    }

    private async Task<string> CreatePasswordResetCodeAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await ConsumeActivePasswordResetCodesAsync(user.Id, now, cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var expiresAt = now.AddMinutes(_email.CodeExpiryMinutes);

        await passwordResetCodes.AddAsync(new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = HashCode(code),
            CreatedAt = now,
            ExpiresAt = expiresAt,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendPasswordResetCodeAsync(
                user.Email ?? string.Empty,
                code,
                _email.CodeExpiryMinutes,
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "No se pudo enviar el código de recuperación a {UserId}", user.Id);
        }

        return code;
    }

    private async Task ConsumeActiveCodesAsync(
        Guid userId,
        DateTime consumedAt,
        CancellationToken cancellationToken)
    {
        var active = await verificationCodes.Query()
            .Where(c => c.UserId == userId && c.ConsumedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in active)
        {
            code.ConsumedAt = consumedAt;
        }
    }

    private async Task ConsumeActivePasswordResetCodesAsync(
        Guid userId,
        DateTime consumedAt,
        CancellationToken cancellationToken)
    {
        var active = await passwordResetCodes.Query()
            .Where(c => c.UserId == userId && c.ConsumedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in active)
        {
            code.ConsumedAt = consumedAt;
        }
    }

    private static ValidationAppException InvalidVerificationCode()
        => new("El código no es válido o expiró. Solicita uno nuevo.");

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length
               && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static string HashCode(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexString(bytes);
    }

    private static ValidationAppException ToValidation(IdentityResult result)
    {
        var errors = new Dictionary<string, string[]>();

        foreach (var group in result.Errors.GroupBy(e => MapField(e.Code)))
        {
            errors[group.Key] = group.Select(e => Translate(e.Code, e.Description)).Distinct().ToArray();
        }

        return new ValidationAppException("Revisa los datos ingresados.", errors);
    }

    private static string MapField(string code) => code switch
    {
        "DuplicateEmail" or "DuplicateUserName" or "InvalidEmail" or "InvalidUserName" => "Email",
        _ when code.StartsWith("Password", StringComparison.Ordinal) => "Password",
        _ => "general",
    };

    private static string Translate(string code, string fallback) => code switch
    {
        "DuplicateEmail" or "DuplicateUserName" => "El correo ya está registrado.",
        "InvalidEmail" or "InvalidUserName" => "El correo no tiene un formato válido.",
        "PasswordTooShort" => "La contraseña debe tener al menos 8 caracteres.",
        "PasswordRequiresNonAlphanumeric" => "La contraseña debe incluir al menos un símbolo.",
        "PasswordRequiresDigit" => "La contraseña debe incluir al menos un número.",
        "PasswordRequiresUpper" => "La contraseña debe incluir al menos una mayúscula.",
        "PasswordRequiresLower" => "La contraseña debe incluir al menos una minúscula.",
        "PasswordRequiresUniqueChars" => "La contraseña debe usar más caracteres distintos.",
        _ => fallback,
    };
}
