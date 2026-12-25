using Application.Models;
using Application.Models.Users.Admin;

namespace Application.Interfaces;

public interface IAdminUserService
{
    Task<PagedResult<AdminUserListItemModel>> GetUsersAsync(AdminUserFilterModel filter, CancellationToken cancellationToken = default);
}
