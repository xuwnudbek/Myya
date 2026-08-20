namespace Myya.Api.DTOs.Projects;

public sealed class CreateProjectDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? BaseUrl { get; set; }
    public string? Rules { get; set; }
}
