using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Myya.Api.Data;
using Myya.Api.DTOs.Projects;
using Myya.Api.Models;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly IOpenApiService _openApiService;

    public ProjectService(ApplicationDbContext dbContext, IFileStorageService fileStorageService, IOpenApiService openApiService)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _openApiService = openApiService;
    }

    public async Task<IReadOnlyList<ProjectResponseDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var projects = await _dbContext.Projects
            .Where(p => p.OwnerId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectResponseDTO
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                BaseUrl = p.BaseUrl,
                Rules = p.Rules,
                OpenApiFilePath = p.OpenApiFilePath,
                OpenApiFileName = p.OpenApiFileName,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return projects;
    }

    public async Task<ProjectResponseDTO?> GetByIdAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Where(p => p.OwnerId == userId && p.Id == projectId)
            .Select(p => new ProjectResponseDTO
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                BaseUrl = p.BaseUrl,
                Rules = p.Rules,
                OpenApiFilePath = p.OpenApiFilePath,
                OpenApiFileName = p.OpenApiFileName,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return project;
    }

    public async Task<ProjectResponseDTO> CreateAsync(Guid userId, CreateProjectDTO request, CancellationToken cancellationToken = default)
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            BaseUrl = request.BaseUrl?.Trim(),
            Rules = request.Rules?.Trim(),
            OwnerId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _dbContext.Projects.AddAsync(project, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProjectResponseDTO
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            BaseUrl = project.BaseUrl,
            Rules = project.Rules,
            OpenApiFilePath = project.OpenApiFilePath,
            OpenApiFileName = project.OpenApiFileName,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }

    public async Task<ProjectResponseDTO?> UpdateAsync(Guid userId, Guid projectId, UpdateProjectDTO request, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects.FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId, cancellationToken);
        if (project is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(request.Name)) project.Name = request.Name.Trim();
        if (request.Description is not null) project.Description = request.Description.Trim();
        if (request.BaseUrl is not null) project.BaseUrl = request.BaseUrl.Trim();
        if (request.Rules is not null) project.Rules = request.Rules.Trim();

        project.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProjectResponseDTO
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            BaseUrl = project.BaseUrl,
            Rules = project.Rules,
            OpenApiFilePath = project.OpenApiFilePath,
            OpenApiFileName = project.OpenApiFileName,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt
        };
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects.FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId, cancellationToken);
        if (project is null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(project.OpenApiFilePath))
        {
            await _fileStorageService.DeleteAsync(project.OpenApiFilePath, cancellationToken);
        }

        _dbContext.Projects.Remove(project);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<OpenApiUploadResponseDTO> UploadOpenApiAsync(Guid userId, Guid projectId, IFormFile file, string? baseUrl, string? rules, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new InvalidOperationException("An OpenAPI JSON file is required.");
        }

        var project = await _dbContext.Projects.FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId, cancellationToken);
        if (project is null)
        {
            throw new KeyNotFoundException("Project not found.");
        }

        if (!file.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only .json files are supported.");
        }

        await using var stream = file.OpenReadStream();
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync(cancellationToken);

        try
        {
            JsonDocument.Parse(content);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("The uploaded file is not valid JSON.");
        }

        using var jsonDocument = JsonDocument.Parse(content);
        var root = jsonDocument.RootElement;
        if (!root.TryGetProperty("openapi", out var openApiVersionElement) || openApiVersionElement.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException("The uploaded file is not a valid OpenAPI document.");
        }

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            project.BaseUrl = baseUrl.Trim();
        }

        if (!string.IsNullOrWhiteSpace(rules))
        {
            project.Rules = rules.Trim();
        }

        if (!string.IsNullOrWhiteSpace(project.OpenApiFilePath))
        {
            await _fileStorageService.DeleteAsync(project.OpenApiFilePath, cancellationToken);
        }

        var storedPath = await _fileStorageService.SaveAsync(file.FileName, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)), cancellationToken);
        project.OpenApiFilePath = storedPath;
        project.OpenApiFileName = file.FileName;
        project.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var endpoints = ExtractEndpoints(root);

        return new OpenApiUploadResponseDTO
        {
            ProjectId = project.Id,
            FileName = file.FileName,
            StoredPath = storedPath,
            BaseUrl = project.BaseUrl,
            Endpoints = endpoints
        };
    }

    public async Task<IReadOnlyList<OpenApiEndpointDTO>> GetEndpointsAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects.FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId, cancellationToken);
        if (project is null || string.IsNullOrWhiteSpace(project.OpenApiFilePath))
        {
            return Array.Empty<OpenApiEndpointDTO>();
        }

        var descriptors = await _openApiService.LoadEndpointsAsync(project, cancellationToken);
        return descriptors.Select(d => new OpenApiEndpointDTO
        {
            Path = d.Path,
            Method = d.Method,
            Summary = d.Summary,
            OperationId = d.OperationId,
            Description = d.Description
        }).ToList();
    }

    private static IReadOnlyList<OpenApiEndpointDTO> ExtractEndpoints(JsonElement document)
    {
        var endpoints = new List<OpenApiEndpointDTO>();

        if (!document.TryGetProperty("paths", out var pathsElement) || pathsElement.ValueKind != JsonValueKind.Object)
        {
            return endpoints;
        }

        foreach (var pathProperty in pathsElement.EnumerateObject())
        {
            if (pathProperty.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            foreach (var operationProperty in pathProperty.Value.EnumerateObject())
            {
                var method = operationProperty.Name.ToLowerInvariant();
                if (method is not "get" and not "post" and not "put" and not "delete" and not "patch" and not "options" and not "head")
                {
                    continue;
                }

                var operation = operationProperty.Value;
                endpoints.Add(new OpenApiEndpointDTO
                {
                    Path = pathProperty.Name,
                    Method = method.ToUpperInvariant(),
                    Summary = GetStringProperty(operation, "summary"),
                    OperationId = GetStringProperty(operation, "operationId"),
                    Description = GetStringProperty(operation, "description")
                });
            }
        }

        return endpoints;
    }

    private static string GetStringProperty(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString() ?? string.Empty
            : string.Empty;
    }
}
