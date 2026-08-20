namespace Myya.Api.DTOs.Projects;

public sealed class UpdateProjectDTO
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? BaseUrl { get; set; }
    public string? Rules { get; set; }
}
