using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public sealed record GateStatusDto(
    bool CanAcceptConnections,
    bool CanPublishOffers,
    string? Message);

public interface IGateService
{
    Task<GateStatusDto> GetStatusAsync(Guid userId, string role, CancellationToken cancellationToken = default);
    Task EnsureCanAcceptAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task EnsureCanPublishAsync(Guid employerId, CancellationToken cancellationToken = default);
}

public sealed class GateService(
    IRepository<Connection> connections,
    IRepository<Rating> ratings,
    IConfigurationService configuration) : IGateService
{
    public async Task<GateStatusDto> GetStatusAsync(
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var gateDays = await configuration.GetIntAsync(ConfigKeys.GateDiasEspera, 7, cancellationToken);
        var sinRespuestaDias = await configuration.GetIntAsync(ConfigKeys.SinRespuestaDias, 7, cancellationToken);
        var windowDays = await configuration.GetIntAsync(ConfigKeys.CalificacionVentanaDias, 7, cancellationToken);
        var gateFrom = now.AddDays(-Math.Max(1, gateDays));
        var windowFrom = now.AddDays(-Math.Max(1, windowDays));

        if (role == RoleNames.Estudiante)
        {
            var pendingContacts = await connections.QueryNoTracking()
                .Include(c => c.Proposal)
                .Include(c => c.Offer)
                .Where(c => c.StudentId == userId
                            && c.Status == ConnectionStatus.EnCurso
                            && c.StudentContacted == null)
                .ToListAsync(cancellationToken);

            var blocking = pendingContacts
                .Select(c => new
                {
                    Connection = c,
                    AvailableAt = ConnectionTiming.GetContactResponseAvailableAt(c, sinRespuestaDias),
                })
                .Where(item => item.AvailableAt <= now
                               && now < item.AvailableAt.AddDays(Math.Max(1, gateDays)))
                .OrderBy(item => item.AvailableAt)
                .FirstOrDefault();

            if (blocking is not null)
            {
                var releaseAt = blocking.AvailableAt.AddDays(Math.Max(1, gateDays));
                return new GateStatusDto(
                    false,
                    true,
                    $"Tienes una conexión en la que aún no confirmas si el empleador te contactó. Para aceptar una nueva, responde en «Conexiones». El bloqueo se liberará automáticamente el {releaseAt.ToLocalTime():dd-MM-yyyy} o antes si respondes.");
            }

            var nextPendingContact = pendingContacts
                .Select(c => new
                {
                    Connection = c,
                    AvailableAt = ConnectionTiming.GetContactResponseAvailableAt(c, sinRespuestaDias),
                })
                .Where(item => item.AvailableAt > now)
                .OrderBy(item => item.AvailableAt)
                .FirstOrDefault();

            if (nextPendingContact is not null)
            {
                return new GateStatusDto(
                    true,
                    true,
                    $"Tienes una confirmación de contacto pendiente. Podrás responder en «Conexiones» a partir del {nextPendingContact.AvailableAt.ToLocalTime():dd-MM-yyyy}; mientras tanto puedes seguir usando la aplicación.");
            }

            var pendingRating = await connections.QueryNoTracking()
                .AnyAsync(c => c.StudentId == userId
                               && c.EmployerAgreement == true
                               && c.RatingAvailableAt != null
                               && c.RatingAvailableAt <= now
                               && c.RatingAvailableAt > windowFrom
                               && !ratings.QueryNoTracking()
                                   .Any(r => r.ConnectionId == c.Id && r.EvaluatorId == userId), cancellationToken);

            if (pendingRating)
            {
                return new GateStatusDto(
                    false,
                    true,
                    $"Tienes una evaluación pendiente de una conexión reciente. Para aceptar una nueva, califica en «Conexiones». El bloqueo se libera al calificar o cuando termina la ventana de {windowDays} días.");
            }

            return new GateStatusDto(true, true, null);
        }

        if (role == RoleNames.Empleador)
        {
            var pendingAgreement = await connections.QueryNoTracking()
                .AnyAsync(c => c.EmployerId == userId
                               && c.Status == ConnectionStatus.EnCurso
                               && c.StudentContacted == true
                               && c.EmployerAgreement == null
                               && c.StudentRespondedAt > gateFrom, cancellationToken);

            if (pendingAgreement)
            {
                return new GateStatusDto(
                    true,
                    false,
                    $"Tienes una conexión en la que el estudiante confirmó contacto y falta que indiques si hubo acuerdo. Para publicar una nueva oferta, responde en «Conexiones». Si no respondes, el bloqueo se liberará automáticamente a los {gateDays} días.");
            }

            var pendingRating = await connections.QueryNoTracking()
                .AnyAsync(c => c.EmployerId == userId
                               && c.EmployerAgreement == true
                               && c.RatingAvailableAt != null
                               && c.RatingAvailableAt <= now
                               && c.RatingAvailableAt > windowFrom
                               && !ratings.QueryNoTracking()
                                   .Any(r => r.ConnectionId == c.Id && r.EvaluatorId == userId), cancellationToken);

            if (pendingRating)
            {
                return new GateStatusDto(
                    true,
                    false,
                    $"Tienes una evaluación pendiente de una conexión reciente. Para publicar una nueva oferta, califica en «Conexiones». El bloqueo se libera al calificar o cuando termina la ventana de {windowDays} días.");
            }

            return new GateStatusDto(true, true, null);
        }

        return new GateStatusDto(true, true, null);
    }

    public async Task EnsureCanAcceptAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var status = await GetStatusAsync(studentId, RoleNames.Estudiante, cancellationToken);
        if (!status.CanAcceptConnections)
        {
            throw new ConflictException(status.Message ?? "No puedes aceptar una nueva conexión por ahora.");
        }
    }

    public async Task EnsureCanPublishAsync(Guid employerId, CancellationToken cancellationToken = default)
    {
        var status = await GetStatusAsync(employerId, RoleNames.Empleador, cancellationToken);
        if (!status.CanPublishOffers)
        {
            throw new ConflictException(status.Message ?? "No puedes publicar una nueva oferta por ahora.");
        }
    }
}
