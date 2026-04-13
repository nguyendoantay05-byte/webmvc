namespace CinemaMini.Mvc.Services;

public sealed class AppStateStoreOptions
{
    public string Provider { get; set; } = "Json";
    public string JsonStatePath { get; set; } = "App_Data/cinema-mvc-state.json";
    public string? LegacyJsonImportPath { get; set; } = "App_Data/cinema-mvc-state.json";
}
