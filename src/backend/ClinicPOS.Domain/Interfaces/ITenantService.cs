namespace ClinicPOS.Domain.Interfaces;

/// <summary>
/// Service to resolve the current tenant context from the request pipeline.
/// </summary>
public interface ITenantService
{
    Guid GetCurrentTenantId();
    void SetCurrentTenantId(Guid tenantId);
}
