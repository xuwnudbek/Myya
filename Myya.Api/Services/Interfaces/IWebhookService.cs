using Myya.Api.Models;

namespace Myya.Api.Services.Interfaces;

public interface IWebhookService
{
    Task<WebhookSubscription> CreateSubscriptionAsync(Guid userId, string name, string url, string eventType, string secret, Guid? projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WebhookSubscription>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeliverAsync(string eventType, object payload, Guid? projectId = null, CancellationToken cancellationToken = default);
}
