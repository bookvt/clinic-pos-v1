using ClinicPOS.Domain.Entities;
using ClinicPOS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicPOS.Infrastructure.Data;

/// <summary>
/// EF Core DbContext with Global Query Filters for tenant isolation.
/// Every query is automatically scoped to the current tenant.
/// </summary>
public class ClinicDbContext : DbContext
{
    private readonly ITenantService _tenantService;

    public ClinicDbContext(DbContextOptions<ClinicDbContext> options, ITenantService tenantService)
        : base(options)
    {
        _tenantService = tenantService;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tenant entity (not tenant-scoped itself)
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Slug).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Slug).HasMaxLength(100).IsRequired();
        });

        // Branch — scoped to tenant
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.Phone).HasMaxLength(20);

            entity.HasOne(e => e.Tenant)
                  .WithMany(t => t.Branches)
                  .HasForeignKey(e => e.TenantId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Global Query Filter for tenant isolation
            entity.HasQueryFilter(e => e.TenantId == _tenantService.GetCurrentTenantId());
        });

        // User — scoped to tenant
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Username).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.PasswordHash).HasMaxLength(500).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.Username }).IsUnique();

            entity.HasOne(e => e.Tenant)
                  .WithMany(t => t.Users)
                  .HasForeignKey(e => e.TenantId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Global Query Filter for tenant isolation
            entity.HasQueryFilter(e => e.TenantId == _tenantService.GetCurrentTenantId());
        });

        // Patient — scoped to tenant with unique phone per tenant
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Phone).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Gender).HasMaxLength(20);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.MedicalNotes).HasMaxLength(2000);

            // Unique phone within the same tenant
            entity.HasIndex(e => new { e.TenantId, e.Phone }).IsUnique();

            entity.HasOne(e => e.Tenant)
                  .WithMany(t => t.Patients)
                  .HasForeignKey(e => e.TenantId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Global Query Filter for tenant isolation
            entity.HasQueryFilter(e => e.TenantId == _tenantService.GetCurrentTenantId());
        });
    }
}
