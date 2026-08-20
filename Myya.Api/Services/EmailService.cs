using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Myya.Api.Configurations;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class EmailService : IEmailService
{
    private readonly SmtpSettings _smtpSettings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<SmtpSettings> smtpOptions,
        IHostEnvironment environment,
        ILogger<EmailService> logger)
    {
        _smtpSettings = smtpOptions.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendEmailVerificationAsync(string toEmail, string code)
    {
        if (_environment.IsDevelopment() && _smtpSettings.Host.Equals("smtp.example.com", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Development email verification code for {Email}: {VerificationCode}", toEmail, code);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_smtpSettings.FromName, _smtpSettings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = "Myya Email Verification Code";
        message.Body = new TextPart("plain")
        {
            Text = $"Your verification code is: {code}. This code expires in 15 minutes."
        };

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, _smtpSettings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password);
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }
}
