using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Myya.Api.HealthChecks;

public sealed class CustomHealthCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(HealthCheckResult.Healthy("Application is healthy."));
    }
}
