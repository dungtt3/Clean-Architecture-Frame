using Banking.Application.Common.Caching;
using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Transactions;

public record TransactionDto(
    Guid Id,
    Guid AccountId,
    string Type,
    decimal Amount,
    decimal BalanceAfter,
    string? Description,
    Guid CorrelationId,
    DateTime CreatedAtUtc);

public record GetAccountTransactionsQuery(Guid AccountId, int Page = 1, int PageSize = 20)
    : IRequest<IReadOnlyList<TransactionDto>>, ICacheableQuery
{
    public string CacheKey => $"{CacheKeys.Transactions(AccountId)}:p{Page}:s{PageSize}";
    public TimeSpan Expiration => TimeSpan.FromMinutes(2);
}

public sealed class GetAccountTransactionsQueryValidator : AbstractValidator<GetAccountTransactionsQuery>
{
    public GetAccountTransactionsQueryValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetAccountTransactionsQueryHandler
    : IRequestHandler<GetAccountTransactionsQuery, IReadOnlyList<TransactionDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetAccountTransactionsQueryHandler(IAppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<TransactionDto>> Handle(
        GetAccountTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        var account = await _db.Accounts
                          .AsNoTracking()
                          .FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken)
                      ?? throw new NotFoundException(nameof(Account), request.AccountId);

        if (account.UserId != _currentUser.UserId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException();
        }

        return await _db.Transactions
            .AsNoTracking()
            .Where(t => t.AccountId == request.AccountId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(t => new TransactionDto(
                t.Id, t.AccountId, t.Type.ToString(), t.Amount, t.BalanceAfter,
                t.Description, t.CorrelationId, t.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }
}
