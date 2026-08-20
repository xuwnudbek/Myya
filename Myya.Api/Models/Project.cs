using System.ComponentModel.DataAnnotations;

namespace Myya.Api.Models;

public sealed class Project
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = null!;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? BaseUrl { get; set; }

    [MaxLength(2000)]
    public string? Rules { get; set; }

    [MaxLength(500)]
    public string? OpenApiFilePath { get; set; }

    [MaxLength(255)]
    public string? OpenApiFileName { get; set; }

    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ApiSchema> ApiSchemas { get; set; } = new List<ApiSchema>();
}
