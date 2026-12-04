using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<NamedItemDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommuneDto>> GetCommunesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NamedItemDto>> GetCareersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NamedItemDto>> GetLanguagesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InstitutionDto>> GetInstitutionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TagDto>> GetTagsAsync(TagTargetRole? targetRole, CancellationToken cancellationToken = default);
    Task<object> GetByNameAsync(string name, TagTargetRole? targetRole = null, CancellationToken cancellationToken = default);
}

public sealed class CatalogService(
    IRepository<Category> categories,
    IRepository<Commune> communes,
    IRepository<Career> careers,
    IRepository<Language> languages,
    IRepository<Institution> institutions,
    IRepository<Tag> tags) : ICatalogService
{
    public async Task<IReadOnlyList<NamedItemDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        => await categories.QueryNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new NamedItemDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CommuneDto>> GetCommunesAsync(CancellationToken cancellationToken = default)
        => await communes.QueryNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Region)
            .ThenBy(c => c.Name)
            .Select(c => new CommuneDto(c.Id, c.Name, c.Region))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<NamedItemDto>> GetCareersAsync(CancellationToken cancellationToken = default)
        => await careers.QueryNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new NamedItemDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<NamedItemDto>> GetLanguagesAsync(CancellationToken cancellationToken = default)
        => await languages.QueryNoTracking()
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new NamedItemDto(l.Id, l.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InstitutionDto>> GetInstitutionsAsync(CancellationToken cancellationToken = default)
        => await institutions.QueryNoTracking()
            .Where(i => i.IsActive)
            .OrderBy(i => i.Name)
            .Select(i => new InstitutionDto(
                i.Id,
                i.Name,
                i.Type,
                i.Domains.OrderBy(d => d.Domain).Select(d => d.Domain).ToList()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TagDto>> GetTagsAsync(TagTargetRole? targetRole, CancellationToken cancellationToken = default)
    {
        var query = tags.QueryNoTracking().Where(t => t.IsActive);

        if (targetRole is { } role)
            query = query.Where(t => t.TargetRole == role);

        return await query
            .OrderBy(t => t.TargetRole)
            .ThenBy(t => t.Type)
            .ThenBy(t => t.Text)
            .Select(t => new TagDto(t.Id, t.Text, t.TargetRole, t.Type))
            .ToListAsync(cancellationToken);
    }

    public async Task<object> GetByNameAsync(
        string name,
        TagTargetRole? targetRole = null,
        CancellationToken cancellationToken = default)
        => name.Trim().ToLowerInvariant() switch
        {
            "categorias" or "categories" => await GetCategoriesAsync(cancellationToken),
            "regiones" or "regions" => ChileRegions.All,
            "comunas" or "communes" => await GetCommunesAsync(cancellationToken),
            "carreras" or "careers" => await GetCareersAsync(cancellationToken),
            "idiomas" or "languages" => await GetLanguagesAsync(cancellationToken),
            "instituciones" or "institutions" => await GetInstitutionsAsync(cancellationToken),
            "etiquetas" or "tags" => await GetTagsAsync(targetRole, cancellationToken),
            _ => throw new NotFoundException("El catálogo solicitado no existe."),
        };
}
