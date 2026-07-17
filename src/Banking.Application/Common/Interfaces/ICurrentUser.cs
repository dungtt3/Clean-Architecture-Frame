using Banking.Domain.Enums;

namespace Banking.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid UserId { get; }
    UserRole Role { get; }
    bool IsAdmin { get; }
}
