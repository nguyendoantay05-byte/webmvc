using CinemaMini.Mvc.Models;
using MySqlConnector;

namespace CinemaMini.Mvc.Services;

public sealed class MySqlTicketCatalogStore : ITicketCatalogStore
{
    private readonly string _connectionString;
    private readonly object _syncRoot = new();
    private bool _initialized;

    public MySqlTicketCatalogStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Chưa cấu hình ConnectionStrings:CinemaMiniMySql cho module vé.");
        }

        if (connectionString.Contains("__SET_ME__", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Hãy cập nhật mật khẩu thật trong ConnectionStrings:CinemaMiniMySql trước khi bật MySQL cho module vé.");
        }

        _connectionString = connectionString;
    }

    public bool IsEnabled => true;

    public IReadOnlyList<Ticket> GetAll()
    {
        EnsureTablesReady();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                t.id,
                t.ticket_code,
                t.showtime_id,
                s.seat_code,
                c.full_name,
                c.phone_number,
                c.email,
                t.payment_method,
                t.status,
                t.sold_by_user_id,
                t.amount,
                t.sold_at_utc
            FROM tickets t
            INNER JOIN customers c ON c.id = t.customer_id
            INNER JOIN seats s ON s.id = t.seat_id
            ORDER BY t.sold_at_utc DESC, t.id DESC;
            """;

        using var reader = command.ExecuteReader();
        var items = new List<Ticket>();
        while (reader.Read())
        {
            var emailOrdinal = reader.GetOrdinal("email");
            items.Add(new Ticket
            {
                Id = reader.GetInt32("id"),
                TicketCode = reader.GetString("ticket_code"),
                ShowtimeId = reader.GetInt32("showtime_id"),
                SeatCode = reader.GetString("seat_code"),
                CustomerName = reader.GetString("full_name"),
                PhoneNumber = reader.GetString("phone_number"),
                CustomerEmail = reader.IsDBNull(emailOrdinal) ? null : reader.GetString(emailOrdinal),
                PaymentMethod = (PaymentMethod)reader.GetByte("payment_method"),
                Status = (TicketStatus)reader.GetByte("status"),
                SoldByUserId = reader.GetInt32("sold_by_user_id"),
                Amount = reader.GetDecimal("amount"),
                SoldAtUtc = reader.GetDateTime("sold_at_utc"),
            });
        }

        return items;
    }

    public void Sync(AppState state)
    {
        EnsureTablesReady();

        var items = state.Tickets
            .Select(ticket => new Ticket
            {
                Id = ticket.Id,
                TicketCode = ticket.TicketCode,
                ShowtimeId = ticket.ShowtimeId,
                SeatCode = ticket.SeatCode.Trim().ToUpperInvariant(),
                CustomerName = ticket.CustomerName.Trim(),
                PhoneNumber = ticket.PhoneNumber.Trim(),
                CustomerEmail = string.IsNullOrWhiteSpace(ticket.CustomerEmail) ? null : ticket.CustomerEmail.Trim(),
                PaymentMethod = ticket.PaymentMethod,
                Status = ticket.Status,
                SoldByUserId = ticket.SoldByUserId,
                Amount = ticket.Amount,
                SoldAtUtc = ticket.SoldAtUtc,
            })
            .OrderBy(ticket => ticket.Id)
            .ToList();

        using var connection = new MySqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var seatMap = LoadSeatMap(connection, transaction);
        var userIds = LoadUserIds(connection, transaction);
        var customerMap = LoadCustomerMap(connection, transaction);
        var existingTicketIds = LoadExistingTicketIds(connection, transaction);

        foreach (var ticket in items)
        {
            if (!userIds.Contains(ticket.SoldByUserId))
            {
                throw new InvalidOperationException($"Không tìm thấy nhân viên #{ticket.SoldByUserId} trong bảng users để đồng bộ vé.");
            }

            if (!seatMap.TryGetValue((ticket.ShowtimeId, ticket.SeatCode), out var seatId))
            {
                throw new InvalidOperationException($"Không tìm thấy ghế {ticket.SeatCode} cho lịch chiếu #{ticket.ShowtimeId} khi đồng bộ vé.");
            }

            var customerId = EnsureCustomer(connection, transaction, customerMap, ticket);

            using var upsertCommand = connection.CreateCommand();
            upsertCommand.Transaction = transaction;
            upsertCommand.CommandText = """
                INSERT INTO tickets (
                    id, ticket_code, showtime_id, seat_id, customer_id, sold_by_user_id,
                    payment_method, status, amount, sold_at_utc, cancelled_at_utc, created_at_utc, updated_at_utc
                )
                VALUES (
                    @id, @ticketCode, @showtimeId, @seatId, @customerId, @soldByUserId,
                    @paymentMethod, @status, @amount, @soldAtUtc, @cancelledAtUtc, @createdAtUtc, @updatedAtUtc
                )
                ON DUPLICATE KEY UPDATE
                    ticket_code = VALUES(ticket_code),
                    showtime_id = VALUES(showtime_id),
                    seat_id = VALUES(seat_id),
                    customer_id = VALUES(customer_id),
                    sold_by_user_id = VALUES(sold_by_user_id),
                    payment_method = VALUES(payment_method),
                    status = VALUES(status),
                    amount = VALUES(amount),
                    sold_at_utc = VALUES(sold_at_utc),
                    cancelled_at_utc = VALUES(cancelled_at_utc),
                    updated_at_utc = VALUES(updated_at_utc);
                """;
            upsertCommand.Parameters.AddWithValue("@id", ticket.Id);
            upsertCommand.Parameters.AddWithValue("@ticketCode", ticket.TicketCode);
            upsertCommand.Parameters.AddWithValue("@showtimeId", ticket.ShowtimeId);
            upsertCommand.Parameters.AddWithValue("@seatId", seatId);
            upsertCommand.Parameters.AddWithValue("@customerId", customerId);
            upsertCommand.Parameters.AddWithValue("@soldByUserId", ticket.SoldByUserId);
            upsertCommand.Parameters.AddWithValue("@paymentMethod", (byte)ticket.PaymentMethod);
            upsertCommand.Parameters.AddWithValue("@status", (byte)ticket.Status);
            upsertCommand.Parameters.AddWithValue("@amount", ticket.Amount);
            upsertCommand.Parameters.AddWithValue("@soldAtUtc", ticket.SoldAtUtc);
            upsertCommand.Parameters.AddWithValue("@cancelledAtUtc", ticket.Status == TicketStatus.Cancelled ? ticket.SoldAtUtc : DBNull.Value);
            upsertCommand.Parameters.AddWithValue("@createdAtUtc", ticket.SoldAtUtc);
            upsertCommand.Parameters.AddWithValue("@updatedAtUtc", ticket.SoldAtUtc);
            upsertCommand.ExecuteNonQuery();
        }

        foreach (var staleId in existingTicketIds.Where(id => items.All(ticket => ticket.Id != id)))
        {
            using var deleteTicketCommand = connection.CreateCommand();
            deleteTicketCommand.Transaction = transaction;
            deleteTicketCommand.CommandText = "DELETE FROM tickets WHERE id = @id;";
            deleteTicketCommand.Parameters.AddWithValue("@id", staleId);
            deleteTicketCommand.ExecuteNonQuery();
        }

        using (var deleteOrphanCustomersCommand = connection.CreateCommand())
        {
            deleteOrphanCustomersCommand.Transaction = transaction;
            deleteOrphanCustomersCommand.CommandText = """
                DELETE FROM customers
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM tickets
                    WHERE tickets.customer_id = customers.id
                );
                """;
            deleteOrphanCustomersCommand.ExecuteNonQuery();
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

            using (var customerCommand = connection.CreateCommand())
            {
                customerCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS customers (
                        id INT NOT NULL AUTO_INCREMENT,
                        full_name VARCHAR(120) NOT NULL,
                        phone_number VARCHAR(20) NOT NULL,
                        email VARCHAR(120) NULL,
                        created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                        PRIMARY KEY (id),
                        KEY ix_customers_phone_number (phone_number),
                        KEY ix_customers_email (email)
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                customerCommand.ExecuteNonQuery();
            }

            using (var ticketCommand = connection.CreateCommand())
            {
                ticketCommand.CommandText = """
                    CREATE TABLE IF NOT EXISTS tickets (
                        id INT NOT NULL AUTO_INCREMENT,
                        ticket_code VARCHAR(40) NOT NULL,
                        showtime_id INT NOT NULL,
                        seat_id INT NOT NULL,
                        customer_id INT NOT NULL,
                        sold_by_user_id INT NOT NULL,
                        payment_method TINYINT UNSIGNED NOT NULL DEFAULT 1,
                        status TINYINT UNSIGNED NOT NULL DEFAULT 1,
                        amount DECIMAL(12,2) NOT NULL,
                        sold_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        cancelled_at_utc DATETIME NULL,
                        created_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at_utc DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                        active_ticket_flag TINYINT GENERATED ALWAYS AS (CASE WHEN status = 1 THEN 1 ELSE NULL END) STORED,
                        PRIMARY KEY (id),
                        UNIQUE KEY uk_tickets_ticket_code (ticket_code),
                        UNIQUE KEY uk_tickets_showtime_seat_active (showtime_id, seat_id, active_ticket_flag),
                        KEY ix_tickets_customer_id (customer_id),
                        KEY ix_tickets_sold_by_user_id (sold_by_user_id),
                        KEY ix_tickets_sold_at_utc (sold_at_utc),
                        KEY ix_tickets_status (status),
                        CONSTRAINT fk_tickets_showtimes FOREIGN KEY (showtime_id) REFERENCES showtimes (id),
                        CONSTRAINT fk_tickets_seats FOREIGN KEY (seat_id) REFERENCES seats (id),
                        CONSTRAINT fk_tickets_customers FOREIGN KEY (customer_id) REFERENCES customers (id),
                        CONSTRAINT fk_tickets_users FOREIGN KEY (sold_by_user_id) REFERENCES users (id)
                    ) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
                    """;
                ticketCommand.ExecuteNonQuery();
            }

            _initialized = true;
        }
    }

    private static Dictionary<(int ShowtimeId, string SeatCode), int> LoadSeatMap(MySqlConnection connection, MySqlTransaction transaction)
    {
        var result = new Dictionary<(int ShowtimeId, string SeatCode), int>();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT st.id AS showtime_id, s.id AS seat_id, s.seat_code
            FROM showtimes st
            INNER JOIN seats s ON s.room_id = st.room_id;
            """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var key = (reader.GetInt32("showtime_id"), reader.GetString("seat_code").Trim().ToUpperInvariant());
            result[key] = reader.GetInt32("seat_id");
        }

        return result;
    }

    private static HashSet<int> LoadUserIds(MySqlConnection connection, MySqlTransaction transaction)
    {
        var result = new HashSet<int>();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id FROM users;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(reader.GetInt32(0));
        }

        return result;
    }

    private static HashSet<int> LoadExistingTicketIds(MySqlConnection connection, MySqlTransaction transaction)
    {
        var result = new HashSet<int>();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id FROM tickets;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(reader.GetInt32(0));
        }

        return result;
    }

    private static Dictionary<string, int> LoadCustomerMap(MySqlConnection connection, MySqlTransaction transaction)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, full_name, phone_number, email
            FROM customers;
            """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var emailOrdinal = reader.GetOrdinal("email");
            var key = BuildCustomerKey(
                reader.GetString("full_name"),
                reader.GetString("phone_number"),
                reader.IsDBNull(emailOrdinal) ? null : reader.GetString(emailOrdinal));

            if (!result.ContainsKey(key))
            {
                result[key] = reader.GetInt32("id");
            }
        }

        return result;
    }

    private static int EnsureCustomer(
        MySqlConnection connection,
        MySqlTransaction transaction,
        IDictionary<string, int> customerMap,
        Ticket ticket)
    {
        var key = BuildCustomerKey(ticket.CustomerName, ticket.PhoneNumber, ticket.CustomerEmail);
        if (customerMap.TryGetValue(key, out var existingId))
        {
            using var updateCommand = connection.CreateCommand();
            updateCommand.Transaction = transaction;
            updateCommand.CommandText = """
                UPDATE customers
                SET full_name = @fullName,
                    phone_number = @phoneNumber,
                    email = @email
                WHERE id = @id;
                """;
            updateCommand.Parameters.AddWithValue("@id", existingId);
            updateCommand.Parameters.AddWithValue("@fullName", ticket.CustomerName);
            updateCommand.Parameters.AddWithValue("@phoneNumber", ticket.PhoneNumber);
            updateCommand.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(ticket.CustomerEmail) ? DBNull.Value : ticket.CustomerEmail);
            updateCommand.ExecuteNonQuery();
            return existingId;
        }

        using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = """
            INSERT INTO customers (full_name, phone_number, email)
            VALUES (@fullName, @phoneNumber, @email);
            """;
        insertCommand.Parameters.AddWithValue("@fullName", ticket.CustomerName);
        insertCommand.Parameters.AddWithValue("@phoneNumber", ticket.PhoneNumber);
        insertCommand.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(ticket.CustomerEmail) ? DBNull.Value : ticket.CustomerEmail);

        insertCommand.ExecuteNonQuery();
        var createdId = Convert.ToInt32(insertCommand.LastInsertedId);
        customerMap[key] = createdId;
        return createdId;
    }

    private static string BuildCustomerKey(string name, string phone, string? email)
    {
        return string.Join(
            "|",
            (name ?? string.Empty).Trim().ToUpperInvariant(),
            (phone ?? string.Empty).Trim(),
            string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToUpperInvariant());
    }
}
