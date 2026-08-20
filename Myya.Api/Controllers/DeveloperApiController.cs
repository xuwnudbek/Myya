using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Myya.Api.DTOs.Public;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/developer")]
[Authorize]
public sealed class DeveloperApiController : ControllerBase
{
    private readonly IDeveloperApiKeyService _developerApiKeyService;

    public DeveloperApiController(IDeveloperApiKeyService developerApiKeyService)
    {
        _developerApiKeyService = developerApiKeyService;
    }

    [HttpPost("keys")]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateDeveloperApiKeyRequestDTO request, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirst("sub")?.Value ?? throw new InvalidOperationException("Missing user identity."));
        var key = await _developerApiKeyService.CreateAsync(userId, request.Name, request.ExpiresAt, cancellationToken);
        return Ok(new { key = $"{key.KeyPrefix}_REDACTED", createdAt = key.CreatedAt });
    }
}
