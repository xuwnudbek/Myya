using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using StackExchange.Redis;

namespace Myya.Api.HealthChecks;

public sealed class RedisHealthCheck(
    IServiceProvider serviceProvider,
    IOptions<RedisSettings> redisOptions) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = redisOptions.Value;
        if (!settings.Enabled)
        {
            return HealthCheckResult.Healthy("Redis is disabled; in-memory cache is active.");
        }

        var multiplexer = serviceProvider.GetService<IConnectionMultiplexer>();
        if (multiplexer is null || !multiplexer.IsConnected)
        {
            return HealthCheckResult.Unhealthy("Redis connection is unavailable.");
        }

        try
        {
            var endpoint = multiplexer.GetEndPoints().FirstOrDefault();
            if (endpoint is null)
            {
                return HealthCheckResult.Unhealthy("Redis has no configured endpoints.");
            }

            var database = multiplexer.GetDatabase();
            var latency = await database.PingAsync();
            return HealthCheckResult.Healthy($"Redis responded in {latency.TotalMilliseconds:0} ms.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Redis ping failed.", exception);
        }
    }
}
