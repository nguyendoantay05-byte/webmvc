using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CinemaMini.Mvc.ViewModels;

public sealed class MovieFormViewModel
{
    [Required(ErrorMessage = "Tên phim là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Tên phim tối đa 120 ký tự.")]
    [Display(Name = "Tên phim")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Thể loại là bắt buộc.")]
    [StringLength(80, ErrorMessage = "Thể loại tối đa 80 ký tự.")]
    [Display(Name = "Thể loại")]
    public string Genre { get; set; } = string.Empty;

    [Range(1, 500, ErrorMessage = "Thời lượng phải từ 1 đến 500 phút.")]
    [Display(Name = "Thời lượng (phút)")]
    public int DurationMinutes { get; set; }

    [Display(Name = "Mô tả")]
    public string DescriptionHtml { get; set; } = string.Empty;

    [Display(Name = "Ảnh nền phim")]
    public IFormFile? PosterFile { get; set; }

    public string? ExistingPosterPath { get; set; }

    [Display(Name = "Đang áp dụng")]
    public bool IsActive { get; set; } = true;
}
