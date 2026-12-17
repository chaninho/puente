using Puente.Api.Data.Entities;

namespace Puente.Api.Services;

/// <summary>
/// Calcula los plazos de la confirmación de contacto. En invitaciones directas
/// se respeta el tiempo estimado elegido por el empleador; en conexiones por
/// oferta (o sin tiempo estimado) se usa el plazo configurado.
/// </summary>
public static class ConnectionTiming
{
    public static DateTime GetContactResponseAvailableAt(Connection connection, int configuredDays)
    {
        var isOffer = connection.Modality == ConnectionModality.Oferta
                      || connection.Proposal?.Origin == ProposalOrigin.Postulacion;
        var isDirectWithOffer = !isOffer && connection.Offer is not null;

        if (isOffer || isDirectWithOffer)
        {
            if (isDirectWithOffer)
            {
                var estimatedDays = GetDirectContactDays(connection.Proposal?.EstimatedContactTime);
                if (estimatedDays is not null)
                    return connection.AcceptedAt.AddDays(Math.Max(0, estimatedDays.Value));
            }

            var offerDate = connection.Offer?.StartDate ?? connection.Offer?.EndDate;
            if (offerDate is { } date)
            {
                var acceptedDate = DateOnly.FromDateTime(connection.AcceptedAt);
                if (date <= acceptedDate) return connection.AcceptedAt;

                var daysUntilStart = date.DayNumber - acceptedDate.DayNumber;
                var days = Math.Min(Math.Max(0, configuredDays), daysUntilStart);
                return connection.AcceptedAt.AddDays(Math.Max(0, days));
            }

            return connection.AcceptedAt.AddDays(Math.Max(0, configuredDays));
        }

        var directDays = GetDirectContactDays(connection.Proposal?.EstimatedContactTime) ?? configuredDays;
        return connection.AcceptedAt.AddDays(Math.Max(0, directDays));
    }

    public static DateTime GetContactResponseCloseAt(Connection connection, int configuredDays)
        => GetContactResponseAvailableAt(connection, configuredDays)
            .AddDays(Math.Max(1, configuredDays));

    public static int? GetDirectContactDays(string? estimatedContactTime)
    {
        if (string.IsNullOrWhiteSpace(estimatedContactTime)) return null;

        var normalized = estimatedContactTime.Trim().ToLowerInvariant()
            .Replace("á", "a")
            .Replace("é", "e")
            .Replace("í", "i")
            .Replace("ó", "o")
            .Replace("ú", "u");

        return normalized switch
        {
            "el mismo dia" => 0,
            // Se conserva por compatibilidad con propuestas creadas antes de quitar la opción.
            "hoy" => 0,
            "en 2 dias" => 2,
            "esta semana" => 7,
            "la proxima semana" => 14,
            "en 2 semanas" => 14,
            "este mes" => 30,
            _ => null,
        };
    }
}
