using Myya.Api.Models;

namespace Myya.Api.Services.Interfaces;

public interface IDeveloperApiKeyService
{
    Task<DeveloperApiKey> CreateAsync(Guid userId, string name, DateTime? expiresAt, CancellationToken cancellationToken = default);
    Task<DeveloperApiKey?> ValidateAsync(string? rawKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeveloperApiKey>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
}
