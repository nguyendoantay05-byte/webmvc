using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class DisabledRoomCatalogStore : IRoomCatalogStore
{
    public bool IsEnabled => false;

    public IReadOnlyList<Room> GetAll()
    {
        return [];
    }

    public void Sync(IEnumerable<Room> rooms)
    {
    }
}
