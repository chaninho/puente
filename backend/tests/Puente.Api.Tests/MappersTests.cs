using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Services;

namespace Puente.Api.Tests;

public class MappersTests
{
    private static StudentProfile BuildStudent()
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FirstName = "Camila",
            LastName = "rojas",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
        };

        return new StudentProfile
        {
            UserId = user.Id,
            User = user,
            Institution = new Institution { Name = "Universidad de Concepción" },
            Career = new Career { Name = "Ingeniería Civil Informática" },
            Commune = new Commune { Name = "Concepción" },
            Categories =
            {
                new StudentCategory { Category = new Category { Name = "Diseño" } },
                new StudentCategory { Category = new Category { Name = "Análisis de datos" } },
            },
            Languages =
            {
                new StudentLanguage { Language = new Language { Name = "Inglés" } },
            },
            Availabilities =
            {
                new StudentAvailability
                {
                    DayOfWeek = 3,
                    StartTime = new TimeOnly(15, 0),
                    EndTime = new TimeOnly(18, 0),
                },
                new StudentAvailability
                {
                    DayOfWeek = 1,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(12, 0),
                },
            },
        };
    }

    [Fact]
    public void ToPublic_OnlyExposesLastNameInitial()
    {
        var student = BuildStudent();

        var dto = Mappers.ToPublic(student, ReputationDto.Empty);

        Assert.Equal("Camila", dto.FirstName);
        Assert.Equal("R.", dto.LastNameInitial);
        Assert.DoesNotContain("rojas", dto.LastNameInitial, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ToPublic_SortsCategoriesAndAvailabilities()
    {
        var dto = Mappers.ToPublic(BuildStudent(), ReputationDto.Empty);

        Assert.Equal(new[] { "Análisis de datos", "Diseño" }, dto.Categories.Select(c => c.Name));
        Assert.Equal(new[] { 1, 3 }, dto.Availabilities.Select(a => a.DayOfWeek));
    }

    [Fact]
    public void ToPublic_MarksRecentlyActiveStudents()
    {
        var dto = Mappers.ToPublic(BuildStudent(), ReputationDto.Empty);

        Assert.True(dto.RecentlyActive);
    }

    [Fact]
    public void ToPublic_HandlesEmptyLastName()
    {
        var student = BuildStudent();
        student.User.LastName = "  ";

        var dto = Mappers.ToPublic(student, ReputationDto.Empty);

        Assert.Equal(string.Empty, dto.LastNameInitial);
    }

    [Fact]
    public void DisplayName_PrefersBusinessNameForCompanies()
    {
        var employer = new EmployerProfile
        {
            Type = EmployerType.Empresa,
            BusinessName = "Café Biobío",
            LegalName = "Café Biobío SpA",
            User = new ApplicationUser { FirstName = "Ignacio", LastName = "Pérez" },
        };

        Assert.Equal("Café Biobío", Mappers.DisplayName(employer));
    }

    [Fact]
    public void DisplayName_FallsBackToLegalNameThenPersonName()
    {
        var company = new EmployerProfile
        {
            Type = EmployerType.Empresa,
            LegalName = "Comercial Andes SpA",
            User = new ApplicationUser { FirstName = "Ignacio", LastName = "Pérez" },
        };
        Assert.Equal("Comercial Andes SpA", Mappers.DisplayName(company));

        var person = new EmployerProfile
        {
            Type = EmployerType.PersonaNatural,
            FirstName = "Ignacio",
            LastName = "Pérez",
            User = new ApplicationUser { FirstName = "Otro", LastName = "Nombre" },
        };
        Assert.Equal("Ignacio Pérez", Mappers.DisplayName(person));
    }

    [Fact]
    public void DisplayName_UsesUserFullNameAsLastResort()
    {
        var employer = new EmployerProfile
        {
            Type = EmployerType.PersonaNatural,
            User = new ApplicationUser { FirstName = "Ana", LastName = "Soto" },
        };

        Assert.Equal("Ana Soto", Mappers.DisplayName(employer));
    }

    [Fact]
    public void ToMinimal_UsesDisplayNameAndCommune()
    {
        var employer = new EmployerProfile
        {
            UserId = Guid.NewGuid(),
            Type = EmployerType.Empresa,
            BusinessName = "Café Biobío",
            Commune = new Commune { Name = "Los Ángeles" },
            CreatedAt = DateTime.UtcNow,
            User = new ApplicationUser { FirstName = "Ignacio", LastName = "Pérez" },
        };

        var dto = Mappers.ToMinimal(employer, ReputationDto.Empty);

        Assert.Equal("Café Biobío", dto.DisplayName);
        Assert.Equal("Los Ángeles", dto.Commune);
    }
}
