using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.ViewModels;

public sealed class UserSessionViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public AppRole Role { get; set; }
}
