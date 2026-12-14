using System.Collections.Concurrent;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.IntegrationTests.Fixtures;

public class TestSmsService : ISmsService
{
    private readonly ConcurrentDictionary<string, string> _messages
        = new();

    public Task SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _messages[phoneNumber] = message;

        return Task.CompletedTask;
    }

    public string? GetMessage(string phoneNumber)
    {
        return _messages.TryGetValue(phoneNumber, out var message)
            ? message
            : null;
    }
}
