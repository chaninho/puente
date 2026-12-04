using Puente.Api.Data.Entities;
using Puente.Api.Dtos;

namespace Puente.Api.Services;

public static class Mappers
{
    public static StudentPublicDto ToPublic(
        StudentProfile student,
        ReputationDto reputation,
        Guid? connectionId = null,
        Guid? photoFileId = null)
    {
        var lastName = student.User.LastName?.Trim() ?? string.Empty;
        var initial = lastName.Length == 0
            ? string.Empty
            : $"{char.ToUpperInvariant(lastName[0])}.";

        var lastActivity = student.User.UpdatedAt ?? student.User.CreatedAt;

        return new StudentPublicDto(
            student.UserId,
            student.User.FirstName,
            initial,
            student.Commune?.Name,
            student.Institution?.Name ?? string.Empty,
            student.Career?.Name ?? string.Empty,
            student.Categories
                .Select(c => new NamedItemDto(c.CategoryId, c.Category.Name))
                .OrderBy(c => c.Name)
                .ToList(),
            student.Languages
                .Select(l => new NamedItemDto(l.LanguageId, l.Language.Name))
                .OrderBy(l => l.Name)
                .ToList(),
            student.Availabilities
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilityItemDto(a.DayOfWeek, a.StartTime, a.EndTime))
                .ToList(),
            reputation,
            lastActivity >= DateTime.UtcNow.AddDays(-30),
            student.StudentVerifiedAt is not null,
            connectionId,
            photoFileId);
    }

    public static EmployerMinimalDto ToMinimal(EmployerProfile employer, ReputationDto reputation)
        => new(
            employer.UserId,
            employer.Type,
            DisplayName(employer),
            employer.Commune?.Name,
            reputation,
            employer.CreatedAt);

    public static string DisplayName(EmployerProfile employer)
    {
        if (employer.Type == EmployerType.Empresa)
        {
            var business = employer.BusinessName ?? employer.LegalName;
            if (!string.IsNullOrWhiteSpace(business)) return business!;
        }

        var fullName = $"{employer.FirstName} {employer.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(fullName)) return fullName;

        return employer.User?.FullName ?? "Empleador";
    }
}
