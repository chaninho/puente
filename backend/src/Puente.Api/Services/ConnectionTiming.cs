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

        var days = isOffer
            ? configuredDays
            : GetDirectContactDays(connection.Proposal?.EstimatedContactTime) ?? configuredDays;

        return connection.AcceptedAt.AddDays(Math.Max(0, days));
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
