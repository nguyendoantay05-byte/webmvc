using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlUserCatalogStore : IUserCatalogStore
{
    private readonly string _connectionString;
    private readonly object _syncRoot = new();
    private bool _initialized;

    public MySqlUserCatalogStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho module tài khoản.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL cho module tài khoản.");
        }

        _connectionString = connectionString;
    }

    public bool IsEnabled => true;

    public IReadOnlyList<UserAccount> GetAll()
    {
        EnsureTablesReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, full_name, username, password_hash, role_id, is_active
            FROM users
            ORDER BY role_id ASC, id ASC;
            """;

        using var reader = command.ExecuteReader();
        var items = new List<UserAccount>();
        while (reader.Read())
        {
            items.Add(new UserAccount
            {
                Id = reader.GetInt32("id"),
                FullName = reader.GetString("full_name"),
                Username = reader.GetString("username"),
                PasswordHash = reader.GetString("password_hash"),
                Role = (AppRole)reader.GetByte("role_id"),
                IsActive = ReadBoolean(reader, "is_active"),
            });
        }

        return items;
    }

    public void Sync(IEnumerable<UserAccount> users)
    {
        EnsureTablesReady();

        var items = users
            .Select(user => new UserAccount
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                PasswordHash = user.PasswordHash,
                Role = user.Role,
                IsActive = user.IsActive,
            })
            .ToList();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        EnsureRolesSeeded(connection, transaction);

        foreach (var user in items)
        {
            using var upsertCommand = connection.CreateCommand();
            upsertCommand.Transaction = transaction;
            upsertCommand.CommandText = """
                INSERT INTO users (
                    id, role_id, full_name, username, password_hash, is_active
                )
                VALUES (
                    @id, @roleId, @fullName, @username, @passwordHash, @isActive
                )
                ON DUPLICATE KEY UPDATE
                    role_id = VALUES(role_id),
                    full_name = VALUES(full_name),
                    username = VALUES(username),
                    password_hash = VALUES(password_hash),
                    is_active = VALUES(is_active);
                """;
            upsertCommand.Parameters.AddWithValue("@id", user.Id);
            upsertCommand.Parameters.AddWithValue("@roleId", (byte)user.Role);
            upsertCommand.Parameters.AddWithValue("@fullName", user.FullName);
            upsertCommand.Parameters.AddWithValue("@username", user.Username);
            upsertCommand.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
            upsertCommand.Parameters.AddWithValue("@isActive", user.IsActive);
            upsertCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void EnsureTablesReady()
    {
        if (_initialized)
        {
            return;
        }

        lock (_syncRoot)
        {
            if (_initialized)
            {
                return;
            }

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using (var roleCommand = connection.CreateCommand())
            {
                roleCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS roles (
                        id TINYINT UNSIGNED NOT NULL,
                        role_name VARCHAR(30) NOT NULL,
                        display_name VARCHAR(50) NOT NULL,
                        PRIMARY KEY (id),
                        UNIQUE KEY uk_roles_role_name (role_name)
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                roleCommand.ExecuteNonQuery();
            }

            using (var userCommand = connection.CreateCommand())
            {
                userCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS users (
                        id INT NOT NULL AUTO_INCREMENT,
                        role_id TINYINT UNSIGNED NOT NULL,
                        full_name VARCHAR(120) NOT NULL,
                        username VARCHAR(50) NOT NULL,
                        password_hash VARCHAR(255) NOT NULL,
                        is_active BIT(1) NOT NULL DEFAULT b'1',
                        created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                        PRIMARY KEY (id),
                        UNIQUE KEY uk_users_username (username),
                        KEY ix_users_role_id (role_id),
                        CONSTRAINT fk_users_roles FOREIGN KEY (role_id) REFERENCES roles (id)
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                userCommand.ExecuteNonQuery();
            }

            EnsureRolesSeeded(connection, transaction: null);
            _initialized = true;
        }
    }

    private static void EnsureRolesSeeded(MySqlConnection connection, MySqlTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT IGNORE INTO roles (id, role_name, display_name)
            VALUES
                (1, 'Admin', 'Quản trị viên'),
                (2, 'Staff', 'Nhân viên');
            """;
        command.ExecuteNonQuery();
    }

    private static bool ReadBoolean(MySqlDataReader reader, string columnName)
    {
        var value = reader.GetValue(reader.GetOrdinal(columnName));
        return value switch
        {
            bool booleanValue => booleanValue,
            byte byteValue => byteValue != 0,
            sbyte sbyteValue => sbyteValue != 0,
            short shortValue => shortValue != 0,
            int intValue => intValue != 0,
            long longValue => longValue != 0,
            _ => Convert.ToBoolean(value),
        };
    }
}
