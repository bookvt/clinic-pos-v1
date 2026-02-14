using ClinicPOS.Application.Interfaces;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicPOS.Infrastructure.Repositories;

/// <summary>
/// User repository with tenant-aware queries.
/// Supports bypassing tenant filter for login (using IgnoreQueryFilters).
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly ClinicDbContext _context;

    public UserRepository(ClinicDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByUsernameAsync(string username, Guid tenantId)
    {
        // If tenantId is Guid.Empty, search across all tenants (for login)
        if (tenantId == Guid.Empty)
        {
            return await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == username);
        }

        return await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task<IEnumerable<User>> GetAllAsync(Guid tenantId)
    {
        return await _context.Users.ToListAsync();
    }

    public async Task<User> CreateAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }
}
