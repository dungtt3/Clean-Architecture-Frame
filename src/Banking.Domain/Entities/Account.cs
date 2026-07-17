using Banking.Domain.Common;
using Banking.Domain.Enums;
using Banking.Domain.Exceptions;

namespace Banking.Domain.Entities;

public class Account : BaseEntity
{
    public string AccountNumber { get; private set; } = default!;
    public Guid UserId { get; private set; }
    public string Currency { get; private set; } = default!;
    public decimal Balance { get; private set; }
    public AccountStatus Status { get; private set; }

    private Account()
    {
    }

    public static Account Open(Guid userId, string currency) =>
        new()
        {
            AccountNumber = $"ACC-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
            UserId = userId,
            Currency = currency.Trim().ToUpperInvariant(),
            Balance = 0m,
            Status = AccountStatus.Active
        };

    public Transaction Deposit(decimal amount, string? description = null)
    {
        EnsureActive();
        EnsurePositive(amount);
        Balance += amount;
        return Transaction.Create(Id, TransactionType.Deposit, amount, Balance, description);
    }

    public Transaction Withdraw(decimal amount, string? description = null)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (Balance < amount)
        {
            throw new InsufficientFundsException(AccountNumber, Balance, amount);
        }

        Balance -= amount;
        return Transaction.Create(Id, TransactionType.Withdrawal, amount, Balance, description);
    }

    public (Transaction OutLeg, Transaction InLeg) TransferTo(Account destination, decimal amount, string? description = null)
    {
        EnsureActive();
        destination.EnsureActive();
        EnsurePositive(amount);

        if (destination.Id == Id)
        {
            throw new DomainException("Cannot transfer to the same account.");
        }

        if (!string.Equals(Currency, destination.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException($"Currency mismatch: {Currency} -> {destination.Currency}.");
        }

        if (Balance < amount)
        {
            throw new InsufficientFundsException(AccountNumber, Balance, amount);
        }

        var correlationId = Guid.NewGuid();

        Balance -= amount;
        var outLeg = Transaction.Create(Id, TransactionType.TransferOut, amount, Balance,
            description ?? $"Transfer to {destination.AccountNumber}", correlationId);

        destination.Balance += amount;
        var inLeg = Transaction.Create(destination.Id, TransactionType.TransferIn, amount, destination.Balance,
            description ?? $"Transfer from {AccountNumber}", correlationId);

        return (outLeg, inLeg);
    }

    private void EnsureActive()
    {
        if (Status != AccountStatus.Active)
        {
            throw new DomainException($"Account '{AccountNumber}' is {Status} and cannot be used.");
        }
    }

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0)
        {
            throw new DomainException("Amount must be greater than zero.");
        }
    }
}
