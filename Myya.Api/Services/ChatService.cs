using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Myya.Api.Configurations;
using Myya.Api.Data;
using Myya.Api.DTOs.Ai;
using Myya.Api.Models;
using Myya.Api.Models.Ai;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class ChatService : IChatService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEncryptionService _encryptionService;
    private readonly IOpenApiService _openApiService;
    private readonly ICacheService _cacheService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AiSettings _aiSettings;
    private readonly RedisSettings _redisSettings;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        ApplicationDbContext dbContext,
        IEncryptionService encryptionService,
        IOpenApiService openApiService,
        ICacheService cacheService,
        IHttpClientFactory httpClientFactory,
        IOptions<AiSettings> aiOptions,
        IOptions<RedisSettings> redisOptions,
        ILogger<ChatService> logger)
    {
        _dbContext = dbContext;
        _encryptionService = encryptionService;
        _openApiService = openApiService;
        _cacheService = cacheService;
        _httpClientFactory = httpClientFactory;
        _aiSettings = aiOptions.Value;
        _redisSettings = redisOptions.Value;
        _logger = logger;
    }

    public async Task<ChatResponseDTO> AskAsync(Guid userId, ChatRequestDTO request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            return new ChatResponseDTO { Reply = "Message is required.", Success = false };
        }

        try
        {
            var project = await ResolveProjectAsync(userId, request.ProjectId, cancellationToken);
            var session = await GetOrCreateSessionAsync(userId, project?.Id, request.Message, cancellationToken);
            var history = session.Messages.OrderBy(m => m.CreatedAt).ToList();

            var endpoints = project is null
                ? Array.Empty<OpenApiEndpointDescriptor>()
                : await _openApiService.LoadEndpointsAsync(project, cancellationToken);

            var msgLower = request.Message.Trim().ToLowerInvariant();

            // 1. Salomlashish (Greetings)
            if (IsGreeting(msgLower))
            {
                var greetingPrompt = $"Foydalanuvchi sizga salom berdi: '{request.Message}'.\n" +
                                     $"Unga o'zbek tilida samimiy va qisqa salom bering va '{project?.Name ?? "API"}' loyihasining AI assistenti ekanligingizni aytib, yordam berishga tayyorligingizni bildiring.";

                var aiGreeting = await CallAiModelAsync(greetingPrompt, cancellationToken);
                var replyGreeting = !string.IsNullOrWhiteSpace(aiGreeting)
                    ? aiGreeting
                    : $"Assalomu alaykum! Men Myya AI assistentiman. '{project?.Name ?? "Loyihangiz"}' API si bo'yicha qanday yordam bera olaman?";

                await SaveMessageAsync(session.Id, "assistant", replyGreeting, cancellationToken);
                return new ChatResponseDTO
                {
                    Reply = replyGreeting,
                    Source = project?.Name,
                    Success = true
                };
            }

            // 2. OpenAPI schema tekshiruvi (Schema hali yuklanmagan bo'lsa)
            if (endpoints.Count == 0)
            {
                var noSchemaReply = project is null
                    ? "Hali hech qanday loyiha yaratilmagan. Avval loyiha yarating va unga OpenAPI schema yuklang."
                    : $"'{project.Name}' loyihasi uchun OpenAPI schema yuklanmagan. Loyiha sahifasidagi 'OpenAPI Schema' bo'limiga o'tib .yaml/.json fayl yuklang.";
                await SaveMessageAsync(session.Id, "assistant", noSchemaReply, cancellationToken);
                return new ChatResponseDTO
                {
                    Reply = noSchemaReply,
                    Source = project?.Name,
                    Success = true
                };
            }

            // 3. Endpointlar soni va ro'yxati haqida savollar ("nechta endpoint", "ro'yxat", "list")
            if (IsEndpointListQuestion(msgLower))
            {
                var prompt = $"Foydalanuvchi savoli: '{request.Message}'.\nLoyihada {endpoints.Count} ta endpoint bor:\n" +
                             string.Join("\n", endpoints.Select(e => $"{e.Method} {e.Path} - {e.Summary}")) +
                             "\nFoydalanuvchiga loyihadagi endpointlar haqida o'zbek tilida aniq va chiroyli javob bering.";

                var aiDirectReply = await CallAiModelAsync(prompt, cancellationToken);

                var replyText = !string.IsNullOrWhiteSpace(aiDirectReply)
                    ? aiDirectReply
                    : $"Loyihangizda jami **{endpoints.Count} ta** API endpoint aniqlangan:\n\n" +
                      string.Join("\n", endpoints.Select(e => $"• **{e.Method}** `{e.Path}` {(string.IsNullOrWhiteSpace(e.Summary) ? "" : "- " + e.Summary)}"));

                await SaveMessageAsync(session.Id, "assistant", replyText, cancellationToken);
                return new ChatResponseDTO
                {
                    Reply = replyText,
                    Source = project?.Name,
                    Success = true
                };
            }

            // 4. Aniq endpointni aniqlash va tushuntirish berish
            var selectedEndpoint = await SelectEndpointAsync(request.Message, endpoints, history, cancellationToken);

            if (selectedEndpoint is null)
            {
                var fallbackText = $"Loyiha bo'yicha jami {endpoints.Count} ta endpoint mavjud. Lekin savolingizga mos aniq endpoint topilmadi. Savolingizni aniqroq bering.";
                await SaveMessageAsync(session.Id, "assistant", fallbackText, cancellationToken);
                return new ChatResponseDTO { Reply = fallbackText, Source = project?.Name, Success = true };
            }

            var baseUrlStr = string.IsNullOrWhiteSpace(project?.BaseUrl) ? "https://kitchen.zenko.uz" : project.BaseUrl.TrimEnd('/');
            var fullUrl = $"{baseUrlStr}{(selectedEndpoint.Path.StartsWith('/') ? selectedEndpoint.Path : "/" + selectedEndpoint.Path)}";

            var docPrompt = $"""
                Foydalanuvchi savoli: '{request.Message}'
                Tanlangan API Endpoint: {selectedEndpoint.Method} {selectedEndpoint.Path}
                Tavsif / Summary: {selectedEndpoint.Summary}
                OperationId: {selectedEndpoint.OperationId}
                To'liq URL: {fullUrl}

                Vazifangiz: Usbhu API endpoint bo'yicha foydalanuvchiga o'zbek tilida to'liq, professional va chiroyli hujjatli javob tayyorlang:
                1. Endpoint nima ish qilishini tushuntiring.
                2. HTTP Method va to'liq URL ni ko'rsating.
                3. So'rov yuborish namunasi (Headers va JSON Request Body namunasi).
                4. Qaytadigan javoblar (200 OK, 400 Bad Request) va namunalari.
                """;

            var aiExplanation = await CallAiModelAsync(docPrompt, cancellationToken);

            var finalReply = !string.IsNullOrWhiteSpace(aiExplanation)
                ? aiExplanation
                : $"""
                  ### 📡 Endpoint: **{selectedEndpoint.Method}** `{selectedEndpoint.Path}`

                  **Tavsif:** {selectedEndpoint.Summary}

                  **To'liq URL:** `{fullUrl}`

                  **So'rov yuborish namunasi:**
                  ```http
                  {selectedEndpoint.Method} {selectedEndpoint.Path} HTTP/1.1
                  Host: {new Uri(baseUrlStr).Host}
                  Content-Type: application/json
                  Authorization: Bearer <your_access_token>
                  ```
                  """;

            await SaveMessageAsync(session.Id, "assistant", finalReply, cancellationToken);

            return new ChatResponseDTO
            {
                Reply = finalReply,
                Endpoint = $"{selectedEndpoint.Method} {selectedEndpoint.Path}",
                Source = project?.Name,
                Success = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI Chat so'rovini qayta ishlashda xatolik yuz berdi. UserId: {UserId}, Message: {Message}", userId, request.Message);

            return new ChatResponseDTO
            {
                Reply = $"So'rovni qayta ishlashda xatolik yuz berdi: {ex.Message}",
                Success = false
            };
        }
    }

    private static bool IsGreeting(string msgLower)
    {
        var trimmed = msgLower.Trim();
        return trimmed is "salom" or "hello" or "hi" or "assalomu alaykum" or "assalom alaykum" or "salom alaykum" ||
               trimmed.StartsWith("salom ") ||
               trimmed.StartsWith("assalom");
    }

    private static bool IsEndpointListQuestion(string msgLower)
    {
        return msgLower.Contains("nechta") ||
               msgLower.Contains("birinchi") ||
               msgLower.Contains("ro'yxat") ||
               msgLower.Contains("roʻyxat") ||
               msgLower.Contains("list") ||
               msgLower.Contains("hamma") ||
               msgLower.Contains("barcha") ||
               msgLower.Contains("qanday endpoint") ||
               msgLower.Contains("qaysi endpoint");
    }

    private async Task<Project?> ResolveProjectAsync(Guid userId, Guid? projectId, CancellationToken cancellationToken)
    {
        if (projectId is null)
        {
            return await _dbContext.Projects
                .AsNoTracking()
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return await _dbContext.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OwnerId == userId && p.Id == projectId.Value, cancellationToken);
    }

    private async Task<ChatSession> GetOrCreateSessionAsync(Guid userId, Guid? projectId, string firstMessage, CancellationToken cancellationToken)
    {
        var session = await _dbContext.ChatSessions
            .AsNoTracking()
            .Include(s => s.Messages)
            .Where(s => s.UserId == userId && s.ProjectId == projectId)
            .OrderByDescending(s => s.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (session is not null)
        {
            return session;
        }

        session = new ChatSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProjectId = projectId,
            Title = firstMessage.Length > 40 ? firstMessage[..40] + "..." : firstMessage,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            _dbContext.ChatSessions.Add(session);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ChatSession saqlashda xatolik (bir vaqtda yaratilgan bo'lishi mumkin)");
        }

        return session;
    }

    private async Task SaveMessageAsync(Guid sessionId, string role, string content, CancellationToken cancellationToken)
    {
        try
        {
            var message = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = role,
                Content = content,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.ChatMessages.Add(message);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ChatMessage bazaga saqlashda xatolik yuz berdi. SessionId: {SessionId}", sessionId);
        }
    }

    private async Task<OpenApiEndpointDescriptor?> SelectEndpointAsync(string message, IReadOnlyList<OpenApiEndpointDescriptor> endpoints, IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken)
    {
        if (endpoints.Count == 0)
        {
            return null;
        }

        var prompt = $"Select the best single endpoint for this request: '{message}'.\n" +
                     $"Available endpoints:\n{string.Join("\n", endpoints.Select(e => $"{e.Method} {e.Path} - {e.Summary}"))}\n" +
                     $"Respond ONLY with the METHOD and PATH in the format: METHOD /path (e.g. GET /api/users).";

        var aiReply = await CallAiModelAsync(prompt, cancellationToken);

        if (!string.IsNullOrWhiteSpace(aiReply))
        {
            var endpointLine = aiReply.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (endpointLine is not null)
            {
                var parts = endpointLine.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    var method = parts[0].Trim().ToUpperInvariant();
                    var path = parts[1].Trim();
                    var matched = endpoints.FirstOrDefault(e => e.Method == method && e.Path == path);
                    if (matched is not null) return matched;
                }
            }
        }

        // Keyword fallback
        var msgLower = message.ToLowerInvariant();
        var words = msgLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return endpoints.FirstOrDefault(e =>
            words.Any(w => w.Length > 2 && (e.Path.ToLowerInvariant().Contains(w) || e.Summary.ToLowerInvariant().Contains(w))))
            ?? endpoints.FirstOrDefault();
    }

    private async Task<string?> CallAiModelAsync(string prompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_aiSettings.ApiKey))
        {
            _logger.LogWarning("Ai:ApiKey sozlamalarda ko'rsatilmadi");
            return "⚠️ `appsettings.Development.json` faylida `Ai:ApiKey` ko'rsatilmadi. Iltimos, Gemini API key kiriting.";
        }

        try
        {
            var isGemini = _aiSettings.BaseUrl.Contains("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase) ||
                           _aiSettings.Model.Contains("gemini", StringComparison.OrdinalIgnoreCase);

            if (isGemini)
            {
                var baseUrl = string.IsNullOrWhiteSpace(_aiSettings.BaseUrl)
                    ? "https://generativelanguage.googleapis.com/v1beta"
                    : _aiSettings.BaseUrl.TrimEnd('/');

                var primaryModel = string.IsNullOrWhiteSpace(_aiSettings.Model) ? "gemini-1.5-flash" : _aiSettings.Model;
                var candidateModels = new[] { primaryModel, "gemini-1.5-flash-8b", "gemini-1.5-flash", "gemini-2.0-flash-exp", "gemini-2.0-flash", "gemini-1.5-pro" }
                    .Distinct()
                    .ToArray();

                string lastError = "";

                foreach (var model in candidateModels)
                {
                    var url = $"{baseUrl}/models/{model}:generateContent?key={_aiSettings.ApiKey.Trim()}";

                    var geminiPayload = new
                    {
                        contents = new[]
                        {
                            new
                            {
                                parts = new[]
                                {
                                    new { text = $"{_aiSettings.SystemPrompt}\n\n{prompt}" }
                                }
                            }
                        }
                    };

                    using var client = _httpClientFactory.CreateClient("ExternalApi");
                    var reqMessage = new HttpRequestMessage(HttpMethod.Post, url);
                    reqMessage.Headers.Add("x-goog-api-key", _aiSettings.ApiKey.Trim());
                    reqMessage.Content = new StringContent(JsonSerializer.Serialize(geminiPayload), Encoding.UTF8, "application/json");

                    using var response = await client.SendAsync(reqMessage, cancellationToken);
                    var json = await response.Content.ReadAsStringAsync(cancellationToken);

                    if (response.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(json);
                        return doc.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text")
                            .GetString();
                    }

                    try
                    {
                        using var errDoc = JsonDocument.Parse(json);
                        if (errDoc.RootElement.TryGetProperty("error", out var err) && err.TryGetProperty("message", out var msg))
                        {
                            lastError = msg.GetString() ?? "";
                            _logger.LogError("Gemini AI API Xatosi (Model: {Model}): {Error}", model, lastError);
                            if (lastError.Contains("not found", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                        }
                    }
                    catch (Exception jsonEx)
                    {
                        _logger.LogError(jsonEx, "Gemini AI response JSON parse qilishda xato. Status: {StatusCode}", response.StatusCode);
                    }

                    return $"⚠️ **Gemini AI Xatosi ({model}):** {lastError}";
                }

                _logger.LogError("Barcha Gemini modellar so'rovi muvaffaqiyatsiz tugadi. Oxirgi xato: {LastError}", lastError);
                return $"⚠️ **Gemini AI Xatosi:** {lastError}";
            }
            else
            {
                var payload = new
                {
                    model = _aiSettings.Model,
                    messages = new[]
                    {
                        new { role = "system", content = _aiSettings.SystemPrompt },
                        new { role = "user", content = prompt }
                    },
                    temperature = 0.1
                };

                using var client = _httpClientFactory.CreateClient("OpenAi");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _aiSettings.ApiKey);

                using var response = await client.PostAsync("/chat/completions", new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"), cancellationToken);
                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("OpenAI HTTP Xatosi: {StatusCode} {ReasonPhrase}", response.StatusCode, response.ReasonPhrase);
                    return $"⚠️ **OpenAI HTTP Xatosi:** {(int)response.StatusCode} {response.ReasonPhrase}";
                }

                using var doc = JsonDocument.Parse(json);
                return doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CallAiModelAsync bajarilishida kutilmagan xatolik yuz berdi");
            return $"⚠️ **AI Ulanish Xatosi:** {ex.Message}";
        }
    }
}
