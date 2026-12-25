namespace Application.Models.Users.Admin;

public enum UserSortBy
{
    DateCreated,
    Email,
    UserName,
    FirstName,
    LastName,
    IsEmailConfirmed,
    IsDeleted
}

public class AdminUserFilterModel
{
    /// <summary>Пошук за іменем, прізвищем, логіном або поштою.</summary>
    public string? Search { get; set; }

    /// <summary>Фільтр за ролями (користувач має містити хоча б одну з указаних ролей).</summary>
    public List<string>? Roles { get; set; }

    /// <summary>Фільтр за підтвердженням email.</summary>
    public bool? IsEmailConfirmed { get; set; }

    /// <summary>Фільтр за провайдером входу (наприклад, Google).</summary>
    public string? Provider { get; set; }

    /// <summary>Фільтр за станом видалення.</summary>
    public bool? IsDeleted { get; set; }

    public UserSortBy SortBy { get; set; } = UserSortBy.DateCreated;
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
