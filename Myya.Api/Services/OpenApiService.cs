using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Myya.Api.Models;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class OpenApiService : IOpenApiService
{
    private readonly IWebHostEnvironment _environment;

    public OpenApiService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<IReadOnlyList<OpenApiEndpointDescriptor>> LoadEndpointsAsync(Project project, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(project.OpenApiFilePath))
        {
            return Array.Empty<OpenApiEndpointDescriptor>();
        }

        var relativePath = project.OpenApiFilePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);
        if (!File.Exists(fullPath))
        {
            fullPath = Path.Combine(_environment.ContentRootPath, relativePath);
        }

        if (!File.Exists(fullPath))
        {
            return Array.Empty<OpenApiEndpointDescriptor>();
        }

        await using var stream = File.OpenRead(fullPath);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var endpoints = new List<OpenApiEndpointDescriptor>();

        if (!document.RootElement.TryGetProperty("paths", out var pathsElement) || pathsElement.ValueKind != JsonValueKind.Object)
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
                endpoints.Add(new OpenApiEndpointDescriptor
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
