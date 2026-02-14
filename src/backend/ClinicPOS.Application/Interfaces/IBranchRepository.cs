using ClinicPOS.Domain.Entities;

namespace ClinicPOS.Application.Interfaces;

public interface IBranchRepository
{
    Task<IEnumerable<Branch>> GetByIdsAsync(IEnumerable<Guid> ids, Guid tenantId);
}
