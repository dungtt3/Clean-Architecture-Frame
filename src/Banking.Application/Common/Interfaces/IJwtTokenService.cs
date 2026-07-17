using Banking.Domain.Entities;

namespace Banking.Application.Common.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}
