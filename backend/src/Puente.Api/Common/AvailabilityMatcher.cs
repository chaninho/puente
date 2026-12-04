using Puente.Api.Data.Entities;

namespace Puente.Api.Common;

public static class AvailabilityMatcher
{
    /// <summary>
    /// Hay coincidencia cuando algún bloque de la oferta está completamente
    /// contenido en un bloque disponible del estudiante, en el mismo día.
    /// </summary>
    public static bool Matches(
        IReadOnlyCollection<StudentAvailability> studentAvailabilities,
        IReadOnlyCollection<OfferAvailability> offerAvailabilities)
        => studentAvailabilities.Any(student =>
            offerAvailabilities.Any(offer =>
                offer.DayOfWeek == student.DayOfWeek
                && offer.StartTime >= student.StartTime
                && offer.EndTime <= student.EndTime));
}
