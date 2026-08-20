namespace Myya.Api.Configurations;

public sealed class RedisSettings
{
    public const string SectionName = "Redis";

    public bool Enabled { get; set; } = true;
    public string ConnectionString { get; set; } = "localhost:6379";
    public string InstanceName { get; set; } = "Myya";
    public int DefaultExpirationSeconds { get; set; } = 300;
    public bool EnablePublicApiCaching { get; set; } = true;
    public int PublicApiCacheTtlSeconds { get; set; } = 60;
    public bool EnableDistributedRateLimiting { get; set; } = true;
    public int RateLimitRequestsPerMinute { get; set; } = 60;
    public int OtpExpirationMinutes { get; set; } = 5;
    public int ChatHistoryTtlMinutes { get; set; } = 30;
}
