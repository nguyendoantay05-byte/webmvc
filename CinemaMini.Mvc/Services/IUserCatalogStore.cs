using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface IUserCatalogStore
{
    bool IsEnabled { get; }
    IReadOnlyList<UserAccount> GetAll();
    void Sync(IEnumerable<UserAccount> users);
}
