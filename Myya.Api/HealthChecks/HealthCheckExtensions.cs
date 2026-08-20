using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Myya.Api.HealthChecks;

public static class HealthCheckExtensions
{
    public static IHealthChecksBuilder AddMyyaHealthChecks(this IHealthChecksBuilder builder)
    {
        builder
            .AddCheck<CustomHealthCheck>("application", tags: new[] { "live" })
            .AddCheck<PostgresHealthCheck>("postgres", tags: new[] { "ready", "db" })
            .AddCheck<RedisHealthCheck>("redis", tags: new[] { "ready", "cache" });

        return builder;
    }
}
