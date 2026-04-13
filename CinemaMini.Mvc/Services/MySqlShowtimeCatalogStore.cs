using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlShowtimeCatalogStore : IShowtimeCatalogStore
{
    private readonly string _connectionString;
    private readonly object _syncRoot = new();
    private bool _initialized;

    public MySqlShowtimeCatalogStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho module lịch chiếu.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL cho module lịch chiếu.");
        }

        _connectionString = connectionString;
    }

    public bool IsEnabled => true;

    public IReadOnlyList<Showtime> GetAll()
    {
        EnsureTableReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, movie_id, room_id, start_at_utc, base_price, status, created_at_utc, updated_at_utc
            FROM showtimes
            ORDER BY start_at_utc ASC, id ASC;
            """;

        using var reader = command.ExecuteReader();
        var items = new List<Showtime>();
        while (reader.Read())
        {
            items.Add(new Showtime
            {
                Id = reader.GetInt32("id"),
                MovieId = reader.GetInt32("movie_id"),
                RoomId = reader.GetInt32("room_id"),
                StartAt = reader.GetDateTime("start_at_utc"),
                BasePrice = reader.GetDecimal("base_price"),
                Status = (ShowtimeStatus)reader.GetByte("status"),
                CreatedAtUtc = reader.GetDateTime("created_at_utc"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc"),
            });
        }

        return items;
    }

    public void Sync(IEnumerable<Showtime> showtimes)
    {
        EnsureTableReady();

        var items = showtimes
            .Select(showtime => new Showtime
            {
                Id = showtime.Id,
                MovieId = showtime.MovieId,
                RoomId = showtime.RoomId,
                StartAt = showtime.StartAt,
                BasePrice = showtime.BasePrice,
                Status = showtime.Status,
                CreatedAtUtc = showtime.CreatedAtUtc,
                UpdatedAtUtc = showtime.UpdatedAtUtc,
            })
            .ToList();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var existingIds = new HashSet<int>();
        using (var selectIdsCommand = connection.CreateCommand())
        {
            selectIdsCommand.Transaction = transaction;
            selectIdsCommand.CommandText = "SELECT id FROM showtimes;";
            using var reader = selectIdsCommand.ExecuteReader();
            while (reader.Read())
            {
                existingIds.Add(reader.GetInt32(0));
            }
        }

        foreach (var showtime in items)
        {
            using var upsertCommand = connection.CreateCommand();
            upsertCommand.Transaction = transaction;
            upsertCommand.CommandText = """
                INSERT INTO showtimes (
                    id, movie_id, room_id, start_at_utc, base_price, status, created_at_utc, updated_at_utc
                )
                VALUES (
                    @id, @movieId, @roomId, @startAtUtc, @basePrice, @status, @createdAtUtc, @updatedAtUtc
                )
                ON DUPLICATE KEY UPDATE
                    movie_id = VALUES(movie_id),
                    room_id = VALUES(room_id),
                    start_at_utc = VALUES(start_at_utc),
                    base_price = VALUES(base_price),
                    status = VALUES(status),
                    created_at_utc = VALUES(created_at_utc),
                    updated_at_utc = VALUES(updated_at_utc);
                """;
            upsertCommand.Parameters.AddWithValue("@id", showtime.Id);
            upsertCommand.Parameters.AddWithValue("@movieId", showtime.MovieId);
            upsertCommand.Parameters.AddWithValue("@roomId", showtime.RoomId);
            upsertCommand.Parameters.AddWithValue("@startAtUtc", showtime.StartAt);
            upsertCommand.Parameters.AddWithValue("@basePrice", showtime.BasePrice);
            upsertCommand.Parameters.AddWithValue("@status", (byte)showtime.Status);
            upsertCommand.Parameters.AddWithValue("@createdAtUtc", showtime.CreatedAtUtc);
            upsertCommand.Parameters.AddWithValue("@updatedAtUtc", showtime.UpdatedAtUtc);
            upsertCommand.ExecuteNonQuery();
        }

        foreach (var staleId in existingIds.Where(id => items.All(showtime => showtime.Id != id)))
        {
            using var deleteCommand = connection.CreateCommand();
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM showtimes WHERE id = @id;";
            deleteCommand.Parameters.AddWithValue("@id", staleId);
            deleteCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void EnsureTableReady()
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

            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS showtimes (
                    id INT NOT NULL AUTO_INCREMENT,
                    movie_id INT NOT NULL,
                    room_id INT NOT NULL,
                    start_at_utc DATETIME NOT NULL,
                    base_price DECIMAL(12,2) NOT NULL,
                    status TINYINT UNSIGNED NOT NULL DEFAULT 1,
                    created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                    PRIMARY KEY (id),
                    KEY ix_showtimes_movie_id (movie_id),
                    KEY ix_showtimes_room_start (room_id, start_at_utc),
                    KEY ix_showtimes_status (status),
                    CONSTRAINT fk_showtimes_movies FOREIGN KEY (movie_id) REFERENCES movies (id),
                    CONSTRAINT fk_showtimes_rooms FOREIGN KEY (room_id) REFERENCES rooms (id)
                ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                """;
            command.ExecuteNonQuery();

            _initialized = true;
        }
    }
}
