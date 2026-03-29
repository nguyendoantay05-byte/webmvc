using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Staff)]
[Route("staff")]
public sealed class StaffController(CinemaStore store) : AppController
{
    [HttpGet("")]
    public IActionResult Index()
    {
        return View(store.GetStaffDashboard(CurrentUser!));
    }

    [HttpGet("showtimes")]
    public IActionResult Showtimes([FromQuery] StaffShowtimeFilterViewModel filter)
    {
        return View(store.GetStaffShowtimes(filter));
    }

    [HttpGet("sales")]
    public IActionResult Sales(int? showtimeId)
    {
        return View(store.GetStaffSalesPage(showtimeId));
    }

    [HttpPost("sales/create")]
    [ValidateAntiForgeryToken]
    public IActionResult CreateSale([Bind(Prefix = "Form")] StaffSaleFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Sales", store.GetStaffSalesPage(model.ShowtimeId, model));
        }

        var result = store.CreateSale(model, CurrentUser!);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tạo vé.");
            return View("Sales", store.GetStaffSalesPage(model.ShowtimeId, model));
        }

        SetNotice("success", $"Tạo {result.TicketCodes.Count} vé thành công: {string.Join(", ", result.TicketCodes)}");
        return RedirectToAction(nameof(Sales), new { showtimeId = model.ShowtimeId });
    }

    [HttpGet("tickets")]
    public IActionResult Tickets([FromQuery] StaffTicketFilterViewModel filter)
    {
        return View(store.GetStaffTickets(CurrentUser!, filter));
    }

    [HttpPost("tickets/cancel")]
    [ValidateAntiForgeryToken]
    public IActionResult CancelTicket(int id)
    {
        var result = store.CancelTicketForStaff(id, CurrentUser!);
        SetNotice(result.Success ? "success" : "danger", result.Success ? "Hủy vé thành công." : result.ErrorMessage ?? "Không thể hủy vé.");
        return RedirectToAction(nameof(Tickets));
    }

    [HttpGet("tickets/print")]
    public IActionResult Print(string code)
    {
        var ticket = store.GetPrintTicket(code, CurrentUser!);
        if (ticket is null)
        {
            SetNotice("danger", "Bạn không có quyền in vé này.");
            return RedirectToAction(nameof(Tickets));
        }

        return View(ticket);
    }
}
