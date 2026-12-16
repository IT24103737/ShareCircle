using System.Threading.Channels;

namespace ShareCircle.Infrastructure.Services;

internal sealed class PasswordRecoveryEmailQueue
{
    private readonly Channel<string> _requests = Channel.CreateBounded<string>(new BoundedChannelOptions(100)
    {
        SingleReader = true
    });

    public bool TryEnqueue(string email) => _requests.Writer.TryWrite(email);

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _requests.Reader.ReadAllAsync(cancellationToken);
    }
}
