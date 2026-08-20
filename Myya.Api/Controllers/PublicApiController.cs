using Microsoft.AspNetCore.Mvc;
using Myya.Api.DTOs.Ai;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/public")]
public sealed class PublicApiController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly IApiMonitoringService _monitoringService;

    public PublicApiController(IChatService chatService, IApiMonitoringService monitoringService)
    {
        _chatService = chatService;
        _monitoringService = monitoringService;
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequestDTO request, CancellationToken cancellationToken)
    {
        await _monitoringService.RecordAsync("/api/public/chat", HttpMethods.Post, cancellationToken);
        var userId = Guid.Parse(User.FindFirst("sub")?.Value ?? Guid.NewGuid().ToString());
        var response = await _chatService.AskAsync(userId, request, cancellationToken);
        return Ok(response);
    }
}
