using System.Text;
using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Infrastructure;

public sealed class RedisCachingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ICacheService _cacheService;
    private readonly RedisSettings _redisSettings;
    private readonly ILogger<RedisCachingMiddleware> _logger;

    public RedisCachingMiddleware(
        RequestDelegate next,
        ICacheService cacheService,
        IOptions<RedisSettings> redisOptions,
        ILogger<RedisCachingMiddleware> logger)
    {
        _next = next;
        _cacheService = cacheService;
        _redisSettings = redisOptions.Value;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_redisSettings.EnablePublicApiCaching || !context.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase) || !context.Request.Path.StartsWithSegments("/api/public"))
        {
            await _next(context);
            return;
        }

        var cacheKey = $"public-api:{context.Request.Path.Value}:{context.Request.QueryString.Value}";
        var cachedResponse = await _cacheService.GetAsync<string>(cacheKey);
        if (!string.IsNullOrWhiteSpace(cachedResponse))
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(cachedResponse);
            return;
        }

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
            buffer.Position = 0;
            var responseBody = await new StreamReader(buffer, Encoding.UTF8, leaveOpen: true).ReadToEndAsync();

            if (context.Response.StatusCode == StatusCodes.Status200OK)
            {
                await _cacheService.SetAsync(cacheKey, responseBody, TimeSpan.FromSeconds(_redisSettings.PublicApiCacheTtlSeconds));
            }

            buffer.Position = 0;
            await buffer.CopyToAsync(originalBody);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }
}
