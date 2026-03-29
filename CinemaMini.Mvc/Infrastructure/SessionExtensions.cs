using System.Text.Json;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Http;

namespace CinemaMini.Mvc.Infrastructure;

public static class SessionExtensions
{
    private const string CurrentUserKey = "current_user";

    public static void SetCurrentUser(this HttpContext httpContext, UserSessionViewModel user)
    {
        httpContext.Session.SetString(CurrentUserKey, JsonSerializer.Serialize(user));
    }

    public static UserSessionViewModel? GetCurrentUser(this HttpContext httpContext)
    {
        var json = httpContext.Session.GetString(CurrentUserKey);
        return string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<UserSessionViewModel>(json);
    }

    public static void ClearCurrentUser(this HttpContext httpContext)
    {
        httpContext.Session.Remove(CurrentUserKey);
    }
}
