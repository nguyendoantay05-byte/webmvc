using System.ComponentModel.DataAnnotations;

namespace CinemaMini.Mvc.ViewModels;

public sealed class StaffAccountFormViewModel
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(120, ErrorMessage = "Họ tên tối đa 120 ký tự.")]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập tối đa 50 ký tự.")]
    [Display(Name = "Tên đăng nhập")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Mật khẩu")]
    [StringLength(50, MinimumLength = 6, ErrorMessage = "Mật khẩu từ 6 đến 50 ký tự.")]
    public string? Password { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;
}

public sealed class StaffAccountIndexViewModel
{
    public IReadOnlyList<StaffAccountListItemViewModel> StaffAccounts { get; set; } = [];
}

public sealed class StaffAccountListItemViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
