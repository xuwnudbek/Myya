using System.Text;
using Microsoft.AspNetCore.Hosting;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class FileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly string _rootPath;

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
        _rootPath = Path.Combine(_environment.WebRootPath, "uploads");

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        var safeFileName = Path.GetFileName(fileName);
        var extension = Path.GetExtension(safeFileName);
        if (!string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only .json files are allowed.");
        }

        var uniqueName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_rootPath, uniqueName);

        await using var stream = File.Create(fullPath);
        await content.CopyToAsync(stream, cancellationToken);

        return Path.Combine("uploads", uniqueName).Replace('\\', '/');
    }

    public Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
        {
            return Task.CompletedTask;
        }

        var relativePath = storedPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
