using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class StaffAccountsController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index()
    {
        return View(store.GetStaffAccounts());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new StaffAccountFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(StaffAccountFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = store.CreateStaffAccount(model, CurrentUser?.FullName ?? "Hệ thống");
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tạo tài khoản nhân viên.");
            return View(model);
        }

        SetNotice("success", "Tạo tài khoản nhân viên thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var account = store.GetStaffAccountById(id);
        if (account is null)
        {
            SetNotice("danger", "Không tìm thấy tài khoản nhân viên cần chỉnh sửa.");
            return RedirectToAction(nameof(Index));
        }

        return View(new StaffAccountFormViewModel
        {
            FullName = account.FullName,
            Username = account.Username,
            IsActive = account.IsActive,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, StaffAccountFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = store.UpdateStaffAccount(id, model, CurrentUser?.FullName ?? "Hệ thống");
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể cập nhật tài khoản nhân viên.");
            return View(model);
        }

        SetNotice("success", "Cập nhật tài khoản nhân viên thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Toggle(int id)
    {
        var success = store.ToggleStaffAccount(id, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice(success ? "success" : "danger", success ? "Cập nhật trạng thái tài khoản thành công." : "Không thể cập nhật trạng thái tài khoản.");
        return RedirectToAction(nameof(Index));
    }
}
