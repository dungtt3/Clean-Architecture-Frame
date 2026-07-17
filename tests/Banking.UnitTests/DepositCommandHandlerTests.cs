using Banking.Application.Common.Caching;
using Banking.Application.Common.Interfaces;
using Banking.Application.Features.Accounts;
using Banking.Domain.Entities;
using Banking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Banking.UnitTests;

public class DepositCommandHandlerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    public DepositCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"banking-tests-{Guid.NewGuid()}")
            .Options;
        _db = new AppDbContext(options);
    }

    [Fact]
    public async Task Deposit_UpdatesBalance_AddsTransaction_AndInvalidatesCache()
    {
        var userId = Guid.NewGuid();
        _currentUser.UserId.Returns(userId);

        var account = Account.Open(userId, "USD");
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        var handler = new DepositCommandHandler(_db, _currentUser, _cache);
        var result = await handler.Handle(
            new DepositCommand(account.Id, 150m, "first deposit"),
            CancellationToken.None);

        Assert.Equal(150m, result.Balance);
        Assert.Equal(1, await _db.Transactions.CountAsync(t => t.AccountId == account.Id));

        await _cache.Received(1).RemoveByPrefixAsync(CacheKeys.Account(account.Id), Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveByPrefixAsync(CacheKeys.Transactions(account.Id), Arg.Any<CancellationToken>());
        await _cache.Received(1).RemoveByPrefixAsync(CacheKeys.AccountsByUser(userId), Arg.Any<CancellationToken>());
    }

    public void Dispose() => _db.Dispose();
}
