using ClinicPOS.Application.DTOs;

namespace ClinicPOS.Application.Interfaces;

public interface IUserService
{
    Task<UserDto> CreateAsync(CreateUserRequest request);
    Task<IEnumerable<UserDto>> GetAllAsync();
}
