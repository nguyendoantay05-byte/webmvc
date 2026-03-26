const fs = require('node:fs');
const path = require('node:path');
const { DatabaseSync } = require('node:sqlite');
const {
  generateToken,
  hashPassword,
  normalizeToArray,
  notEmpty,
  toDateTimeLocalValue,
  todayKey,
} = require('./utils');

const databasePath = path.join(__dirname, '..', 'data', 'cinema-mini.db');
fs.mkdirSync(path.dirname(databasePath), { recursive: true });
const db = new DatabaseSync(databasePath);
const SHOWTIME_BUFFER_MINUTES = 15;

db.exec('PRAGMA foreign_keys = ON;');

function run(sql, params = []) {
  return db.prepare(sql).run(...params);
}

function get(sql, params = []) {
  return db.prepare(sql).get(...params) || null;
}

function all(sql, params = []) {
  return db.prepare(sql).all(...params);
}

function transaction(callback) {
  db.exec('BEGIN');

  try {
    const result = callback();
    db.exec('COMMIT');
    return result;
  } catch (error) {
    db.exec('ROLLBACK');
    throw error;
  }
}

function roleIdByName(roleName) {
  const role = get('SELECT id FROM roles WHERE name = ?', [roleName]);
  return role ? role.id : null;
}

function tableColumns(tableName) {
  return all(`PRAGMA table_info(${tableName})`);
}

function parseStoredDateTime(value) {
  return new Date(String(value).replace(' ', 'T'));
}

function addMinutes(date, minutes) {
  return new Date(date.getTime() + minutes * 60 * 1000);
}

function seatRowLabel(index) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ';

  if (index < alphabet.length) {
    return alphabet[index];
  }

  return `${seatRowLabel(Math.floor(index / alphabet.length) - 1)}${alphabet[index % alphabet.length]}`;
}

function generateSeatsForRoom(roomId, totalRows, seatsPerRow) {
  const insertSeat = db.prepare(`
    INSERT INTO seats (room_id, seat_code, row_label, seat_number, status)
    VALUES (?, ?, ?, ?, 'active')
  `);

  for (let rowIndex = 0; rowIndex < totalRows; rowIndex += 1) {
    const rowLabel = seatRowLabel(rowIndex);

    for (let seatNumber = 1; seatNumber <= seatsPerRow; seatNumber += 1) {
      insertSeat.run(roomId, `${rowLabel}${seatNumber}`, rowLabel, seatNumber);
    }
  }
}

function roomHasSoldTickets(roomId) {
  const row = get(`
    SELECT COUNT(tickets.id) AS sold_count
    FROM tickets
    INNER JOIN showtimes ON showtimes.id = tickets.showtime_id
    WHERE showtimes.room_id = ?
  `, [roomId]);

  return Number(row?.sold_count || 0) > 0;
}

function showtimeHasSoldTickets(showtimeId) {
  const row = get('SELECT COUNT(id) AS sold_count FROM tickets WHERE showtime_id = ?', [showtimeId]);
  return Number(row?.sold_count || 0) > 0;
}

function paidTicketCondition(alias = 'tickets') {
  return `${alias}.status = 'paid'`;
}

function ensureSchema() {
  db.exec(`
    CREATE TABLE IF NOT EXISTS roles (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      name TEXT NOT NULL UNIQUE
    );

    CREATE TABLE IF NOT EXISTS users (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      role_id INTEGER NOT NULL,
      full_name TEXT NOT NULL,
      username TEXT NOT NULL UNIQUE,
      password_hash TEXT NOT NULL,
      phone TEXT,
      is_active INTEGER NOT NULL DEFAULT 1,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (role_id) REFERENCES roles (id)
    );

    CREATE TABLE IF NOT EXISTS movies (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      title TEXT NOT NULL,
      genre TEXT NOT NULL,
      duration_minutes INTEGER NOT NULL,
      description TEXT,
      poster_url TEXT,
      is_active INTEGER NOT NULL DEFAULT 1,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
    );

    CREATE TABLE IF NOT EXISTS rooms (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      name TEXT NOT NULL UNIQUE,
      total_rows INTEGER NOT NULL,
      seats_per_row INTEGER NOT NULL,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
    );

    CREATE TABLE IF NOT EXISTS seats (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      room_id INTEGER NOT NULL,
      seat_code TEXT NOT NULL,
      row_label TEXT NOT NULL,
      seat_number INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('active', 'maintenance')),
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      UNIQUE(room_id, seat_code),
      FOREIGN KEY (room_id) REFERENCES rooms (id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS showtimes (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      movie_id INTEGER NOT NULL,
      room_id INTEGER NOT NULL,
      start_time TEXT NOT NULL,
      base_price INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'scheduled' CHECK (status IN ('scheduled', 'open', 'closed')),
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (movie_id) REFERENCES movies (id),
      FOREIGN KEY (room_id) REFERENCES rooms (id)
    );

    CREATE TABLE IF NOT EXISTS customers (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      full_name TEXT NOT NULL,
      phone TEXT NOT NULL UNIQUE,
      email TEXT,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
    );

    CREATE TABLE IF NOT EXISTS tickets (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      ticket_code TEXT NOT NULL UNIQUE,
      showtime_id INTEGER NOT NULL,
      seat_id INTEGER NOT NULL,
      customer_id INTEGER NOT NULL,
      sold_by_user_id INTEGER NOT NULL,
      price INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'paid' CHECK (status IN ('paid', 'cancelled')),
      payment_method TEXT NOT NULL CHECK (payment_method IN ('cash', 'transfer')),
      paid_at TEXT NOT NULL,
      cancelled_at TEXT,
      cancelled_by_user_id INTEGER,
      cancel_reason TEXT,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (showtime_id) REFERENCES showtimes (id),
      FOREIGN KEY (seat_id) REFERENCES seats (id),
      FOREIGN KEY (customer_id) REFERENCES customers (id),
      FOREIGN KEY (sold_by_user_id) REFERENCES users (id),
      FOREIGN KEY (cancelled_by_user_id) REFERENCES users (id)
    );

    CREATE TABLE IF NOT EXISTS payments (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      ticket_id INTEGER NOT NULL UNIQUE,
      method TEXT NOT NULL CHECK (method IN ('cash', 'transfer')),
      amount INTEGER NOT NULL,
      status TEXT NOT NULL DEFAULT 'paid' CHECK (status IN ('pending', 'paid')),
      reference_code TEXT,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (ticket_id) REFERENCES tickets (id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS sessions (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      user_id INTEGER NOT NULL,
      token TEXT NOT NULL UNIQUE,
      expires_at TEXT NOT NULL,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS activity_logs (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      user_id INTEGER NOT NULL,
      action TEXT NOT NULL,
      entity_type TEXT NOT NULL,
      entity_id INTEGER,
      description TEXT NOT NULL,
      created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
      FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
    );

    CREATE INDEX IF NOT EXISTS idx_showtimes_start_time ON showtimes (start_time);
    CREATE INDEX IF NOT EXISTS idx_tickets_paid_at ON tickets (paid_at);
    CREATE INDEX IF NOT EXISTS idx_tickets_showtime ON tickets (showtime_id);
    CREATE UNIQUE INDEX IF NOT EXISTS idx_tickets_showtime_seat_paid
      ON tickets (showtime_id, seat_id)
      WHERE status = 'paid';
    CREATE INDEX IF NOT EXISTS idx_sessions_token ON sessions (token);
    CREATE INDEX IF NOT EXISTS idx_activity_logs_created_at ON activity_logs (created_at);
  `);
}

