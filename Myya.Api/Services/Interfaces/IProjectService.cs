using Myya.Api.DTOs.Projects;
using Microsoft.AspNetCore.Http;

namespace Myya.Api.Services.Interfaces;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponseDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ProjectResponseDTO?> GetByIdAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);
    Task<ProjectResponseDTO> CreateAsync(Guid userId, CreateProjectDTO request, CancellationToken cancellationToken = default);
    Task<ProjectResponseDTO?> UpdateAsync(Guid userId, Guid projectId, UpdateProjectDTO request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);
    Task<OpenApiUploadResponseDTO> UploadOpenApiAsync(Guid userId, Guid projectId, IFormFile file, string? baseUrl, string? rules, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OpenApiEndpointDTO>> GetEndpointsAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);
}
