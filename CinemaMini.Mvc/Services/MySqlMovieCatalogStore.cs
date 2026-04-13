using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlMovieCatalogStore : IMovieCatalogStore
{
    private readonly string _connectionString;
    private readonly object _syncRoot = new();
    private bool _initialized;

    public MySqlMovieCatalogStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho module phim.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL cho module phim.");
        }

        _connectionString = connectionString;
    }

    public bool IsEnabled => true;

    public IReadOnlyList<Movie> GetAll()
    {
        EnsureTableReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, title, genre, duration_minutes, description_html, poster_path, is_active, created_at_utc, updated_at_utc
            FROM movies
            ORDER BY updated_at_utc DESC, id DESC;
            """;

        using var reader = command.ExecuteReader();
        var items = new List<Movie>();
        while (reader.Read())
        {
            var posterPathOrdinal = reader.GetOrdinal("poster_path");
            items.Add(new Movie
            {
                Id = reader.GetInt32("id"),
                Title = reader.GetString("title"),
                Genre = reader.GetString("genre"),
                DurationMinutes = reader.GetInt32("duration_minutes"),
                DescriptionHtml = reader.GetString("description_html"),
                PosterPath = reader.IsDBNull(posterPathOrdinal) ? null : reader.GetString(posterPathOrdinal),
                IsActive = ReadBoolean(reader, "is_active"),
                CreatedAtUtc = reader.GetDateTime("created_at_utc"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc"),
            });
        }

        return items;
    }

    public void Sync(IEnumerable<Movie> movies)
    {
        EnsureTableReady();

        var items = movies
            .Select(movie => new Movie
            {
                Id = movie.Id,
                Title = movie.Title,
                Genre = movie.Genre,
                DurationMinutes = movie.DurationMinutes,
                DescriptionHtml = movie.DescriptionHtml,
                PosterPath = movie.PosterPath,
                IsActive = movie.IsActive,
                CreatedAtUtc = movie.CreatedAtUtc,
                UpdatedAtUtc = movie.UpdatedAtUtc,
            })
            .ToList();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var existingIds = new HashSet<int>();
        using (var selectIdsCommand = connection.CreateCommand())
        {
            selectIdsCommand.Transaction = transaction;
            selectIdsCommand.CommandText = "SELECT id FROM movies;";
            using var reader = selectIdsCommand.ExecuteReader();
            while (reader.Read())
            {
                existingIds.Add(reader.GetInt32(0));
            }
        }

        foreach (var movie in items)
        {
            using var upsertCommand = connection.CreateCommand();
            upsertCommand.Transaction = transaction;
            upsertCommand.CommandText = """
                INSERT INTO movies (
                    id, title, genre, duration_minutes, description_html, poster_path, is_active, created_at_utc, updated_at_utc
                )
                VALUES (
                    @id, @title, @genre, @durationMinutes, @descriptionHtml, @posterPath, @isActive, @createdAtUtc, @updatedAtUtc
                )
                ON DUPLICATE KEY UPDATE
                    title = VALUES(title),
                    genre = VALUES(genre),
                    duration_minutes = VALUES(duration_minutes),
                    description_html = VALUES(description_html),
                    poster_path = VALUES(poster_path),
                    is_active = VALUES(is_active),
                    created_at_utc = VALUES(created_at_utc),
                    updated_at_utc = VALUES(updated_at_utc);
                """;
            BindMovie(upsertCommand, movie);
            upsertCommand.ExecuteNonQuery();
        }

        foreach (var staleId in existingIds.Where(id => items.All(movie => movie.Id != id)))
        {
            using var deleteCommand = connection.CreateCommand();
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM movies WHERE id = @id;";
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
                CREATE TABLE IF NOT EXISTS movies (
                    id INT NOT NULL AUTO_INCREMENT,
                    title VARCHAR(120) NOT NULL,
                    genre VARCHAR(80) NOT NULL,
                    duration_minutes INT NOT NULL,
                    description_html TEXT NOT NULL,
                    poster_path VARCHAR(255) NULL,
                    is_active BIT(1) NOT NULL DEFAULT b'1',
                    created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                    PRIMARY KEY (id),
                    KEY ix_movies_title (title),
                    KEY ix_movies_is_active (is_active)
                ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                """;
            command.ExecuteNonQuery();

            _initialized = true;
        }
    }

    private static void BindMovie(MySqlCommand command, Movie movie)
    {
        command.Parameters.AddWithValue("@id", movie.Id);
        command.Parameters.AddWithValue("@title", movie.Title);
        command.Parameters.AddWithValue("@genre", movie.Genre);
        command.Parameters.AddWithValue("@durationMinutes", movie.DurationMinutes);
        command.Parameters.AddWithValue("@descriptionHtml", movie.DescriptionHtml);
        command.Parameters.AddWithValue("@posterPath", string.IsNullOrWhiteSpace(movie.PosterPath) ? DBNull.Value : movie.PosterPath);
        command.Parameters.AddWithValue("@isActive", movie.IsActive);
        command.Parameters.AddWithValue("@createdAtUtc", movie.CreatedAtUtc);
        command.Parameters.AddWithValue("@updatedAtUtc", movie.UpdatedAtUtc);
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
