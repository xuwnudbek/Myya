using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class LoginDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string Password { get; set; } = null!;
}
