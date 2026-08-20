using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Myya.Api.DTOs.Auth;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDTO request)
    {
        await _authService.RegisterAsync(request);
        return Created(string.Empty, new { Message = "Verification code sent to email." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO request)
    {
        var response = await _authService.LoginAsync(request);
        return Ok(response);
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDTO request)
    {
        await _authService.VerifyEmailAsync(request.Email, request.Code);
        return Ok(new { Message = "Email verified successfully." });
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDTO request)
    {
        var response = await _authService.RefreshTokenAsync(request);
        return Ok(response);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutDTO request)
    {
        await _authService.LogoutAsync(request.RefreshToken);
        return Ok(new { Message = "Logged out successfully." });
    }

    [HttpPost("add-api-token")]
    [Authorize]
    public async Task<IActionResult> AddApiToken([FromBody] AddApiTokenDTO request)
    {
        var userId = Guid.Parse(User.FindFirst("sub")?.Value ?? throw new InvalidOperationException("Missing user claim."));
        await _authService.AddApiTokenAsync(userId, request);
        return Ok(new { Message = "API token stored securely." });
    }
}
