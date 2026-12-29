using System.Net;
using Microsoft.AspNetCore.Http;
using ServeDigital.Api.Security;
using Xunit;

namespace ServeDigital.IntegrationTests.Auth;

/// <summary>The anonymous register lookups are limited per client address, by minute and by hour.</summary>
public class PublicLookupRateLimitPolicyTests
{
    private static HttpContext From(string ip) =>
        new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(ip) } };

    private static int Acquire(PublicLookupRateLimitPolicy policy, string ip, int attempts)
    {
        var partition = policy.GetPartition(From(ip));
        var limiter = partition.Factory(partition.PartitionKey);
        return Enumerable.Range(0, attempts).Count(_ => limiter.AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void BurstLimit_AllowsOnlyThePerMinuteNumber()
    {
        var policy = new PublicLookupRateLimitPolicy(perMinute: 5, perHour: 100);
        Assert.Equal(5, Acquire(policy, "203.0.113.7", 8));
    }

    [Fact]
    public void HourlyCap_AppliesEvenWhenTheMinuteAllowsMore()
    {
        var policy = new PublicLookupRateLimitPolicy(perMinute: 50, perHour: 3);
        Assert.Equal(3, Acquire(policy, "203.0.113.7", 10));
    }

    [Fact]
    public void Limits_AreCountedPerClientAddress()
    {
        var policy = new PublicLookupRateLimitPolicy(perMinute: 5, perHour: 100);
        Assert.Equal("203.0.113.7", policy.GetPartition(From("203.0.113.7")).PartitionKey);
        Assert.NotEqual(
            policy.GetPartition(From("203.0.113.7")).PartitionKey,
            policy.GetPartition(From("198.51.100.4")).PartitionKey);
    }
}
