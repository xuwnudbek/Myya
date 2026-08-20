using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Myya.Api.DTOs.Public;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/webhooks")]
[Authorize]
public sealed class WebhookController : ControllerBase
{
    private readonly IWebhookService _webhookService;

    public WebhookController(IWebhookService webhookService)
    {
        _webhookService = webhookService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] WebhookSubscriptionRequestDTO request, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirst("sub")?.Value ?? throw new InvalidOperationException("Missing user identity."));
        var subscription = await _webhookService.CreateSubscriptionAsync(userId, request.Name, request.Url, request.EventType, request.Secret, request.ProjectId, cancellationToken);
        return Ok(subscription);
    }
}
