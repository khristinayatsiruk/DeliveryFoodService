using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Admin;

public interface IAdminQueries
{
    Task<DashboardCounters> GetCountersAsync(DateTime todayStartUtc, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUserDto>> SearchUsersAsync(AdminUserFilter filter, CancellationToken cancellationToken = default);
    Task<AdminUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
