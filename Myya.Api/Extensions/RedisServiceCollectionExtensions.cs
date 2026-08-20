using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Myya.Api.Configurations;
using Myya.Api.Services;
using Myya.Api.Services.Interfaces;
using StackExchange.Redis;

namespace Myya.Api.Extensions;

public static class RedisServiceCollectionExtensions
{
    public static IServiceCollection AddRedisInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RedisSettings>(configuration.GetSection(RedisSettings.SectionName));
        var redisSettings = configuration.GetSection(RedisSettings.SectionName).Get<RedisSettings>() ?? new RedisSettings();

        if (redisSettings.Enabled && !string.IsNullOrWhiteSpace(redisSettings.ConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisSettings.ConnectionString;
                options.InstanceName = redisSettings.InstanceName;
            });

            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                try
                {
                    var options = ConfigurationOptions.Parse(redisSettings.ConnectionString);
                    options.AbortOnConnectFail = false;
                    options.ConnectRetry = 1;
                    options.ConnectTimeout = 1_000;
                    return ConnectionMultiplexer.Connect(options);
                }
                catch (Exception ex)
                {
                    sp.GetRequiredService<ILoggerFactory>()
                        .CreateLogger("Redis")
                        .LogWarning(ex, "Redis connection failed; falling back to in-memory cache for this process.");
                    throw new InvalidOperationException("Redis connection could not be created.", ex);
                }
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddSingleton<ICacheService, RedisCacheService>();
        return services;
    }
}
