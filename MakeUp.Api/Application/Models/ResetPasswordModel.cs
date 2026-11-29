using System.ComponentModel.DataAnnotations;

namespace Application.Models;

public sealed record ResetPasswordModel(
    [Required, EmailAddress] string Email,
    [Required, StringLength(6, MinimumLength = 6)] string Code,
    [Required, MinLength(6)] string NewPassword);