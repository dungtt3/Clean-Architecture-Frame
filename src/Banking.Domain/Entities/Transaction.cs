using Banking.Domain.Common;
using Banking.Domain.Enums;

namespace Banking.Domain.Entities;

public class Transaction : BaseEntity
{
    public Guid AccountId { get; private set; }
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string? Description { get; private set; }

    /// <summary>Links the two legs of a transfer together.</summary>
    public Guid CorrelationId { get; private set; }

    private Transaction()
    {
    }

    internal static Transaction Create(
        Guid accountId,
        TransactionType type,
        decimal amount,
        decimal balanceAfter,
        string? description,
        Guid? correlationId = null) =>
        new()
        {
            AccountId = accountId,
            Type = type,
            Amount = amount,
            BalanceAfter = balanceAfter,
            Description = description,
            CorrelationId = correlationId ?? Guid.NewGuid()
        };
}
