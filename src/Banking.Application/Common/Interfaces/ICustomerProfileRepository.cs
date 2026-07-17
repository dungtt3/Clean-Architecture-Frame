using Banking.Domain.Entities;

namespace Banking.Application.Common.Interfaces;

public interface ICustomerProfileRepository
{
    Task<CustomerProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpsertAsync(CustomerProfile profile, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
