namespace CinemaMini.Mvc.ViewModels;

public sealed class TicketFilterViewModel
{
    public string? Search { get; set; }
    public string Status { get; set; } = "all";
    public string PaymentMethod { get; set; } = "all";
}

public sealed class TicketIndexViewModel
{
    public TicketFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<TicketListItemViewModel> Tickets { get; set; } = [];
}

public sealed class TicketListItemViewModel
{
    public int Id { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public string MovieTitle { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PaymentMethodText { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string SoldByName { get; set; } = string.Empty;
    public DateTime SoldAtUtc { get; set; }
    public bool CanCancel { get; set; }
}
