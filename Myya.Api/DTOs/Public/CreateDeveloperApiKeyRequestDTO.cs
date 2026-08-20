namespace Myya.Api.DTOs.Public;

public sealed class CreateDeveloperApiKeyRequestDTO
{
    public string Name { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
}