function migrateLegacySchema() {
  const ticketColumns = tableColumns('tickets');

  if (ticketColumns.length && !ticketColumns.some((column) => column.name === 'cancelled_at')) {
    db.exec('PRAGMA foreign_keys = OFF;');
    db.exec('BEGIN');

    try {
      db.exec(`
        ALTER TABLE tickets RENAME TO tickets_old;
        ALTER TABLE payments RENAME TO payments_old;
      `);

      db.exec(`
        CREATE TABLE tickets (
          id INTEGER PRIMARY KEY AUTOINCREMENT,
          ticket_code TEXT NOT NULL UNIQUE,
          showtime_id INTEGER NOT NULL,
          seat_id INTEGER NOT NULL,
          customer_id INTEGER NOT NULL,
          sold_by_user_id INTEGER NOT NULL,
          price INTEGER NOT NULL,
          status TEXT NOT NULL DEFAULT 'paid' CHECK (status IN ('paid', 'cancelled')),
          payment_method TEXT NOT NULL CHECK (payment_method IN ('cash', 'transfer')),
          paid_at TEXT NOT NULL,
          cancelled_at TEXT,
          cancelled_by_user_id INTEGER,
          cancel_reason TEXT,
          created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
          FOREIGN KEY (showtime_id) REFERENCES showtimes (id),
          FOREIGN KEY (seat_id) REFERENCES seats (id),
          FOREIGN KEY (customer_id) REFERENCES customers (id),
          FOREIGN KEY (sold_by_user_id) REFERENCES users (id),
          FOREIGN KEY (cancelled_by_user_id) REFERENCES users (id)
        );

        CREATE TABLE payments (
          id INTEGER PRIMARY KEY AUTOINCREMENT,
          ticket_id INTEGER NOT NULL UNIQUE,
          method TEXT NOT NULL CHECK (method IN ('cash', 'transfer')),
          amount INTEGER NOT NULL,
          status TEXT NOT NULL DEFAULT 'paid' CHECK (status IN ('pending', 'paid')),
          reference_code TEXT,
          created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
          FOREIGN KEY (ticket_id) REFERENCES tickets (id) ON DELETE CASCADE
        );
      `);

      db.exec(`
        INSERT INTO tickets (
          id, ticket_code, showtime_id, seat_id, customer_id, sold_by_user_id,
          price, status, payment_method, paid_at, cancelled_at,
          cancelled_by_user_id, cancel_reason, created_at
        )
        SELECT
          id, ticket_code, showtime_id, seat_id, customer_id, sold_by_user_id,
          price, status, payment_method, paid_at, NULL, NULL, NULL, created_at
        FROM tickets_old;

        INSERT INTO payments (id, ticket_id, method, amount, status, reference_code, created_at)
        SELECT id, ticket_id, method, amount, status, reference_code, created_at
        FROM payments_old;

        DROP TABLE payments_old;
        DROP TABLE tickets_old;
      `);

      db.exec(`
        CREATE INDEX IF NOT EXISTS idx_tickets_paid_at ON tickets (paid_at);
        CREATE INDEX IF NOT EXISTS idx_tickets_showtime ON tickets (showtime_id);
        CREATE UNIQUE INDEX IF NOT EXISTS idx_tickets_showtime_seat_paid
          ON tickets (showtime_id, seat_id)
          WHERE status = 'paid';
      `);

      db.exec('COMMIT');
    } catch (error) {
      db.exec('ROLLBACK');
      throw error;
    } finally {
      db.exec('PRAGMA foreign_keys = ON;');
    }
  }

  if (!tableColumns('activity_logs').length) {
    db.exec(`
      CREATE TABLE IF NOT EXISTS activity_logs (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        user_id INTEGER NOT NULL,
        action TEXT NOT NULL,
        entity_type TEXT NOT NULL,
        entity_id INTEGER,
        description TEXT NOT NULL,
        created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
        FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
      );
      CREATE INDEX IF NOT EXISTS idx_activity_logs_created_at ON activity_logs (created_at);
    `);
  }
}

function seedRoles() {
  for (const roleName of ['admin', 'staff']) {
    run('INSERT OR IGNORE INTO roles (name) VALUES (?)', [roleName]);
  }
}

