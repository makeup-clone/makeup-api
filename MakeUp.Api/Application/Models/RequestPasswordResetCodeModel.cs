using System.ComponentModel.DataAnnotations;

namespace Application.Models;

//public sealed record RequestPasswordResetCodeModel(
//    [Required, EmailAddress] string Email);

/// <summary>
/// Модель запиту на надсилання коду підтвердження для скидання пароля.
/// </summary>
public sealed class RequestPasswordResetCodeModel
{
    /// <summary>
    /// Електронна адреса користувача, на яку буде надіслано код відновлення пароля.
    /// </summary>
    /// <example>exampleEmail@gmail.com</example>
    [Required(ErrorMessage = "Email є обов'язковим")]
    [EmailAddress(ErrorMessage = "Невірний формат email")]
    public string Email { get; set; } = string.Empty;
}