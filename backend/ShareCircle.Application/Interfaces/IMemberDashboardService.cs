using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IMemberDashboardService
{
    Task<MemberDashboardResponse> GetAsync(Guid memberId, CancellationToken cancellationToken);
}
