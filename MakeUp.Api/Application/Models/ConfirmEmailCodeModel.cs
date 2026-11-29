using System.ComponentModel.DataAnnotations;

namespace Application.Models;

//Новий незвичний запис, рішив спробувати
public sealed record ConfirmEmailCodeModel(
    [Required, EmailAddress] string Email,
    [Required, StringLength(6, MinimumLength = 6)] string Code);
