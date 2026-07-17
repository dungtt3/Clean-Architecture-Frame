using Banking.Application.Common.Interfaces;
using Banking.Application.Features.Accounts;
using Banking.Application.Features.Transactions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.WebApi.Controllers;

public record OpenAccountRequest(string Currency);

public record AmountRequest(decimal Amount, string? Description);

public record TransferRequest(string ToAccountNumber, decimal Amount, string? Description);

[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUser _currentUser;

    public AccountsController(ISender mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AccountDto>>> GetMyAccounts(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyAccountsQuery(_currentUser.UserId), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccountDto>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAccountByIdQuery(id), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<AccountDto>> Open(OpenAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await _mediator.Send(new OpenAccountCommand(request.Currency), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = account.Id }, account);
    }

    [HttpPost("{id:guid}/deposit")]
    public async Task<ActionResult<AccountDto>> Deposit(Guid id, AmountRequest request, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new DepositCommand(id, request.Amount, request.Description), cancellationToken));

    [HttpPost("{id:guid}/withdraw")]
    public async Task<ActionResult<AccountDto>> Withdraw(Guid id, AmountRequest request, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new WithdrawCommand(id, request.Amount, request.Description), cancellationToken));

    [HttpPost("{id:guid}/transfer")]
    public async Task<ActionResult<TransferResult>> Transfer(Guid id, TransferRequest request, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new TransferCommand(id, request.ToAccountNumber, request.Amount, request.Description),
            cancellationToken));

    [HttpGet("{id:guid}/transactions")]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new GetAccountTransactionsQuery(id, page, pageSize), cancellationToken));
}
