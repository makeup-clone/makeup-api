using Application.Models;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Auth;

public class GoogleLoginModelValidator : AbstractValidator<GoogleLoginModel>
{
    public GoogleLoginModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.GoogleIdToken)
            .NotEmpty().WithMessage(localizer["Auth_GoogleLoginFailed"]);
    }
}
