using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class ShowtimesController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index([FromQuery] ShowtimeFilterViewModel filter)
    {
        return View(store.GetShowtimes(filter));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(store.GetShowtimeCreatePage());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ShowtimeFormPageViewModel pageModel)
    {
        var model = pageModel.Form;
        if (!ModelState.IsValid)
        {
            return View(store.GetShowtimeCreatePage(model));
        }

        var result = store.CreateShowtime(model, CurrentUser?.FullName ?? "Hệ thống");
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tạo lịch chiếu.");
            return View(store.GetShowtimeCreatePage(model));
        }

        SetNotice("success", "Tạo lịch chiếu thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var page = store.GetShowtimeEditPage(id);
        if (page is null)
        {
            SetNotice("danger", "Không tìm thấy lịch chiếu cần chỉnh sửa.");
            return RedirectToAction(nameof(Index));
        }

        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, ShowtimeFormPageViewModel pageModel)
    {
        var model = pageModel.Form;
        if (!ModelState.IsValid)
        {
            var invalidPage = store.GetShowtimeEditPage(id, model);
            return invalidPage is null ? RedirectToAction(nameof(Index)) : View(invalidPage);
        }

        var result = store.UpdateShowtime(id, model, CurrentUser?.FullName ?? "Hệ thống");
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể cập nhật lịch chiếu.");
            var page = store.GetShowtimeEditPage(id, model);
            return page is null ? RedirectToAction(nameof(Index)) : View(page);
        }

        SetNotice("success", "Cập nhật lịch chiếu thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var result = store.DeleteShowtime(id, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice(result.Success ? "success" : "danger", result.Success ? "Xóa lịch chiếu thành công." : result.ErrorMessage ?? "Không thể xóa lịch chiếu.");
        return RedirectToAction(nameof(Index));
    }
}
