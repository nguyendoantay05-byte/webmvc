using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class RoomsController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index()
    {
        return View(store.GetRooms());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new RoomFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(RoomFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        store.CreateRoom(model, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice("success", "Thêm phòng thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var room = store.GetRoomById(id);
        if (room is null)
        {
            SetNotice("danger", "Không tìm thấy phòng cần chỉnh sửa.");
            return RedirectToAction(nameof(Index));
        }

        return View(new RoomFormViewModel
        {
            Name = room.Name,
            RowCount = room.RowCount,
            ColumnCount = room.ColumnCount,
            MaintenanceSeatCodes = string.Join(", ", room.MaintenanceSeatCodes),
            IsActive = room.IsActive,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, RoomFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = store.UpdateRoom(id, model, CurrentUser?.FullName ?? "Hệ thống");
        if (!result.Success)
        {
            SetNotice("danger", result.ErrorMessage ?? "Không thể cập nhật phòng.");
            return RedirectToAction(nameof(Index));
        }

        SetNotice("success", "Cập nhật phòng thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var result = store.DeleteRoom(id, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice(result.Success ? "success" : "danger", result.Success ? "Xóa phòng thành công." : result.ErrorMessage ?? "Không thể xóa phòng.");
        return RedirectToAction(nameof(Index));
    }
}
