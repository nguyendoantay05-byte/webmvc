namespace CinemaMini.Mvc.ViewModels;

public sealed class ReportsViewModel
{
    public ReportsFilterViewModel Filter { get; set; } = new();
    public string RangeLabel { get; set; } = "Toàn thời gian";
    public decimal RevenueToday { get; set; }
    public decimal RevenueInRange { get; set; }
    public int SoldTicketsInRange { get; set; }
    public int CancelledTicketsInRange { get; set; }
    public IReadOnlyList<ReportMovieMetricViewModel> MoviePerformance { get; set; } = [];
    public IReadOnlyList<ReportStaffMetricViewModel> StaffPerformance { get; set; } = [];
}

public sealed class ReportsFilterViewModel
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string MovieSort { get; set; } = "revenue_desc";
    public string StaffSort { get; set; } = "revenue_desc";
}

public sealed class ReportMovieMetricViewModel
{
    public string MovieTitle { get; set; } = string.Empty;
    public int TicketsSold { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class ReportStaffMetricViewModel
{
    public string StaffName { get; set; } = string.Empty;
    public int TicketsSold { get; set; }
    public decimal Revenue { get; set; }
}
