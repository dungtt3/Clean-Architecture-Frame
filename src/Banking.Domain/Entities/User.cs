using Banking.Domain.Common;
using Banking.Domain.Enums;

namespace Banking.Domain.Entities;

public class User : BaseEntity
{
    public string Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public UserRole Role { get; private set; }

    private User()
    {
    }

    public static User Create(string email, string passwordHash, string fullName, UserRole role = UserRole.Customer) =>
        new()
        {
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Role = role
        };
}
