using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Myya.Api.Configurations;
using Myya.Api.Data;
using Myya.Api.DTOs.Auth;
using Myya.Api.Models;
using Myya.Api.Models.Auth;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IEncryptionService _encryptionService;
    private readonly ICacheService _cacheService;
    private readonly JwtSettings _jwtSettings;
    private readonly RedisSettings _redisSettings;

    public AuthService(
        ApplicationDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        IEmailService emailService,
        IEncryptionService encryptionService,
        ICacheService cacheService,
        IOptions<JwtSettings> jwtOptions,
        IOptions<RedisSettings> redisOptions)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _encryptionService = encryptionService;
        _cacheService = cacheService;
        _jwtSettings = jwtOptions.Value;
        _redisSettings = redisOptions.Value;
    }

    public async Task RegisterAsync(RegisterDTO request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await _dbContext.Users.AnyAsync(u => u.Email == normalizedEmail))
        {
            throw new InvalidOperationException("Email is already registered.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = normalizedEmail,
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.HashPassword(null!, request.Password),
            IsEmailVerified = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var verificationCode = GenerateVerificationCode();
        user.EmailVerification = new EmailVerification
        {
            Id = Guid.NewGuid(),
            Code = verificationCode,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false,
            User = user
        };

        await _dbContext.Users.AddAsync(user);
        await _dbContext.SaveChangesAsync();

        await _cacheService.SetAsync($"otp:{normalizedEmail}", verificationCode, TimeSpan.FromMinutes(_redisSettings.OtpExpirationMinutes));
        await _emailService.SendEmailVerificationAsync(user.Email, verificationCode);
    }

    public async Task<AuthResponseDTO> LoginAsync(LoginDTO request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _dbContext.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null)
            throw new UnauthorizedAccessException("Invalid credentials.");

        var passwordVerification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (passwordVerification == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (!user.IsEmailVerified)
            throw new UnauthorizedAccessException("Email address is not verified.");

        return await GenerateAuthResponseAsync(user);
    }

    public async Task VerifyEmailAsync(string email, string code)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .Include(u => u.EmailVerification)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null)
            throw new InvalidOperationException("User not found.");

        if (user.EmailVerification is null || user.EmailVerification.IsUsed)
            throw new InvalidOperationException("Verification code is invalid.");

        var cachedCode = await _cacheService.GetAsync<string>($"otp:{normalizedEmail}");
        if (string.IsNullOrWhiteSpace(cachedCode))
        {
            if (user.EmailVerification.ExpiresAt < DateTime.UtcNow)
                throw new InvalidOperationException("Verification code has expired.");
        }

        if (!string.Equals(cachedCode ?? user.EmailVerification.Code, code, StringComparison.Ordinal))
            throw new InvalidOperationException("Verification code is invalid.");

        user.IsEmailVerified = true;
        user.EmailVerification.IsUsed = true;
        user.UpdatedAt = DateTime.UtcNow;

        _dbContext.Users.Update(user);
        await _dbContext.SaveChangesAsync();
        await _cacheService.RemoveAsync($"otp:{normalizedEmail}");
    }

    public async Task<AuthResponseDTO> RefreshTokenAsync(RefreshTokenRequestDTO request)
    {
        var existingRefreshToken = await _dbContext.Set<RefreshToken>()
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && !rt.IsRevoked);

        if (existingRefreshToken is null || existingRefreshToken.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Refresh token is invalid or expired.");

        existingRefreshToken.IsRevoked = true;
        _dbContext.Set<RefreshToken>().Update(existingRefreshToken);
        await _dbContext.SaveChangesAsync();

        return await GenerateAuthResponseAsync(existingRefreshToken.User);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var token = await _dbContext.Set<RefreshToken>()
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken && !rt.IsRevoked);

        if (token is null)
            return;

        token.IsRevoked = true;
        _dbContext.Set<RefreshToken>().Update(token);
        await _dbContext.SaveChangesAsync();
    }

    public async Task AddApiTokenAsync(Guid userId, AddApiTokenDTO request)
    {
        var user = await _dbContext.Users.FindAsync(userId);
        if (user is null)
            throw new InvalidOperationException("User not found.");

        var apiToken = new ApiToken
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Token = _encryptionService.Encrypt(request.Token),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresAt,
            UserId = userId
        };

        await _dbContext.AddAsync(apiToken);
        await _dbContext.SaveChangesAsync();
    }

    private string GenerateVerificationCode()
    {
        var random = RandomNumberGenerator.GetInt32(100000, 999999);
        return random.ToString("D6");
    }

    private async Task<AuthResponseDTO> GenerateAuthResponseAsync(User user)
    {
        var now = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("email_verified", user.IsEmailVerified.ToString().ToLowerInvariant())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = now.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            IsRevoked = false,
            UserId = user.Id,
            User = user
        };

        await _dbContext.RefreshTokens.AddAsync(refreshToken);
        await _dbContext.SaveChangesAsync();

        return new AuthResponseDTO
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresAt = expires
        };
    }
}