function seedUsers() {
  const adminRoleId = roleIdByName('admin');
  const staffRoleId = roleIdByName('staff');

  if (!get('SELECT id FROM users WHERE username = ?', ['admin'])) {
    run(`
      INSERT INTO users (role_id, full_name, username, password_hash, phone, is_active)
      VALUES (?, ?, ?, ?, ?, 1)
    `, [adminRoleId, 'Quản trị viên Cinema', 'admin', hashPassword('admin123'), '0900000001']);
  }

  if (!get('SELECT id FROM users WHERE username = ?', ['staff01'])) {
    run(`
      INSERT INTO users (role_id, full_name, username, password_hash, phone, is_active)
      VALUES (?, ?, ?, ?, ?, 1)
    `, [staffRoleId, 'Nhân viên Lê Thu', 'staff01', hashPassword('staff123'), '0900000002']);
  }
}

function seedMovies() {
  const movieCount = Number(get('SELECT COUNT(id) AS total FROM movies')?.total || 0);

  if (movieCount > 0) {
    return;
  }

  const insertMovie = db.prepare(`
    INSERT INTO movies (title, genre, duration_minutes, description, poster_url, is_active)
    VALUES (?, ?, ?, ?, ?, ?)
  `);

  const movies = [
    ['Đấu Trường Sao Hỏa', 'Hành động', 125, 'Bom tấn khoa học viễn tưởng dành cho suất chiếu tối.', 'https://images.unsplash.com/photo-1489599849927-2ee91cede3ba?auto=format&fit=crop&w=900&q=80', 1],
    ['Mùa Hè Cuối Cùng', 'Tình cảm', 102, 'Phim tình cảm nhẹ nhàng phù hợp khung giờ trẻ.', 'https://images.unsplash.com/photo-1517604931442-7e0c8ed2963c?auto=format&fit=crop&w=900&q=80', 1],
    ['Bí Ẩn Trong Đêm', 'Kinh dị', 98, 'Tác phẩm kinh dị được staff ưu tiên bán vé buổi tối.', 'https://images.unsplash.com/photo-1440404653325-ab127d49abc1?auto=format&fit=crop&w=900&q=80', 1],
  ];

  for (const movie of movies) {
    insertMovie.run(...movie);
  }
}

function seedRooms() {
  const roomCount = Number(get('SELECT COUNT(id) AS total FROM rooms')?.total || 0);

  if (roomCount > 0) {
    return;
  }

  transaction(() => {
    const insertRoom = db.prepare(`
      INSERT INTO rooms (name, total_rows, seats_per_row)
      VALUES (?, ?, ?)
    `);

    for (const [name, totalRows, seatsPerRow] of [['Phòng 1', 6, 8], ['Phòng 2', 5, 6]]) {
      const result = insertRoom.run(name, totalRows, seatsPerRow);
      generateSeatsForRoom(Number(result.lastInsertRowid), totalRows, seatsPerRow);
    }
  });
}

function seedShowtimes() {
  const showtimeCount = Number(get('SELECT COUNT(id) AS total FROM showtimes')?.total || 0);

  if (showtimeCount > 0) {
    return;
  }

  const movies = all('SELECT id FROM movies ORDER BY id ASC');
  const rooms = all('SELECT id FROM rooms ORDER BY id ASC');

  if (!movies.length || !rooms.length) {
    return;
  }

  const now = new Date();
  const insertShowtime = db.prepare(`
    INSERT INTO showtimes (movie_id, room_id, start_time, base_price, status)
    VALUES (?, ?, ?, ?, ?)
  `);
  const schedule = [
    [movies[0].id, rooms[0].id, new Date(now.getFullYear(), now.getMonth(), now.getDate(), 9, 30), 95000, 'open'],
    [movies[1].id, rooms[1].id, new Date(now.getFullYear(), now.getMonth(), now.getDate(), 14, 0), 85000, 'open'],
    [movies[2].id, rooms[0].id, new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1, 19, 30), 105000, 'scheduled'],
    [movies[0].id, rooms[1].id, new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1, 16, 15), 90000, 'scheduled'],
  ];

  for (const [movieId, roomId, startTime, basePrice, status] of schedule) {
    insertShowtime.run(movieId, roomId, toDateTimeLocalValue(startTime), basePrice, status);
  }
}

function createOrUpdateCustomer(fullName, phone, email = '') {
  const existing = get('SELECT id FROM customers WHERE phone = ?', [phone]);

  if (existing) {
    run(`
      UPDATE customers
      SET full_name = ?, email = ?
      WHERE id = ?
    `, [fullName, notEmpty(email), existing.id]);
    return existing.id;
  }

  const result = run(`
    INSERT INTO customers (full_name, phone, email)
    VALUES (?, ?, ?)
  `, [fullName, phone, notEmpty(email)]);

  return Number(result.lastInsertRowid);
}

function getShowtimeById(showtimeId) {
  return get(`
    SELECT
      showtimes.*,
      movies.title AS movie_title,
      movies.duration_minutes,
      rooms.name AS room_name,
      rooms.total_rows,
      rooms.seats_per_row
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    WHERE showtimes.id = ?
  `, [showtimeId]);
}

