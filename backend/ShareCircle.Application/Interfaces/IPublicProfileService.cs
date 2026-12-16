using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IPublicProfileService
{
    Task<PublicProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<PublicProfileResponse?> UpdateAsync(Guid userId, PublicProfileRequest request, CancellationToken cancellationToken);
}
