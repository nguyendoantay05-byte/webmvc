using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaMini.Mvc.ViewModels;

public sealed class StaffShowtimeOptionViewModel
{
    public int Id { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public decimal BasePrice { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public bool CanSell { get; set; }
}

public sealed class StaffSeatRowViewModel
{
    public string RowLabel { get; set; } = string.Empty;
    public IReadOnlyList<StaffSeatItemViewModel> Seats { get; set; } = [];
}

public sealed class StaffSeatItemViewModel
{
    public string SeatCode { get; set; } = string.Empty;
    public bool IsSold { get; set; }
    public bool IsMaintenance { get; set; }
    public bool IsSelected { get; set; }
}

public sealed class StaffSaleFormViewModel
{
    public int ShowtimeId { get; set; }

    public List<string> SeatCodes { get; set; } = [];

    [Required(ErrorMessage = "Họ và tên khách hàng là bắt buộc.")]
    [Display(Name = "Họ và tên")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại là bắt buộc.")]
    [Display(Name = "Số điện thoại")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Display(Name = "Phương thức thanh toán")]
    public string PaymentMethod { get; set; } = "Cash";
}

public sealed class StaffSalesPageViewModel
{
    public IReadOnlyList<StaffShowtimeOptionViewModel> Showtimes { get; set; } = [];
    public StaffShowtimeOptionViewModel? SelectedShowtime { get; set; }
    public IReadOnlyList<StaffSeatRowViewModel> SeatRows { get; set; } = [];
    public StaffSaleFormViewModel Form { get; set; } = new();
    public bool CanSell { get; set; }
}

public sealed class StaffShowtimeFilterViewModel
{
    [Display(Name = "Từ khóa")]
    public string? Search { get; set; }

    [Display(Name = "Ngày chiếu")]
    public string? Date { get; set; }

    [Display(Name = "Trạng thái")]
    public string Status { get; set; } = "all";
}

public sealed class StaffShowtimesPageViewModel
{
    public StaffShowtimeFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<StaffShowtimeOptionViewModel> Showtimes { get; set; } = [];
}

public sealed class StaffTicketFilterViewModel
{
    [Display(Name = "Ngày")]
    public string Date { get; set; } = string.Empty;

    [Display(Name = "Mã vé")]
    public string? TicketCode { get; set; }

    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [Display(Name = "Phim")]
    public int? MovieId { get; set; }

    [Display(Name = "Thanh toán")]
    public string PaymentMethod { get; set; } = string.Empty;

    [Display(Name = "Trạng thái")]
    public string Status { get; set; } = string.Empty;
}

public sealed class StaffTicketsPageViewModel
{
    public StaffTicketFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<SelectListItem> MovieOptions { get; set; } = [];
    public IReadOnlyList<TicketListItemViewModel> Tickets { get; set; } = [];
}

public sealed class PrintTicketViewModel
{
    public string TicketCode { get; set; } = string.Empty;
    public string MovieTitle { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PaymentMethodText { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public string SellerUsername { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public string BackPath { get; set; } = "/staff/tickets";
}
