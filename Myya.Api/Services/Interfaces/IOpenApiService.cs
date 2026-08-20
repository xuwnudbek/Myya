using Myya.Api.Models;

namespace Myya.Api.Services.Interfaces;

public interface IOpenApiService
{
    Task<IReadOnlyList<OpenApiEndpointDescriptor>> LoadEndpointsAsync(Project project, CancellationToken cancellationToken = default);
}

public sealed class OpenApiEndpointDescriptor
{
    public string Path { get; init; } = string.Empty;
    public string Method { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string OperationId { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
