namespace Application.Interfaces;

public interface IEmailVerificationService
{
    public Task RequestCodeAsync(string email, CancellationToken cancellationToken = default);
    public Task<bool> ConfirmCodeAsync(string email, string code, CancellationToken cancellationToken = default);
}
