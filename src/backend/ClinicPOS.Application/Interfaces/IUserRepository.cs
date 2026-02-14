using ClinicPOS.Domain.Entities;

namespace ClinicPOS.Application.Interfaces;

/// <summary>
/// Repository interface for User entity.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, Guid tenantId);
    Task<IEnumerable<User>> GetAllAsync(Guid tenantId);
    Task<User> CreateAsync(User user);
}
