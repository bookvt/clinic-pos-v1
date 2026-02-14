using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicPOS.Application.DTOs;
using ClinicPOS.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ClinicPOS.Application.Services;

/// <summary>
/// JWT-based authentication service.
/// Validates credentials and issues signed tokens with tenant + role claims.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthService(IUserRepository userRepository, IConfiguration configuration)
    {
        _userRepository = userRepository;
        _configuration = configuration;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        // For simplicity, we search across all tenants by username.
        // In production, tenant would be resolved from subdomain/header first.
        // Here we use a special "system" search that checks all tenants.
        var user = await FindUserByUsernameAsync(request.Username);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is deactivated.");
        }

        var token = GenerateJwtToken(user);
        var expiry = DateTime.UtcNow.AddHours(
            double.Parse(_configuration["Jwt:ExpireHours"] ?? "8"));

        return new LoginResponse
        {
            Token = token,
            Username = user.Username,
            FullName = user.FullName,
            Role = user.Role.ToString(),
            TenantId = user.TenantId,
            ExpiresAt = expiry
        };
    }

    private async Task<ClinicPOS.Domain.Entities.User?> FindUserByUsernameAsync(string username)
    {
        // Search with Guid.Empty to bypass tenant filter for login
        return await _userRepository.GetByUsernameAsync(username, Guid.Empty);
    }

    private string GenerateJwtToken(ClinicPOS.Domain.Entities.User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT key not configured")));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("TenantId", user.TenantId.ToString()),
            new Claim("FullName", user.FullName)
        };

        var expiry = DateTime.UtcNow.AddHours(
            double.Parse(_configuration["Jwt:ExpireHours"] ?? "8"));

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expiry,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
