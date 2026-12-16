using Application.Models;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Auth;

public class LoginModelValidator : AbstractValidator<LoginModel>
{
    public LoginModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(localizer["Auth_EmailRequired"])
            .EmailAddress().WithMessage(localizer["Auth_InvalidEmail"])
            .MaximumLength(256).WithMessage(localizer["Auth_EmailMaxLength", 256]);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(localizer["Auth_PasswordRequired"])
            .MinimumLength(6).WithMessage(localizer["Auth_PasswordMinLength", 6])
            .MaximumLength(100).WithMessage(localizer["Auth_PasswordMaxLength", 100]);
    }
}
