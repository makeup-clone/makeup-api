namespace Application.Models.Users.Admin;

public enum UserSortBy
{
    CreatedAt,
    Email,
    UserName,
    Role
}

public class AdminUserFilterModel
{
    /// <summary>Пошук за іменем або поштою.</summary>
    public string? Search { get; set; }
    public string? Role { get; set; }
    public bool? IsDeleted { get; set; }
    public UserSortBy SortBy { get; set; } = UserSortBy.CreatedAt;
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
