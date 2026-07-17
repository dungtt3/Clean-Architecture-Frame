using Banking.Application.Common.Exceptions;
using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using MediatR;

namespace Banking.Application.Features.Customers;

public record CustomerProfileDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string? PhoneNumber,
    string? Street,
    string? City,
    string? Country,
    Dictionary<string, string> Attributes,
    DateTime UpdatedAtUtc)
{
    public static CustomerProfileDto FromEntity(CustomerProfile p) => new(
        p.Id, p.UserId, p.FullName, p.PhoneNumber,
        p.Address?.Street, p.Address?.City, p.Address?.Country,
        p.Attributes, p.UpdatedAtUtc);
}

public record GetCustomerProfileQuery : IRequest<CustomerProfileDto>;

public sealed class GetCustomerProfileQueryHandler : IRequestHandler<GetCustomerProfileQuery, CustomerProfileDto>
{
    private readonly ICustomerProfileRepository _profiles;
    private readonly ICurrentUser _currentUser;

    public GetCustomerProfileQueryHandler(ICustomerProfileRepository profiles, ICurrentUser currentUser)
    {
        _profiles = profiles;
        _currentUser = currentUser;
    }

    public async Task<CustomerProfileDto> Handle(GetCustomerProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetByUserIdAsync(_currentUser.UserId, cancellationToken)
                      ?? throw new NotFoundException(nameof(CustomerProfile), _currentUser.UserId);

        return CustomerProfileDto.FromEntity(profile);
    }
}
