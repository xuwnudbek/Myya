using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Myya.Api.Data;
using Myya.Api.Models;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class DeveloperApiKeyService : IDeveloperApiKeyService
{
    private readonly ApplicationDbContext _dbContext;

    public DeveloperApiKeyService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DeveloperApiKey> CreateAsync(Guid userId, string name, DateTime? expiresAt, CancellationToken cancellationToken = default)
    {
        var key = GenerateKey();
        var keyHash = HashKey(key);
        var prefix = key[..8];

        var entity = new DeveloperApiKey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = name,
            KeyHash = keyHash,
            KeyPrefix = prefix,
            ExpiresAt = expiresAt,
            IsActive = true
        };

        _dbContext.DeveloperApiKeys.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        entity.KeyHash = string.Empty;
        return entity;
    }

    public async Task<DeveloperApiKey?> ValidateAsync(string? rawKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return null;
        }

        var keyHash = HashKey(rawKey);
        var entity = await _dbContext.DeveloperApiKeys
            .FirstOrDefaultAsync(k => k.KeyHash == keyHash && k.IsActive && (k.ExpiresAt == null || k.ExpiresAt > DateTime.UtcNow), cancellationToken);

        if (entity is null)
        {
            return null;
        }

        entity.LastUsedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<IReadOnlyList<DeveloperApiKey>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.DeveloperApiKeys
            .Where(k => k.UserId == userId)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    private static string GenerateKey()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        return "myya_" + Convert.ToHexString(randomBytes);
    }

    private static string HashKey(string key)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }
}
