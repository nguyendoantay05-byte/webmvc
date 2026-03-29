using System.ComponentModel.DataAnnotations;

namespace CinemaMini.Mvc.ViewModels;

public sealed class RoomFormViewModel
{
    [Required(ErrorMessage = "Tên phòng là bắt buộc.")]
    [StringLength(50, ErrorMessage = "Tên phòng tối đa 50 ký tự.")]
    [Display(Name = "Tên phòng")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "Số hàng ghế từ 1 đến 12.")]
    [Display(Name = "Số hàng")]
    public int RowCount { get; set; } = 5;

    [Range(1, 20, ErrorMessage = "Số cột ghế từ 1 đến 20.")]
    [Display(Name = "Số cột")]
    public int ColumnCount { get; set; } = 6;

    [Display(Name = "Ghế bảo trì")]
    public string MaintenanceSeatCodes { get; set; } = string.Empty;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;
}

public sealed class RoomIndexViewModel
{
    public IReadOnlyList<RoomListItemViewModel> Rooms { get; set; } = [];
}

public sealed class RoomListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int RowCount { get; set; }
    public int ColumnCount { get; set; }
    public int TotalSeats { get; set; }
    public int MaintenanceSeats { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<string> SeatCodes { get; set; } = [];
    public IReadOnlySet<string> MaintenanceSeatCodes { get; set; } = new HashSet<string>();
}
