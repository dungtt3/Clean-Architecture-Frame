using Banking.Application.Common.Caching;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Banking.Application.Features.Accounts;

public record AccountDto(
    Guid Id,
    string AccountNumber,
    Guid UserId,
    string Currency,
    decimal Balance,
    string Status,
    DateTime CreatedAtUtc)
{
    public static AccountDto FromEntity(Account a) =>
        new(a.Id, a.AccountNumber, a.UserId, a.Currency, a.Balance, a.Status.ToString(), a.CreatedAtUtc);
}

public record OpenAccountCommand(string Currency) : IRequest<AccountDto>;

public sealed class OpenAccountCommandValidator : AbstractValidator<OpenAccountCommand>
{
    private static readonly string[] SupportedCurrencies = ["USD", "EUR", "VND"];

    public OpenAccountCommandValidator()
    {
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Must(c => SupportedCurrencies.Contains(c?.Trim().ToUpperInvariant()))
            .WithMessage($"Currency must be one of: {string.Join(", ", SupportedCurrencies)}.");
    }
}

public sealed class OpenAccountCommandHandler : IRequestHandler<OpenAccountCommand, AccountDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICacheService _cache;

    public OpenAccountCommandHandler(IAppDbContext db, ICurrentUser currentUser, ICacheService cache)
    {
        _db = db;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<AccountDto> Handle(OpenAccountCommand request, CancellationToken cancellationToken)
    {
        var account = Account.Open(_currentUser.UserId, request.Currency);
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);

        await _cache.RemoveByPrefixAsync(CacheKeys.AccountsByUser(_currentUser.UserId), cancellationToken);

        return AccountDto.FromEntity(account);
    }
}
