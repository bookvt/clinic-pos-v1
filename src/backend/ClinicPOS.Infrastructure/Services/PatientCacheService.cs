using System.Text.Json;
using ClinicPOS.Application.DTOs;
using ClinicPOS.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace ClinicPOS.Infrastructure.Services;

/// <summary>
/// Redis-backed patient cache service.
/// Uses key pattern: tenant:{tenantId}:patients for tenant isolation.
/// </summary>
public class PatientCacheService : IPatientCacheService
{
    private readonly IDistributedCache _cache;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public PatientCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<IEnumerable<PatientDto>?> GetCachedPatientsAsync(Guid tenantId)
    {
        var key = BuildKey(tenantId);
        var cached = await _cache.GetStringAsync(key);

        if (string.IsNullOrEmpty(cached)) return null;

        return JsonSerializer.Deserialize<IEnumerable<PatientDto>>(cached);
    }

    public async Task SetCachedPatientsAsync(Guid tenantId, IEnumerable<PatientDto> patients)
    {
        var key = BuildKey(tenantId);
        var json = JsonSerializer.Serialize(patients);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CacheDuration
        };

        await _cache.SetStringAsync(key, json, options);
    }

    public async Task InvalidateCacheAsync(Guid tenantId)
    {
        var key = BuildKey(tenantId);
        await _cache.RemoveAsync(key);
    }

    /// <summary>
    /// Builds the Redis key using the pattern: tenant:{tenantId}:patients
    /// </summary>
    private static string BuildKey(Guid tenantId) => $"tenant:{tenantId}:patients";
}
