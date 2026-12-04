using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Puente.Api.Data.Entities;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IConfigurationService
{
    Task<IReadOnlyDictionary<string, string>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<string> GetStringAsync(string key, string fallback, CancellationToken cancellationToken = default);
    Task<int> GetIntAsync(string key, int fallback, CancellationToken cancellationToken = default);
    Task<decimal> GetDecimalAsync(string key, decimal fallback, CancellationToken cancellationToken = default);
    Task<bool> GetBoolAsync(string key, bool fallback, CancellationToken cancellationToken = default);
    Task UpdateAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken = default);
}

public sealed class ConfigurationService(
    IRepository<ConfigurationEntry> repository,
    IUnitOfWork unitOfWork,
    IMemoryCache cache) : IConfigurationService
{
    private const string CacheKey = "configuration:all";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public async Task<IReadOnlyDictionary<string, string>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, string>? cached) && cached is not null)
        {
            return cached;
        }

        var values = await repository.QueryNoTracking()
            .ToDictionaryAsync(c => c.Key, c => c.Value, cancellationToken);

        cache.Set(CacheKey, values, CacheDuration);
        return values;
    }

    public async Task<string> GetStringAsync(string key, string fallback, CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken);
        return all.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;
    }

    public async Task<int> GetIntAsync(string key, int fallback, CancellationToken cancellationToken = default)
    {
        var raw = await GetStringAsync(key, fallback.ToString(), cancellationToken);
        return int.TryParse(raw, out var value) ? value : fallback;
    }

    public async Task<decimal> GetDecimalAsync(string key, decimal fallback, CancellationToken cancellationToken = default)
    {
        var raw = await GetStringAsync(key, fallback.ToString(), cancellationToken);
        return decimal.TryParse(raw, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }

    public async Task<bool> GetBoolAsync(string key, bool fallback, CancellationToken cancellationToken = default)
    {
        var raw = await GetStringAsync(key, fallback.ToString(), cancellationToken);
        return bool.TryParse(raw, out var value) ? value : fallback;
    }

    public async Task UpdateAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken = default)
    {
        var keys = values.Keys.ToList();
        var existing = await repository.Query()
            .Where(c => keys.Contains(c.Key))
            .ToListAsync(cancellationToken);

        foreach (var (key, value) in values)
        {
            var entry = existing.FirstOrDefault(c => c.Key == key);
            if (entry is null)
            {
                await repository.AddAsync(new ConfigurationEntry
                {
                    Key = key,
                    Value = value,
                    Description = null,
                    UpdatedAt = DateTime.UtcNow,
                }, cancellationToken);
            }
            else
            {
                entry.Value = value;
                entry.UpdatedAt = DateTime.UtcNow;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey);
    }
}
