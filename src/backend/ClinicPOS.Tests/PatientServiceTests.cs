using ClinicPOS.Application.DTOs;
using ClinicPOS.Application.Interfaces;
using ClinicPOS.Application.Services;
using ClinicPOS.Domain.Entities;
using ClinicPOS.Domain.Interfaces;
using NSubstitute;

namespace ClinicPOS.Tests;

/// <summary>
/// Tests for PatientService verifying:
/// 1. Tenant scoping (data isolation)
/// 2. Duplicate phone rejection within the same tenant
/// 3. Duplicate phone allowed across different tenants
/// </summary>
public class PatientServiceTests
{
    private readonly IPatientRepository _mockRepository;
    private readonly ITenantService _mockTenantService;
    private readonly IPatientCacheService _mockCacheService;
    private readonly PatientService _sut; // System Under Test

    private static readonly Guid Tenant1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Tenant2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public PatientServiceTests()
    {
        _mockRepository = Substitute.For<IPatientRepository>();
        _mockTenantService = Substitute.For<ITenantService>();
        _mockCacheService = Substitute.For<IPatientCacheService>();

        _sut = new PatientService(_mockRepository, _mockTenantService, _mockCacheService);
    }

    /// <summary>
    /// Test 1: Verify that GetAllAsync only returns patients for the current tenant.
    /// Ensures strict tenant data isolation.
    /// </summary>
    [Fact]
    public async Task GetAllAsync_ReturnsOnlyCurrentTenantPatients()
    {
        // Arrange
        _mockTenantService.GetCurrentTenantId().Returns(Tenant1Id);

        var tenant1Patients = new List<Patient>
        {
            new() { Id = Guid.NewGuid(), TenantId = Tenant1Id, FirstName = "Alice", LastName = "Smith", Phone = "111-0001" },
            new() { Id = Guid.NewGuid(), TenantId = Tenant1Id, FirstName = "Bob", LastName = "Jones", Phone = "111-0002" }
        };

        // Repository (backed by Global Query Filter) returns only Tenant1's patients
        _mockRepository.GetAllAsync(Tenant1Id).Returns(tenant1Patients);

        // No cached data
        _mockCacheService.GetCachedPatientsAsync(Tenant1Id).Returns((IEnumerable<PatientDto>?)null);

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        var patients = result.ToList();
        Assert.Equal(2, patients.Count);
        Assert.All(patients, p => Assert.True(
            p.FirstName == "Alice" || p.FirstName == "Bob",
            "Only Tenant1's patients should be returned"));

        // Verify the repository was called with the correct tenant ID
        await _mockRepository.Received(1).GetAllAsync(Tenant1Id);
    }

    /// <summary>
    /// Test 2: Verify that creating a patient with a duplicate phone number
    /// within the same tenant throws an InvalidOperationException.
    /// </summary>
    [Fact]
    public async Task CreateAsync_RejectsDuplicatePhoneWithinSameTenant()
    {
        // Arrange
        _mockTenantService.GetCurrentTenantId().Returns(Tenant1Id);

        var existingPatient = new Patient
        {
            Id = Guid.NewGuid(),
            TenantId = Tenant1Id,
            FirstName = "Existing",
            LastName = "Patient",
            Phone = "089-999-9999"
        };

        // Simulate that a patient with this phone already exists in the same tenant
        _mockRepository.GetByPhoneAsync("089-999-9999", Tenant1Id).Returns(existingPatient);

        var request = new CreatePatientRequest
        {
            FirstName = "New",
            LastName = "Patient",
            Phone = "089-999-9999" // Same phone!
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.CreateAsync(request));

        Assert.Contains("already exists", exception.Message);

        // Verify that CreateAsync was never called on the repository
        await _mockRepository.DidNotReceive().CreateAsync(Arg.Any<Patient>());
    }

    /// <summary>
    /// Test 3: Verify that the same phone number can be used by patients
    /// in different tenants (cross-tenant phone duplication is allowed).
    /// </summary>
    [Fact]
    public async Task CreateAsync_AllowsDuplicatePhoneAcrossTenants()
    {
        // Arrange — set context to Tenant2
        _mockTenantService.GetCurrentTenantId().Returns(Tenant2Id);

        // No patient with this phone in Tenant2 (even though Tenant1 has one)
        _mockRepository.GetByPhoneAsync("089-999-9999", Tenant2Id).Returns((Patient?)null);

        var expectedPatient = new Patient
        {
            Id = Guid.NewGuid(),
            TenantId = Tenant2Id,
            FirstName = "Cross",
            LastName = "Tenant",
            Phone = "089-999-9999"
        };

        _mockRepository.CreateAsync(Arg.Any<Patient>()).Returns(expectedPatient);

        var request = new CreatePatientRequest
        {
            FirstName = "Cross",
            LastName = "Tenant",
            Phone = "089-999-9999" // Same phone as Tenant1, but this is Tenant2
        };

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Cross", result.FirstName);
        Assert.Equal("089-999-9999", result.Phone);

        // Verify that CreateAsync WAS called (phone is valid in this tenant)
        await _mockRepository.Received(1).CreateAsync(Arg.Any<Patient>());

        // Verify cache was invalidated for the correct tenant
        await _mockCacheService.Received(1).InvalidateCacheAsync(Tenant2Id);
    }
}
