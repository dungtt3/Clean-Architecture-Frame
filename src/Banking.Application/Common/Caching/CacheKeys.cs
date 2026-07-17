namespace Banking.Application.Common.Caching;

public static class CacheKeys
{
    public static string Account(Guid accountId) => $"acct:{accountId}";
    public static string AccountsByUser(Guid userId) => $"accts:user:{userId}";
    public static string Transactions(Guid accountId) => $"txns:{accountId}";
}
