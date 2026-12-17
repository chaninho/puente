using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IAdminService
{
    Task<SettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<SettingsDto> UpdateSettingsAsync(UpdateSettingsRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminCatalogItemDto>> GetCatalogAsync(
        string catalog,
        TagTargetRole? targetRole,
        CancellationToken cancellationToken = default);
    Task<AdminStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
    Task<Guid> CreateCatalogItemAsync(string catalog, CatalogUpsertRequest request, CancellationToken cancellationToken = default);
    Task UpdateCatalogItemAsync(string catalog, Guid id, CatalogUpsertRequest request, CancellationToken cancellationToken = default);
    Task DeleteCatalogItemAsync(string catalog, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FlaggedAccountDto>> GetFlaggedAsync(CancellationToken cancellationToken = default);
    Task ReviewFlaggedAsync(Guid adminId, Guid reviewId, ReviewFlaggedAccountRequest request, CancellationToken cancellationToken = default);
}

public sealed class AdminService(
    IRepository<Category> categories,
    IRepository<Commune> communes,
    IRepository<Career> careers,
    IRepository<Language> languages,
    IRepository<Institution> institutions,
    IRepository<InstitutionalDomain> domains,
    IRepository<Tag> tags,
    IRepository<Offer> offers,
    IRepository<Connection> connections,
    IRepository<AccountReview> reviews,
    IRepository<ApplicationUser> users,
    IRepository<StudentProfile> students,
    IRepository<EmployerProfile> employers,
    IConfigurationService configuration,
    INotificationService notifications,
    IUnitOfWork unitOfWork) : IAdminService
{
    private static readonly Dictionary<string, string> DefaultSettings = new(StringComparer.OrdinalIgnoreCase)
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

    private static readonly HashSet<string> NumericSettings = new(StringComparer.OrdinalIgnoreCase)
    {
        ConfigKeys.GateDiasEspera,
        ConfigKeys.SinRespuestaDias,
        ConfigKeys.CalificacionVentanaDias,
        ConfigKeys.CalificacionEsperaDias,
        ConfigKeys.PenalizacionAdvertenciaUmbral,
        ConfigKeys.PenalizacionSuspensionUmbral,
        ConfigKeys.PenalizacionSuspensionDias,
        ConfigKeys.PenalizacionPermanenteUmbral,
        ConfigKeys.CuposInicialesGratis,
        ConfigKeys.CuposMensualesGratis,
        ConfigKeys.CuposPrecioSuscripcionCLP,
        ConfigKeys.CuposPrecioPackCLP,
        ConfigKeys.CuposPackCantidad,
    };

    public async Task<SettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var stored = await configuration.GetAllAsync(cancellationToken);
        var merged = new Dictionary<string, string>(DefaultSettings, StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in stored)
        {
            if (DefaultSettings.ContainsKey(key)) merged[key] = value;
        }

        return new SettingsDto(merged);
    }

    public async Task<IReadOnlyList<AdminCatalogItemDto>> GetCatalogAsync(
        string catalog,
        TagTargetRole? targetRole,
        CancellationToken cancellationToken = default)
    {
        switch (NormalizeCatalog(catalog))
        {
            case "categorias":
                return await categories.QueryNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new AdminCatalogItemDto(c.Id, c.Name))
                    .ToListAsync(cancellationToken);

            case "comunas":
                return await communes.QueryNoTracking()
                    .OrderBy(c => c.Region)
                    .ThenBy(c => c.Name)
                    .Select(c => new AdminCatalogItemDto(c.Id, c.Name, c.Region))
                    .ToListAsync(cancellationToken);

            case "carreras":
                return await careers.QueryNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new AdminCatalogItemDto(c.Id, c.Name))
                    .ToListAsync(cancellationToken);

            case "idiomas":
                return await languages.QueryNoTracking()
                    .OrderBy(l => l.Name)
                    .Select(l => new AdminCatalogItemDto(l.Id, l.Name))
                    .ToListAsync(cancellationToken);

            case "instituciones":
            {
                var list = await institutions.QueryNoTracking()
                    .Include(i => i.Domains)
                    .OrderBy(i => i.Name)
                    .ToListAsync(cancellationToken);

                return list.Select(i => new AdminCatalogItemDto(
                    i.Id,
                    i.Name,
                    Type: i.Type.ToString(),
                    Domains: i.Domains.OrderBy(d => d.Domain).Select(d => d.Domain).ToList())).ToList();
            }

            case "etiquetas":
            {
                var query = tags.QueryNoTracking();
                if (targetRole is { } role)
                    query = query.Where(t => t.TargetRole == role);

                var list = await query
                    .OrderBy(t => t.TargetRole)
                    .ThenBy(t => t.Type)
                    .ThenBy(t => t.Text)
                    .ToListAsync(cancellationToken);

                return list.Select(t => new AdminCatalogItemDto(
                    t.Id,
                    t.Text,
                    Type: t.Type.ToString(),
                    TargetRole: t.TargetRole)).ToList();
            }

            default:
                throw new NotFoundException("El catálogo solicitado no existe.");
        }
    }

    public async Task<SettingsDto> UpdateSettingsAsync(
        UpdateSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Values.TryGetValue(ConfigKeys.CuentaSospechosaPalabras, out var reservedWords))
            request.Values[ConfigKeys.CuentaSospechosaPalabras] = NormalizeReservedWords(reservedWords);

        foreach (var (key, value) in request.Values)
        {
            if (!DefaultSettings.ContainsKey(key))
                throw new ValidationAppException($"La configuración {key} no existe.");

            if (NumericSettings.Contains(key))
            {
                if (!int.TryParse(value, out var number) || number < 0)
                    throw new ValidationAppException($"La configuración {key} debe ser un número entero positivo.");
            }

            if (key.Equals(ConfigKeys.CuposHabilitado, StringComparison.OrdinalIgnoreCase)
                && value is not ("true" or "false"))
            {
                throw new ValidationAppException($"La configuración {key} debe ser 'true' o 'false'.");
            }
        }

        var warning = await GetSettingIntAsync(request, ConfigKeys.PenalizacionAdvertenciaUmbral, 3, cancellationToken);
        var suspension = await GetSettingIntAsync(request, ConfigKeys.PenalizacionSuspensionUmbral, 5, cancellationToken);
        var permanent = await GetSettingIntAsync(request, ConfigKeys.PenalizacionPermanenteUmbral, 8, cancellationToken);

        if (!(warning < suspension && suspension < permanent))
            throw new ValidationAppException("Los umbrales deben cumplir advertencia < suspensión < permanente.");

        await configuration.UpdateAsync(request.Values, cancellationToken);
        return await GetSettingsAsync(cancellationToken);
    }

    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await users.QueryNoTracking().CountAsync(cancellationToken);
        var studentCount = await students.QueryNoTracking().CountAsync(cancellationToken);
        var employerCount = await employers.QueryNoTracking().CountAsync(cancellationToken);
        var openOffers = await offers.QueryNoTracking().CountAsync(o => o.Status == OfferStatus.Abierta, cancellationToken);
        var activeConnections = await connections.QueryNoTracking().CountAsync(c => c.Status == ConnectionStatus.EnCurso, cancellationToken);
        var pendingReviews = await reviews.QueryNoTracking().CountAsync(r => r.Status == ReviewStatus.Pendiente, cancellationToken);

        return new AdminStatsDto(totalUsers, studentCount, employerCount, openOffers, activeConnections, pendingReviews);
    }

    public async Task<Guid> CreateCatalogItemAsync(
        string catalog,
        CatalogUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = NormalizeCatalog(catalog);

        switch (name)
        {
            case "categorias":
            {
                var entity = new Category
                {
                    Name = RequireName(request.Name),
                    Description = request.Description,
                };
                await categories.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            case "comunas":
            {
                var entity = new Commune
                {
                    Name = RequireName(request.Name),
                    Region = RequireRegion(request.Region),
                };
                await communes.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            case "carreras":
            {
                var entity = new Career { Name = RequireName(request.Name) };
                await careers.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            case "idiomas":
            {
                var languageName = RequireName(request.Name);
                if (string.Equals(languageName, "Español", StringComparison.OrdinalIgnoreCase))
                {
                    throw FieldError("Name",
                        "El español es el idioma base y no se declara en el perfil.");
                }

                var entity = new Language { Name = languageName };
                await languages.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            case "instituciones":
            {
                var domainList = NormalizeDomains(request.Domains);
                if (domainList.Count == 0)
                    throw FieldError("Domains", "Agrega al menos un dominio institucional.");

                await EnsureDomainsAvailableAsync(domainList, null, cancellationToken);

                var entity = new Institution
                {
                    Name = RequireName(request.Name),
                    Type = request.InstitutionType
                           ?? throw FieldError("InstitutionType", "Selecciona el tipo de institución."),
                };

                foreach (var domain in domainList)
                {
                    entity.Domains.Add(new InstitutionalDomain { Domain = domain });
                }

                await institutions.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            case "etiquetas":
            {
                var entity = new Tag
                {
                    Text = RequireName(request.Name),
                    TargetRole = request.TargetRole
                                 ?? throw FieldError("TargetRole", "Selecciona el rol objetivo."),
                    Type = RequireTagType(request.TagType),
                };
                await tags.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return entity.Id;
            }
            default:
                throw new NotFoundException("El catálogo solicitado no existe.");
        }
    }

    public async Task UpdateCatalogItemAsync(
        string catalog,
        Guid id,
        CatalogUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = NormalizeCatalog(catalog);

        switch (name)
        {
            case "categorias":
            {
                var entity = await categories.FindAsync(id, cancellationToken)
                             ?? throw new NotFoundException("La categoría no existe.");
                entity.Name = RequireName(request.Name);
                entity.Description = request.Description;
                break;
            }
            case "comunas":
            {
                var entity = await communes.FindAsync(id, cancellationToken)
                             ?? throw new NotFoundException("La comuna no existe.");
                entity.Name = RequireName(request.Name);
                entity.Region = RequireRegion(request.Region);
                break;
            }
            case "carreras":
            {
                var entity = await careers.FindAsync(id, cancellationToken)
                             ?? throw new NotFoundException("La carrera no existe.");
                entity.Name = RequireName(request.Name);
                break;
            }
            case "idiomas":
            {
                var entity = await languages.FindAsync(id, cancellationToken)
                             ?? throw new NotFoundException("El idioma no existe.");
                var languageName = RequireName(request.Name);
                if (string.Equals(languageName, "Español", StringComparison.OrdinalIgnoreCase))
                {
                    throw FieldError("Name",
                        "El español es el idioma base y no se declara en el perfil.");
                }

                entity.Name = languageName;
                break;
            }
            case "instituciones":
            {
                var entity = await institutions.Query()
                    .Include(i => i.Domains)
                    .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
                    ?? throw new NotFoundException("La institución no existe.");

                var domainList = NormalizeDomains(request.Domains);
                if (domainList.Count == 0)
                    throw FieldError("Domains", "Agrega al menos un dominio institucional.");

                await EnsureDomainsAvailableAsync(domainList, id, cancellationToken);

                entity.Name = RequireName(request.Name);
                entity.Type = request.InstitutionType
                              ?? throw FieldError("InstitutionType", "Selecciona el tipo de institución.");

                var removed = entity.Domains
                    .Where(d => !domainList.Contains(d.Domain, StringComparer.OrdinalIgnoreCase))
                    .ToList();

                foreach (var domain in removed)
                {
                    entity.Domains.Remove(domain);
                    domains.Remove(domain);
                }

                foreach (var domain in domainList)
                {
                    if (!entity.Domains.Any(d => string.Equals(d.Domain, domain, StringComparison.OrdinalIgnoreCase)))
                    {
                        entity.Domains.Add(new InstitutionalDomain { InstitutionId = entity.Id, Domain = domain });
                    }
                }

                break;
            }
            case "etiquetas":
            {
                var entity = await tags.FindAsync(id, cancellationToken)
                             ?? throw new NotFoundException("La etiqueta no existe.");
                entity.Text = RequireName(request.Name);
                entity.TargetRole = request.TargetRole
                                    ?? throw FieldError("TargetRole", "Selecciona el rol objetivo.");
                entity.Type = RequireTagType(request.TagType);
                break;
            }
            default:
                throw new NotFoundException("El catálogo solicitado no existe.");
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Ya existe un registro con ese nombre.");
        }
    }

    public async Task DeleteCatalogItemAsync(string catalog, Guid id, CancellationToken cancellationToken = default)
    {
        var name = NormalizeCatalog(catalog);

        switch (name)
        {
            case "categorias":
                categories.Remove(await categories.FindAsync(id, cancellationToken)
                                  ?? throw new NotFoundException("La categoría no existe."));
                break;
            case "comunas":
                communes.Remove(await communes.FindAsync(id, cancellationToken)
                                ?? throw new NotFoundException("La comuna no existe."));
                break;
            case "carreras":
                careers.Remove(await careers.FindAsync(id, cancellationToken)
                               ?? throw new NotFoundException("La carrera no existe."));
                break;
            case "idiomas":
                languages.Remove(await languages.FindAsync(id, cancellationToken)
                                  ?? throw new NotFoundException("El idioma no existe."));
                break;
            case "instituciones":
                institutions.Remove(await institutions.FindAsync(id, cancellationToken)
                                    ?? throw new NotFoundException("La institución no existe."));
                break;
            case "etiquetas":
                tags.Remove(await tags.FindAsync(id, cancellationToken)
                            ?? throw new NotFoundException("La etiqueta no existe."));
                break;
            default:
                throw new NotFoundException("El catálogo solicitado no existe.");
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("No se puede eliminar el registro porque está en uso.");
        }
    }

    public async Task<IReadOnlyList<FlaggedAccountDto>> GetFlaggedAsync(CancellationToken cancellationToken = default)
    {
        var list = await reviews.QueryNoTracking()
            .Include(r => r.User).ThenInclude(u => u.StudentProfile)
            .Include(r => r.User).ThenInclude(u => u.EmployerProfile)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return list.Select(r =>
        {
            var isStudent = r.User.StudentProfile is not null;
            var isEmployer = r.User.EmployerProfile is not null;
            var role = isStudent ? RoleNames.Estudiante : isEmployer ? RoleNames.Empleador : RoleNames.Administrador;

            return new FlaggedAccountDto(
                r.Id,
                r.UserId,
                r.User.FullName,
                r.User.Email ?? string.Empty,
                role,
                r.User.EmployerProfile?.Type,
                r.Reason,
                r.Status,
                r.CreatedAt,
                r.ReviewedAt,
                r.Notes);
        }).ToList();
    }

    public async Task ReviewFlaggedAsync(
        Guid adminId,
        Guid reviewId,
        ReviewFlaggedAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await reviews.Query()
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken)
            ?? throw new NotFoundException("La revisión no existe.");

        if (review.Status is not (ReviewStatus.Pendiente or ReviewStatus.Revisada))
            throw new ConflictException("La revisión ya fue cerrada.");

        if (request.Status is not (ReviewStatus.Revisada or ReviewStatus.Aprobada or ReviewStatus.Rechazada))
            throw FieldError("Status", "Selecciona un estado de revisión válido.");

        review.Status = request.Status;
        review.Notes = request.Notes;
        review.ReviewedByUserId = adminId;
        review.ReviewedAt = DateTime.UtcNow;

        if (request.Status == ReviewStatus.Aprobada)
        {
            review.User.SuspiciousReason = null;
        }
        else if (request.Status == ReviewStatus.Rechazada)
        {
            review.User.Status = AccountStatus.Bloqueada;
            review.User.SuspendedUntil = null;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var message = request.Status switch
        {
            ReviewStatus.Aprobada => "Revisamos tu cuenta y no encontramos problemas. Ya puedes usar la plataforma con normalidad.",
            ReviewStatus.Rechazada => "Revisamos tu cuenta y fue bloqueada. Contacta al equipo de Puente si necesitas más información.",
            _ => "Revisamos tu cuenta. El equipo de Puente registró el resultado de la revisión.",
        };

        await notifications.CreateAsync(
            review.UserId,
            NotificationType.CuentaRevisada,
            "Revisión de cuenta",
            message,
            "/perfil",
            cancellationToken);
    }

    private async Task<int> GetSettingIntAsync(
        UpdateSettingsRequest request,
        string key,
        int fallback,
        CancellationToken cancellationToken)
    {
        if (request.Values.TryGetValue(key, out var raw) && int.TryParse(raw, out var value))
            return value;

        return await configuration.GetIntAsync(key, fallback, cancellationToken);
    }

    private async Task EnsureDomainsAvailableAsync(
        IReadOnlyList<string> domainList,
        Guid? institutionId,
        CancellationToken cancellationToken)
    {
        var existing = await domains.QueryNoTracking()
            .Where(d => domainList.Contains(d.Domain) && (institutionId == null || d.InstitutionId != institutionId))
            .Select(d => d.Domain)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
            throw new ConflictException($"Los dominios ya están registrados: {string.Join(", ", existing)}.");
    }

    private static string NormalizeCatalog(string catalog) => catalog.Trim().ToLowerInvariant() switch
    {
        "categorias" or "categories" => "categorias",
        "comunas" or "communes" => "comunas",
        "carreras" or "careers" => "carreras",
        "idiomas" or "languages" => "idiomas",
        "instituciones" or "institutions" => "instituciones",
        "etiquetas" or "tags" => "etiquetas",
        _ => throw new NotFoundException("El catálogo solicitado no existe."),
    };

    private static string RequireName(string? name)
        => string.IsNullOrWhiteSpace(name) ? throw FieldError("Name", "El nombre es obligatorio.") : name.Trim();

    private static TagType RequireTagType(TagType? type)
    {
        if (type is not { } value || !Enum.IsDefined(value))
            throw FieldError("TagType", "Selecciona un tipo de etiqueta válido.");

        return value;
    }

    private static string RequireRegion(string? region)
    {
        var candidate = region?.Trim();
        var match = ChileRegions.All.FirstOrDefault(r =>
            string.Equals(r, candidate, StringComparison.OrdinalIgnoreCase));

        return match ?? throw FieldError("Region", "Selecciona una región válida de Chile.");
    }

    private static string NormalizeReservedWords(string raw)
    {
        var words = raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(w => w.ToLowerInvariant())
            .ToList();

        if (words.Any(w => w.Any(char.IsWhiteSpace)))
            throw FieldError("Values", "Las palabras reservadas no pueden contener espacios.");

        if (words.Any(w => w.Length is < 2 or > 40))
            throw FieldError("Values", "Cada palabra reservada debe tener entre 2 y 40 caracteres.");

        return string.Join(",", words.Distinct());
    }

    private static List<string> NormalizeDomains(List<string>? domainList)
        => (domainList ?? [])
            .Select(d => d.Trim().TrimStart('@').ToLowerInvariant())
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct()
            .ToList();

    private static ValidationAppException FieldError(string field, string message)
        => new(message, new Dictionary<string, string[]> { [field] = [message] });
}
