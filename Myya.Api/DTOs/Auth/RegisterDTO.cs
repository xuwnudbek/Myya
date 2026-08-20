using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class RegisterDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = null!;
}
