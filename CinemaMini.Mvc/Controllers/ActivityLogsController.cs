using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class ActivityLogsController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index([FromQuery] ActivityLogFilterViewModel filter)
    {
        return View(store.GetActivityLogs(filter));
    }
}
