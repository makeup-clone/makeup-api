using Domain.Enums;

namespace Application.Interfaces;

public interface IVerificationCodeService
{
    Task<string> GenerateAsync(
        long userId,
        VerificationPurpose purpose,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyAsync(
        long userId,
        VerificationPurpose purpose,
        string code,
        int maxAttempts = 5,
        CancellationToken cancellationToken = default);
}
