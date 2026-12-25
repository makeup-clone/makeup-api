using Application.Interfaces;
using Application.Models;
using Application.Models.Users.Admin;
using Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class AdminUserService(IAppDbContext context) : IAdminUserService
{

    public async Task<PagedResult<AdminUserListItemModel>> GetUsersAsync(AdminUserFilterModel filter, CancellationToken cancellationToken = default)
    {
        //Створюємо query запит
        var query = context.Users.AsNoTracking();

        //Додаємо фільтрацію
        //Фільтранція за поштою, логіно, ім'ям або прізвищем
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                (u.UserName != null && u.UserName.ToLower().Contains(term)) ||
                (u.FirstName != null && u.FirstName.ToLower().Contains(term)) ||
                (u.LastName != null && u.LastName.ToLower().Contains(term)));
        }

        //Фільтрація за ролями
        if (filter.Roles is { Count: > 0 })
        {
            var requiredRoles = filter.Roles
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim().ToLower())
                .Distinct()
                .ToList();

            foreach (var roleName in requiredRoles)
            {
                query = query.Where(u => u.UserRoles != null &&
                                         u.UserRoles.Any(ur =>
                                             ur.Role.Name != null &&
                                             ur.Role.Name.ToLower() == roleName));
            }
        }

        //Фільтрація за підтвердженою поштою
        if (filter.IsEmailConfirmed.HasValue)
            query = query.Where(u => u.EmailConfirmed == filter.IsEmailConfirmed.Value);

        if (!string.IsNullOrWhiteSpace(filter.Provider))
        {
            var provider = filter.Provider.Trim().ToLower();
            query = query.Where(u => u.UserLogins != null &&
                                     u.UserLogins.Any(ul => ul.LoginProvider != null &&
                                     ul.LoginProvider.ToLower() == provider));
        }

        //Фільтрація за видаленням/можливо блокуванням
        if (filter.IsDeleted.HasValue)
            query = query.Where(u => u.IsDeleted == filter.IsDeleted.Value);

        //Сортуємо користувачів за визаначеними вище фільтрами
        query = ApplySorting(query, filter.SortBy, filter.SortDescending);

        var totalCount = await query.CountAsync(cancellationToken);

        //Формуємо список потрібних нам користувачів
        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(u => new AdminUserListItemModel
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                UserName = u.UserName,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Image = u.Image,
                Roles = u.UserRoles != null
                    ? u.UserRoles
                        .Where(ur => ur.Role.Name != null)
                        .Select(ur => ur.Role.Name!)
                        .Distinct()
                        .ToList()
                    : new List<string>(),
                IsEmailConfirmed = u.EmailConfirmed,
                Providers = u.UserLogins != null
                    ? u.UserLogins
                        .Where(ul => ul.LoginProvider != null)
                        .Select(ul => ul.LoginProvider)
                        .Distinct()
                        .ToList()
                    : new List<string>(),
                DateCreated = u.DateCreated,
                IsDeleted = u.IsDeleted
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminUserListItemModel>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    private static IQueryable<UserEntity> ApplySorting(IQueryable<UserEntity> query, UserSortBy sortBy, bool sortDescending)
    {
        return (sortBy, sortDescending) switch
        {
            (UserSortBy.Email, false) => query.OrderBy(u => u.Email).ThenBy(u => u.Id),
            (UserSortBy.Email, true) => query.OrderByDescending(u => u.Email).ThenByDescending(u => u.Id),

            (UserSortBy.UserName, false) => query.OrderBy(u => u.UserName).ThenBy(u => u.Id),
            (UserSortBy.UserName, true) => query.OrderByDescending(u => u.UserName).ThenByDescending(u => u.Id),

            (UserSortBy.FirstName, false) => query.OrderBy(u => u.FirstName).ThenBy(u => u.Id),
            (UserSortBy.FirstName, true) => query.OrderByDescending(u => u.FirstName).ThenByDescending(u => u.Id),

            (UserSortBy.LastName, false) => query.OrderBy(u => u.LastName).ThenBy(u => u.Id),
            (UserSortBy.LastName, true) => query.OrderByDescending(u => u.LastName).ThenByDescending(u => u.Id),

            (UserSortBy.IsEmailConfirmed, false) => query.OrderBy(u => u.EmailConfirmed).ThenBy(u => u.Id),
            (UserSortBy.IsEmailConfirmed, true) => query.OrderByDescending(u => u.EmailConfirmed).ThenByDescending(u => u.Id),

            (UserSortBy.IsDeleted, false) => query.OrderBy(u => u.IsDeleted).ThenBy(u => u.Id),
            (UserSortBy.IsDeleted, true) => query.OrderByDescending(u => u.IsDeleted).ThenByDescending(u => u.Id),

            (UserSortBy.DateCreated, false) => query.OrderBy(u => u.DateCreated).ThenBy(u => u.Id),
            _ => query.OrderByDescending(u => u.DateCreated).ThenByDescending(u => u.Id)
        };
    }
}
