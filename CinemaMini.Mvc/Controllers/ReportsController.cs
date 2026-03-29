using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class ReportsController(CinemaStore store) : AppController
{
    [HttpGet]
    public IActionResult Index([FromQuery] ReportsFilterViewModel filter)
    {
        return View(store.GetReports(filter));
    }
}
