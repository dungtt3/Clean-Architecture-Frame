using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Banking.Application.Features.Customers;

public record SaveCustomerProfileCommand(
    string FullName,
    string? PhoneNumber,
    string? Street,
    string? City,
    string? Country,
    Dictionary<string, string>? Attributes) : IRequest<CustomerProfileDto>;

public sealed class SaveCustomerProfileCommandValidator : AbstractValidator<SaveCustomerProfileCommand>
{
    public SaveCustomerProfileCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
        RuleFor(x => x.Country).MaximumLength(100);
    }
}

public sealed class SaveCustomerProfileCommandHandler : IRequestHandler<SaveCustomerProfileCommand, CustomerProfileDto>
{
    private readonly ICustomerProfileRepository _profiles;
    private readonly ICurrentUser _currentUser;

    public SaveCustomerProfileCommandHandler(ICustomerProfileRepository profiles, ICurrentUser currentUser)
    {
        _profiles = profiles;
        _currentUser = currentUser;
    }

    public async Task<CustomerProfileDto> Handle(SaveCustomerProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetByUserIdAsync(_currentUser.UserId, cancellationToken)
                      ?? new CustomerProfile { UserId = _currentUser.UserId };

        profile.FullName = request.FullName.Trim();
        profile.PhoneNumber = request.PhoneNumber;
        profile.Attributes = request.Attributes ?? profile.Attributes;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.Street) || !string.IsNullOrWhiteSpace(request.City) ||
            !string.IsNullOrWhiteSpace(request.Country))
        {
            profile.Address = new Address
            {
                Street = request.Street ?? string.Empty,
                City = request.City ?? string.Empty,
                Country = request.Country ?? string.Empty
            };
        }

        await _profiles.UpsertAsync(profile, cancellationToken);
        return CustomerProfileDto.FromEntity(profile);
    }
}
