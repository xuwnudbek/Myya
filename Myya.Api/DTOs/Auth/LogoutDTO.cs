using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class LogoutDTO
{
    [Required]
    public string RefreshToken { get; set; } = null!;
}
