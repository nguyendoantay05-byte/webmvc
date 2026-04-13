using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class DisabledUserCatalogStore : IUserCatalogStore
{
    public bool IsEnabled => false;

    public IReadOnlyList<UserAccount> GetAll() => [];

    public void Sync(IEnumerable<UserAccount> users)
    {
    }
}
