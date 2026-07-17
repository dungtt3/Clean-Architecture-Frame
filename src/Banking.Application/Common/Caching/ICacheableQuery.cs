namespace Banking.Application.Common.Caching;

/// <summary>Marker for queries whose results are cached in Redis by the CachingBehavior.</summary>
public interface ICacheableQuery
{
    string CacheKey { get; }
    TimeSpan Expiration { get; }
}
