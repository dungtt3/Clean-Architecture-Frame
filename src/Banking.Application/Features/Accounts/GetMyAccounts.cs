using Banking.Application.Common.Caching;
using Banking.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Accounts;

public record GetMyAccountsQuery(Guid UserId) : IRequest<IReadOnlyList<AccountDto>>, ICacheableQuery
{
    public string CacheKey => CacheKeys.AccountsByUser(UserId);
    public TimeSpan Expiration => TimeSpan.FromMinutes(5);
}

public sealed class GetMyAccountsQueryHandler : IRequestHandler<GetMyAccountsQuery, IReadOnlyList<AccountDto>>
{
    private readonly IAppDbContext _db;

    public GetMyAccountsQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AccountDto>> Handle(GetMyAccountsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Accounts
            .AsNoTracking()
            .Where(a => a.UserId == request.UserId)
            .OrderBy(a => a.CreatedAtUtc)
            .Select(a => AccountDto.FromEntity(a))
            .ToListAsync(cancellationToken);
    }
}
