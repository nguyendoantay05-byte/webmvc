using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface ITicketCatalogStore
{
    bool IsEnabled { get; }
    IReadOnlyList<Ticket> GetAll();
    void Sync(AppState state);
}
