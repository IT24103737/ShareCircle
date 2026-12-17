using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<AdminDashboardResponse> GetAsync(CancellationToken cancellationToken);
    Task<AdminStatisticPage?> DetailAsync(string category, int page, CancellationToken cancellationToken);
}
