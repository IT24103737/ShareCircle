using Microsoft.Extensions.Options;
using ShareCircle.Application.Settings;
using ShareCircle.Application.Templates;
using ShareCircle.Infrastructure.Services;
using Xunit;

namespace ShareCircle.IntegrationTests.Services;

public class SmtpEmailServiceTests
{
    [Fact]
    [Trait("Category", "LocalEmail")]
    public async Task SendAsync_SendsVerificationEmailToMailpit()
    {
        var settings = new EmailSettings
        {
            Host = "localhost",
            Port = 1025,
            SenderName = "ShareCircle",
            SenderEmail = "no-reply@sharecircle.test",
            UseStartTls = false
        };

        var service = new SmtpEmailService(
            Options.Create(settings));

        var htmlBody = EmailTemplates.EmailVerification(
            "Test User",
            "123456",
            5);

        await service.SendAsync(
            "test@example.com",
            "Verify your ShareCircle account",
            htmlBody);
    }
}