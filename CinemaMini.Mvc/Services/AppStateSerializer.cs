using System.Text;
using System.Text.Json;
using CinemaMini.Mvc.Models;

namespace CinemaMini.Mvc.Services;

internal static class AppStateSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static AppState Deserialize(string json)
    {
        return JsonSerializer.Deserialize<AppState>(json, JsonOptions)
            ?? throw new InvalidOperationException("Không thể đọc dữ liệu trạng thái ứng dụng.");
    }

    public static string Serialize(AppState state)
    {
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    public static AppState? DeserializeFileIfExists(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var json = File.ReadAllText(path, Encoding.UTF8);
        return Deserialize(json);
    }

    public static void SerializeToFile(string path, AppState state)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, Serialize(state), new UTF8Encoding(false));
    }
}
