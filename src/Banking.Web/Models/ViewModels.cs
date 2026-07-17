using System.ComponentModel.DataAnnotations;

namespace Banking.Web.Models;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class RegisterViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required, Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;
}

public class OpenAccountViewModel
{
    [Required]
    public string Currency { get; set; } = "USD";
}

public class AmountViewModel
{
    [Required]
    public Guid AccountId { get; set; }

    [Required, Range(0.01, 1_000_000_000)]
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}

public class TransferViewModel
{
    [Required]
    public Guid FromAccountId { get; set; }

    [Required, Display(Name = "Destination account number")]
    public string ToAccountNumber { get; set; } = string.Empty;

    [Required, Range(0.01, 1_000_000_000)]
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}

public class ProfileViewModel
{
    [Required, Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Phone, Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    public string? Street { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
}

public class AccountDetailsViewModel
{
    public AccountDto Account { get; set; } = default!;
    public IReadOnlyList<TransactionDto> Transactions { get; set; } = [];
    public int Page { get; set; } = 1;
}