function createSale({ showtimeId, seatIds, customerName, phone, email = '', paymentMethod, soldByUserId }) {
  const normalizedSeatIds = normalizeToArray(seatIds).map((seatId) => Number(seatId)).filter(Boolean);
  const showtime = getShowtimeById(Number(showtimeId));

  if (!showtime) {
    throw new Error('Không tìm thấy lịch chiếu để bán vé.');
  }

  if (!normalizedSeatIds.length) {
    throw new Error('Cần chọn ít nhất một ghế trống.');
  }

  const fullName = notEmpty(customerName);
  const customerPhone = notEmpty(phone);

  if (!fullName || !customerPhone) {
    throw new Error('Cần nhập tên và số điện thoại khách hàng.');
  }

  if (!['cash', 'transfer'].includes(paymentMethod)) {
    throw new Error('Hình thức thanh toán không hợp lệ.');
  }

  return transaction(() => {
    const customerId = createOrUpdateCustomer(fullName, customerPhone, email);
    const saleTime = toDateTimeLocalValue(new Date());
    const createdTickets = [];

    for (const seatId of normalizedSeatIds) {
      const seat = get(`
        SELECT
          seats.id,
          seats.seat_code,
          seats.status,
          CASE WHEN tickets.id IS NOT NULL THEN 1 ELSE 0 END AS is_sold
        FROM seats
        LEFT JOIN tickets ON tickets.showtime_id = ?
          AND tickets.seat_id = seats.id
          AND ${paidTicketCondition('tickets')}
        WHERE seats.id = ?
          AND seats.room_id = ?
      `, [showtime.id, seatId, showtime.room_id]);

      if (!seat) {
        throw new Error('Có ghế không thuộc phòng chiếu đã chọn.');
      }

      if (seat.status !== 'active') {
        throw new Error(`Ghế ${seat.seat_code} đang bảo trì.`);
      }

      if (Number(seat.is_sold) === 1) {
        throw new Error(`Ghế ${seat.seat_code} đã được bán.`);
      }

      const ticketCode = `VE${Date.now().toString().slice(-6)}${Math.random().toString(36).slice(2, 6).toUpperCase()}`;
      const ticketResult = run(`
        INSERT INTO tickets (
          ticket_code, showtime_id, seat_id, customer_id, sold_by_user_id,
          price, status, payment_method, paid_at
        )
        VALUES (?, ?, ?, ?, ?, ?, 'paid', ?, ?)
      `, [
        ticketCode,
        showtime.id,
        seatId,
        customerId,
        soldByUserId,
        showtime.base_price,
        paymentMethod,
        saleTime,
      ]);

      run(`
        INSERT INTO payments (ticket_id, method, amount, status, reference_code)
        VALUES (?, ?, ?, 'paid', ?)
      `, [
        Number(ticketResult.lastInsertRowid),
        paymentMethod,
        showtime.base_price,
        paymentMethod === 'transfer' ? `CK-${generateToken(4).toUpperCase()}` : null,
      ]);

      createdTickets.push({
        id: Number(ticketResult.lastInsertRowid),
        ticketCode,
      });
    }

    return createdTickets;
  });
}

function seedSampleSales() {
  const ticketCount = Number(get('SELECT COUNT(id) AS total FROM tickets')?.total || 0);

  if (ticketCount > 0) {
    return;
  }

  const staffUser = get(`
    SELECT users.id
    FROM users
    INNER JOIN roles ON roles.id = users.role_id
    WHERE roles.name = 'staff'
    ORDER BY users.id ASC
    LIMIT 1
  `);
  const showtime = get('SELECT id FROM showtimes ORDER BY start_time ASC LIMIT 1');

  if (!staffUser || !showtime) {
    return;
  }

  createSale({
    showtimeId: showtime.id,
    seatIds: all(`
      SELECT seats.id
      FROM seats
      INNER JOIN showtimes ON showtimes.room_id = seats.room_id
      WHERE showtimes.id = ?
      ORDER BY seats.row_label, seats.seat_number
      LIMIT 2
    `, [showtime.id]).map((seat) => seat.id),
    customerName: 'Nguyễn Văn Demo',
    phone: '0911222333',
    paymentMethod: 'cash',
    soldByUserId: staffUser.id,
  });
}

function normalizeSeedVietnameseText() {
  run(`
    UPDATE users
    SET full_name = 'Quản trị viên Cinema'
    WHERE username = 'admin' AND full_name = 'Cinema Admin'
  `);
  run(`
    UPDATE users
    SET full_name = 'Nhân viên Lê Thu'
    WHERE username = 'staff01' AND full_name = 'Le Thu Staff'
  `);
  run(`
    UPDATE movies
    SET title = 'Đấu Trường Sao Hỏa',
        genre = 'Hành động',
        description = 'Bom tấn khoa học viễn tưởng dành cho suất chiếu tối.'
    WHERE title = 'Dau Truong Sao Hoa'
  `);
  run(`
    UPDATE movies
    SET title = 'Mùa Hè Cuối Cùng',
        genre = 'Tình cảm',
        description = 'Phim tình cảm nhẹ nhàng phù hợp khung giờ trẻ.'
    WHERE title = 'Mua He Cuoi Cung'
  `);
  run(`
    UPDATE movies
    SET title = 'Bí Ẩn Trong Đêm',
        genre = 'Kinh dị',
        description = 'Tác phẩm kinh dị được staff ưu tiên bán vé buổi tối.'
    WHERE title = 'Bi An Trong Dem'
  `);
  run(`
    UPDATE rooms
    SET name = 'Phòng 1'
    WHERE name = 'Phong 1'
  `);
  run(`
    UPDATE rooms
    SET name = 'Phòng 2'
    WHERE name = 'Phong 2'
  `);
  run(`
    UPDATE customers
    SET full_name = 'Nguyễn Văn Demo'
    WHERE phone = '0911222333' AND full_name = 'Nguyen Van Demo'
  `);
}

function cleanupExpiredSessions() {
  run('DELETE FROM sessions WHERE expires_at <= ?', [toDateTimeLocalValue(new Date())]);
}

function initDatabase() {
  ensureSchema();
  migrateLegacySchema();
  seedRoles();
  seedUsers();
  seedMovies();
  seedRooms();
  seedShowtimes();
  seedSampleSales();
  normalizeSeedVietnameseText();
  cleanupExpiredSessions();
}

function getUserByUsername(username) {
  return get(`
    SELECT users.*, roles.name AS role_name
    FROM users
    INNER JOIN roles ON roles.id = users.role_id
    WHERE users.username = ?
  `, [username]);
}

function getSessionUser(token) {
  if (!token) {
    return null;
  }

  cleanupExpiredSessions();

  return get(`
    SELECT users.*, roles.name AS role_name
    FROM sessions
    INNER JOIN users ON users.id = sessions.user_id
    INNER JOIN roles ON roles.id = users.role_id
    WHERE sessions.token = ?
      AND sessions.expires_at > ?
      AND users.is_active = 1
  `, [token, toDateTimeLocalValue(new Date())]);
}

function createSession(userId) {
  const token = generateToken();
  const expiresAt = new Date(Date.now() + 1000 * 60 * 60 * 8);

  run(`
    INSERT INTO sessions (user_id, token, expires_at)
    VALUES (?, ?, ?)
  `, [userId, token, toDateTimeLocalValue(expiresAt)]);

  return token;
}

