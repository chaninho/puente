using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Puente.Api.Common;
using Puente.Api.Data;
using Puente.Api.Data.Entities;
using Puente.Api.Options;

namespace Puente.Api.Seed;

public sealed class SeedService(
    PuenteDbContext db,
    IServiceProvider services,
    IOptions<SeedOptions> seedOptions,
    ILogger<SeedService> logger)
{
    private readonly SeedOptions _options = seedOptions.Value;

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Seed deshabilitado.");
            return;
        }

        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        await SeedRolesAsync();
        await SeedCatalogsAsync(cancellationToken);
        await SeedConfigurationAsync(cancellationToken);

        _ = await EnsureUserAsync(
            "admin@puente.cl",
            _options.AdminPassword,
            "Equipo",
            "Puente",
            "+56911111111",
            RoleNames.Administrador,
            cancellationToken);

        _ = await EnsureStudentAsync(
            "estudiante@udec.cl",
            "Camila",
            "Rojas",
            "+56922222222",
            "Universidad de Concepción",
            "Ingeniería Civil Informática",
            "Concepción",
            cancellationToken);

        _ = await EnsureStudentAsync(
            "estudiante2@ubiobio.cl",
            "Diego",
            "Muñoz",
            "+56933333333",
            "Universidad del Bío-Bío",
            "Ingeniería Comercial",
            "Concepción",
            cancellationToken);

        var employer = await EnsureEmployerAsync(
            "empleador@cafebiobio.cl",
            EmployerType.Empresa,
            "76.123.456-0",
            "Café del Biobío SpA",
            "Café del Biobío SpA",
            null,
            null,
            "Concepción",
            cancellationToken);

        var employer2 = await EnsureEmployerAsync(
            "rodrigo@puente.cl",
            EmployerType.PersonaNatural,
            "12.345.678-5",
            null,
            null,
            "Rodrigo",
            "Salazar",
            "Talcahuano",
            cancellationToken);

        if (_options.DemoOffers)
        {
            await SeedOffersAsync(employer.UserId, employer2.UserId, cancellationToken);
        }

        logger.LogInformation("Datos iniciales verificados.");
    }

    private async Task SeedRolesAsync()
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }
    }

    private async Task SeedCatalogsAsync(CancellationToken cancellationToken)
    {
        if (!await db.Institutions.AnyAsync(cancellationToken))
        {
            var institutions = new[]
            {
                NewInstitution("Universidad de Concepción", InstitutionType.Universidad, ["udec.cl", "alumnos.udec.cl"]),
                NewInstitution("Universidad del Bío-Bío", InstitutionType.Universidad, ["ubiobio.cl", "alumnos.ubiobio.cl"]),
                NewInstitution("Universidad Católica de la Santísima Concepción", InstitutionType.Universidad, ["ucsc.cl"]),
                NewInstitution("Universidad San Sebastián", InstitutionType.Universidad, ["uss.cl"]),
                NewInstitution("Instituto Profesional Virginio Gómez", InstitutionType.InstitutoProfesional, ["virginiogomez.cl"]),
                NewInstitution("Instituto Profesional AIEP", InstitutionType.InstitutoProfesional, ["aiep.cl"]),
                NewInstitution("CFT Lota Arauco", InstitutionType.CentroFormacionTecnica, ["cftlotaarauco.cl"]),
                NewInstitution("CFT San Agustín", InstitutionType.CentroFormacionTecnica, ["cftsanagustin.cl"]),
            };

            db.Institutions.AddRange(institutions);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Communes.AnyAsync(cancellationToken))
        {
            var communes = new[]
            {
                "Concepción", "Talcahuano", "Chiguayante", "San Pedro de la Paz", "Hualpén",
                "Coronel", "Lota", "Penco", "Tomé", "Florida", "Los Ángeles", "Chillán",
            }.Select(name => new Commune { Name = name, Region = "Biobío" });

            db.Communes.AddRange(communes);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Careers.AnyAsync(cancellationToken))
        {
            var careers = new[]
            {
                "Ingeniería Civil Informática", "Ingeniería Civil Industrial", "Ingeniería Comercial",
                "Contabilidad y Auditoría", "Administración de Empresas", "Derecho", "Psicología",
                "Arquitectura", "Enfermería", "Técnico en Enfermería", "Diseño Gráfico",
                "Publicidad", "Pedagogía en Educación Básica", "Ingeniería en Construcción",
            }.Select(name => new Career { Name = name });

            db.Careers.AddRange(careers);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            var categories = new[]
            {
                "Apoyo administrativo", "Atención de público", "Ventas y promotoría",
                "Docencia y tutorías", "Diseño y contenido", "Tecnología y desarrollo",
                "Gastronomía y eventos", "Logística y reparto", "Cuidado y niñera",
                "Limpieza y mantenimiento", "Construcción y oficios", "Traducción e idiomas",
            }.Select(name => new Category { Name = name });

            db.Categories.AddRange(categories);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Languages.AnyAsync(cancellationToken))
        {
            var languages = new[] { "Inglés", "Portugués", "Francés", "Alemán", "Mapudungun" }
                .Select(name => new Language { Name = name });

            db.Languages.AddRange(languages);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Tags.AnyAsync(cancellationToken))
        {
            var tags = new List<Tag>
            {
                NewTag("Respetuoso", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("Paga a tiempo", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("Comunicación clara", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("Buena organización", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("Flexible con horarios", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("Ambiente seguro", TagTargetRole.Empleador, TagType.Positiva),
                NewTag("No paga a tiempo", TagTargetRole.Empleador, TagType.Negativa),
                NewTag(ReviewTriggerTags.FakeIdentity, TagTargetRole.Empleador, TagType.Negativa),
                NewTag(ReviewTriggerTags.NotEmployer, TagTargetRole.Empleador, TagType.Negativa),
                NewTag("No respeta acuerdos", TagTargetRole.Empleador, TagType.Negativa),
                NewTag("Comunicación deficiente", TagTargetRole.Empleador, TagType.Negativa),
                NewTag("Condiciones distintas a lo publicado", TagTargetRole.Empleador, TagType.Negativa),
                NewTag("Trato irrespetuoso", TagTargetRole.Empleador, TagType.Negativa),

                NewTag("Puntual", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Responsable", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Buena comunicación", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Proactivo", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Aprende rápido", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Trabajo de calidad", TagTargetRole.Estudiante, TagType.Positiva),
                NewTag("Impuntual", TagTargetRole.Estudiante, TagType.Negativa),
                NewTag(ReviewTriggerTags.FakeIdentity, TagTargetRole.Estudiante, TagType.Negativa),
                NewTag(ReviewTriggerTags.NotStudent, TagTargetRole.Estudiante, TagType.Negativa),
                NewTag("No cumple acuerdos", TagTargetRole.Estudiante, TagType.Negativa),
                NewTag("Comunicación deficiente", TagTargetRole.Estudiante, TagType.Negativa),
                NewTag("Abandona el trabajo", TagTargetRole.Estudiante, TagType.Negativa),
                NewTag("Trabajo de baja calidad", TagTargetRole.Estudiante, TagType.Negativa),
            };

            db.Tags.AddRange(tags);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedConfigurationAsync(CancellationToken cancellationToken)
    {
        var defaults = new Dictionary<string, string>
        {
            [ConfigKeys.GateDiasEspera] = "7",
            [ConfigKeys.SinRespuestaDias] = "7",
            [ConfigKeys.CalificacionVentanaDias] = "7",
            [ConfigKeys.CalificacionEsperaDias] = "7",
            [ConfigKeys.PenalizacionAdvertenciaUmbral] = "3",
            [ConfigKeys.PenalizacionSuspensionUmbral] = "5",
            [ConfigKeys.PenalizacionSuspensionDias] = "7",
            [ConfigKeys.PenalizacionPermanenteUmbral] = "8",
            [ConfigKeys.CuentaSospechosaPalabras] = "test,prueba,asdf,admin,xxxx",
            [ConfigKeys.CuposHabilitado] = "false",
            [ConfigKeys.CuposInicialesGratis] = "10",
            [ConfigKeys.CuposMensualesGratis] = "5",
            [ConfigKeys.CuposPrecioSuscripcionCLP] = "14990",
            [ConfigKeys.CuposPrecioPackCLP] = "4990",
            [ConfigKeys.CuposPackCantidad] = "5",
        };

        var existingKeys = await db.ConfigurationEntries
            .Select(c => c.Key)
            .ToListAsync(cancellationToken);

        foreach (var (key, value) in defaults)
        {
            if (!existingKeys.Contains(key))
            {
                db.ConfigurationEntries.Add(new ConfigurationEntry
                {
                    Key = key,
                    Value = value,
                    Description = "Valor inicial cargado por el seed.",
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApplicationUser> EnsureUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string phone,
        string role,
        CancellationToken cancellationToken)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null) return existing;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phone,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo crear el usuario {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private async Task<StudentProfile> EnsureStudentAsync(
        string email,
        string firstName,
        string lastName,
        string phone,
        string institutionName,
        string careerName,
        string communeName,
        CancellationToken cancellationToken)
    {
        var user = await EnsureUserAsync(email, _options.DemoPassword, firstName, lastName, phone, RoleNames.Estudiante, cancellationToken);
        var profile = await db.StudentProfiles.FirstOrDefaultAsync(s => s.UserId == user.Id, cancellationToken);
        if (profile is not null) return profile;

        var institution = await db.Institutions.FirstAsync(i => i.Name == institutionName, cancellationToken);
        var career = await db.Careers.FirstAsync(c => c.Name == careerName, cancellationToken);
        var commune = await db.Communes.FirstAsync(c => c.Name == communeName, cancellationToken);

        profile = new StudentProfile
        {
            UserId = user.Id,
            InstitutionId = institution.Id,
            CareerId = career.Id,
            CommuneId = commune.Id,
            Biography = "Estudiante con disponibilidad para trabajos puntuales y proyectos freelance.",
            CertificateFolio = "UDEC-2026-0451",
        };

        var categoryIds = await db.Categories
            .Where(c => c.Name == "Tecnología y desarrollo" || c.Name == "Diseño y contenido" || c.Name == "Docencia y tutorías")
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        foreach (var categoryId in categoryIds)
        {
            profile.Categories.Add(new StudentCategory { StudentId = user.Id, CategoryId = categoryId });
        }

        var languageIds = await db.Languages
            .Where(l => l.Name == "Inglés" || l.Name == "Portugués")
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        foreach (var languageId in languageIds)
        {
            profile.Languages.Add(new StudentLanguage { StudentId = user.Id, LanguageId = languageId });
        }

        profile.Availabilities.Add(new StudentAvailability
        {
            StudentId = user.Id,
            DayOfWeek = 1,
            StartTime = new TimeOnly(15, 0),
            EndTime = new TimeOnly(20, 0),
        });

        profile.Availabilities.Add(new StudentAvailability
        {
            StudentId = user.Id,
            DayOfWeek = 6,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(14, 0),
        });

        db.StudentProfiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);
        return profile;
    }

    private async Task<EmployerProfile> EnsureEmployerAsync(
        string email,
        EmployerType type,
        string rut,
        string? businessName,
        string? legalName,
        string? firstName,
        string? lastName,
        string communeName,
        CancellationToken cancellationToken)
    {
        var displayFirst = firstName ?? businessName ?? "Empleador";
        var user = await EnsureUserAsync(
            email,
            _options.DemoPassword,
            displayFirst,
            lastName ?? "Empresa",
            "+56944444444",
            RoleNames.Empleador,
            cancellationToken);

        var profile = await db.EmployerProfiles.FirstOrDefaultAsync(e => e.UserId == user.Id, cancellationToken);
        if (profile is not null) return profile;

        var commune = await db.Communes.FirstAsync(c => c.Name == communeName, cancellationToken);

        profile = new EmployerProfile
        {
            UserId = user.Id,
            Type = type,
            Rut = rut.Replace(".", string.Empty).Replace("-", string.Empty).ToUpperInvariant(),
            BusinessName = businessName,
            LegalName = legalName,
            FirstName = firstName,
            LastName = lastName,
            CommuneId = commune.Id,
        };

        db.EmployerProfiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);
        return profile;
    }

    private async Task SeedOffersAsync(Guid employer1, Guid employer2, CancellationToken cancellationToken)
    {
        var target = Math.Max(0, _options.DemoOfferCount);
        var existing = await db.Offers.CountAsync(cancellationToken);
        if (existing >= target) return;

        var categoryIds = await db.Categories.Select(c => c.Id).ToListAsync(cancellationToken);
        var careerIds = await db.Careers.Select(c => c.Id).ToListAsync(cancellationToken);
        var communeIds = await db.Communes.Select(c => c.Id).ToListAsync(cancellationToken);
        var employers = new[] { employer1, employer2 };

        // Las primeras 24 ofertas cubren las 2 primeras páginas del listado
        // (12 por página) y se muestran con títulos reales.
        var curatedTitles = new[]
        {
            "Apoyo en inventario", "Promotor/a de ventas", "Tutor/a de matemáticas",
            "Diseño de piezas gráficas", "Atención en cafetería", "Reparto en bicicleta",
            "Armado de muebles", "Asistente de bodega", "Community manager",
            "Niñera por tardes", "Garzón/a para eventos", "Digitador/a de datos",
            "Soporte técnico básico", "Traducción de documentos", "Limpieza de oficina",
            "Asistente de marketing", "Monitor/a de talleres", "Ayudante de cocina",
            "Desarrollo de landing page", "Edición de video", "Fotografía de productos",
            "Clases de inglés", "Reposición en supermercado", "Anfitrión/a de eventos",
        };

        var random = new Random(20261202);
        var now = DateTime.UtcNow;
        var toCreate = target - existing;
        var curatedCount = Math.Min(curatedTitles.Length, target);

        for (var batchStart = 0; batchStart < toCreate; batchStart += 100)
        {
            var batch = new List<Offer>();
            var batchSize = Math.Min(100, toCreate - batchStart);

            for (var i = 0; i < batchSize; i++)
            {
                var index = existing + batchStart + i;
                var isCurated = index < curatedCount;
                var type = random.NextDouble() < 0.6 ? OfferType.Puntual : OfferType.Fija;
                var start = DateOnly.FromDateTime(now.AddDays(random.Next(1, 45)));
                DateOnly? end;
                var indefinite = false;
                var singleDay = false;

                if (type == OfferType.Puntual)
                {
                    singleDay = index % 9 == 0;
                    end = singleDay ? start : start.AddDays(random.Next(1, 15));
                }
                else
                {
                    indefinite = random.NextDouble() < 0.3;
                    end = indefinite ? null : start.AddDays(random.Next(30, 180));
                }
                var title = isCurated
                    ? curatedTitles[index]
                    : $"Prueba · {index + 1}";

                var offer = new Offer
                {
                    EmployerId = employers[index % employers.Length],
                    Title = title,
                    Type = type,
                    Description = isCurated
                        ? $"Buscamos estudiante para {title.ToLowerInvariant()} en la provincia de Concepción. "
                          + "Se ofrece un ambiente respetuoso, horario flexible y pago acordado al finalizar la tarea."
                        : "Oferta de prueba generada para la demo.",
                    CommuneId = communeIds[random.Next(communeIds.Count)],
                    StartDate = start,
                    EndDate = end,
                    ApproximateDuration = type == OfferType.Puntual
                        ? singleDay ? "1 día" : $"{random.Next(1, 6)} semanas"
                        : null,
                    WorkDaysCount = type == OfferType.Puntual
                        ? singleDay ? 1 : random.Next(1, end!.Value.DayNumber - start.DayNumber + 1)
                        : null,
                    IsIndefinite = indefinite,
                    IsScheduleFlexible = isCurated ? index % 5 == 0 : random.NextDouble() < 0.05,
                    Amount = random.Next(2, 80) * 10000,
                    PaymentUnit = type == OfferType.Puntual ? PaymentUnit.Total : PaymentUnit.Mes,
                    IsNegotiable = random.NextDouble() < 0.2,
                    Status = isCurated
                        ? OfferStatus.Abierta
                        : random.NextDouble() < 0.9 ? OfferStatus.Abierta : OfferStatus.Cerrada,
                    CreatedAt = isCurated
                        ? now.AddMinutes(-index)
                        : now.AddDays(-2).AddMinutes(-index),
                };

                var categoryCount = isCurated ? 2 : 1;
                for (var categoryIndex = 0; categoryIndex < categoryCount; categoryIndex++)
                {
                    offer.Categories.Add(new OfferCategory
                    {
                        CategoryId = categoryIds[(index + categoryIndex) % categoryIds.Count],
                    });
                }

                var careerCount = isCurated ? 2 : 1;
                for (var careerIndex = 0; careerIndex < careerCount; careerIndex++)
                {
                    offer.Careers.Add(new OfferCareer
                    {
                        CareerId = careerIds[(index + careerIndex) % careerIds.Count],
                    });
                }

                // Las curadas alternan ofertas de 1, 2, 3 y 7 días para probar el filtro.
                var dayCount = isCurated
                    ? index % 8 == 0 ? 7 : (index % 3) + 1
                    : 1;
                var firstDay = (index % 7) + 1;

                for (var dayIndex = 0; dayIndex < dayCount; dayIndex++)
                {
                    var day = ((firstDay + dayIndex - 1) % 7) + 1;
                    var startHour = 8 + random.Next(0, 6);

                    offer.Availabilities.Add(new OfferAvailability
                    {
                        OfferId = offer.Id,
                        DayOfWeek = day,
                        StartTime = new TimeOnly(startHour, 0),
                        EndTime = new TimeOnly(startHour + 5, 0),
                    });
                }

                batch.Add(offer);
            }

            db.Offers.AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("Se generaron {Count} ofertas ficticias.", toCreate);
    }

    public async Task RestoreDemoConnectionsAsync(CancellationToken cancellationToken = default)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var emails = new[]
        {
            "estudiante@udec.cl",
            "estudiante2@ubiobio.cl",
            "empleador@cafebiobio.cl",
            "rodrigo@puente.cl",
        };

        var demoUsers = new List<ApplicationUser>();
        foreach (var email in emails)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                logger.LogWarning("No se pudieron restaurar las conexiones demo: falta la cuenta {Email}.", email);
                return;
            }

            demoUsers.Add(user);
        }

        var demoUserIds = demoUsers.Select(u => u.Id).ToList();

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            IDbContextTransaction? transaction = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(cancellationToken)
                : null;

            await using (transaction)
            {
                var affectedConnections = await db.Connections
                    .Where(c => demoUserIds.Contains(c.StudentId) || demoUserIds.Contains(c.EmployerId))
                    .ToListAsync(cancellationToken);

                var connectionIds = affectedConnections.Select(c => c.Id).ToList();
                var connectionLinks = connectionIds.Select(id => $"/conexiones/{id}").ToHashSet();

                var notifications = await db.Notifications
                    .Where(n => demoUserIds.Contains(n.UserId) || (n.Link != null && n.Link.StartsWith("/conexiones/")))
                    .ToListAsync(cancellationToken);
                db.Notifications.RemoveRange(notifications.Where(n =>
                    demoUserIds.Contains(n.UserId) || connectionLinks.Contains(n.Link!)));

                var consumptions = await db.QuotaConsumptions
                    .Where(q => demoUserIds.Contains(q.StudentId)
                                || (q.ConnectionId != null && connectionIds.Contains(q.ConnectionId.Value)))
                    .ToListAsync(cancellationToken);
                db.QuotaConsumptions.RemoveRange(consumptions);

                var assignedTags = await db.AssignedTags
                    .Where(a => demoUserIds.Contains(a.EvaluatorId) || demoUserIds.Contains(a.EvaluatedId))
                    .ToListAsync(cancellationToken);
                db.AssignedTags.RemoveRange(assignedTags);

                var applications = await db.OfferApplications
                    .Include(a => a.Offer)
                    .Where(a => demoUserIds.Contains(a.StudentId) || demoUserIds.Contains(a.Offer.EmployerId))
                    .ToListAsync(cancellationToken);

                var now = DateTime.UtcNow;
                foreach (var offer in applications
                             .Where(a => a.Status == ApplicationStatus.Aceptada && a.Offer.Status == OfferStatus.Cerrada)
                             .Select(a => a.Offer)
                             .DistinctBy(o => o.Id))
                {
                    offer.Status = OfferStatus.Abierta;
                    offer.UpdatedAt = now;
                }

                db.OfferApplications.RemoveRange(applications);

                var proposals = await db.Proposals
                    .Where(p => demoUserIds.Contains(p.StudentId) || demoUserIds.Contains(p.EmployerId))
                    .ToListAsync(cancellationToken);
                db.Proposals.RemoveRange(proposals);
                db.Connections.RemoveRange(affectedConnections);

                var penalties = await db.Penalties
                    .Where(p => demoUserIds.Contains(p.UserId))
                    .ToListAsync(cancellationToken);
                db.Penalties.RemoveRange(penalties);

                var reviews = await db.AccountReviews
                    .Where(r => demoUserIds.Contains(r.UserId))
                    .ToListAsync(cancellationToken);
                db.AccountReviews.RemoveRange(reviews);

                foreach (var user in demoUsers)
                {
                    user.SuspiciousReason = null;
                }

                await db.SaveChangesAsync(cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
        });

        logger.LogWarning("Conexiones, propuestas y postulaciones demo restablecidas.");
    }

    private static Institution NewInstitution(string name, InstitutionType type, string[] domains)
    {
        var institution = new Institution { Name = name, Type = type };
        foreach (var domain in domains)
        {
            institution.Domains.Add(new InstitutionalDomain { Domain = domain });
        }
        return institution;
    }

    private static Tag NewTag(string text, TagTargetRole targetRole, TagType type)
        => new() { Text = text, TargetRole = targetRole, Type = type };
}
