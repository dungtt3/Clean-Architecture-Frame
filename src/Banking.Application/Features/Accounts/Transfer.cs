using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Accounts;

public record TransferCommand(
    Guid FromAccountId,
    string ToAccountNumber,
    decimal Amount,
    string? Description) : IRequest<TransferResult>;

public record TransferResult(
    Guid CorrelationId,
    AccountDto FromAccount,
    string ToAccountNumber,
    decimal Amount);

/// <summary>Integration event published to Kafka after a successful transfer.</summary>
public record TransferCompletedEvent(
    Guid CorrelationId,
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount,
    string Currency,
    DateTime OccurredAtUtc);

public sealed class TransferCommandValidator : AbstractValidator<TransferCommand>
{
    public TransferCommandValidator()
    {
        RuleFor(x => x.FromAccountId).NotEmpty();
        RuleFor(x => x.ToAccountNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class TransferCommandHandler : IRequestHandler<TransferCommand, TransferResult>
{
    public const string EventsTopic = "banking.events";

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICacheService _cache;
    private readonly IEventPublisher _events;

    public TransferCommandHandler(IAppDbContext db, ICurrentUser currentUser, ICacheService cache, IEventPublisher events)
    {
        _db = db;
        _currentUser = currentUser;
        _cache = cache;
        _events = events;
    }

    public async Task<TransferResult> Handle(TransferCommand request, CancellationToken cancellationToken)
    {
        var source = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.FromAccountId, cancellationToken)
                     ?? throw new NotFoundException(nameof(Account), request.FromAccountId);

        if (source.UserId != _currentUser.UserId && !_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException();
        }

        var toNumber = request.ToAccountNumber.Trim().ToUpperInvariant();
        var destination = await _db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == toNumber, cancellationToken)
                          ?? throw new NotFoundException(nameof(Account), toNumber);

        var (outLeg, inLeg) = source.TransferTo(destination, request.Amount, request.Description);
        _db.Transactions.Add(outLeg);
        _db.Transactions.Add(inLeg);

        // Single SaveChanges = both legs commit atomically in one DB transaction.
        await _db.SaveChangesAsync(cancellationToken);

        await DepositCommandHandler.InvalidateAccountCache(_cache, source, cancellationToken);
        await DepositCommandHandler.InvalidateAccountCache(_cache, destination, cancellationToken);

        var @event = new TransferCompletedEvent(
            outLeg.CorrelationId, source.Id, destination.Id, request.Amount, source.Currency, DateTime.UtcNow);
        await _events.PublishAsync(EventsTopic, outLeg.CorrelationId.ToString(), @event, cancellationToken);

        return new TransferResult(outLeg.CorrelationId, AccountDto.FromEntity(source), destination.AccountNumber, request.Amount);
    }
}
