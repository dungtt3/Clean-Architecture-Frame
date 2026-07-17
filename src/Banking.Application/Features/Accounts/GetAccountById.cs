using Banking.Application.Common.Caching;
using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Accounts;

public record GetAccountByIdQuery(Guid AccountId) : IRequest<AccountDto>, ICacheableQuery
{
    public string CacheKey => CacheKeys.Account(AccountId);
    public TimeSpan Expiration => TimeSpan.FromMinutes(5);
}

public sealed class GetAccountByIdQueryHandler : IRequestHandler<GetAccountByIdQuery, AccountDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetAccountByIdQueryHandler(IAppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<AccountDto> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _db.Accounts
                          .AsNoTracking()
                          .FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken)
                      ?? throw new NotFoundException(nameof(Account), request.AccountId);

        if (account.UserId != _currentUser.UserId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException();
        }

        return AccountDto.FromEntity(account);
    }
}
