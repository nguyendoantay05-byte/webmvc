namespace CinemaMini.Mvc.ViewModels;

public sealed class AdminDashboardViewModel
{
    public int TotalMovies { get; set; }
    public int TotalRooms { get; set; }
    public int TotalShowtimes { get; set; }
    public int SoldTickets { get; set; }
    public int CancelledTickets { get; set; }
    public int TotalStaff { get; set; }
    public decimal RevenueToday { get; set; }
    public IReadOnlyList<DashboardShowtimeItemViewModel> RecentShowtimes { get; set; } = [];
}

public sealed class DashboardShowtimeItemViewModel
{
    public string MovieTitle { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public decimal BasePrice { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public int SoldCount { get; set; }
}
