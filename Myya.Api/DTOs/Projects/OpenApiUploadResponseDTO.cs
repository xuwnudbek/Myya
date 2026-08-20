namespace Myya.Api.DTOs.Projects;

public sealed class OpenApiUploadResponseDTO
{
    public Guid ProjectId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string StoredPath { get; init; } = string.Empty;
    public string? BaseUrl { get; init; }
    public IReadOnlyList<OpenApiEndpointDTO> Endpoints { get; init; } = Array.Empty<OpenApiEndpointDTO>();
}

public sealed class OpenApiEndpointDTO
{
    public string Path { get; init; } = string.Empty;
    public string Method { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string OperationId { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
