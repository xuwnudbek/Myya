using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class AddApiTokenDTO
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = null!;

    [Required]
    public string Token { get; set; } = null!;

    public DateTime? ExpiresAt { get; set; }
}
