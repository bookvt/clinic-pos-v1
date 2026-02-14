using ClinicPOS.Application.DTOs;

namespace ClinicPOS.Application.Interfaces;

/// <summary>
/// Cache service for patient data using Redis.
/// </summary>
public interface IPatientCacheService
{
    Task<IEnumerable<PatientDto>?> GetCachedPatientsAsync(Guid tenantId);
    Task SetCachedPatientsAsync(Guid tenantId, IEnumerable<PatientDto> patients);
    Task InvalidateCacheAsync(Guid tenantId);
}
