using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Services;
using Xunit;

namespace Myya.Api.Tests;

public sealed class CacheServiceTests
{
    [Fact]
    public async Task SetAndGet_ShouldRoundTripValue()
    {
        var distributedCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var cacheService = new RedisCacheService(
            distributedCache,
            Options.Create(new RedisSettings { Enabled = true, DefaultExpirationSeconds = 60 }),
            NullLogger<RedisCacheService>.Instance,
            connectionMultiplexer: null);

        await cacheService.SetAsync("demo-key", "hello-redis");
        var result = await cacheService.GetAsync<string>("demo-key");

        Assert.Equal("hello-redis", result);
    }
}
