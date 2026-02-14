namespace ClinicPOS.Domain.Entities;

/// <summary>
/// Represents a patient record scoped to a specific tenant.
/// Phone number must be unique within the same tenant.
/// </summary>
public class Patient : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string MedicalNotes { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // Navigation
    public Tenant Tenant { get; set; } = null!;
}
