using Application.Interfaces;
using Application.Models;
using Application.Models.Users.Admin;
using Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers
{
    [Route("api/admin/users")]
    [ApiController]
    [Authorize (Roles = Roles.Admin)]
    public class AdminUsersController(
        IAdminUserService adminUserService,
        IValidator<AdminUserFilterModel> validator) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<AdminUserListItemModel>>> GetUsers(
        [FromQuery] AdminUserFilterModel filter,
        CancellationToken cancellationToken)
        {
            var validation = await validator.ValidateAsync(filter, cancellationToken);
            if(!validation.IsValid)
                return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

            var result = await adminUserService.GetUsersAsync(filter, cancellationToken);
            return Ok(result);
        }
    }
}
