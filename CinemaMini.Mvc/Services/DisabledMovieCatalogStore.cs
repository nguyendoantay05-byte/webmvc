using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class DisabledMovieCatalogStore : IMovieCatalogStore
{
    public bool IsEnabled => false;

    public IReadOnlyList<Movie> GetAll()
    {
        return [];
    }

    public void Sync(IEnumerable<Movie> movies)
    {
    }
}
