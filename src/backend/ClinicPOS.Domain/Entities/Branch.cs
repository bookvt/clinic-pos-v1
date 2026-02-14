namespace ClinicPOS.Domain.Entities;

/// <summary>
/// Represents a physical branch/location of a clinic tenant.
/// </summary>
public class Branch : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public ICollection<User> Users { get; set; } = new List<User>();
}