function deleteSession(token) {
  if (token) {
    run('DELETE FROM sessions WHERE token = ?', [token]);
  }
}

function createActivityLog(userId, action, entityType, entityId, description) {
  run(`
    INSERT INTO activity_logs (user_id, action, entity_type, entity_id, description)
    VALUES (?, ?, ?, ?, ?)
  `, [userId, action, entityType, entityId || null, description]);
}

function listActivityLogs(filters = {}) {
  const conditions = ['1 = 1'];
  const params = [];

  if (notEmpty(filters.date)) {
    conditions.push('substr(activity_logs.created_at, 1, 10) = ?');
    params.push(notEmpty(filters.date));
  }

  if (Number(filters.userId)) {
    conditions.push('activity_logs.user_id = ?');
    params.push(Number(filters.userId));
  }

  if (notEmpty(filters.action)) {
    conditions.push('activity_logs.action = ?');
    params.push(notEmpty(filters.action));
  }

  if (notEmpty(filters.entityType)) {
    conditions.push('activity_logs.entity_type = ?');
    params.push(notEmpty(filters.entityType));
  }

  return all(`
    SELECT
      activity_logs.*,
      users.full_name AS user_name,
      users.username
    FROM activity_logs
    INNER JOIN users ON users.id = activity_logs.user_id
    WHERE ${conditions.join(' AND ')}
    ORDER BY activity_logs.created_at DESC, activity_logs.id DESC
    LIMIT 200
  `, params);
}

function findShowtimeConflict({ roomId, movieId, startTime, ignoreShowtimeId = null }) {
  const movie = get('SELECT id, title, duration_minutes FROM movies WHERE id = ?', [movieId]);

  if (!movie) {
    throw new Error('Không tìm thấy phim cho lịch chiếu.');
  }

  const candidateStart = parseStoredDateTime(startTime);
  const candidateEnd = addMinutes(candidateStart, movie.duration_minutes + SHOWTIME_BUFFER_MINUTES);
  const showtimes = all(`
    SELECT
      showtimes.id,
      showtimes.start_time,
      movies.title AS movie_title,
      movies.duration_minutes,
      rooms.name AS room_name
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    WHERE showtimes.room_id = ?
      ${ignoreShowtimeId ? 'AND showtimes.id != ?' : ''}
    ORDER BY showtimes.start_time ASC
  `, ignoreShowtimeId ? [roomId, ignoreShowtimeId] : [roomId]);

  return showtimes.find((showtime) => {
    const existingStart = parseStoredDateTime(showtime.start_time);
    const existingEnd = addMinutes(existingStart, showtime.duration_minutes + SHOWTIME_BUFFER_MINUTES);
    return candidateStart < existingEnd && candidateEnd > existingStart;
  }) || null;
}

function getTicketByCode(ticketCode) {
  return get(`
    SELECT
      tickets.*,
      customers.full_name AS customer_name,
      customers.phone AS customer_phone,
      customers.email AS customer_email,
      seats.seat_code,
      rooms.name AS room_name,
      movies.title AS movie_title,
      showtimes.start_time,
      seller.full_name AS seller_name,
      seller.username AS seller_username,
      cancelled_by.full_name AS cancelled_by_name
    FROM tickets
    INNER JOIN customers ON customers.id = tickets.customer_id
    INNER JOIN seats ON seats.id = tickets.seat_id
    INNER JOIN showtimes ON showtimes.id = tickets.showtime_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN users AS seller ON seller.id = tickets.sold_by_user_id
    LEFT JOIN users AS cancelled_by ON cancelled_by.id = tickets.cancelled_by_user_id
    WHERE tickets.ticket_code = ?
  `, [ticketCode]);
}

function cancelTicket(ticketCode, cancelledByUserId, cancelReason = 'Hủy vé tại quầy') {
  const ticket = getTicketByCode(ticketCode);

  if (!ticket) {
    throw new Error('Không tìm thấy vé cần hủy.');
  }

  if (ticket.status === 'cancelled') {
    throw new Error('Vé này đã được hủy trước đó.');
  }

  run(`
    UPDATE tickets
    SET status = 'cancelled',
        cancelled_at = ?,
        cancelled_by_user_id = ?,
        cancel_reason = ?
    WHERE id = ?
  `, [toDateTimeLocalValue(new Date()), cancelledByUserId, notEmpty(cancelReason) || 'Hủy vé tại quầy', ticket.id]);

  return getTicketByCode(ticketCode);
}

function listMovies() {
  return all(`
    SELECT *
    FROM movies
    ORDER BY created_at DESC, id DESC
  `);
}

function createMovie(data) {
  const title = notEmpty(data.title);
  const genre = notEmpty(data.genre);
  const duration = Number(data.duration_minutes || 0);

  if (!title || !genre || duration <= 0) {
    throw new Error('Thông tin phim chưa hợp lệ.');
  }

  const result = run(`
    INSERT INTO movies (title, genre, duration_minutes, description, poster_url, is_active)
    VALUES (?, ?, ?, ?, ?, ?)
  `, [
    title,
    genre,
    duration,
    notEmpty(data.description),
    notEmpty(data.poster_url),
    Number(data.is_active ?? 1) ? 1 : 0,
  ]);

  return Number(result.lastInsertRowid);
}

function updateMovie(data) {
  const movieId = Number(data.id);
  const movie = get('SELECT id FROM movies WHERE id = ?', [movieId]);

  if (!movie) {
    throw new Error('Không tìm thấy phim cần cập nhật.');
  }

  run(`
    UPDATE movies
    SET title = ?, genre = ?, duration_minutes = ?, description = ?, poster_url = ?, is_active = ?
    WHERE id = ?
  `, [
    notEmpty(data.title),
    notEmpty(data.genre),
    Number(data.duration_minutes || 0),
    notEmpty(data.description),
    notEmpty(data.poster_url),
    Number(data.is_active ?? 0) ? 1 : 0,
    movieId,
  ]);

  return movieId;
}

