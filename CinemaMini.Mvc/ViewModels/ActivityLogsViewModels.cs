namespace CinemaMini.Mvc.ViewModels;

public sealed class ActivityLogFilterViewModel
{
    public string? Search { get; set; }
    public string Module { get; set; } = "all";
}

public sealed class ActivityLogIndexViewModel
{
    public ActivityLogFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<string> Modules { get; set; } = [];
    public IReadOnlyList<ActivityLogListItemViewModel> Logs { get; set; } = [];
}

public sealed class ActivityLogListItemViewModel
{
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActorName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
