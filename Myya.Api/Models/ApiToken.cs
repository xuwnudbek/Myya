using System.ComponentModel.DataAnnotations;

namespace Myya.Api.Models;

public sealed class ApiToken
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(512)]
    public string Token { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}
