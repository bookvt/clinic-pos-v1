using ClinicPOS.Application.DTOs;
using ClinicPOS.Application.Interfaces;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Domain.Interfaces;

namespace ClinicPOS.Application.Services;

/// <summary>
/// Implementation of IPatientService with tenant-scoped operations,
/// Redis caching, and duplicate phone validation.
/// </summary>
public class PatientService : IPatientService
{
    private readonly IPatientRepository _repository;
    private readonly ITenantService _tenantService;
    private readonly IPatientCacheService _cacheService;

    public PatientService(
        IPatientRepository repository,
        ITenantService tenantService,
        IPatientCacheService cacheService)
    {
        _repository = repository;
        _tenantService = tenantService;
        _cacheService = cacheService;
    }

    public async Task<IEnumerable<PatientDto>> GetAllAsync()
    {
        var tenantId = _tenantService.GetCurrentTenantId();

        // Try cache first
        var cached = await _cacheService.GetCachedPatientsAsync(tenantId);
        if (cached != null) return cached;

        var patients = await _repository.GetAllAsync(tenantId);
        var dtos = patients.Select(MapToDto).ToList();

        // Populate cache
        await _cacheService.SetCachedPatientsAsync(tenantId, dtos);
        return dtos;
    }

    public async Task<PatientDto?> GetByIdAsync(Guid id)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var patient = await _repository.GetByIdAsync(id, tenantId);
        return patient == null ? null : MapToDto(patient);
    }

    public async Task<PatientDto> CreateAsync(CreatePatientRequest request)
    {
        var tenantId = _tenantService.GetCurrentTenantId();

        // Validate: no duplicate phone within the same tenant
        var existing = await _repository.GetByPhoneAsync(request.Phone, tenantId);
        if (existing != null)
        {
            throw new InvalidOperationException(
                $"A patient with phone number '{request.Phone}' already exists in this clinic.");
        }

        var patient = new Patient
        {
            TenantId = tenantId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Phone = request.Phone,
            Email = request.Email,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Address = request.Address,
            MedicalNotes = request.MedicalNotes
        };

        var created = await _repository.CreateAsync(patient);

        // Invalidate cache so next read fetches fresh data
        await _cacheService.InvalidateCacheAsync(tenantId);

        return MapToDto(created);
    }

    public async Task<PatientDto> UpdateAsync(Guid id, UpdatePatientRequest request)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var patient = await _repository.GetByIdAsync(id, tenantId)
            ?? throw new KeyNotFoundException($"Patient with ID '{id}' not found.");

        // Validate phone uniqueness if phone changed
        if (!string.Equals(patient.Phone, request.Phone, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _repository.GetByPhoneAsync(request.Phone, tenantId);
            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"A patient with phone number '{request.Phone}' already exists in this clinic.");
            }
        }

        patient.FirstName = request.FirstName;
        patient.LastName = request.LastName;
        patient.Phone = request.Phone;
        patient.Email = request.Email;
        patient.DateOfBirth = request.DateOfBirth;
        patient.Gender = request.Gender;
        patient.Address = request.Address;
        patient.MedicalNotes = request.MedicalNotes;
        patient.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(patient);
        await _cacheService.InvalidateCacheAsync(tenantId);

        return MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var result = await _repository.DeleteAsync(id, tenantId);

        if (result) await _cacheService.InvalidateCacheAsync(tenantId);

        return result;
    }

    private static PatientDto MapToDto(Patient patient) => new()
    {
        Id = patient.Id,
        FirstName = patient.FirstName,
        LastName = patient.LastName,
        Phone = patient.Phone,
        Email = patient.Email,
        DateOfBirth = patient.DateOfBirth,
        Gender = patient.Gender,
        Address = patient.Address,
        MedicalNotes = patient.MedicalNotes,
        IsActive = patient.IsActive,
        CreatedAt = patient.CreatedAt,
        UpdatedAt = patient.UpdatedAt
    };
}
