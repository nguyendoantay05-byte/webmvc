using CinemaMini.Mvc.Infrastructure;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

public sealed class AccountController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Login(string? message = null, string type = "info")
    {
        if (CurrentUser is not null)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            ViewBag.PageNoticeType = type;
            ViewBag.PageNoticeMessage = message;
        }

        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = store.Authenticate(model.Username, model.Password);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Sai tên đăng nhập hoặc mật khẩu.");
            return View(model);
        }

        HttpContext.SetCurrentUser(new UserSessionViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Role = user.Role,
        });

        var roleLabel = user.Role == Models.AppRole.Admin ? "quản trị viên" : "nhân viên";
        SetNotice("success", $"Đăng nhập thành công với vai trò {roleLabel}.");
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.ClearCurrentUser();
        SetNotice("success", "Đăng xuất thành công.");
        return RedirectToAction(nameof(Login));
    }
}
