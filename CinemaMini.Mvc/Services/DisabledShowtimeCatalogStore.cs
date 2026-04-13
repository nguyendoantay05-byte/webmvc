using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class DisabledShowtimeCatalogStore : IShowtimeCatalogStore
{
    public bool IsEnabled => false;

    public IReadOnlyList<Showtime> GetAll()
    {
        return [];
    }

    public void Sync(IEnumerable<Showtime> showtimes)
    {
    }
}
