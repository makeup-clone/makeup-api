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
            var validationResult = await validator.ValidateAsync(filter, cancellationToken);
            if (!validationResult.IsValid)
            {
                foreach (var error in validationResult.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }

                return ValidationProblem(ModelState);
            }

            var result = await adminUserService.GetUsersAsync(filter, cancellationToken);
            return Ok(result);
        }
    }
}
