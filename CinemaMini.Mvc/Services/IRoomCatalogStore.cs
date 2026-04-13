using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface IRoomCatalogStore
{
    bool IsEnabled { get; }
    IReadOnlyList<Room> GetAll();
    void Sync(IEnumerable<Room> rooms);
}
