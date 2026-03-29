namespace CinemaMini.Mvc.ViewModels;

public sealed class StaffDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int TicketsSoldToday { get; set; }
    public decimal RevenueToday { get; set; }
    public IReadOnlyList<StaffShowtimeOptionViewModel> TodayShowtimes { get; set; } = [];
    public IReadOnlyList<TicketListItemViewModel> RecentTickets { get; set; } = [];
}
