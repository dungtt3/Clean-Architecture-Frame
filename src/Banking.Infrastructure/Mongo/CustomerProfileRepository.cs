using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using MongoDB.Driver;

namespace Banking.Infrastructure.Mongo;

public class MongoSettings
{
    public const string SectionName = "Mongo";

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string Database { get; set; } = "banking";
}

public class CustomerProfileRepository : ICustomerProfileRepository
{
    private readonly IMongoCollection<CustomerProfile> _collection;

    public CustomerProfileRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<CustomerProfile>("customerProfiles");
    }

    public async Task<CustomerProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _collection
            .Find(p => p.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task UpsertAsync(CustomerProfile profile, CancellationToken cancellationToken = default)
    {
        return _collection.ReplaceOneAsync(
            p => p.UserId == profile.UserId,
            profile,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }

    public Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _collection.DeleteOneAsync(p => p.UserId == userId, cancellationToken);
    }
}
