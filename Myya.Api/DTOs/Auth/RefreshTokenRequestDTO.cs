using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class RefreshTokenRequestDTO
{
    [Required]
    public string RefreshToken { get; set; } = null!;
}
