using Myya.Api.DTOs.Ai;

namespace Myya.Api.Services.Interfaces;

public interface IChatService
{
    Task<ChatResponseDTO> AskAsync(Guid userId, ChatRequestDTO request, CancellationToken cancellationToken = default);
}
