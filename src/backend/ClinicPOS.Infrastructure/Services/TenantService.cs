using ClinicPOS.Domain.Interfaces;

namespace ClinicPOS.Infrastructure.Services;

/// <summary>
/// Scoped tenant service that holds the current tenant ID for each request.
/// Set by TenantMiddleware during the request pipeline.
/// </summary>
public class TenantService : ITenantService
{
    private Guid _currentTenantId;

    public Guid GetCurrentTenantId() => _currentTenantId;

    public void SetCurrentTenantId(Guid tenantId) => _currentTenantId = tenantId;
}
