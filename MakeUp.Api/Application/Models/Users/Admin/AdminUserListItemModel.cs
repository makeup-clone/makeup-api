namespace Application.Models.Users.Admin;

public class AdminUserListItemModel
{
    public long Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Image { get; set; }
    public List<string> Roles { get; set; } = [];
    public bool IsEmailConfirmed { get; set; }
    public List<string> Providers { get; set; } = [];
    public DateTime DateCreated { get; set; }
    public bool IsDeleted { get; set; }
}
