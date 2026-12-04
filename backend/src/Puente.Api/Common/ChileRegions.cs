namespace Puente.Api.Common;

/// <summary>
/// Regiones de Chile fijas. Las comunas se administran desde el catálogo y
/// deben pertenecer a una de estas regiones.
/// </summary>
public static class ChileRegions
{
    public static readonly IReadOnlyList<string> All =
    [
        "Arica y Parinacota",
        "Tarapacá",
        "Antofagasta",
        "Atacama",
        "Coquimbo",
        "Valparaíso",
        "Metropolitana de Santiago",
        "O'Higgins",
        "Maule",
        "Ñuble",
        "Biobío",
        "La Araucanía",
        "Los Ríos",
        "Los Lagos",
        "Aysén",
        "Magallanes",
    ];
}
