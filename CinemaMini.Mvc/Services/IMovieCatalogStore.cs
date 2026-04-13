using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface IMovieCatalogStore
{
    bool IsEnabled { get; }
    IReadOnlyList<Movie> GetAll();
    void Sync(IEnumerable<Movie> movies);
}
