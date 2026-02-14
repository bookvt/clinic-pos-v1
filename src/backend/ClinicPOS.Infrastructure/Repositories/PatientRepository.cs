using ClinicPOS.Application.Interfaces;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicPOS.Infrastructure.Repositories;

/// <summary>
/// Patient repository with tenant-scoped data access.
/// Uses EF Core Global Query Filters for automatic isolation.
/// </summary>
public class PatientRepository : IPatientRepository
{
    private readonly ClinicDbContext _context;

    public PatientRepository(ClinicDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Patient>> GetAllAsync(Guid tenantId)
    {
        return await _context.Patients
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Patient?> GetByIdAsync(Guid id, Guid tenantId)
    {
        return await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Patient?> GetByPhoneAsync(string phone, Guid tenantId)
    {
        return await _context.Patients
            .FirstOrDefaultAsync(p => p.Phone == phone);
    }

    public async Task<Patient> CreateAsync(Patient patient)
    {
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
        return patient;
    }

    public async Task<Patient> UpdateAsync(Patient patient)
    {
        _context.Patients.Update(patient);
        await _context.SaveChangesAsync();
        return patient;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid tenantId)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Id == id);
        if (patient == null) return false;

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();
        return true;
    }
}
