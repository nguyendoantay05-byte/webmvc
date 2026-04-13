using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlRoomCatalogStore : IRoomCatalogStore
{
    private readonly string _connectionString;
    private readonly object _syncRoot = new();
    private bool _initialized;

    public MySqlRoomCatalogStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho module phòng.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL cho module phòng.");
        }

        _connectionString = connectionString;
    }

    public bool IsEnabled => true;

    public IReadOnlyList<Room> GetAll()
    {
        EnsureTablesReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        var rooms = new List<Room>();
        using (var roomCommand = connection.CreateCommand())
        {
            roomCommand.CommandText = """
                SELECT id, name, row_count, column_count, is_active, created_at_utc, updated_at_utc
                FROM rooms
                ORDER BY name ASC, id ASC;
                """;

            using var reader = roomCommand.ExecuteReader();
            while (reader.Read())
            {
                rooms.Add(new Room
                {
                    Id = reader.GetInt32("id"),
                    Name = reader.GetString("name"),
                    RowCount = reader.GetInt32("row_count"),
                    ColumnCount = reader.GetInt32("column_count"),
                    IsActive = ReadBoolean(reader, "is_active"),
                    CreatedAtUtc = reader.GetDateTime("created_at_utc"),
                    UpdatedAtUtc = reader.GetDateTime("updated_at_utc"),
                });
            }
        }

        var maintenanceMap = new Dictionary<int, List<string>>();
        using (var seatCommand = connection.CreateCommand())
        {
            seatCommand.CommandText = """
                SELECT room_id, seat_code
                FROM seats
                WHERE is_maintenance = b'1'
                ORDER BY room_id ASC, seat_code ASC;
                """;

            using var seatReader = seatCommand.ExecuteReader();
            while (seatReader.Read())
            {
                var roomId = seatReader.GetInt32("room_id");
                if (!maintenanceMap.TryGetValue(roomId, out var seatCodes))
                {
                    seatCodes = [];
                    maintenanceMap[roomId] = seatCodes;
                }

                seatCodes.Add(seatReader.GetString("seat_code"));
            }
        }

        foreach (var room in rooms)
        {
            room.MaintenanceSeatCodes = maintenanceMap.TryGetValue(room.Id, out var seatCodes)
                ? seatCodes
                : [];
        }

        return rooms;
    }

    public void Sync(IEnumerable<Room> rooms)
    {
        EnsureTablesReady();

        var items = rooms
            .Select(room => new Room
            {
                Id = room.Id,
                Name = room.Name,
                RowCount = room.RowCount,
                ColumnCount = room.ColumnCount,
                MaintenanceSeatCodes = room.MaintenanceSeatCodes
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .Select(code => code.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                IsActive = room.IsActive,
                CreatedAtUtc = room.CreatedAtUtc,
                UpdatedAtUtc = room.UpdatedAtUtc,
            })
            .ToList();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var existingRoomIds = new HashSet<int>();
        using (var selectIdsCommand = connection.CreateCommand())
        {
            selectIdsCommand.Transaction = transaction;
            selectIdsCommand.CommandText = "SELECT id FROM rooms;";
            using var reader = selectIdsCommand.ExecuteReader();
            while (reader.Read())
            {
                existingRoomIds.Add(reader.GetInt32(0));
            }
        }

        foreach (var room in items)
        {
            using (var upsertRoomCommand = connection.CreateCommand())
            {
                upsertRoomCommand.Transaction = transaction;
                upsertRoomCommand.CommandText = """
                    INSERT INTO rooms (
                        id, name, row_count, column_count, is_active, created_at_utc, updated_at_utc
                    )
                    VALUES (
                        @id, @name, @rowCount, @columnCount, @isActive, @createdAtUtc, @updatedAtUtc
                    )
                    ON DUPLICATE KEY UPDATE
                        name = VALUES(name),
                        row_count = VALUES(row_count),
                        column_count = VALUES(column_count),
                        is_active = VALUES(is_active),
                        created_at_utc = VALUES(created_at_utc),
                        updated_at_utc = VALUES(updated_at_utc);
                    """;
                BindRoom(upsertRoomCommand, room);
                upsertRoomCommand.ExecuteNonQuery();
            }

            var existingSeatCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var selectSeatCodesCommand = connection.CreateCommand())
            {
                selectSeatCodesCommand.Transaction = transaction;
                selectSeatCodesCommand.CommandText = """
                    SELECT seat_code
                    FROM seats
                    WHERE room_id = @roomId;
                    """;
                selectSeatCodesCommand.Parameters.AddWithValue("@roomId", room.Id);

                using var reader = selectSeatCodesCommand.ExecuteReader();
                while (reader.Read())
                {
                    existingSeatCodes.Add(reader.GetString("seat_code"));
                }
            }

            var seats = BuildSeats(room).ToList();
            foreach (var seat in seats)
            {
                using var upsertSeatCommand = connection.CreateCommand();
                upsertSeatCommand.Transaction = transaction;
                upsertSeatCommand.CommandText = """
                    INSERT INTO seats (
                        room_id, seat_code, row_label, seat_number, is_active, is_maintenance, created_at_utc, updated_at_utc
                    )
                    VALUES (
                        @roomId, @seatCode, @rowLabel, @seatNumber, @isActive, @isMaintenance, @createdAtUtc, @updatedAtUtc
                    )
                    ON DUPLICATE KEY UPDATE
                        row_label = VALUES(row_label),
                        seat_number = VALUES(seat_number),
                        is_active = VALUES(is_active),
                        is_maintenance = VALUES(is_maintenance),
                        updated_at_utc = VALUES(updated_at_utc);
                    """;
                upsertSeatCommand.Parameters.AddWithValue("@roomId", room.Id);
                upsertSeatCommand.Parameters.AddWithValue("@seatCode", seat.SeatCode);
                upsertSeatCommand.Parameters.AddWithValue("@rowLabel", seat.RowLabel);
                upsertSeatCommand.Parameters.AddWithValue("@seatNumber", seat.SeatNumber);
                upsertSeatCommand.Parameters.AddWithValue("@isActive", room.IsActive);
                upsertSeatCommand.Parameters.AddWithValue("@isMaintenance", seat.IsMaintenance);
                upsertSeatCommand.Parameters.AddWithValue("@createdAtUtc", room.CreatedAtUtc);
                upsertSeatCommand.Parameters.AddWithValue("@updatedAtUtc", room.UpdatedAtUtc);
                upsertSeatCommand.ExecuteNonQuery();
            }

            var currentSeatCodes = seats
                .Select(seat => seat.SeatCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var staleSeatCode in existingSeatCodes.Where(code => !currentSeatCodes.Contains(code)))
            {
                using var deleteSeatCommand = connection.CreateCommand();
                deleteSeatCommand.Transaction = transaction;
                deleteSeatCommand.CommandText = """
                    DELETE FROM seats
                    WHERE room_id = @roomId AND seat_code = @seatCode;
                    """;
                deleteSeatCommand.Parameters.AddWithValue("@roomId", room.Id);
                deleteSeatCommand.Parameters.AddWithValue("@seatCode", staleSeatCode);
                deleteSeatCommand.ExecuteNonQuery();
            }
        }

        foreach (var staleRoomId in existingRoomIds.Where(id => items.All(room => room.Id != id)))
        {
            using var deleteRoomCommand = connection.CreateCommand();
            deleteRoomCommand.Transaction = transaction;
            deleteRoomCommand.CommandText = "DELETE FROM rooms WHERE id = @roomId;";
            deleteRoomCommand.Parameters.AddWithValue("@roomId", staleRoomId);
            deleteRoomCommand.ExecuteNonQuery();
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

            using (var roomCommand = connection.CreateCommand())
            {
                roomCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS rooms (
                        id INT NOT NULL AUTO_INCREMENT,
                        name VARCHAR(80) NOT NULL,
                        row_count INT NOT NULL,
                        column_count INT NOT NULL,
                        is_active BIT(1) NOT NULL DEFAULT b'1',
                        created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                        PRIMARY KEY (id),
                        UNIQUE KEY uk_rooms_name (name)
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                roomCommand.ExecuteNonQuery();
            }

            using (var seatCommand = connection.CreateCommand())
            {
                seatCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS seats (
                        id INT NOT NULL AUTO_INCREMENT,
                        room_id INT NOT NULL,
                        seat_code VARCHAR(10) NOT NULL,
                        row_label VARCHAR(5) NOT NULL,
                        seat_number INT NOT NULL,
                        is_active BIT(1) NOT NULL DEFAULT b'1',
                        is_maintenance BIT(1) NOT NULL DEFAULT b'0',
                        created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                        PRIMARY KEY (id),
                        UNIQUE KEY uk_seats_room_seat_code (room_id, seat_code),
                        UNIQUE KEY uk_seats_room_position (room_id, row_label, seat_number),
                        KEY ix_seats_room_id (room_id),
                        CONSTRAINT fk_seats_rooms FOREIGN KEY (room_id) REFERENCES rooms (id) ON DELETE CASCADE
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                seatCommand.ExecuteNonQuery();
            }

            _initialized = true;
        }
    }

    private static void BindRoom(MySqlCommand command, Room room)
    {
        command.Parameters.AddWithValue("@id", room.Id);
        command.Parameters.AddWithValue("@name", room.Name);
        command.Parameters.AddWithValue("@rowCount", room.RowCount);
        command.Parameters.AddWithValue("@columnCount", room.ColumnCount);
        command.Parameters.AddWithValue("@isActive", room.IsActive);
        command.Parameters.AddWithValue("@createdAtUtc", room.CreatedAtUtc);
        command.Parameters.AddWithValue("@updatedAtUtc", room.UpdatedAtUtc);
    }

    private static IEnumerable<(string SeatCode, string RowLabel, int SeatNumber, bool IsMaintenance)> BuildSeats(Room room)
    {
        var maintenanceSet = room.MaintenanceSeatCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var row = 0; row < room.RowCount; row++)
        {
            var rowLabel = ((char)('A' + row)).ToString();
            for (var seatNumber = 1; seatNumber <= room.ColumnCount; seatNumber++)
            {
                var seatCode = $"{rowLabel}{seatNumber}";
                yield return (seatCode, rowLabel, seatNumber, maintenanceSet.Contains(seatCode));
            }
        }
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
