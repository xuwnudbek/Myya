using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class RedisCleanupService : BackgroundService
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<RedisCleanupService> _logger;
    private readonly RedisSettings _redisSettings;

    public RedisCleanupService(
        ICacheService cacheService,
        ILogger<RedisCleanupService> logger,
        IOptions<RedisSettings> redisOptions)
    {
        _cacheService = cacheService;
        _logger = logger;
        _redisSettings = redisOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_redisSettings.Enabled)
                {
                    _logger.LogInformation("Redis cleanup heartbeat running.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cleanup background task encountered an error.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
