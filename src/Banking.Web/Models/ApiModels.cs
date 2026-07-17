namespace Banking.Web.Models;

// Response shapes returned by Banking.WebApi.

public record AuthResult(Guid UserId, string FullName, string Role, string AccessToken);

public record AccountDto(
    Guid Id,
    string AccountNumber,
    Guid UserId,
    string Currency,
    decimal Balance,
    string Status,
    DateTime CreatedAtUtc);

public record TransactionDto(
    Guid Id,
    Guid AccountId,
    string Type,
    decimal Amount,
    decimal BalanceAfter,
    string? Description,
    Guid CorrelationId,
    DateTime CreatedAtUtc);

public record TransferResult(Guid CorrelationId, AccountDto FromAccount, string ToAccountNumber, decimal Amount);

public record CustomerProfileDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string? PhoneNumber,
    string? Street,
    string? City,
    string? Country,
    Dictionary<string, string> Attributes,
    DateTime UpdatedAtUtc);

public record DailyVolumeRow(DateOnly Day, string Type, long Count, decimal Total);

public record AccountTotalsRow(Guid AccountId, long TransactionCount, decimal TotalDeposited, decimal TotalWithdrawn);

public record TransactionStatsDto(
    IReadOnlyList<DailyVolumeRow> DailyVolume,
    IReadOnlyList<AccountTotalsRow> AccountTotals);
