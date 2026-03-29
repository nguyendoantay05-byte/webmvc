using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.ViewModels;

public sealed class MovieIndexViewModel
{
    public MovieFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<Movie> Movies { get; set; } = [];
    public IReadOnlyList<string> Genres { get; set; } = [];
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int StartItem => TotalCount == 0 ? 0 : ((Filter.Page - 1) * Filter.PageSize) + 1;
    public int EndItem => Math.Min(Filter.Page * Filter.PageSize, TotalCount);
    public bool HasPreviousPage => Filter.Page > 1;
    public bool HasNextPage => Filter.Page < TotalPages;
}
