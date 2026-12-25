using Application.Models.Users.Admin;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Users;

public class AdminUserFilterModelValidator : AbstractValidator<AdminUserFilterModel>
{
    public const int MinPageSize = 1;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 200;
    public const int MaxProviderLength = 100;
    public const int MaxRoleNameLength = 100;

    public AdminUserFilterModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Search)
            .MaximumLength(MaxSearchLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Search))
            .WithMessage(_ => localizer["Validation_AdminUsers_SearchMaxLength", MaxSearchLength]);

        RuleForEach(x => x.Roles)
            .NotEmpty()
            .WithMessage(_ => localizer["Validation_AdminUsers_RoleEmpty"])
            .MaximumLength(MaxRoleNameLength)
            .WithMessage(_ => localizer["Validation_AdminUsers_RoleMaxLength", MaxRoleNameLength])
            .When(x => x.Roles is not null);

        RuleFor(x => x.Provider)
            .NotEmpty()
            .WithMessage(_ => localizer["Validation_AdminUsers_ProviderEmpty"])
            .MaximumLength(MaxProviderLength)
            .WithMessage(_ => localizer["Validation_AdminUsers_ProviderMaxLength", MaxProviderLength])
            .When(x => x.Provider is not null);

        RuleFor(x => x.SortBy)
            .IsInEnum()
            .WithMessage(_ => localizer["Validation_AdminUsers_InvalidSortBy"]);

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage(_ => localizer["Validation_AdminUsers_PageMustBePositive", 1]);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(MinPageSize, MaxPageSize)
            .WithMessage(_ => localizer["Validation_AdminUsers_PageSizeRange", MinPageSize, MaxPageSize]);
    }
}