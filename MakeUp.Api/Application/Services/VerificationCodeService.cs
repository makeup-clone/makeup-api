using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Application.Services;

// Сервіс відповідає за генерацію, хешування та одноразову перевірку 6-значних кодів
// (підтвердження пошти, скидання пароля тощо). У БД зберігається лише SHA-256 хеш коду.
public class VerificationCodeService(IAppDbContext context) : IVerificationCodeService
{
    // Перетворює сирий код у 64-символьний HEX-рядок SHA-256, щоб не зберігати відкриті коди в БД
    private static string ComputeHash(string rawCode)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawCode));
        return Convert.ToHexString(hashBytes);
    }

    // Порівнює два хеші за фіксований час, щоб уникнути timing-атак при підборі
    private static bool FixedTimeEqualsHex(string leftHex, string rightHex)
    {
        var leftBytes = Encoding.UTF8.GetBytes(leftHex);
        var rightBytes = Encoding.UTF8.GetBytes(rightHex);

        return leftBytes.Length == rightBytes.Length
               && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    public async Task<string> GenerateAsync(
        long userId,
        VerificationPurpose purpose,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        // Працюємо виключно в UTC, щоб терміни дії не залежали від часового поясу сервера
        var now = DateTime.UtcNow;

        // Позначаємо попередні невикористані коди як використані, щоб діяв лише останній виданий код
        var activeCodes = await context.VerificationCodes
            .Where(x => x.UserId == userId
                     && x.Purpose == purpose
                     && x.UsedAt == null
                     && !x.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var active in activeCodes)
        {
            active.UsedAt = now;
        }

        // Криптостійкий 6-значний код від 000000 до 999999; "D6" зберігає нулі на початку
        var rawCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var codeHash = ComputeHash(rawCode);

        // Зберігаємо хеш та метадані для контролю життя і кількості спроб
        var entity = new VerificationCode
        {
            UserId = userId,
            Purpose = purpose,
            CodeHash = codeHash,
            ExpiresAt = now.Add(lifetime),
            AttemptsCount = 0,
            UsedAt = null
        };

        context.VerificationCodes.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        // Повертаємо сирий код викликаючому сценарію (наприклад, для відправки через IEmailService)
        return rawCode;
    }

    public async Task<bool> VerifyAsync(
        long userId,
        VerificationPurpose purpose,
        string code,
        int maxAttempts = 5,
        CancellationToken cancellationToken = default)
    {
        // Відсікаємо порожній ввід без звернення до бази даних
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var now = DateTime.UtcNow;

        // Шукаємо найсвіжіший активний код під конкретну дію користувача
        var record = await context.VerificationCodes
            .Where(x => x.UserId == userId
                     && x.Purpose == purpose
                     && x.UsedAt == null
                     && !x.IsDeleted)
            .OrderByDescending(x => x.DateCreated)
            .FirstOrDefaultAsync(cancellationToken);

        if (record is null)
            return false;

        // Блокуємо перевірку, якщо код прострочений або вичерпано ліміт спроб
        if (record.ExpiresAt <= now || record.AttemptsCount >= maxAttempts)
            return false;

        // Прибираємо випадкові пробіли при копіюванні коду з листа
        var incomingHash = ComputeHash(code.Trim());
        var isMatch = FixedTimeEqualsHex(record.CodeHash, incomingHash);

        if (!isMatch)
        {
            // Фіксуємо невдалу спробу, щоб обмежити brute-force по 6-значному коду
            record.AttemptsCount++;
            await context.SaveChangesAsync(cancellationToken);
            return false;
        }

        // Закриваємо код після першого успішного підтвердження (одноразове використання)
        record.UsedAt = now;
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }
}