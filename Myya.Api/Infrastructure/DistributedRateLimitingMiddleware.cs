using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Infrastructure;

public sealed class DistributedRateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ICacheService _cacheService;
    private readonly RedisSettings _redisSettings;

    public DistributedRateLimitingMiddleware(
        RequestDelegate next,
        ICacheService cacheService,
        IOptions<RedisSettings> redisOptions)
    {
        _next = next;
        _cacheService = cacheService;
        _redisSettings = redisOptions.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_redisSettings.Enabled || !_redisSettings.EnableDistributedRateLimiting)
        {
            await _next(context);
            return;
        }

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = $"rate-limit:{clientIp}";
        var now = DateTimeOffset.UtcNow;
        var bucket = await _cacheService.GetAsync<RateLimitBucket>(key);

        if (bucket is null || bucket.WindowStart.AddMinutes(1) < now)
        {
            bucket = new RateLimitBucket
            {
                WindowStart = now,
                Count = 0
            };
        }

        bucket.Count += 1;

        if (bucket.Count > _redisSettings.RateLimitRequestsPerMinute)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsJsonAsync(new { error = "Too many requests. Please try again shortly." });
            return;
        }

        await _cacheService.SetAsync(key, bucket, TimeSpan.FromMinutes(1));
        await _next(context);
    }

    private sealed class RateLimitBucket
    {
        public DateTimeOffset WindowStart { get; set; }
        public int Count { get; set; }
    }
}
