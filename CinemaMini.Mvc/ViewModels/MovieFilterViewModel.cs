using System.ComponentModel.DataAnnotations;

namespace CinemaMini.Mvc.ViewModels;

public sealed class MovieFilterViewModel
{
    [Display(Name = "Từ khóa")]
    public string? Search { get; set; }

    [Display(Name = "Thể loại")]
    public string? Genre { get; set; }

    [Display(Name = "Trạng thái")]
    public string Status { get; set; } = "all";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;
}
