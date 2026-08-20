using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using Myya.Api.Configurations;
using Myya.Api.Data;
using Myya.Api.DTOs.Ai;
using Myya.Api.Services;
using Myya.Api.Services.Interfaces;
using Xunit;

namespace Myya.Api.Tests;

public sealed class GeminiChatServiceTests
{
    [Fact]
    public async Task AskAsync_ShouldReturnFailureWhenRequestIsEmpty()
    {
        var service = CreateService();
        var request = new ChatRequestDTO { Message = "" };

        var response = await service.AskAsync(Guid.NewGuid(), request);

        response.Should().NotBeNull();
        response.Success.Should().BeFalse();
    }

    private static GeminiChatService CreateService()
    {
        var dbContext = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var encryptionService = Mock.Of<IEncryptionService>();
        var openApiService = Mock.Of<IOpenApiService>();
        var httpClientFactory = Mock.Of<IHttpClientFactory>();
        var aiOptions = Options.Create(new AiSettings { Model = "gemini-1.5-flash", ApiKey = "test-key", BaseUrl = "https://example.com", SystemPrompt = "test" });

        return new GeminiChatService(
            dbContext,
            encryptionService,
            openApiService,
            httpClientFactory,
            aiOptions);
    }
}
