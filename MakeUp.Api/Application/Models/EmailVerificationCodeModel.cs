using System.ComponentModel.DataAnnotations;

namespace Application.Models;

//Новий незвичний запис, рішив спробувати
public sealed record EmailVerificationCodeModel(
    [Required, EmailAddress] string Email);