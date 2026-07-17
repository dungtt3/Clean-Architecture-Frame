using Banking.Application.Features.Reports;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.WebApi.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ISender _mediator;

    public ReportsController(ISender mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Transaction statistics served from ClickHouse (synced from MSSQL via Debezium CDC).</summary>
    [HttpGet("transaction-stats")]
    public async Task<ActionResult<TransactionStatsDto>> GetTransactionStats(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new GetTransactionStatsQuery(days), cancellationToken));
}
