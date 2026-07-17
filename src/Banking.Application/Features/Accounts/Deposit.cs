using Banking.Application.Common.Caching;
using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Accounts;

public record DepositCommand(Guid AccountId, decimal Amount, string? Description) : IRequest<AccountDto>;

public sealed class DepositCommandValidator : AbstractValidator<DepositCommand>
{
    public DepositCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(1_000_000_000);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class DepositCommandHandler : IRequestHandler<DepositCommand, AccountDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICacheService _cache;

    public DepositCommandHandler(IAppDbContext db, ICurrentUser currentUser, ICacheService cache)
    {
        _db = db;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<AccountDto> Handle(DepositCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken)
                      ?? throw new NotFoundException(nameof(Account), request.AccountId);

        if (account.UserId != _currentUser.UserId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException();
        }

        var transaction = account.Deposit(request.Amount, request.Description);
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync(cancellationToken);

        await InvalidateAccountCache(_cache, account, cancellationToken);

        return AccountDto.FromEntity(account);
    }

    internal static async Task InvalidateAccountCache(ICacheService cache, Account account, CancellationToken ct)
    {
        await cache.RemoveByPrefixAsync(CacheKeys.Account(account.Id), ct);
        await cache.RemoveByPrefixAsync(CacheKeys.Transactions(account.Id), ct);
        await cache.RemoveByPrefixAsync(CacheKeys.AccountsByUser(account.UserId), ct);
    }
}
