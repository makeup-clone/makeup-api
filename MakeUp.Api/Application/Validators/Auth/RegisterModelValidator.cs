using Application.Models;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Auth;

public class RegisterModelValidator : AbstractValidator<RegisterModel>
{
    public RegisterModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        //Деякі параметри закоментовані спеціально, на момент розробки, для полекшення тестування додатку. Пізніше вони будуть синхронізовані із налаштуваннями Identity та взяті на озброєння
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(localizer["Auth_EmailRequired"])
            .EmailAddress().WithMessage(localizer["Auth_InvalidEmail"]);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(localizer["Auth_PasswordRequired"])
            .MinimumLength(6).WithMessage(localizer["Auth_PasswordMinLength", 6]);
            //.Matches("[A-Z]").WithMessage(localizer["Auth_PasswordMustContainUppercase"])
            //.Matches("[0-9]").WithMessage(localizer["Auth_PasswordMustContainNumber"]);

        // Якщо в моделі є імена (як у твоєму проєкті раніше)
        RuleFor(x => x.FirstName)
            .MaximumLength(100).WithMessage(localizer["Auth_FirstNameMaxLength", 100]);

        RuleFor(x => x.LastName)
            .MaximumLength(100).WithMessage(localizer["Auth_LastNameMaxLength", 100]);
    }
}
