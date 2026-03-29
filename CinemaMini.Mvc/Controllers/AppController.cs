using CinemaMini.Mvc.Infrastructure;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

public abstract class AppController : Controller
{
    protected UserSessionViewModel? CurrentUser => HttpContext.GetCurrentUser();

    protected void SetNotice(string type, string message)
    {
        TempData["NoticeType"] = type;
        TempData["NoticeMessage"] = message;
    }
}
