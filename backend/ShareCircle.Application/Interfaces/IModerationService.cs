using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IModerationService
{
    Task<ModerationPage<ModerationMember>> MembersAsync(int page, CancellationToken cancellationToken);
    Task<ModerationPage<ModerationListing>> ListingsAsync(int page, CancellationToken cancellationToken);
    Task<ModerationPage<ModerationCommunityRequest>> CommunityRequestsAsync(int page, CancellationToken cancellationToken);
    Task<ModerationStatus> SetMemberAsync(Guid actorId, Guid id, ModerationRequest request, CancellationToken cancellationToken);
    Task<ModerationStatus> SetListingAsync(Guid actorId, Guid id, ModerationRequest request, CancellationToken cancellationToken);
    Task<ModerationStatus> SetCommunityRequestAsync(Guid actorId, Guid id, ModerationRequest request, CancellationToken cancellationToken);
}
