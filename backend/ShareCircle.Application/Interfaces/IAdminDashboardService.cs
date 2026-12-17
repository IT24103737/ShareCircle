using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardResponse> GetAsync(CancellationToken cancellationToken);
}
