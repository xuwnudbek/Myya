using System.ComponentModel.DataAnnotations;

namespace Myya.Api.Models;

public sealed class ApiUsageMetric
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Endpoint { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Method { get; set; } = string.Empty;

    public int Count { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
}
