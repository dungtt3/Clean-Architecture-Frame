using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Application.Features.Accounts;
using Banking.Domain.Entities;
using Banking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Banking.UnitTests;

public class TransferCommandHandlerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly IEventPublisher _events = Substitute.For<IEventPublisher>();

    public TransferCommandHandlerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"banking-tests-{Guid.NewGuid()}")
            .Options;
        _db = new AppDbContext(options);
    }

    private TransferCommandHandler CreateHandler() => new(_db, _currentUser, _cache, _events);

    [Fact]
    public async Task Transfer_MovesMoney_PersistsBothLegs_AndPublishesEvent()
    {
        var userId = Guid.NewGuid();
        _currentUser.UserId.Returns(userId);

        var source = Account.Open(userId, "USD");
        source.Deposit(500m);
        var destination = Account.Open(Guid.NewGuid(), "USD");
        _db.Accounts.AddRange(source, destination);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await CreateHandler().Handle(
            new TransferCommand(source.Id, destination.AccountNumber, 200m, "rent"),
            CancellationToken.None);

        Assert.Equal(300m, result.FromAccount.Balance);

        var balances = await _db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Balance);
        Assert.Equal(300m, balances[source.Id]);
        Assert.Equal(200m, balances[destination.Id]);

        var transactions = await _db.Transactions.AsNoTracking().ToListAsync();
        Assert.Equal(2, transactions.Count); // the two transfer legs
        Assert.All(transactions, t => Assert.Equal(result.CorrelationId, t.CorrelationId));

        await _events.Received(1).PublishAsync(
            TransferCommandHandler.EventsTopic,
            result.CorrelationId.ToString(),
            Arg.Any<TransferCompletedEvent>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Transfer_FromForeignAccount_IsForbidden()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.IsAdmin.Returns(false);

        var source = Account.Open(Guid.NewGuid(), "USD"); // owned by someone else
        source.Deposit(100m);
        var destination = Account.Open(Guid.NewGuid(), "USD");
        _db.Accounts.AddRange(source, destination);
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            CreateHandler().Handle(
                new TransferCommand(source.Id, destination.AccountNumber, 10m, null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Transfer_ToUnknownAccountNumber_IsNotFound()
    {
        var userId = Guid.NewGuid();
        _currentUser.UserId.Returns(userId);

        var source = Account.Open(userId, "USD");
        source.Deposit(100m);
        _db.Accounts.Add(source);
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateHandler().Handle(
                new TransferCommand(source.Id, "ACC-DOES-NOT-EXIST", 10m, null),
                CancellationToken.None));
    }

    public void Dispose() => _db.Dispose();
}
