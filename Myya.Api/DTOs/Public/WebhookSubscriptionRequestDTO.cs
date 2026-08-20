namespace Myya.Api.DTOs.Public;

public sealed class WebhookSubscriptionRequestDTO
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string EventType { get; set; } = "generic";
    public string Secret { get; set; } = string.Empty;
    public Guid? ProjectId { get; set; }
}
