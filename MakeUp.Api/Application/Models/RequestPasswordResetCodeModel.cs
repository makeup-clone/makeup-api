using System.ComponentModel.DataAnnotations;

namespace Application.Models;

public sealed record RequestPasswordResetCodeModel(
    [Required, EmailAddress] string Email);