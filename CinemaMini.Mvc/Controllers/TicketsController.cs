using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class TicketsController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index([FromQuery] TicketFilterViewModel filter)
    {
        return View(store.GetTickets(filter));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(int id)
    {
        var result = store.CancelTicket(id, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice(result.Success ? "success" : "danger", result.Success ? "Hủy vé thành công." : result.ErrorMessage ?? "Không thể hủy vé.");
        return RedirectToAction(nameof(Index));
    }
}
