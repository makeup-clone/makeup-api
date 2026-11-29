using Application.Models;

namespace Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseModel> RegisterAsync(RegisterModel model, CancellationToken cancellationToken = default);
    Task<AuthResponseModel> LoginAsync(LoginModel model, CancellationToken cancellationToken = default);
    Task<AuthResponseModel> GoogleLoginAsync(GoogleLoginModel model, CancellationToken cancellationToken = default);
    Task<AuthResponseModel> RefreshTokenAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);
    Task RequestCodeAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);
}
