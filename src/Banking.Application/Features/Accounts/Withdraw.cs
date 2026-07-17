using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Accounts;

public record WithdrawCommand(Guid AccountId, decimal Amount, string? Description) : IRequest<AccountDto>;

public sealed class WithdrawCommandValidator : AbstractValidator<WithdrawCommand>
{
    public WithdrawCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class WithdrawCommandHandler : IRequestHandler<WithdrawCommand, AccountDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICacheService _cache;

    public WithdrawCommandHandler(IAppDbContext db, ICurrentUser currentUser, ICacheService cache)
    {
        _db = db;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<AccountDto> Handle(WithdrawCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken)
                      ?? throw new NotFoundException(nameof(Account), request.AccountId);

        if (account.UserId != _currentUser.UserId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException();
        }

        var transaction = account.Withdraw(request.Amount, request.Description);
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync(cancellationToken);

        await DepositCommandHandler.InvalidateAccountCache(_cache, account, cancellationToken);

        return AccountDto.FromEntity(account);
    }
}
