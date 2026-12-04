using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IReputationService
{
    Task<ReputationDto> GetReputationAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, ReputationDto>> GetReputationsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
    Task ApplyPenaltiesAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class ReputationService(
    IRepository<Rating> ratings,
    IRepository<AssignedTag> assignedTags,
    IRepository<Penalty> penalties,
    IRepository<ApplicationUser> users,
    IRepository<AccountReview> reviews,
    IConfigurationService configuration,
    INotificationService notifications,
    IUnitOfWork unitOfWork) : IReputationService
{
    public async Task<ReputationDto> GetReputationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var map = await GetReputationsAsync([userId], cancellationToken);
        return map.TryGetValue(userId, out var reputation) ? reputation : ReputationDto.Empty;
    }

    public async Task<IReadOnlyDictionary<Guid, ReputationDto>> GetReputationsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, ReputationDto>();

        var scores = await ratings.QueryNoTracking()
            .Where(r => ids.Contains(r.EvaluatedId) && r.Score != null)
            .GroupBy(r => r.EvaluatedId)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Average = g.Average(r => (double)r.Score!.Value),
            })
            .ToListAsync(cancellationToken);

        var tags = await assignedTags.QueryNoTracking()
            .Where(a => ids.Contains(a.EvaluatedId))
            .GroupBy(a => new { a.EvaluatedId, a.TagId, a.Tag.Text, a.Tag.Type })
            .Select(g => new
            {
                g.Key.EvaluatedId,
                g.Key.TagId,
                g.Key.Text,
                g.Key.Type,
                Count = g.Count(),
            })
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var activePenalties = await penalties.QueryNoTracking()
            .Where(p => ids.Contains(p.UserId) && (p.EndsAt == null || p.EndsAt > now))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        var accounts = await users.QueryNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Status, u.SuspendedUntil })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<Guid, ReputationDto>();

        foreach (var id in ids)
        {
            var score = scores.FirstOrDefault(s => s.UserId == id);
            var userTags = tags
                .Where(t => t.EvaluatedId == id)
                .OrderByDescending(t => t.Count)
                .ThenBy(t => t.Text)
                .Select(t => new TagCountDto(t.TagId, t.Text, t.Type, t.Count))
                .ToList();

            var negative = userTags.Where(t => t.Type == TagType.Negativa).Sum(t => t.Count);
            var account = accounts.FirstOrDefault(a => a.Id == id);
            var penalty = activePenalties.FirstOrDefault(p => p.UserId == id);

            var restricted = false;
            string? message = null;

            if (account?.Status == AccountStatus.Bloqueada)
            {
                restricted = true;
                message = "Cuenta bloqueada por acumulación de etiquetas negativas.";
            }
            else if (account?.Status == AccountStatus.Suspendida)
            {
                restricted = true;
                message = account.SuspendedUntil is { } until
                    ? $"Cuenta suspendida hasta el {until.ToLocalTime():dd-MM-yyyy}."
                    : "Cuenta suspendida temporalmente.";
            }
            else if (penalty is not null)
            {
                restricted = penalty.Type is PenaltyType.SuspensionTemporal or PenaltyType.SuspensionPermanente;
                message = penalty.Type switch
                {
                    PenaltyType.Advertencia => "Advertencia activa por etiquetas negativas.",
                    PenaltyType.SuspensionTemporal => penalty.EndsAt is { } ends
                        ? $"Cuenta suspendida hasta el {ends.ToLocalTime():dd-MM-yyyy}."
                        : "Cuenta suspendida temporalmente.",
                    PenaltyType.SuspensionPermanente => "Cuenta bloqueada por acumulación de etiquetas negativas.",
                    _ => null,
                };
            }

            result[id] = new ReputationDto(
                score is null ? null : Math.Round((decimal)score.Average, 2),
                score?.Count ?? 0,
                userTags,
                negative,
                restricted,
                message);
        }

        return result;
    }

    public async Task ApplyPenaltiesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var negativeCount = await assignedTags.QueryNoTracking()
            .CountAsync(a => a.EvaluatedId == userId && a.Tag.Type == TagType.Negativa, cancellationToken);

        if (negativeCount == 0) return;

        var warningThreshold = await configuration.GetIntAsync(ConfigKeys.PenalizacionAdvertenciaUmbral, 3, cancellationToken);
        var suspensionThreshold = await configuration.GetIntAsync(ConfigKeys.PenalizacionSuspensionUmbral, 5, cancellationToken);
        var suspensionDays = await configuration.GetIntAsync(ConfigKeys.PenalizacionSuspensionDias, 7, cancellationToken);
        var permanentThreshold = await configuration.GetIntAsync(ConfigKeys.PenalizacionPermanenteUmbral, 8, cancellationToken);

        var now = DateTime.UtcNow;
        var user = await users.FindAsync(userId, cancellationToken)
                   ?? throw new NotFoundException("El usuario no existe.");

        var assignedTagTexts = await assignedTags.QueryNoTracking()
            .Where(a => a.EvaluatedId == userId)
            .Select(a => a.Tag.Text)
            .ToListAsync(cancellationToken);

        var triggeredTags = assignedTagTexts
            .Where(text => ReviewTriggerTags.All.Contains(text, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (triggeredTags.Count > 0)
        {
            var reason = $"Evaluación con etiqueta sensible: {string.Join(", ", triggeredTags)}.";
            user.SuspiciousReason = reason;

            var pendingReview = await reviews.QueryNoTracking()
                .AnyAsync(r => r.UserId == userId && r.Status == ReviewStatus.Pendiente, cancellationToken);

            if (!pendingReview)
            {
                await reviews.AddAsync(new AccountReview
                {
                    UserId = userId,
                    Reason = reason,
                    Status = ReviewStatus.Pendiente,
                }, cancellationToken);
            }
        }

        var active = await penalties.Query()
            .Where(p => p.UserId == userId && (p.EndsAt == null || p.EndsAt > now))
            .ToListAsync(cancellationToken);

        var hasPermanent = active.Any(p => p.Type == PenaltyType.SuspensionPermanente);
        var hasSuspension = active.Any(p => p.Type == PenaltyType.SuspensionTemporal);
        var hasWarning = active.Any(p => p.Type == PenaltyType.Advertencia);

        if (negativeCount >= permanentThreshold && !hasPermanent)
        {
            await penalties.AddAsync(new Penalty
            {
                UserId = userId,
                Type = PenaltyType.SuspensionPermanente,
                Reason = $"Acumulación de {negativeCount} etiquetas negativas.",
            }, cancellationToken);

            user.Status = AccountStatus.Bloqueada;
            user.SuspendedUntil = null;

            await notifications.CreateAsync(
                userId,
                NotificationType.Penalizacion,
                "Cuenta bloqueada",
                "Tu cuenta fue bloqueada de forma permanente por la acumulación de etiquetas negativas.",
                cancellationToken: cancellationToken);
        }
        else if (negativeCount >= suspensionThreshold && !hasSuspension && !hasPermanent)
        {
            var endsAt = now.AddDays(Math.Max(1, suspensionDays));
            await penalties.AddAsync(new Penalty
            {
                UserId = userId,
                Type = PenaltyType.SuspensionTemporal,
                Reason = $"Acumulación de {negativeCount} etiquetas negativas.",
                EndsAt = endsAt,
            }, cancellationToken);

            user.Status = AccountStatus.Suspendida;
            user.SuspendedUntil = endsAt;

            await notifications.CreateAsync(
                userId,
                NotificationType.Penalizacion,
                "Cuenta suspendida temporalmente",
                $"Tu cuenta fue suspendida hasta el {endsAt.ToLocalTime():dd-MM-yyyy} por la acumulación de etiquetas negativas.",
                cancellationToken: cancellationToken);
        }
        else if (negativeCount >= warningThreshold && !hasWarning && !hasSuspension && !hasPermanent)
        {
            await penalties.AddAsync(new Penalty
            {
                UserId = userId,
                Type = PenaltyType.Advertencia,
                Reason = $"Acumulación de {negativeCount} etiquetas negativas.",
            }, cancellationToken);

            await notifications.CreateAsync(
                userId,
                NotificationType.Penalizacion,
                "Advertencia de reputación",
                "Recibiste una advertencia por la acumulación de etiquetas negativas.",
                cancellationToken: cancellationToken);
        }

        if (user.Status == AccountStatus.Suspendida
            && user.SuspendedUntil is { } until
            && until <= now
            && negativeCount < suspensionThreshold)
        {
            user.Status = AccountStatus.Activa;
            user.SuspendedUntil = null;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
