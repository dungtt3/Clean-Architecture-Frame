using Banking.Domain.Entities;
using Banking.Domain.Enums;
using Banking.Domain.Exceptions;

namespace Banking.UnitTests;

public class AccountDomainTests
{
    [Fact]
    public void Deposit_IncreasesBalance_AndRecordsTransaction()
    {
        var account = Account.Open(Guid.NewGuid(), "USD");

        var tx = account.Deposit(100m, "salary");

        Assert.Equal(100m, account.Balance);
        Assert.Equal(TransactionType.Deposit, tx.Type);
        Assert.Equal(100m, tx.BalanceAfter);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_Throws()
    {
        var account = Account.Open(Guid.NewGuid(), "USD");
        account.Deposit(50m);

        Assert.Throws<InsufficientFundsException>(() => account.Withdraw(100m));
        Assert.Equal(50m, account.Balance);
    }

    [Fact]
    public void Deposit_NonPositiveAmount_Throws()
    {
        var account = Account.Open(Guid.NewGuid(), "USD");

        Assert.Throws<DomainException>(() => account.Deposit(0m));
        Assert.Throws<DomainException>(() => account.Deposit(-5m));
    }

    [Fact]
    public void Transfer_MovesMoney_AndLinksLegsByCorrelationId()
    {
        var source = Account.Open(Guid.NewGuid(), "USD");
        var destination = Account.Open(Guid.NewGuid(), "USD");
        source.Deposit(200m);

        var (outLeg, inLeg) = source.TransferTo(destination, 80m);

        Assert.Equal(120m, source.Balance);
        Assert.Equal(80m, destination.Balance);
        Assert.Equal(TransactionType.TransferOut, outLeg.Type);
        Assert.Equal(TransactionType.TransferIn, inLeg.Type);
        Assert.Equal(outLeg.CorrelationId, inLeg.CorrelationId);
    }

    [Fact]
    public void Transfer_CurrencyMismatch_Throws()
    {
        var source = Account.Open(Guid.NewGuid(), "USD");
        var destination = Account.Open(Guid.NewGuid(), "EUR");
        source.Deposit(100m);

        Assert.Throws<DomainException>(() => source.TransferTo(destination, 10m));
    }
}
