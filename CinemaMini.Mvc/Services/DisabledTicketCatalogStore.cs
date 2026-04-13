using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class DisabledTicketCatalogStore : ITicketCatalogStore
{
    public bool IsEnabled => false;

    public IReadOnlyList<Ticket> GetAll() => [];

    public void Sync(AppState state)
    {
    }
}
