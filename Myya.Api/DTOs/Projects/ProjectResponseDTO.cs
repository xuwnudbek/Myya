namespace Myya.Api.DTOs.Projects;

public sealed class ProjectResponseDTO
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? BaseUrl { get; init; }
    public string? Rules { get; init; }
    public string? OpenApiFilePath { get; init; }
    public string? OpenApiFileName { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
