namespace Myya.Api.DTOs.Public;

public sealed class DeveloperApiKeyResponseDTO
{
    public string Key { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class WebhookResponseDTO
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
