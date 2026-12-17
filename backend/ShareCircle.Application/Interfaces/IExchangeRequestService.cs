using ShareCircle.Application.DTOs.Exchanges;
using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.Interfaces;

public interface IExchangeRequestService
{
    Task<ExchangeWriteResult> CreateAsync(Guid requesterId, CreateExchangeRequest input, CancellationToken cancellationToken);
    Task<ExchangeRequestPage> GetOutgoingAsync(Guid requesterId, ListingPageQuery query, CancellationToken cancellationToken);
    Task<ExchangeRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken);
    Task<ExchangeWriteResult> ApproveAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<ExchangeWriteResult> DeclineAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<ExchangeWriteResult> CancelAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);
    Task<ExchangeWriteResult> ConfirmAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);
}
