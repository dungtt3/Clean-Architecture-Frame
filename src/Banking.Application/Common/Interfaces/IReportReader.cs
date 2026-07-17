namespace Banking.Application.Common.Interfaces;

/// <summary>Read-side reporting queries served by ClickHouse (fed via Debezium CDC).</summary>
public interface IReportReader
{
    Task<IReadOnlyList<DailyVolumeRow>> GetDailyVolumeAsync(int days, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountTotalsRow>> GetAccountTotalsAsync(CancellationToken cancellationToken = default);
}

public record DailyVolumeRow(DateOnly Day, string Type, long Count, decimal Total);

public record AccountTotalsRow(Guid AccountId, long TransactionCount, decimal TotalDeposited, decimal TotalWithdrawn);
