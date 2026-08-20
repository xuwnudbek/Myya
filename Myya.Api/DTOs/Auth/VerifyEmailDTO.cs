using System.ComponentModel.DataAnnotations;

namespace Myya.Api.DTOs.Auth;

public sealed class VerifyEmailDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = null!;
}
