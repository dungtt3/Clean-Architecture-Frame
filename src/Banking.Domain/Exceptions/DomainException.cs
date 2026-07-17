namespace Banking.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}

public sealed class InsufficientFundsException : DomainException
{
    public InsufficientFundsException(string accountNumber, decimal balance, decimal requested)
        : base($"Account '{accountNumber}' has insufficient funds: balance {balance:0.00}, requested {requested:0.00}.")
    {
    }
}
