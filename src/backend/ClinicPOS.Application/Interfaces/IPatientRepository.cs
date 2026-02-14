using ClinicPOS.Domain.Entities;

namespace ClinicPOS.Application.Interfaces;

/// <summary>
/// Repository interface for Patient entity with tenant-scoped operations.
/// </summary>
public interface IPatientRepository
{
    Task<IEnumerable<Patient>> GetAllAsync(Guid tenantId);
    Task<Patient?> GetByIdAsync(Guid id, Guid tenantId);
    Task<Patient?> GetByPhoneAsync(string phone, Guid tenantId);
    Task<Patient> CreateAsync(Patient patient);
    Task<Patient> UpdateAsync(Patient patient);
    Task<bool> DeleteAsync(Guid id, Guid tenantId);
}
