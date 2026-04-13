using System.Text.RegularExpressions;
using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlAppStateStore : IAppStateStore
{
    private const string StateTableName = "app_state_store";

    private readonly string _connectionString;
    private readonly string? _legacyJsonPath;
    private readonly object _bootstrapLock = new();
    private bool _initialized;

    public MySqlAppStateStore(IWebHostEnvironment environment, AppStateStoreOptions options, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho bản MVC.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL.");
        }

        _connectionString = connectionString;
        if (!string.IsNullOrWhiteSpace(options.LegacyJsonImportPath))
        {
            _legacyJsonPath = JsonAppStateStore.ResolvePath(environment.ContentRootPath, options.LegacyJsonImportPath);
        }
    }

    public AppState? Load()
    {
        EnsureDatabaseReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT state_json FROM {StateTableName} WHERE id = 1 LIMIT 1;";
        var result = command.ExecuteScalar() as string;
        if (!string.IsNullOrWhiteSpace(result))
        {
            return AppStateSerializer.Deserialize(result);
        }

        var legacyState = string.IsNullOrWhiteSpace(_legacyJsonPath)
            ? null
            : AppStateSerializer.DeserializeFileIfExists(_legacyJsonPath);

        if (legacyState is not null)
        {
            Save(legacyState);
        }

        return legacyState;
    }

    public void Save(AppState state)
    {
        EnsureDatabaseReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT INTO {StateTableName} (id, state_json, updated_at)
            VALUES (1, @stateJson, UTC_TIMESTAMP())
            ON DUPLICATE KEY UPDATE
                state_json = VALUES(state_json),
                updated_at = UTC_TIMESTAMP();
            """;
        command.Parameters.AddWithValue("@stateJson", AppStateSerializer.Serialize(state));
        command.ExecuteNonQuery();
    }

    private void EnsureDatabaseReady()
    {
        if (_initialized)
        {
            return;
        }

        lock (_bootstrapLock)
        {
            if (_initialized)
            {
                return;
            }

            var builder = new MySqlConnectionStringBuilder(_connectionString);
            if (string.IsNullOrWhiteSpace(builder.Server))
            {
                throw new InvalidOperationException("ConnectionStrings:CinemaMiniMySql chưa có Server.");
            }

            if (string.IsNullOrWhiteSpace(builder.UserID))
            {
                throw new InvalidOperationException("ConnectionStrings:CinemaMiniMySql chưa có User ID.");
            }

            if (string.IsNullOrWhiteSpace(builder.Database))
            {
                builder.Database = "cinema_mini_mvc";
            }

            var databaseName = builder.Database;
            if (!Regex.IsMatch(databaseName, "^[A-Za-z0-9_]+$"))
            {
                throw new InvalidOperationException("Tên database MySQL chỉ nên gồm chữ cái, số và dấu gạch dưới.");
            }

            var adminBuilder = new MySqlConnectionStringBuilder(builder.ConnectionString)
            {
                Database = string.Empty,
            };

            using (var adminConnection = new MySqlConnection(adminBuilder.ConnectionString))
            {
                adminConnection.Open();
                using var createDatabaseCommand = adminConnection.CreateCommand();
                createDatabaseCommand.CommandText = $"CREATE DATABASE IF NOT EXISTS `{databaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;";
                createDatabaseCommand.ExecuteNonQuery();
            }

            using (var connection = new MySqlConnection(builder.ConnectionString))
            {
                connection.Open();
                using var createTableCommand = connection.CreateCommand();
                createTableCommand.CommandText = $"""
                    CREATE TABLE IF NOT EXISTS {StateTableName} (
                        id TINYINT NOT NULL PRIMARY KEY,
                        state_json LONGTEXT NOT NULL,
                        updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                createTableCommand.ExecuteNonQuery();
            }

            _initialized = true;
        }
    }
}
