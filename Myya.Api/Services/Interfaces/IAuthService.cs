using Myya.Api.DTOs.Auth;

namespace Myya.Api.Services.Interfaces;

public interface IAuthService
{
    Task RegisterAsync(RegisterDTO request);
    Task<AuthResponseDTO> LoginAsync(LoginDTO request);
    Task VerifyEmailAsync(string email, string code);
    Task<AuthResponseDTO> RefreshTokenAsync(RefreshTokenRequestDTO request);
    Task LogoutAsync(string refreshToken);
    Task AddApiTokenAsync(Guid userId, AddApiTokenDTO request);
}
