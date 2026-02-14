using ClinicPOS.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace ClinicPOS.Application.DTOs;

public class CreateUserRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public List<Guid> BranchIds { get; set; } = new();
}
