using System.ComponentModel.DataAnnotations;

namespace CinemaMini.Mvc.ViewModels;

public sealed class MovieApiRequest
{
    [Required]
    [StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Genre { get; set; } = string.Empty;

    [Range(1, 500)]
    public int DurationMinutes { get; set; }

    public string DescriptionHtml { get; set; } = string.Empty;
    public string? PosterPath { get; set; }
    public bool IsActive { get; set; } = true;
}
