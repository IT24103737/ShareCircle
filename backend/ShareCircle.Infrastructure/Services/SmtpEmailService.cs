using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;

namespace ShareCircle.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;

    public SmtpEmailService(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public async Task SendAsync(
        string recipientEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        // Validate email configuration
        if (string.IsNullOrWhiteSpace(_settings.Host) ||
            string.IsNullOrWhiteSpace(_settings.SenderEmail))
        {
            throw new InvalidOperationException(
                "Email service is not configured.");
        }

        // Create sender and recipient addresses
        var sender = new MailboxAddress(
            _settings.SenderName,
            _settings.SenderEmail);

        var recipient = MailboxAddress.Parse(recipientEmail);

        // Create the email message
        var message = new MimeMessage();

        message.From.Add(sender);
        message.To.Add(recipient);
        message.Subject = subject;

        // Set the HTML email content
        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = htmlBody
        };

        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();

        try
        {
            // Configure SMTP connection security
            var security = _settings.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            if (!_settings.UseStartTls &&
                _settings.Host != "localhost" &&
                _settings.Host != "127.0.0.1")
            {
                throw new InvalidOperationException(
                    "Unencrypted SMTP is only allowed for local testing.");
            }

            // Connect to the SMTP server
            await client.ConnectAsync(
                _settings.Host,
                _settings.Port,
                security,
                cancellationToken);

            // Authenticate when credentials are configured
            if (!string.IsNullOrWhiteSpace(
                _settings.Username))
            {
                await client.AuthenticateAsync(
                    _settings.Username,
                    _settings.Password,
                    cancellationToken);
            }

            // Create the MailKit send request
            var request = new SendRequest(
                message,
                sender,
                new[] { recipient });

            // Send the email using the updated MailKit API
            await client.SendAsync(
                FormatOptions.Default,
                request,
                cancellationToken);
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(
                    true,
                    CancellationToken.None);
            }
        }
    }
}