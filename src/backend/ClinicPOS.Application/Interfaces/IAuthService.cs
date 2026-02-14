using ClinicPOS.Application.DTOs;

namespace ClinicPOS.Application.Interfaces;

/// <summary>
/// Authentication service interface for JWT-based login.
/// </summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
}
