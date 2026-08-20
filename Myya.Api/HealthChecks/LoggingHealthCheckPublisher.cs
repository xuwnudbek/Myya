using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Myya.Api.HealthChecks;

public sealed class LoggingHealthCheckPublisher : IHealthCheckPublisher
{
    private readonly ILogger<LoggingHealthCheckPublisher> _logger;

    public LoggingHealthCheckPublisher(ILogger<LoggingHealthCheckPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(HealthReport report, CancellationToken cancellationToken)
    {
        if (report.Status == HealthStatus.Healthy)
        {
            _logger.LogInformation("Health check passed.");
        }
        else
        {
            _logger.LogWarning("Health check failed: {Status}", report.Status);
        }

        return Task.CompletedTask;
    }
}
