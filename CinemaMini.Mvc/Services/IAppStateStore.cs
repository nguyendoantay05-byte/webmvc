using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public interface IAppStateStore
{
    AppState? Load();
    void Save(AppState state);
}
