using Application.Models.Users.Admin;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Users;

public class AdminUserFilterModelValidator : AbstractValidator<AdminUserFilterModel>
{
    const int MaxPageSize = 50;
    const int MaxLenghtSize = 200;
    public AdminUserFilterModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage(_ => localizer["Validation_AdminUsers_PageMustBePositive"]);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage(_ => localizer["Validation_AdminUsers_PageSizeRange", 1, MaxPageSize]);

        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null)
            .WithMessage(_ => localizer["Validation_AdminUsers_SearchMaxLength", 200]);

        RuleFor(x => x.SortBy)
            .IsInEnum()
            .WithMessage(_ => localizer["Validation_AdminUsers_InvalidSortBy"]);
    }
}
