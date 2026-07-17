using Banking.Application.Common.Interfaces;
using FluentValidation;
using MediatR;

namespace Banking.Application.Features.Reports;

public record TransactionStatsDto(
    IReadOnlyList<DailyVolumeRow> DailyVolume,
    IReadOnlyList<AccountTotalsRow> AccountTotals);

/// <summary>Served from ClickHouse (read database, synced from MSSQL via Debezium CDC).</summary>
public record GetTransactionStatsQuery(int Days = 30) : IRequest<TransactionStatsDto>;

public sealed class GetTransactionStatsQueryValidator : AbstractValidator<GetTransactionStatsQuery>
{
    public GetTransactionStatsQueryValidator()
    {
        RuleFor(x => x.Days).InclusiveBetween(1, 365);
    }
}

public sealed class GetTransactionStatsQueryHandler : IRequestHandler<GetTransactionStatsQuery, TransactionStatsDto>
{
    private readonly IReportReader _reports;

    public GetTransactionStatsQueryHandler(IReportReader reports)
    {
        _reports = reports;
    }

    public async Task<TransactionStatsDto> Handle(GetTransactionStatsQuery request, CancellationToken cancellationToken)
    {
        var dailyVolume = await _reports.GetDailyVolumeAsync(request.Days, cancellationToken);
        var accountTotals = await _reports.GetAccountTotalsAsync(cancellationToken);
        return new TransactionStatsDto(dailyVolume, accountTotals);
    }
}
