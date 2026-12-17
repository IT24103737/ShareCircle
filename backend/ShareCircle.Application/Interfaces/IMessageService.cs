using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.DTOs.Messages;

namespace ShareCircle.Application.Interfaces;

public interface IMessageService
{
    Task<ThreadWriteResult> StartThreadAsync(Guid memberId, Guid listingId, CancellationToken cancellationToken);
    Task<MessageThreadPage> GetThreadsAsync(Guid memberId, ListingPageQuery query, CancellationToken cancellationToken);
    Task<DirectMessagePage?> GetThreadAsync(Guid memberId, Guid threadId, ListingPageQuery query,
        CancellationToken cancellationToken);
    Task<MessageWriteResult> SendAsync(Guid memberId, Guid threadId, string? body, CancellationToken cancellationToken);
}
