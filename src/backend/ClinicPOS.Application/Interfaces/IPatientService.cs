using ClinicPOS.Application.DTOs;

namespace ClinicPOS.Application.Interfaces;

/// <summary>
/// Patient service interface defining CRUD operations scoped to the current tenant.
/// </summary>
public interface IPatientService
{
    Task<IEnumerable<PatientDto>> GetAllAsync();
    Task<PatientDto?> GetByIdAsync(Guid id);
    Task<PatientDto> CreateAsync(CreatePatientRequest request);
    Task<PatientDto> UpdateAsync(Guid id, UpdatePatientRequest request);
    Task<bool> DeleteAsync(Guid id);
}
