using ClinicPOS.Application.DTOs;
using ClinicPOS.Application.Interfaces;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Domain.Interfaces;
using BCrypt.Net;

namespace ClinicPOS.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ITenantService _tenantService;
    private readonly IBranchRepository _branchRepository;

    public UserService(
        IUserRepository userRepository,
        ITenantService tenantService,
        IBranchRepository branchRepository)
    {
        _userRepository = userRepository;
        _tenantService = tenantService;
        _branchRepository = branchRepository;
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request)
    {
        var tenantId = _tenantService.GetCurrentTenantId();

        // 1. Check if username exists in tenant
        var existing = await _userRepository.GetByUsernameAsync(request.Username, tenantId);
        if (existing != null)
        {
            throw new InvalidOperationException($"Username '{request.Username}' is already taken.");
        }

        // 2. Hash Password
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        // 3. Resolve Branches
        var branches = new List<Branch>();
        if (request.BranchIds != null && request.BranchIds.Any())
        {
            // Verify branches belong to this tenant
            var foundBranches = await _branchRepository.GetByIdsAsync(request.BranchIds, tenantId);
            branches = foundBranches.ToList();

            if (branches.Count != request.BranchIds.Count)
            {
                throw new KeyNotFoundException("One or more branch IDs are invalid for this tenant.");
            }
        }

        // 4. Create User
        var user = new User
        {
            TenantId = tenantId,
            Username = request.Username,
            PasswordHash = passwordHash,
            FullName = request.FullName,
            Role = request.Role,
            IsActive = true,
            Branches = branches
        };

        var created = await _userRepository.CreateAsync(user);

        return new UserDto
        {
            Id = created.Id,
            Username = created.Username,
            FullName = created.FullName,
            Email = created.Email,
            Role = created.Role,
            IsActive = created.IsActive,
            Branches = created.Branches.Select(b => new BranchDto
            {
                Id = b.Id,
                Name = b.Name,
                Address = b.Address,
                Phone = b.Phone,
                IsActive = b.IsActive
            }).ToList()
        };
    }

    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        var users = await _userRepository.GetAllAsync(tenantId);

        return users.Select(u => new UserDto
        {
            Id = u.Id,
            Username = u.Username,
            FullName = u.FullName,
            Email = u.Email,
            Role = u.Role,
            IsActive = u.IsActive,
            Branches = u.Branches.Select(b => new BranchDto
            {
                Id = b.Id,
                Name = b.Name,
                Address = b.Address,
                Phone = b.Phone,
                IsActive = b.IsActive
            }).ToList()
        });
    }
}
