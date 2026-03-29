using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaMini.Mvc.ViewModels;

public sealed class ShowtimeFilterViewModel
{
    public string? Search { get; set; }
    public string Status { get; set; } = "all";
}

public sealed class ShowtimeFormViewModel
{
    [Display(Name = "Phim")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phim.")]
    public int MovieId { get; set; }

    [Display(Name = "Phòng")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phòng.")]
    public int RoomId { get; set; }

    [Display(Name = "Ngày giờ chiếu")]
    [DataType(DataType.DateTime)]
    public DateTime StartAt { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(19);

    [Display(Name = "Giá vé cơ bản")]
    [Range(typeof(decimal), "1000", "10000000", ErrorMessage = "Giá vé phải lớn hơn 1.000.")]
    public decimal BasePrice { get; set; } = 90000;

    [Display(Name = "Trạng thái")]
    public string Status { get; set; } = "Upcoming";
}

public sealed class ShowtimeIndexViewModel
{
    public ShowtimeFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<ShowtimeListItemViewModel> Showtimes { get; set; } = [];
}

public sealed class ShowtimeListItemViewModel
{
    public int Id { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public decimal BasePrice { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public int SoldCount { get; set; }
}

public sealed class ShowtimeFormPageViewModel
{
    public int? ShowtimeId { get; set; }
    public ShowtimeFormViewModel Form { get; set; } = new();
    public IReadOnlyList<SelectListItem> MovieOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> RoomOptions { get; set; } = [];
    public bool IsEdit { get; set; }
    public bool LockCoreFields { get; set; }
    public string CurrentStatusText { get; set; } = string.Empty;
}
