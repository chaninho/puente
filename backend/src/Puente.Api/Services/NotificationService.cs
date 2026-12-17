using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface INotificationService
{
    Task CreateAsync(
        Guid userId,
        NotificationType type,
        string title,
        string body,
        string? link = null,
        CancellationToken cancellationToken = default);

    Task NotifyNewApplicationAsync(
        Guid employerId,
        Guid offerId,
        string offerTitle,
        int pendingCount,
        CancellationToken cancellationToken = default);

    Task<NotificationsResponse> GetMineAsync(Guid userId, int take = 50, CancellationToken cancellationToken = default);
    Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default);
    Task ClearAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class NotificationService(
    IRepository<Notification> repository,
    IUnitOfWork unitOfWork) : INotificationService
{
    public async Task CreateAsync(
        Guid userId,
        NotificationType type,
        string title,
        string body,
        string? link = null,
        CancellationToken cancellationToken = default)
    {
        await repository.AddAsync(new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            Link = link,
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task NotifyNewApplicationAsync(
        Guid employerId,
        Guid offerId,
        string offerTitle,
        int pendingCount,
        CancellationToken cancellationToken = default)
    {
        var link = $"/mis-ofertas/{offerId}/postulaciones";
        var title = pendingCount == 1 ? "Nueva postulación" : "Nuevas postulaciones";
        var body = pendingCount == 1
            ? $"Tienes 1 postulación nueva para «{offerTitle}»."
            : $"Tienes {pendingCount} postulaciones nuevas para «{offerTitle}».";

        var existing = await repository.Query()
            .FirstOrDefaultAsync(n => n.UserId == employerId
                                      && n.Type == NotificationType.PostulacionRecibida
                                      && n.Link == link
                                      && !n.IsRead,
                cancellationToken);

        if (existing is null)
        {
            await repository.AddAsync(new Notification
            {
                UserId = employerId,
                Type = NotificationType.PostulacionRecibida,
                Title = title,
                Body = body,
                Link = link,
            }, cancellationToken);
        }
        else
        {
            existing.Title = title;
            existing.Body = body;
            existing.CreatedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<NotificationsResponse> GetMineAsync(Guid userId, int take = 50, CancellationToken cancellationToken = default)
    {
        var query = repository.QueryNoTracking().Where(n => n.UserId == userId);
        var unread = await query.CountAsync(n => !n.IsRead, cancellationToken);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(Math.Clamp(take, 1, 100))
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);

        return new NotificationsResponse(items, unread);
    }

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await repository.Query()
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("La notificación no existe.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ClearAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var notifications = await repository.Query()
            .Where(n => n.UserId == userId)
            .ToListAsync(cancellationToken);

        if (notifications.Count == 0) return;

        foreach (var notification in notifications)
            repository.Remove(notification);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pending = await repository.Query()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0) return;

        foreach (var notification in pending)
        {
            notification.IsRead = true;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
