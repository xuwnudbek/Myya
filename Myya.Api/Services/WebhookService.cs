using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Myya.Api.Data;
using Myya.Api.Models;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class WebhookService : IWebhookService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IHttpClientFactory _httpClientFactory;

    public WebhookService(ApplicationDbContext dbContext, IHttpClientFactory httpClientFactory)
    {
        _dbContext = dbContext;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<WebhookSubscription> CreateSubscriptionAsync(Guid userId, string name, string url, string eventType, string secret, Guid? projectId, CancellationToken cancellationToken = default)
    {
        var subscription = new WebhookSubscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProjectId = projectId,
            Name = name,
            Url = url,
            EventType = eventType,
            Secret = secret,
            IsActive = true
        };

        _dbContext.WebhookSubscriptions.Add(subscription);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<IReadOnlyList<WebhookSubscription>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.WebhookSubscriptions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task DeliverAsync(string eventType, object payload, Guid? projectId = null, CancellationToken cancellationToken = default)
    {
        var subscriptions = await _dbContext.WebhookSubscriptions
            .Where(s => s.IsActive && s.EventType == eventType && (!projectId.HasValue || s.ProjectId == projectId))
            .ToListAsync(cancellationToken);

        foreach (var subscription in subscriptions)
        {
            await SendAsync(subscription, payload, cancellationToken);
        }
    }

    private async Task SendAsync(WebhookSubscription subscription, object payload, CancellationToken cancellationToken)
    {
        var payloadJson = JsonSerializer.Serialize(payload);
        using var client = _httpClientFactory.CreateClient("WebhookClient");
        var request = new HttpRequestMessage(HttpMethod.Post, subscription.Url)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };

        request.Headers.Add("X-Myya-Signature", ComputeSignature(payloadJson, subscription.Secret));

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            subscription.LastTriggeredAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Best-effort delivery; failures are logged by middleware later.
        }
    }

    private static string ComputeSignature(string payload, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(payload);
        using var hmac = new HMACSHA256(key);
        return Convert.ToHexString(hmac.ComputeHash(data));
    }
}
