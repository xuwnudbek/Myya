using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/admin/monitoring")]
[Authorize]
public sealed class MonitoringController : ControllerBase
{
    private readonly IApiMonitoringService _monitoringService;

    public MonitoringController(IApiMonitoringService monitoringService)
    {
        _monitoringService = monitoringService;
    }

    [HttpGet]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var count = await _monitoringService.GetCountAsync("/api/public/chat", HttpMethods.Post, cancellationToken);
        return Ok(new { publicChatCalls = count });
    }
}
