using Banking.Application.Common.Interfaces;
using ClickHouse.Client.ADO;
using ClickHouse.Client.Utility;

namespace Banking.Infrastructure.Reporting;

public class ClickHouseSettings
{
    public const string SectionName = "ClickHouse";

    public string ConnectionString { get; set; } = "Host=localhost;Port=8123;Database=banking";
}

public class ClickHouseReportReader : IReportReader
{
    private readonly ClickHouseSettings _settings;

    public ClickHouseReportReader(ClickHouseSettings settings)
    {
        _settings = settings;
    }

    public async Task<IReadOnlyList<DailyVolumeRow>> GetDailyVolumeAsync(
        int days,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new ClickHouseConnection(_settings.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT toDate(CreatedAt) AS Day,
                   TypeName          AS Type,
                   count()           AS Cnt,
                   sum(Amount)       AS Total
            FROM transactions
            WHERE CreatedAt >= now() - INTERVAL {days:Int32} DAY
            GROUP BY Day, Type
            ORDER BY Day, Type
            """;
        command.AddParameter("days", days);

        var rows = new List<DailyVolumeRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new DailyVolumeRow(
                DateOnly.FromDateTime(reader.GetDateTime(0)),
                reader.GetString(1),
                (long)Convert.ToUInt64(reader.GetValue(2)),
                Convert.ToDecimal(reader.GetDouble(3))));
        }

        return rows;
    }

    public async Task<IReadOnlyList<AccountTotalsRow>> GetAccountTotalsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var connection = new ClickHouseConnection(_settings.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT AccountId,
                   count() AS Cnt,
                   sumIf(Amount, TypeName IN ('Deposit', 'TransferIn'))     AS Deposited,
                   sumIf(Amount, TypeName IN ('Withdrawal', 'TransferOut')) AS Withdrawn
            FROM transactions
            GROUP BY AccountId
            ORDER BY Cnt DESC
            LIMIT 100
            """;

        var rows = new List<AccountTotalsRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new AccountTotalsRow(
                Guid.Parse(reader.GetString(0)),
                (long)Convert.ToUInt64(reader.GetValue(1)),
                Convert.ToDecimal(reader.GetDouble(2)),
                Convert.ToDecimal(reader.GetDouble(3))));
        }

        return rows;
    }
}
