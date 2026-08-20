namespace Myya.Api.Configurations;

public sealed class AiSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4o";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string SystemPrompt { get; set; } = "You are Myya AI, a helpful assistant that selects the best API endpoint for the user's request and returns structured JSON.";
}
