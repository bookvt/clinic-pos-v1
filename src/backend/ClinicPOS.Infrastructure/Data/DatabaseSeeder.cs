using ClinicPOS.Domain.Entities;
using ClinicPOS.Domain.Enums;
using ClinicPOS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ClinicPOS.Infrastructure.Data;

/// <summary>
/// Database seeder that creates:
/// - 1 Tenant ("Aura Clinic")
/// - 2 Branches
/// - 3 Users (Admin, User, Viewer)
/// Uses BCrypt for password hashing.
/// </summary>
public static class DatabaseSeeder
{
    // Fixed GUIDs for reproducible seeding
    public static readonly Guid TenantId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
    public static readonly Guid Branch1Id = Guid.Parse("b2c3d4e5-f6a7-8901-bcde-f12345678901");
    public static readonly Guid Branch2Id = Guid.Parse("c3d4e5f6-a7b8-9012-cdef-123456789012");
    public static readonly Guid AdminUserId = Guid.Parse("d4e5f6a7-b8c9-0123-defa-234567890123");
    public static readonly Guid NormalUserId = Guid.Parse("e5f6a7b8-c9d0-1234-efab-345678901234");
    public static readonly Guid ViewerUserId = Guid.Parse("f6a7b8c9-d0e1-2345-fabc-456789012345");

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ClinicDbContext>>();

        // Create tables from the DbContext model (no EF migrations needed)
        await context.Database.EnsureCreatedAsync();
        logger.LogInformation("Database schema ensured.");

        // Check if already seeded — use IgnoreQueryFilters because no
        // tenant context exists at startup, which would cause the
        // Global Query Filter to filter out all results.
        if (await context.Tenants.IgnoreQueryFilters().AnyAsync())
        {
            logger.LogInformation("Database already seeded. Skipping.");
            return;
        }

        logger.LogInformation("Seeding database...");

        // 1. Create Tenant
        var tenant = new Tenant
        {
            Id = TenantId,
            Name = "Aura Clinic",
            Slug = "aura-clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Tenants.Add(tenant);

        // 2. Create Branches
        var branches = new List<Branch>
        {
            new()
            {
                Id = Branch1Id,
                TenantId = TenantId,
                Name = "Aura Clinic - Downtown",
                Address = "123 Main Street, Bangkok",
                Phone = "+66-2-000-0001",
                IsActive = true
            },
            new()
            {
                Id = Branch2Id,
                TenantId = TenantId,
                Name = "Aura Clinic - Riverside",
                Address = "456 River Road, Bangkok",
                Phone = "+66-2-000-0002",
                IsActive = true
            }
        };
        context.Branches.AddRange(branches);

        // 3. Create Users (password: "P@ssw0rd123" for all)
        var passwordHash = BCrypt.Net.BCrypt.HashPassword("P@ssw0rd123");

        var users = new List<User>
        {
            new()
            {
                Id = AdminUserId,
                TenantId = TenantId,
                Username = "admin",
                Email = "admin@auraclinic.com",
                FullName = "System Administrator",
                PasswordHash = passwordHash,
                Role = UserRole.Admin,
                IsActive = true
            },
            new()
            {
                Id = NormalUserId,
                TenantId = TenantId,
                Username = "user",
                Email = "user@auraclinic.com",
                FullName = "Staff User",
                PasswordHash = passwordHash,
                Role = UserRole.User,
                IsActive = true
            },
            new()
            {
                Id = ViewerUserId,
                TenantId = TenantId,
                Username = "viewer",
                Email = "viewer@auraclinic.com",
                FullName = "Read-Only Viewer",
                PasswordHash = passwordHash,
                Role = UserRole.Viewer,
                IsActive = true
            }
        };
        context.Users.AddRange(users);

        await context.SaveChangesAsync();
        logger.LogInformation("Database seeded successfully: 1 Tenant, 2 Branches, 3 Users.");
    }
}
