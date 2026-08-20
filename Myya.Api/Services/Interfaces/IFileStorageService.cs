namespace Myya.Api.Services.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default);
}
