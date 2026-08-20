namespace Myya.Api.DTOs.Ai;

public sealed class ChatResponseDTO
{
    public string Reply { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? Endpoint { get; set; }
    public bool Success { get; set; }
}
