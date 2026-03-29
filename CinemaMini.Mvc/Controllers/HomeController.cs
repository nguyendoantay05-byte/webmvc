using System.Diagnostics;
using CinemaMini.Mvc.Models;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

public sealed class HomeController : AppController
{
    [HttpGet("/Home")]
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet("/Home/Privacy")]
    public IActionResult Privacy()
    {
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet("/Home/Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View("~/Views/Shared/Error.cshtml", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
        });
    }
}
