using ClinicPOS.Application.Interfaces;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicPOS.Infrastructure.Repositories;

public class BranchRepository : IBranchRepository
{
    private readonly ClinicDbContext _context;

    public BranchRepository(ClinicDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Branch>> GetByIdsAsync(IEnumerable<Guid> ids, Guid tenantId)
    {
        // Global query filter handles tenantId automatically if configured, 
        // but explicit check is safer if we want to be sure.
        // Since we have global filter, just fetching by ID is enough to respect tenant.
        return await _context.Branches
            .Where(b => ids.Contains(b.Id))
            .ToListAsync();
    }
}
