using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using Myya.Api.Configurations;
using Myya.Api.Data;
using Myya.Api.Models;
using Myya.Api.Services;
using Myya.Api.Services.Interfaces;
using Xunit;

namespace Myya.Api.Tests;

public sealed class AuthServiceTests
{
    [Fact]
    public void GenerateVerificationCode_ShouldReturnSixDigitCode()
    {
        var service = CreateService();

        var code = service.GetType().GetMethod("GenerateVerificationCode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var result = code!.Invoke(service, null) as string;

        result.Should().NotBeNull();
        result.Should().MatchRegex("^\\d{6}$");
    }

    private static AuthService CreateService()
    {
        var dbContext = CreateDbContext();
        var passwordHasher = new PasswordHasher<User>();
        var emailService = Mock.Of<IEmailService>();
        var encryptionService = Mock.Of<IEncryptionService>();
        var cacheService = Mock.Of<ICacheService>();
        var jwtOptions = Options.Create(new JwtSettings { SecretKey = "test-secret", Issuer = "issuer", Audience = "audience", AccessTokenExpirationMinutes = 15, RefreshTokenExpirationDays = 7 });
        var redisOptions = Options.Create(new RedisSettings { OtpExpirationMinutes = 5 });

        return new AuthService(
            dbContext,
            passwordHasher,
            emailService,
            encryptionService,
            cacheService,
            jwtOptions,
            redisOptions);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
