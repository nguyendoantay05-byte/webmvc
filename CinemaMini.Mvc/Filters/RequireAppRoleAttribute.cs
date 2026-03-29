using CinemaMini.Mvc.Infrastructure;
using CinemaMini.Mvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CinemaMini.Mvc.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireAppRoleAttribute(params AppRole[] roles) : ActionFilterAttribute
{
    private readonly AppRole[] _roles = roles;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var currentUser = context.HttpContext.GetCurrentUser();

        if (currentUser is null)
        {
            if (IsApiRequest(context))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    message = "Vui lòng đăng nhập để tiếp tục.",
                });
                return;
            }

            context.Result = new RedirectToActionResult("Login", "Account", new
            {
                message = "Vui lòng đăng nhập để tiếp tục.",
                type = "warning",
            });
            return;
        }

        if (_roles.Length > 0 && !_roles.Contains(currentUser.Role))
        {
            if (IsApiRequest(context))
            {
                context.Result = new ObjectResult(new
                {
                    message = "Bạn không có quyền truy cập chức năng này.",
                })
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                };
                return;
            }

            context.Result = new RedirectToActionResult("Index", "Dashboard", new
            {
                message = "Bạn không có quyền truy cập chức năng này.",
                type = "danger",
            });
        }
    }

    private static bool IsApiRequest(ActionExecutingContext context)
    {
        return context.HttpContext.Request.Path.StartsWithSegments("/api");
    }
}