function deleteMovie(movieId) {
  const relatedShowtime = get('SELECT id FROM showtimes WHERE movie_id = ? LIMIT 1', [movieId]);

  if (relatedShowtime) {
    throw new Error('Phim đã có lịch chiếu, hãy xóa lịch chiếu trước.');
  }

  run('DELETE FROM movies WHERE id = ?', [movieId]);
}

function listRooms() {
  return all(`
    SELECT
      rooms.*,
      COUNT(DISTINCT seats.id) AS seat_count,
      COUNT(DISTINCT showtimes.id) AS showtime_count
    FROM rooms
    LEFT JOIN seats ON seats.room_id = rooms.id
    LEFT JOIN showtimes ON showtimes.room_id = rooms.id
    GROUP BY rooms.id
    ORDER BY rooms.id ASC
  `);
}

function getRoomById(roomId) {
  return get(`
    SELECT
      rooms.*,
      COUNT(DISTINCT seats.id) AS seat_count
    FROM rooms
    LEFT JOIN seats ON seats.room_id = rooms.id
    WHERE rooms.id = ?
    GROUP BY rooms.id
  `, [roomId]);
}

function createRoom(data) {
  const name = notEmpty(data.name);
  const totalRows = Number(data.total_rows || 0);
  const seatsPerRow = Number(data.seats_per_row || 0);

  if (!name || totalRows <= 0 || seatsPerRow <= 0) {
    throw new Error('Thông tin phòng chiếu chưa hợp lệ.');
  }

  return transaction(() => {
    const result = run(`
      INSERT INTO rooms (name, total_rows, seats_per_row)
      VALUES (?, ?, ?)
    `, [name, totalRows, seatsPerRow]);

    const roomId = Number(result.lastInsertRowid);
      generateSeatsForRoom(roomId, totalRows, seatsPerRow);
      return roomId;
  });
}

function updateRoom(data) {
  const roomId = Number(data.id);
  const room = get('SELECT * FROM rooms WHERE id = ?', [roomId]);

  if (!room) {
    throw new Error('Không tìm thấy phòng chiếu.');
  }

  const name = notEmpty(data.name);
  const totalRows = Number(data.total_rows || 0);
  const seatsPerRow = Number(data.seats_per_row || 0);
  const dimensionsChanged = room.total_rows !== totalRows || room.seats_per_row !== seatsPerRow;

  if (!name || totalRows <= 0 || seatsPerRow <= 0) {
    throw new Error('Thông tin phòng chiếu chưa hợp lệ.');
  }

  transaction(() => {
    if (dimensionsChanged && roomHasSoldTickets(roomId)) {
      throw new Error('Phòng đã phát sinh vé, không thể tạo lại sơ đồ ghế.');
    }

    run(`
      UPDATE rooms
      SET name = ?, total_rows = ?, seats_per_row = ?
      WHERE id = ?
    `, [name, totalRows, seatsPerRow, roomId]);

    if (dimensionsChanged) {
      run('DELETE FROM seats WHERE room_id = ?', [roomId]);
      generateSeatsForRoom(roomId, totalRows, seatsPerRow);
    }
  });

  return roomId;
}

function deleteRoom(roomId) {
  const relatedShowtime = get('SELECT id FROM showtimes WHERE room_id = ? LIMIT 1', [roomId]);

  if (relatedShowtime) {
    throw new Error('Phòng đã có lịch chiếu, hãy xóa lịch chiếu trước.');
  }

  run('DELETE FROM rooms WHERE id = ?', [roomId]);
}

function listSeatsByRoom(roomId) {
  return all(`
    SELECT seats.*
    FROM seats
    WHERE seats.room_id = ?
    ORDER BY seats.row_label ASC, seats.seat_number ASC
  `, [roomId]);
}

function updateSeatStatus(seatId, status) {
  if (!['active', 'maintenance'].includes(status)) {
    throw new Error('Trạng thái ghế không hợp lệ.');
  }

  run('UPDATE seats SET status = ? WHERE id = ?', [status, seatId]);
}

function listShowtimes(filters = {}) {
  const conditions = ['1 = 1'];
  const params = [];

  if (notEmpty(filters.date)) {
    conditions.push('substr(showtimes.start_time, 1, 10) = ?');
    params.push(notEmpty(filters.date));
  }

  if (Number(filters.movieId)) {
    conditions.push('showtimes.movie_id = ?');
    params.push(Number(filters.movieId));
  }

  if (Number(filters.roomId)) {
    conditions.push('showtimes.room_id = ?');
    params.push(Number(filters.roomId));
  }

  if (notEmpty(filters.status)) {
    conditions.push('showtimes.status = ?');
    params.push(notEmpty(filters.status));
  }

  return all(`
    SELECT
      showtimes.*,
      movies.title AS movie_title,
      rooms.name AS room_name,
      COUNT(tickets.id) AS sold_count
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    LEFT JOIN tickets ON tickets.showtime_id = showtimes.id AND ${paidTicketCondition('tickets')}
    WHERE ${conditions.join(' AND ')}
    GROUP BY showtimes.id
    ORDER BY showtimes.start_time DESC, showtimes.id DESC
  `, params);
}

function listShowtimeOptions() {
  return all(`
    SELECT
      showtimes.id,
      showtimes.start_time,
      showtimes.base_price,
      showtimes.status,
      movies.title AS movie_title,
      rooms.name AS room_name
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    ORDER BY showtimes.start_time ASC, showtimes.id ASC
  `);
}

function createShowtime(data) {
  const movieId = Number(data.movie_id);
  const roomId = Number(data.room_id);
  const basePrice = Number(data.base_price || 0);
  const startTime = notEmpty(data.start_time);

  if (!movieId || !roomId || !startTime || basePrice <= 0) {
    throw new Error('Thông tin lịch chiếu chưa hợp lệ.');
  }

  const conflict = findShowtimeConflict({ roomId, movieId, startTime });

  if (conflict) {
    throw new Error(`Phòng đã có lịch chiếu trùng giờ với "${conflict.movie_title}" lúc ${conflict.start_time}.`);
  }

  const result = run(`
    INSERT INTO showtimes (movie_id, room_id, start_time, base_price, status)
    VALUES (?, ?, ?, ?, ?)
  `, [movieId, roomId, startTime, basePrice, notEmpty(data.status) || 'scheduled']);

  return Number(result.lastInsertRowid);
}

