using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Options;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IStudentVerificationService
{
    Task<string?> RequestAsync(Guid userId, CancellationToken cancellationToken = default);
    Task ConfirmAsync(Guid userId, string code, CancellationToken cancellationToken = default);
}

public sealed class StudentVerificationService(
    IRepository<StudentProfile> students,
    IRepository<StudentVerificationCode> codes,
    IEmailSender emailSender,
    IOptions<EmailOptions> emailOptions,
    IUnitOfWork unitOfWork,
    ILogger<StudentVerificationService> logger) : IStudentVerificationService
{
    private readonly EmailOptions _email = emailOptions.Value;

    public async Task<string?> RequestAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var student = await students.Query()
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de estudiante para este usuario.");

        if (student.StudentVerifiedAt is not null)
        {
            throw new ValidationAppException("Tu condición de estudiante ya está verificada.");
        }

        var now = DateTime.UtcNow;
        var newest = await codes.Query()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (newest is not null
            && newest.CreatedAt.AddSeconds(_email.ResendCooldownSeconds) > now)
        {
            throw new ValidationAppException("Espera un momento antes de solicitar otro código.");
        }

        var active = await codes.Query()
            .Where(c => c.UserId == userId && c.ConsumedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var previous in active)
        {
            previous.ConsumedAt = now;
        }

        var code = VerificationCode.Generate();
        await codes.AddAsync(new StudentVerificationCode
        {
            UserId = userId,
            CodeHash = VerificationCode.Hash(code),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(_email.CodeExpiryMinutes),
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendStudentVerificationCodeAsync(
                student.User.Email ?? string.Empty,
                code,
                _email.CodeExpiryMinutes,
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "No se pudo enviar el código de verificación de estudiante a {UserId}", userId);
        }

        return _email.DemoMode ? code : null;
    }

    public async Task ConfirmAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        var student = await students.Query()
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de estudiante para este usuario.");

        if (student.StudentVerifiedAt is not null)
        {
            throw new ValidationAppException("Tu condición de estudiante ya está verificada.");
        }

        var now = DateTime.UtcNow;
        var active = await codes.Query()
            .Where(c => c.UserId == userId && c.ConsumedAt == null && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw InvalidCode();

        if (active.Attempts >= _email.CodeMaxAttempts)
        {
            throw new ValidationAppException("Demasiados intentos. Solicita un código nuevo.");
        }

        if (!VerificationCode.Matches(active.CodeHash, code))
        {
            active.Attempts++;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw InvalidCode();
        }

        var activeCodes = await codes.Query()
            .Where(c => c.UserId == userId && c.ConsumedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var item in activeCodes)
        {
            item.ConsumedAt = now;
        }

        student.StudentVerifiedAt = now;
        student.UpdatedAt = now;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Condición de estudiante verificada para {UserId}", userId);
    }

    private static ValidationAppException InvalidCode()
        => new("El código no es válido o expiró. Solicita uno nuevo.");
}
