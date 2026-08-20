namespace Myya.Api.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailVerificationAsync(string toEmail, string code);
}
