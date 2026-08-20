namespace Myya.Api.DTOs.Ai;

public sealed class ChatRequestDTO
{
    public string Message { get; set; } = string.Empty;
    public Guid? ProjectId { get; set; }
}
