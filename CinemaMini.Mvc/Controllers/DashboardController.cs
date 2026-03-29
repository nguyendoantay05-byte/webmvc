using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

public sealed class DashboardController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index(string? message = null, string type = "info")
    {
        if (CurrentUser is null)
        {
            return RedirectToAction("Login", "Account");
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            SetNotice(type, message);
        }

        return CurrentUser.Role switch
        {
            AppRole.Admin => RedirectToAction(nameof(Admin)),
            _ => RedirectToAction("Index", "Staff"),
        };
    }

    [HttpGet]
    [RequireAppRole(AppRole.Admin)]
    public IActionResult Admin()
    {
        return View(store.GetAdminDashboard());
    }

    [HttpGet]
    [RequireAppRole(AppRole.Staff)]
    public IActionResult Staff()
    {
        return RedirectToAction("Index", "Staff");
    }
}
