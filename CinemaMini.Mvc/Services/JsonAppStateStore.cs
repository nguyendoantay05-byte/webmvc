using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

public sealed class JsonAppStateStore : IAppStateStore
{
    private readonly string _stateFilePath;

    public JsonAppStateStore(IWebHostEnvironment environment, AppStateStoreOptions options)
    {
        _stateFilePath = ResolvePath(environment.ContentRootPath, options.JsonStatePath);
    }

    public AppState? Load()
    {
        return AppStateSerializer.DeserializeFileIfExists(_stateFilePath);
    }

    public void Save(AppState state)
    {
        AppStateSerializer.SerializeToFile(_stateFilePath, state);
    }

    internal static string ResolvePath(string contentRootPath, string relativeOrAbsolutePath)
    {
        if (Path.IsPathRooted(relativeOrAbsolutePath))
        {
            return relativeOrAbsolutePath;
        }

        var normalized = relativeOrAbsolutePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        return Path.Combine(contentRootPath, normalized);
    }
}
