using System.Collections.Concurrent;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.IntegrationTests.Fixtures;

public class TestEmailService : IEmailService
{
    private readonly ConcurrentDictionary<string, string> _messages
        = new();

    public Task SendAsync(
        string recipientEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _messages[recipientEmail] = htmlBody;

        return Task.CompletedTask;
    }

    public string? GetMessage(string email)
    {
        return _messages.TryGetValue(email, out var message)
            ? message
            : null;
    }
}
