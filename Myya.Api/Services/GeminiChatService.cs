using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Google;
using Myya.Api.Configurations;
using Myya.Api.Data;
using Myya.Api.DTOs.Ai;
using Myya.Api.Models;
using Myya.Api.Models.Ai;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class GeminiChatService : IGeminiChatService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEncryptionService _encryptionService;
    private readonly IOpenApiService _openApiService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AiSettings _aiSettings;
    private readonly Kernel _kernel;

    public GeminiChatService(
        ApplicationDbContext dbContext,
        IEncryptionService encryptionService,
        IOpenApiService openApiService,
        IHttpClientFactory httpClientFactory,
        IOptions<AiSettings> aiOptions)
    {
        _dbContext = dbContext;
        _encryptionService = encryptionService;
        _openApiService = openApiService;
        _httpClientFactory = httpClientFactory;
        _aiSettings = aiOptions.Value;

        var builder = Kernel.CreateBuilder();
        builder.AddGoogleAIGeminiChatCompletion(
            modelId: _aiSettings.Model,
            apiKey: _aiSettings.ApiKey,
            apiVersion: GoogleAIVersion.V1,
            serviceId: "gemini",
            httpClient: new HttpClient());

        _kernel = builder.Build();
    }

    public async Task<ChatResponseDTO> AskAsync(Guid userId, ChatRequestDTO request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return new ChatResponseDTO { Reply = "A message is required.", Success = false };
        }

        try
        {
            var project = await ResolveProjectAsync(userId, request.ProjectId, cancellationToken);
            var session = await GetOrCreateSessionAsync(userId, project?.Id, request.Message, cancellationToken);
            var history = session.Messages.OrderBy(m => m.CreatedAt).ToList();
            var endpoints = project is null
                ? Array.Empty<OpenApiEndpointDescriptor>()
                : await _openApiService.LoadEndpointsAsync(project, cancellationToken);

            var selectedEndpoint = await SelectEndpointAsync(request.Message, endpoints, history, cancellationToken);
            if (selectedEndpoint is null)
            {
                await SaveMessageAsync(session, "assistant", "I could not find a suitable API endpoint for that request.", cancellationToken);
                return new ChatResponseDTO { Reply = "I could not find a suitable API endpoint for that request.", Success = false };
            }

            var responsePayload = await ExecuteExternalApiAsync(project!, selectedEndpoint, request.Message, cancellationToken);
            var reply = await SummarizeAsync(request.Message, responsePayload, history, cancellationToken);
            await SaveMessageAsync(session, "assistant", reply, cancellationToken);

            return new ChatResponseDTO { Reply = reply, Endpoint = $"{selectedEndpoint.Method} {selectedEndpoint.Path}", Source = project?.Name, Success = true };
        }
        catch (Exception ex)
        {
            return new ChatResponseDTO { Reply = $"I hit an issue while processing your request: {ex.Message}", Success = false };
        }
    }

    private async Task<Project?> ResolveProjectAsync(Guid userId, Guid? projectId, CancellationToken cancellationToken)
    {
        if (projectId is null)
        {
            return await _dbContext.Projects.AsNoTracking().Where(p => p.OwnerId == userId).OrderBy(p => p.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        }

        return await _dbContext.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId.Value, cancellationToken);
    }

    private async Task<ChatSession> GetOrCreateSessionAsync(Guid userId, Guid? projectId, string firstMessage, CancellationToken cancellationToken)
    {
        var session = await _dbContext.ChatSessions.Include(s => s.Messages).Where(s => s.UserId == userId && s.ProjectId == projectId).OrderByDescending(s => s.UpdatedAt).FirstOrDefaultAsync(cancellationToken);
        if (session is not null)
        {
            return session;
        }

        session = new ChatSession { UserId = userId, ProjectId = projectId, Title = firstMessage.Length > 40 ? firstMessage[..40] : firstMessage };
        _dbContext.ChatSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return session;
    }

    private async Task SaveMessageAsync(ChatSession session, string role, string content, CancellationToken cancellationToken)
    {
        session.Messages.Add(new ChatMessage { SessionId = session.Id, Role = role, Content = content });
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<OpenApiEndpointDescriptor?> SelectEndpointAsync(string message, IReadOnlyList<OpenApiEndpointDescriptor> endpoints, IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken)
    {
        if (endpoints.Count == 0)
        {
            return null;
        }

        var historyText = string.Join(Environment.NewLine, history.Select(h => $"{h.Role}: {h.Content}"));
        var prompt = $"""
You are Myya AI using Gemini. Select the single best endpoint for this user request.
User request: {message}
Conversation history:
{historyText}
Available endpoints:
{string.Join(Environment.NewLine, endpoints.Select(e => $"{e.Method} {e.Path} - {e.Summary}"))}
Return only one line in the format: METHOD PATH
""";

        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(prompt);

        var result = await chatService.GetChatMessageContentsAsync(
            chatHistory,
            new GeminiPromptExecutionSettings { Temperature = 0.1 },
            _kernel,
            cancellationToken);

        var content = result.FirstOrDefault()?.Content ?? string.Empty;
        var endpointLine = content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (endpointLine is null)
        {
            return null;
        }

        var parts = endpointLine.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return null;
        }

        var method = parts[0].Trim().ToUpperInvariant();
        var path = parts[1].Trim();
        return endpoints.FirstOrDefault(e => e.Method == method && e.Path == path);
    }

    private async Task<string> ExecuteExternalApiAsync(Project project, OpenApiEndpointDescriptor endpoint, string userMessage, CancellationToken cancellationToken)
    {
        var apiToken = await _dbContext.ApiTokens.AsNoTracking().Where(t => t.UserId == project.OwnerId).OrderBy(t => t.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        var tokenValue = apiToken is not null ? _encryptionService.Decrypt(apiToken.Token) : null;
        var baseUrl = string.IsNullOrWhiteSpace(project.BaseUrl) ? "https://api.example.com" : project.BaseUrl;
        var path = endpoint.Path.StartsWith('/') ? endpoint.Path : "/" + endpoint.Path;
        var url = baseUrl.TrimEnd('/') + path;

        try
        {
            using var client = _httpClientFactory.CreateClient("ExternalApi");
            client.Timeout = TimeSpan.FromSeconds(5);
            if (!string.IsNullOrWhiteSpace(tokenValue))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenValue);
            }
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), url);
            request.Headers.Add("X-User-Message", userMessage);

            using var response = await client.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return content;
            }

            return $"Endpoint aniqlandi: [{endpoint.Method} {path}]. Tashqi server ({baseUrl}) javobi: {(int)response.StatusCode} {response.ReasonPhrase}.";
        }
        catch (Exception ex)
        {
            return $"Endpoint aniqlandi: [{endpoint.Method} {path}]. Tashqi server ({baseUrl}) ga ulanishda xato: {ex.Message}";
        }
    }

    private async Task<string> SummarizeAsync(string userMessage, string payload, IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken)
    {
        var historyText = string.Join(Environment.NewLine, history.Select(h => $"{h.Role}: {h.Content}"));
        var prompt = $"""
You are Myya AI using Gemini. Convert the JSON response into a short human-friendly answer.
User request: {userMessage}
Conversation history:
{historyText}
API response JSON:
{payload}
Return only the final answer text.
""";

        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(prompt);

        var result = await chatService.GetChatMessageContentsAsync(
            chatHistory,
            new GeminiPromptExecutionSettings { Temperature = 0.1 },
            _kernel,
            cancellationToken);

        return result.FirstOrDefault()?.Content ?? "I could not summarize the response.";
    }
}
