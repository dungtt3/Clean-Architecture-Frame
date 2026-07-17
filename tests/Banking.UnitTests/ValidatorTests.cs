using Banking.Application.Features.Accounts;
using Banking.Application.Features.Auth;

namespace Banking.UnitTests;

public class ValidatorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void TransferValidator_RejectsNonPositiveAmounts(decimal amount)
    {
        var validator = new TransferCommandValidator();
        var result = validator.Validate(new TransferCommand(Guid.NewGuid(), "ACC-123", amount, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(TransferCommand.Amount));
    }

    [Fact]
    public void TransferValidator_RejectsMissingDestination()
    {
        var validator = new TransferCommandValidator();
        var result = validator.Validate(new TransferCommand(Guid.NewGuid(), "", 10m, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(TransferCommand.ToAccountNumber));
    }

    [Fact]
    public void TransferValidator_AcceptsValidCommand()
    {
        var validator = new TransferCommandValidator();
        var result = validator.Validate(new TransferCommand(Guid.NewGuid(), "ACC-ABC123", 10m, "rent"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("USD", true)]
    [InlineData("usd", true)]
    [InlineData("GBP", false)]
    [InlineData("", false)]
    public void OpenAccountValidator_ChecksCurrencyWhitelist(string currency, bool expectedValid)
    {
        var validator = new OpenAccountCommandValidator();
        var result = validator.Validate(new OpenAccountCommand(currency));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Theory]
    [InlineData("not-an-email", "password123", false)]
    [InlineData("a@b.com", "short", false)]
    [InlineData("a@b.com", "password123", true)]
    public void RegisterValidator_ChecksEmailAndPassword(string email, string password, bool expectedValid)
    {
        var validator = new RegisterCommandValidator();
        var result = validator.Validate(new RegisterCommand(email, password, "Test User"));

        Assert.Equal(expectedValid, result.IsValid);
    }
}
