using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface IShowtimeCatalogStore
{
    bool IsEnabled { get; }
    IReadOnlyList<Showtime> GetAll();
    void Sync(IEnumerable<Showtime> showtimes);
}