function updateShowtime(data) {
  const showtimeId = Number(data.id);
  const current = get('SELECT * FROM showtimes WHERE id = ?', [showtimeId]);

  if (!current) {
    throw new Error('Không tìm thấy lịch chiếu.');
  }

  const movieId = Number(data.movie_id);
  const roomId = Number(data.room_id);
  const basePrice = Number(data.base_price || 0);
  const startTime = notEmpty(data.start_time);
  const soldTickets = showtimeHasSoldTickets(showtimeId);

  if (soldTickets && (movieId !== current.movie_id || roomId !== current.room_id)) {
    throw new Error('Lịch chiếu đã bán vé, không thể đổi phim hoặc phòng.');
  }

  const conflict = findShowtimeConflict({
    roomId,
    movieId,
    startTime,
    ignoreShowtimeId: showtimeId,
  });

  if (conflict) {
    throw new Error(`Phòng đã có lịch chiếu trùng giờ với "${conflict.movie_title}" lúc ${conflict.start_time}.`);
  }

  run(`
    UPDATE showtimes
    SET movie_id = ?, room_id = ?, start_time = ?, base_price = ?, status = ?
    WHERE id = ?
  `, [movieId, roomId, startTime, basePrice, notEmpty(data.status) || 'scheduled', showtimeId]);

  return showtimeId;
}

function deleteShowtime(showtimeId) {
  if (showtimeHasSoldTickets(showtimeId)) {
    throw new Error('Lịch chiếu đã bán vé, không thể xóa.');
  }

  run('DELETE FROM showtimes WHERE id = ?', [showtimeId]);
}

function listUsers() {
  return all(`
    SELECT users.*, roles.name AS role_name
    FROM users
    INNER JOIN roles ON roles.id = users.role_id
    ORDER BY roles.name ASC, users.created_at DESC
  `);
}

function createStaffUser(data) {
  const username = notEmpty(data.username);
  const password = notEmpty(data.password);
  const fullName = notEmpty(data.full_name);

  if (!username || !password || !fullName) {
    throw new Error('Tài khoản staff cần đủ tên, username và mật khẩu.');
  }

  if (get('SELECT id FROM users WHERE username = ?', [username])) {
    throw new Error('Tên đăng nhập đã tồn tại.');
  }

  const result = run(`
    INSERT INTO users (role_id, full_name, username, password_hash, phone, is_active)
    VALUES (?, ?, ?, ?, ?, ?)
  `, [
    roleIdByName('staff'),
    fullName,
    username,
    hashPassword(password),
    notEmpty(data.phone),
    Number(data.is_active ?? 1) ? 1 : 0,
  ]);

  return Number(result.lastInsertRowid);
}

function updateUser(data) {
  const userId = Number(data.id);
  const user = get(`
    SELECT users.*, roles.name AS role_name
    FROM users
    INNER JOIN roles ON roles.id = users.role_id
    WHERE users.id = ?
  `, [userId]);

  if (!user) {
    throw new Error('Không tìm thấy tài khoản.');
  }

  const password = notEmpty(data.password);

  run(`
    UPDATE users
    SET full_name = ?, phone = ?, is_active = ?, password_hash = ?
    WHERE id = ?
  `, [
    notEmpty(data.full_name) || user.full_name,
    notEmpty(data.phone),
    user.role_name === 'admin' ? 1 : (Number(data.is_active ?? 0) ? 1 : 0),
    password ? hashPassword(password) : user.password_hash,
    userId,
  ]);

  return userId;
}

function getAdminDashboardData() {
  const stats = get(`
    SELECT
      (SELECT COUNT(id) FROM movies) AS movie_count,
      (SELECT COUNT(id) FROM rooms) AS room_count,
      (SELECT COUNT(id) FROM showtimes) AS showtime_count,
      (SELECT COUNT(id) FROM tickets WHERE status = 'paid') AS ticket_count,
      (SELECT COUNT(id) FROM tickets WHERE status = 'cancelled') AS cancelled_ticket_count,
      (SELECT COUNT(id) FROM users WHERE role_id = (SELECT id FROM roles WHERE name = 'staff')) AS staff_count,
      (SELECT COALESCE(SUM(price), 0) FROM tickets WHERE status = 'paid' AND substr(paid_at, 1, 10) = ?) AS today_revenue
  `, [todayKey()]);

  const upcomingShowtimes = all(`
    SELECT
      showtimes.id,
      showtimes.start_time,
      showtimes.base_price,
      showtimes.status,
      movies.title AS movie_title,
      rooms.name AS room_name,
      COUNT(tickets.id) AS sold_count
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    LEFT JOIN tickets ON tickets.showtime_id = showtimes.id AND ${paidTicketCondition('tickets')}
    GROUP BY showtimes.id
    ORDER BY showtimes.start_time ASC
    LIMIT 6
  `);

  return {
    stats,
    upcomingShowtimes,
  };
}

