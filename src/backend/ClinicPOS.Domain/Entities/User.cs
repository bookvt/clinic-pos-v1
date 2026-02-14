using ClinicPOS.Domain.Enums;

namespace ClinicPOS.Domain.Entities;

/// <summary>
/// Represents an authenticated user within a tenant.
/// </summary>
public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Viewer;
    public bool IsActive { get; set; } = true;

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}
