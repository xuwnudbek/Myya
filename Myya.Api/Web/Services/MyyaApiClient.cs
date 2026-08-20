using System.Net.Http.Headers;
using System.Net.Http.Json;
using Myya.Api.DTOs.Ai;
using Myya.Api.DTOs.Auth;
using Myya.Api.DTOs.Projects;
using Myya.Api.DTOs.Public;

namespace Myya.Api.Web.Services;

public sealed class MyyaApiClient(HttpClient httpClient, BrowserAuthState authState)
{
    // ─── Auth ────────────────────────────────────────────────────────────────
    public async Task RegisterAsync(RegisterDTO request) =>
        await SendAsync(HttpMethod.Post, "api/auth/register", request);

    public async Task VerifyEmailAsync(VerifyEmailDTO request) =>
        await SendAsync(HttpMethod.Post, "api/auth/verify-email", request);

    public async Task<AuthResponseDTO> LoginAsync(LoginDTO request) =>
        await SendAsync<AuthResponseDTO>(HttpMethod.Post, "api/auth/login", request);

    // ─── Projects ────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<ProjectResponseDTO>> GetProjectsAsync() =>
        await SendAsync<IReadOnlyList<ProjectResponseDTO>>(HttpMethod.Get, "api/projects");

    public async Task<ProjectResponseDTO> GetProjectAsync(Guid projectId) =>
        await SendAsync<ProjectResponseDTO>(HttpMethod.Get, $"api/projects/{projectId}");

    public async Task<ProjectResponseDTO> CreateProjectAsync(CreateProjectDTO request) =>
        await SendAsync<ProjectResponseDTO>(HttpMethod.Post, "api/projects", request);

    public async Task<ProjectResponseDTO> UpdateProjectAsync(Guid projectId, UpdateProjectDTO request) =>
        await SendAsync<ProjectResponseDTO>(HttpMethod.Put, $"api/projects/{projectId}", request);

    public async Task DeleteProjectAsync(Guid projectId) =>
        await SendAsync(HttpMethod.Delete, $"api/projects/{projectId}");

    public async Task<IReadOnlyList<OpenApiEndpointDTO>> GetProjectEndpointsAsync(Guid projectId) =>
        await SendAsync<IReadOnlyList<OpenApiEndpointDTO>>(HttpMethod.Get, $"api/projects/{projectId}/endpoints");

    // ─── OpenAPI ─────────────────────────────────────────────────────────────
    public async Task<OpenApiUploadResponseDTO> UploadOpenApiAsync(Guid projectId, Stream fileStream, string fileName, string? baseUrl, string? rules)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"api/projects/{projectId}/openapi");
        AddAuthHeader(request);

        var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetContentType(fileName));
        content.Add(fileContent, "file", fileName);
        if (!string.IsNullOrWhiteSpace(baseUrl))   content.Add(new StringContent(baseUrl), "baseUrl");
        if (!string.IsNullOrWhiteSpace(rules))     content.Add(new StringContent(rules), "rules");
        request.Content = content;

        using var response = await httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<OpenApiUploadResponseDTO>()
            ?? throw new InvalidOperationException("Server returned an empty response.");
    }

    // ─── Chat ─────────────────────────────────────────────────────────────────
    public async Task<ChatResponseDTO> SendChatAsync(ChatRequestDTO request) =>
        await SendAsync<ChatResponseDTO>(HttpMethod.Post, "api/chat", request);

    // ─── Developer API Keys ───────────────────────────────────────────────────
    public async Task<DeveloperApiKeyResponseDTO> CreateApiKeyAsync(CreateDeveloperApiKeyRequestDTO request) =>
        await SendAsync<DeveloperApiKeyResponseDTO>(HttpMethod.Post, "api/developer/keys", request);

    // ─── Webhooks ─────────────────────────────────────────────────────────────
    public async Task<WebhookResponseDTO> CreateWebhookAsync(WebhookSubscriptionRequestDTO request) =>
        await SendAsync<WebhookResponseDTO>(HttpMethod.Post, "api/webhooks", request);

    // ─── Internal helpers ─────────────────────────────────────────────────────
    private async Task SendAsync<TRequest>(HttpMethod method, string path, TRequest body) where TRequest : class
    {
        using var response = await SendRequestAsync(method, path, body);
        await EnsureSuccessAsync(response);
    }

    private async Task SendAsync(HttpMethod method, string path)
    {
        using var response = await SendRequestAsync<object?>(method, path, null);
        await EnsureSuccessAsync(response);
    }

    private async Task<TResponse> SendAsync<TResponse>(HttpMethod method, string path)
    {
        using var response = await SendRequestAsync<object?>(method, path, null);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<TResponse>()
            ?? throw new InvalidOperationException("Server returned an empty response.");
    }

    private async Task<TResponse> SendAsync<TResponse>(HttpMethod method, string path, object body)
    {
        using var response = await SendRequestAsync(method, path, body);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<TResponse>()
            ?? throw new InvalidOperationException("Server returned an empty response.");
    }

    private async Task<HttpResponseMessage> SendRequestAsync<TRequest>(HttpMethod method, string path, TRequest? body)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        AddAuthHeader(request);
        return await httpClient.SendAsync(request);
    }

    private void AddAuthHeader(HttpRequestMessage request)
    {
        if (authState.IsAuthenticated)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authState.AccessToken);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var error = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
            ? $"Request failed with status {(int)response.StatusCode}."
            : error);
    }

    private static string GetContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".json" => "application/json",
            ".yaml" or ".yml" => "application/yaml",
            _ => "application/octet-stream"
        };
    }
}
