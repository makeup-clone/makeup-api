using System.ComponentModel.DataAnnotations;

namespace Application.Models;

//public sealed record ResetPasswordModel(
//    [Required, EmailAddress] string Email,
//    [Required, StringLength(6, MinimumLength = 6)] string Code,
//    [Required, MinLength(8)] string NewPassword,
//    bool RememberMe = false);

/// <summary>
/// Модель запиту на скидання пароля та подальшу авторизацію.
/// </summary>
public sealed class ResetPasswordModel
{
    /// <summary>
    /// Електронна адреса користувача, для якого відновлюється пароль.
    /// </summary>
    /// <example>exampleEmail@gmail.com</example>
    [Required(ErrorMessage = "Email є обов'язковим")]
    [EmailAddress(ErrorMessage = "Невірний формат email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// 6-значний код підтвердження, надісланий на електронну пошту.
    /// </summary>
    /// <example>123456</example>
    [Required(ErrorMessage = "Код підтвердження є обов'язковим")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "Код підтвердження має містити 6 символів")]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Новий пароль користувача (щонайменше 8 символів).
    /// </summary>
    /// <example>NewPass123</example>
    [Required(ErrorMessage = "Новий пароль є обов'язковим")]
    [MinLength(8, ErrorMessage = "Пароль має містити щонайменше 8 символів")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>
    /// Запам'ятати мене (false - коротка сесія)
    /// </summary>
    /// <example>false</example>
    public bool RememberMe { get; set; } = false;
}