function getReportData() {
  const summary = get(`
    SELECT
      SUM(CASE WHEN status = 'paid' THEN 1 ELSE 0 END) AS total_tickets,
      SUM(CASE WHEN status = 'cancelled' THEN 1 ELSE 0 END) AS cancelled_tickets,
      COALESCE(SUM(CASE WHEN status = 'paid' THEN price ELSE 0 END), 0) AS total_revenue
    FROM tickets
  `);

  const dailyRevenue = all(`
    SELECT
      substr(paid_at, 1, 10) AS sale_day,
      COUNT(id) AS ticket_count,
      COALESCE(SUM(price), 0) AS revenue
    FROM tickets
    WHERE status = 'paid'
    GROUP BY substr(paid_at, 1, 10)
    ORDER BY sale_day DESC
    LIMIT 7
  `);

  const movieRanking = all(`
    SELECT
      movies.title,
      COUNT(tickets.id) AS ticket_count,
      COALESCE(SUM(tickets.price), 0) AS revenue
    FROM tickets
    INNER JOIN showtimes ON showtimes.id = tickets.showtime_id
    INNER JOIN movies ON movies.id = showtimes.movie_id
    WHERE tickets.status = 'paid'
    GROUP BY movies.id
    ORDER BY ticket_count DESC, revenue DESC
    LIMIT 5
  `);

  const staffRanking = all(`
    SELECT
      users.full_name,
      users.username,
      COUNT(tickets.id) AS ticket_count,
      COALESCE(SUM(tickets.price), 0) AS revenue
    FROM tickets
    INNER JOIN users ON users.id = tickets.sold_by_user_id
    WHERE tickets.status = 'paid'
    GROUP BY users.id
    ORDER BY revenue DESC, ticket_count DESC
    LIMIT 5
  `);

  return {
    summary,
    dailyRevenue,
    movieRanking,
    staffRanking,
    topMovie: movieRanking[0] || null,
    topStaff: staffRanking[0] || null,
  };
}

function listTickets(filters = {}, options = {}) {
  const conditions = ['1 = 1'];
  const params = [];

  if (notEmpty(filters.date)) {
    conditions.push('substr(tickets.paid_at, 1, 10) = ?');
    params.push(notEmpty(filters.date));
  }

  if (notEmpty(filters.ticketCode)) {
    conditions.push('tickets.ticket_code LIKE ?');
    params.push(`%${notEmpty(filters.ticketCode)}%`);
  }

  if (notEmpty(filters.phone)) {
    conditions.push('customers.phone LIKE ?');
    params.push(`%${notEmpty(filters.phone)}%`);
  }

  if (notEmpty(filters.paymentMethod)) {
    conditions.push('tickets.payment_method = ?');
    params.push(notEmpty(filters.paymentMethod));
  }

  if (notEmpty(filters.status)) {
    conditions.push('tickets.status = ?');
    params.push(notEmpty(filters.status));
  }

  if (Number(filters.movieId)) {
    conditions.push('movies.id = ?');
    params.push(Number(filters.movieId));
  }

  if (options.soldByUserId) {
    conditions.push('tickets.sold_by_user_id = ?');
    params.push(options.soldByUserId);
  }

  if (Number(filters.soldByUserId)) {
    conditions.push('tickets.sold_by_user_id = ?');
    params.push(Number(filters.soldByUserId));
  }

  return all(`
    SELECT
      tickets.id,
      tickets.ticket_code,
      tickets.price,
      tickets.status,
      tickets.payment_method,
      tickets.paid_at,
      tickets.cancelled_at,
      tickets.cancel_reason,
      tickets.sold_by_user_id,
      customers.full_name AS customer_name,
      customers.phone AS customer_phone,
      seats.seat_code,
      movies.title AS movie_title,
      movies.id AS movie_id,
      rooms.name AS room_name,
      showtimes.start_time,
      users.full_name AS seller_name
    FROM tickets
    INNER JOIN customers ON customers.id = tickets.customer_id
    INNER JOIN seats ON seats.id = tickets.seat_id
    INNER JOIN showtimes ON showtimes.id = tickets.showtime_id
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    INNER JOIN users ON users.id = tickets.sold_by_user_id
    WHERE ${conditions.join(' AND ')}
    ORDER BY tickets.paid_at DESC, tickets.id DESC
    LIMIT 200
  `, params);
}

function getStaffDashboardData(userId) {
  const today = todayKey();

  const stats = get(`
    SELECT
      COUNT(id) AS ticket_count,
      COALESCE(SUM(price), 0) AS revenue
    FROM tickets
    WHERE sold_by_user_id = ?
      AND status = 'paid'
      AND substr(paid_at, 1, 10) = ?
  `, [userId, today]);

  const todayShowtimes = all(`
    SELECT
      showtimes.id,
      showtimes.start_time,
      showtimes.base_price,
      showtimes.status,
      movies.title AS movie_title,
      rooms.name AS room_name
    FROM showtimes
    INNER JOIN movies ON movies.id = showtimes.movie_id
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    WHERE substr(showtimes.start_time, 1, 10) = ?
      AND showtimes.status != 'closed'
    ORDER BY showtimes.start_time ASC
  `, [today]);

  return {
    stats,
    todayShowtimes,
    recentTickets: listTickets({ date: today, status: 'paid' }, { soldByUserId: userId }).slice(0, 5),
  };
}

function getShowtimeSeatMap(showtimeId) {
  return all(`
    SELECT
      seats.id,
      seats.seat_code,
      seats.row_label,
      seats.seat_number,
      seats.status,
      CASE WHEN tickets.id IS NOT NULL THEN 1 ELSE 0 END AS is_sold
    FROM showtimes
    INNER JOIN rooms ON rooms.id = showtimes.room_id
    INNER JOIN seats ON seats.room_id = rooms.id
    LEFT JOIN tickets ON tickets.showtime_id = showtimes.id
      AND tickets.seat_id = seats.id
      AND ${paidTicketCondition('tickets')}
    WHERE showtimes.id = ?
    ORDER BY seats.row_label ASC, seats.seat_number ASC
  `, [showtimeId]);
}

module.exports = {
  cancelTicket,
  createActivityLog,
  createMovie,
  createRoom,
  createSale,
  createSession,
  createShowtime,
  createStaffUser,
  deleteMovie,
  deleteRoom,
  deleteSession,
  deleteShowtime,
  getAdminDashboardData,
  getReportData,
  getRoomById,
  getSessionUser,
  getShowtimeById,
  getShowtimeSeatMap,
  getStaffDashboardData,
  getTicketByCode,
  getUserByUsername,
  initDatabase,
  listActivityLogs,
  listMovies,
  listRooms,
  listSeatsByRoom,
  listShowtimeOptions,
  listShowtimes,
  listTickets,
  listUsers,
  updateMovie,
  updateRoom,
  updateSeatStatus,
  updateShowtime,
  updateUser,
};
