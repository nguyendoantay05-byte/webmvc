const {
  escapeHtml,
  formatCurrency,
  formatDate,
  formatDateTime,
  todayKey,
} = require('../../backend/src/utils');

const adminLinks = [
  { key: 'admin-home', href: '/admin', label: 'Dashboard' },
  { key: 'admin-movies', href: '/admin/movies', label: 'Quản lý phim' },
  { key: 'admin-rooms', href: '/admin/rooms', label: 'Phòng và ghế' },
  { key: 'admin-showtimes', href: '/admin/showtimes', label: 'Lịch chiếu' },
  { key: 'admin-users', href: '/admin/users', label: 'Tài khoản staff' },
  { key: 'admin-tickets', href: '/admin/tickets', label: 'Danh sách vé' },
  { key: 'admin-reports', href: '/admin/reports', label: 'Thống kê' },
  { key: 'admin-logs', href: '/admin/logs', label: 'Nhật ký hoạt động' },
];

const staffLinks = [
  { key: 'staff-home', href: '/staff', label: 'Dashboard' },
  { key: 'staff-sales', href: '/staff/sales', label: 'Bán vé tại quầy' },
  { key: 'staff-tickets', href: '/staff/tickets', label: 'Vé đã bán hôm nay' },
];

function getRoleLabel(roleName) {
  return roleName === 'admin' ? 'Quản trị viên' : 'Nhân viên';
}

function getShowtimeStatusLabel(status) {
  const labels = {
    scheduled: 'Sắp chiếu',
    open: 'Mở bán',
    closed: 'Đã đóng',
  };

  return labels[status] || status;
}

function getSeatStatusLabel(status) {
  const labels = {
    active: 'Hoạt động',
    maintenance: 'Bảo trì',
  };

  return labels[status] || status;
}

function getPaymentMethodLabel(paymentMethod) {
  const labels = {
    cash: 'Tiền mặt',
    transfer: 'Chuyển khoản',
  };

  return labels[paymentMethod] || paymentMethod;
}

function renderDevReloadScript() {
  if (process.env.DEV_RELOAD !== '1') {
    return '';
  }

  const buildId = JSON.stringify(process.env.DEV_BUILD_ID || String(Date.now()));

  return `
    <script>
      (() => {
        const buildId = ${buildId};
        let stopped = false;

        async function checkForRestart() {
          if (stopped) {
            return;
          }

          try {
            const response = await fetch('/__dev-status', {
              cache: 'no-store',
              headers: {
                'x-dev-reload': '1',
              },
            });

            if (response.ok) {
              const data = await response.json();

              if (String(data.buildId) !== String(buildId)) {
                window.location.reload();
                return;
              }
            }
          } catch (error) {
            // Server may be restarting; retry on the next tick.
          }

          setTimeout(checkForRestart, 1000);
        }

        window.addEventListener('beforeunload', () => {
          stopped = true;
        });

        setTimeout(checkForRestart, 1000);
      })();
    </script>
  `;
}

function getTicketStatusLabel(status) {
  const labels = {
    paid: 'Đã thanh toán',
    cancelled: 'Đã hủy',
  };

  return labels[status] || status;
}

function getActionLabel(action) {
  const labels = {
    create: 'Tạo mới',
    update: 'Cập nhật',
    delete: 'Xóa',
    cancel: 'Hủy vé',
  };

  return labels[action] || action;
}

function renderNotice(notice) {
  if (!notice?.message) {
    return '';
  }

  const type = escapeHtml(notice.type || 'success');
  return `<div class="notice notice-${type}">${escapeHtml(notice.message)}</div>`;
}

function renderSidebar(user, activeKey) {
  const links = user.role_name === 'admin' ? adminLinks : staffLinks;

  return `
    <aside class="sidebar">
      <div class="brand">
        <div class="brand-badge">CM</div>
        <div>
          <strong>CinemaMini</strong>
          <p>Quản lý rạp chiếu phim nội bộ</p>
        </div>
      </div>

      <nav class="nav-links">
        ${links.map((link) => `
          <a class="nav-link ${link.key === activeKey ? 'active' : ''}" href="${link.href}">
            ${escapeHtml(link.label)}
          </a>
        `).join('')}
      </nav>

      <div class="sidebar-foot">
        <div class="profile-chip">
          <span>${escapeHtml(user.full_name)}</span>
          <small>${escapeHtml(getRoleLabel(user.role_name))}</small>
        </div>
        <form method="post" action="/logout">
          <button class="ghost-button full-width" type="submit">Đăng xuất</button>
        </form>
      </div>
    </aside>
  `;
}

function renderLayout({ title, user, activeKey, notice, content }) {
  const pageTitle = escapeHtml(title);

  if (!user) {
    return `
      <!DOCTYPE html>
      <html lang="vi">
      <head>
        <meta charset="UTF-8">
        <meta name="viewport" content="width=device-width, initial-scale=1.0">
        <title>${pageTitle}</title>
        <link rel="stylesheet" href="/styles.css">
      </head>
      <body class="login-body">
        <main class="login-shell">
          ${renderNotice(notice)}
          ${content}
        </main>
        ${renderDevReloadScript()}
      </body>
      </html>
    `;
  }

  return `
    <!DOCTYPE html>
    <html lang="vi">
    <head>
      <meta charset="UTF-8">
      <meta name="viewport" content="width=device-width, initial-scale=1.0">
      <title>${pageTitle}</title>
      <link rel="stylesheet" href="/styles.css">
    </head>
    <body>
      <div class="app-shell">
        ${renderSidebar(user, activeKey)}
        <main class="content-shell">
          <header class="page-head">
            <div>
              <p class="eyebrow">${escapeHtml(getRoleLabel(user.role_name))}</p>
              <h1>${pageTitle}</h1>
            </div>
            <div class="page-head-meta">
              <span>${escapeHtml(user.username)}</span>
              <span>${formatDateTime(new Date())}</span>
            </div>
          </header>
          ${renderNotice(notice)}
          ${content}
        </main>
      </div>
      ${renderDevReloadScript()}
    </body>
    </html>
  `;
}

function renderStatCards(stats) {
  return `
    <section class="stats-grid">
      ${stats.map((item) => `
        <article class="stat-card">
          <span>${escapeHtml(item.label)}</span>
          <strong>${escapeHtml(item.value)}</strong>
          <small>${escapeHtml(item.description || '')}</small>
        </article>
      `).join('')}
    </section>
  `;
}

function renderEmptyState(message) {
  return `<div class="empty-state">${escapeHtml(message)}</div>`;
}

function renderMovieOptions(movies, selectedId) {
  return movies.map((movie) => `
    <option value="${movie.id}" ${Number(selectedId) === movie.id ? 'selected' : ''}>
      ${escapeHtml(movie.title)}
    </option>
  `).join('');
}

function renderRoomOptions(rooms, selectedId) {
  return rooms.map((room) => `
    <option value="${room.id}" ${Number(selectedId) === room.id ? 'selected' : ''}>
      ${escapeHtml(room.name)}
    </option>
  `).join('');
}

function renderShowtimeOptions(showtimes, selectedId) {
  return showtimes.map((showtime) => `
    <option value="${showtime.id}" ${Number(selectedId) === showtime.id ? 'selected' : ''}>
      ${escapeHtml(showtime.movie_title)} | ${escapeHtml(showtime.room_name)} | ${escapeHtml(formatDateTime(showtime.start_time))}
    </option>
  `).join('');
}

function renderTicketTable(tickets, options = {}) {
  if (!tickets.length) {
    return renderEmptyState('Chưa có dữ liệu vé phù hợp bộ lọc.');
  }

  const {
    rolePrefix = '/admin',
    canCancel = false,
  } = options;

  return `
    <div class="table-wrap">
      <table class="data-table">
        <thead>
          <tr>
            <th>Mã vé</th>
            <th>Phim</th>
            <th>Phòng / ghế</th>
            <th>Khách hàng</th>
            <th>Thanh toán</th>
            <th>Trạng thái</th>
            <th>Thu ngân</th>
            <th>Thời gian</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          ${tickets.map((ticket) => `
            <tr>
              <td><strong>${escapeHtml(ticket.ticket_code)}</strong></td>
              <td>
                <div>${escapeHtml(ticket.movie_title)}</div>
                <small>${escapeHtml(formatDateTime(ticket.start_time))}</small>
              </td>
              <td>${escapeHtml(ticket.room_name)} / ${escapeHtml(ticket.seat_code)}</td>
              <td>
                <div>${escapeHtml(ticket.customer_name)}</div>
                <small>${escapeHtml(ticket.customer_phone)}</small>
              </td>
              <td>
                <div>${formatCurrency(ticket.price)}</div>
                <small>${escapeHtml(getPaymentMethodLabel(ticket.payment_method))}</small>
              </td>
              <td>
                <div><span class="status-pill">${escapeHtml(getTicketStatusLabel(ticket.status))}</span></div>
                <small>${ticket.cancelled_at ? escapeHtml(formatDateTime(ticket.cancelled_at)) : ''}</small>
              </td>
              <td>${escapeHtml(ticket.seller_name)}</td>
              <td>${escapeHtml(formatDateTime(ticket.paid_at))}</td>
              <td>
                <div class="table-actions">
                  <a class="ghost-button" href="${rolePrefix}/tickets/print?code=${encodeURIComponent(ticket.ticket_code)}">In vé</a>
                  ${canCancel && ticket.status === 'paid' ? `
                    <form method="post" action="${rolePrefix}/tickets/cancel" class="inline-form">
                      <input type="hidden" name="ticket_code" value="${escapeHtml(ticket.ticket_code)}">
                      <input type="hidden" name="cancel_reason" value="Hủy vé tại quầy">
                      <button class="danger-button" type="submit">Hủy vé</button>
                    </form>
                  ` : ''}
                </div>
              </td>
            </tr>
          `).join('')}
        </tbody>
      </table>
    </div>
  `;
}

function renderSeatLegend() {
  return `
    <div class="legend">
      <span><i class="legend-box available"></i> Trống</span>
      <span><i class="legend-box sold"></i> Đã bán</span>
      <span><i class="legend-box maintenance"></i> Bảo trì</span>
    </div>
  `;
}

function groupSeatsByRow(seats) {
  return seats.reduce((rows, seat) => {
    rows[seat.row_label] = rows[seat.row_label] || [];
    rows[seat.row_label].push(seat);
    return rows;
  }, {});
}

function renderLoginPage(notice) {
  const content = `
    <section class="login-card">
      <div class="hero-copy">
        <p class="eyebrow">BTL hệ thống thông tin</p>
        <h1>CinemaMini</h1>
        <p>Hệ thống quản lý rạp chiếu phim nội bộ với 2 phân quyền Admin và Staff.</p>
      </div>

      <form class="form-card" method="post" action="/login">
        <h2>Đăng nhập</h2>
        <label>
          <span>Tên đăng nhập</span>
          <input type="text" name="username" placeholder="admin hoặc staff01" required>
        </label>
        <label>
          <span>Mật khẩu</span>
          <input type="password" name="password" placeholder="Nhập mật khẩu" required>
        </label>
        <button type="submit">Vào hệ thống</button>
        <div class="login-hint">
          <div><strong>Admin:</strong> admin / admin123</div>
          <div><strong>Staff:</strong> staff01 / staff123</div>
        </div>
      </form>
    </section>
  `;

  return renderLayout({
    title: 'Đăng nhập CinemaMini',
    notice,
    content,
  });
}

function renderAdminDashboardPage({ user, notice, data }) {
  const stats = [
    { label: 'Phim', value: String(data.stats.movie_count || 0), description: 'Tổng số phim trong hệ thống' },
    { label: 'Phòng chiếu', value: String(data.stats.room_count || 0), description: 'Phòng và sơ đồ ghế đang quản lý' },
    { label: 'Lịch chiếu', value: String(data.stats.showtime_count || 0), description: 'Toàn bộ suất chiếu đã tạo' },
    { label: 'Vé đã bán', value: String(data.stats.ticket_count || 0), description: 'Tổng số vé của hệ thống' },
    { label: 'Vé đã hủy', value: String(data.stats.cancelled_ticket_count || 0), description: 'Số vé đã hủy để hoàn ghế' },
    { label: 'Nhân viên', value: String(data.stats.staff_count || 0), description: 'Tài khoản staff đang hoạt động' },
    { label: 'Doanh thu hôm nay', value: formatCurrency(data.stats.today_revenue || 0), description: 'Thống kê doanh thu theo ngày' },
  ];

  const content = `
    ${renderStatCards(stats)}

    <section class="panel">
        <div class="panel-head">
          <div>
            <h2>Tác vụ nhanh</h2>
            <p>Những chức năng cần demo trong bài tập lớn.</p>
          </div>
          <div class="chip-row">
            <a class="ghost-button" href="/admin/movies">Thêm phim</a>
            <a class="ghost-button" href="/admin/showtimes">Lập lịch chiếu</a>
            <a class="ghost-button" href="/admin/reports">Xem thống kê</a>
            <a class="ghost-button" href="/admin/logs">Xem nhật ký</a>
          </div>
        </div>
        <div class="quick-links">
        <a class="quick-link-card" href="/admin/movies"><strong>Quản lý phim</strong><span>Thêm, sửa, xóa phim và poster</span></a>
        <a class="quick-link-card" href="/admin/rooms"><strong>Phòng và ghế</strong><span>Tạo phòng, sơ đồ ghế, cập nhật bảo trì</span></a>
        <a class="quick-link-card" href="/admin/users"><strong>Staff</strong><span>Tạo tài khoản, khóa mở tài khoản</span></a>
        </div>
      </section>

    <section class="panel">
        <div class="panel-head">
          <div>
            <h2>Lịch chiếu gần nhất</h2>
            <p>Danh sách suất chiếu phục vụ demo dashboard.</p>
          </div>
        </div>
      ${data.upcomingShowtimes.length ? `
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Phim</th>
                <th>Phòng</th>
                <th>Bắt đầu</th>
                <th>Giá vé</th>
                <th>Trạng thái</th>
                <th>Đã bán</th>
              </tr>
            </thead>
            <tbody>
              ${data.upcomingShowtimes.map((showtime) => `
                <tr>
                  <td>${escapeHtml(showtime.movie_title)}</td>
                  <td>${escapeHtml(showtime.room_name)}</td>
                  <td>${escapeHtml(formatDateTime(showtime.start_time))}</td>
                  <td>${formatCurrency(showtime.base_price)}</td>
                  <td><span class="status-pill">${escapeHtml(getShowtimeStatusLabel(showtime.status))}</span></td>
                  <td>${showtime.sold_count}</td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      ` : renderEmptyState('Chưa có lịch chiếu.')}
    </section>
  `;

  return renderLayout({
    title: 'Dashboard Admin',
    user,
    activeKey: 'admin-home',
    notice,
    content,
  });
}

function renderStaffDashboardPage({ user, notice, data }) {
  const stats = [
    { label: 'Vé bán hôm nay', value: String(data.stats.ticket_count || 0), description: 'Tổng số vé staff đã tạo trong ngày' },
    { label: 'Doanh thu hôm nay', value: formatCurrency(data.stats.revenue || 0), description: 'Chỉ tính các vé do staff này xử lý' },
    { label: 'Suất chiếu hôm nay', value: String(data.todayShowtimes.length || 0), description: 'Để staff chọn nhanh khi bán vé' },
  ];

  const content = `
    ${renderStatCards(stats)}

    <section class="panel dual-panel">
      <div>
        <div class="panel-head">
          <div>
            <h2>Lịch chiếu hôm nay</h2>
            <p>Chọn suất chiếu để vào màn bán vé tại quầy.</p>
          </div>
          <a class="ghost-button" href="/staff/sales">Bán vé ngay</a>
        </div>
        ${data.todayShowtimes.length ? `
          <div class="list-cards">
            ${data.todayShowtimes.map((showtime) => `
              <a class="list-card" href="/staff/sales?showtimeId=${showtime.id}">
                <strong>${escapeHtml(showtime.movie_title)}</strong>
                <span>${escapeHtml(showtime.room_name)} | ${escapeHtml(formatDateTime(showtime.start_time))}</span>
                <small>${formatCurrency(showtime.base_price)} | ${escapeHtml(getShowtimeStatusLabel(showtime.status))}</small>
              </a>
            `).join('')}
          </div>
        ` : renderEmptyState('Hôm nay chưa có lịch chiếu.')}
      </div>

      <div>
        <div class="panel-head">
          <div>
            <h2>5 vé gần nhất</h2>
            <p>Thu ngân có thể tra cứu nhanh trong ngày.</p>
          </div>
          <a class="ghost-button" href="/staff/tickets">Xem toàn bộ</a>
        </div>
        ${data.recentTickets.length ? `
          <div class="mini-list">
            ${data.recentTickets.map((ticket) => `
              <div class="mini-item">
                <strong>${escapeHtml(ticket.ticket_code)}</strong>
                <span>${escapeHtml(ticket.movie_title)} - ${escapeHtml(ticket.seat_code)}</span>
                <small>${escapeHtml(ticket.customer_name)} | ${formatCurrency(ticket.price)}</small>
              </div>
            `).join('')}
          </div>
        ` : renderEmptyState('Staff này chưa bán vé hôm nay.')}
      </div>
    </section>
  `;

  return renderLayout({
    title: 'Dashboard Staff',
    user,
    activeKey: 'staff-home',
    notice,
    content,
  });
}

function renderMoviesPage({ user, notice, movies }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Thêm phim mới</h2>
          <p>Thông tin cơ bản phục vụ bài tập lớn: tên, thể loại, thời lượng, mô tả, poster.</p>
        </div>
      </div>
      <form method="post" action="/admin/movies/create" class="grid-form">
        <label><span>Tên phim</span><input type="text" name="title" required></label>
        <label><span>Thể loại</span><input type="text" name="genre" required></label>
        <label><span>Thời lượng (phút)</span><input type="number" min="1" name="duration_minutes" required></label>
        <label><span>Poster URL</span><input type="url" name="poster_url" placeholder="https://..."></label>
        <label class="span-2"><span>Mô tả</span><textarea name="description" rows="3"></textarea></label>
        <label><span>Trạng thái</span>
          <select name="is_active">
            <option value="1">Đang áp dụng</option>
            <option value="0">Tạm ẩn</option>
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Thêm phim</button>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách phim</h2>
          <p>Có thể sửa nhanh từng phim ngay trong danh sách.</p>
        </div>
      </div>
      ${movies.length ? `
        <div class="entity-stack">
          ${movies.map((movie) => `
            <form method="post" action="/admin/movies/update" class="entity-card">
              <input type="hidden" name="id" value="${movie.id}">
              <div class="entity-header">
                <div>
                  <strong>${escapeHtml(movie.title)}</strong>
                  <small>${escapeHtml(movie.genre)} | ${movie.duration_minutes} phút</small>
                </div>
                <span class="status-pill">${movie.is_active ? 'Đang áp dụng' : 'Tạm ẩn'}</span>
              </div>
              <div class="grid-form compact">
                <label><span>Tên phim</span><input type="text" name="title" value="${escapeHtml(movie.title)}" required></label>
                <label><span>Thể loại</span><input type="text" name="genre" value="${escapeHtml(movie.genre)}" required></label>
                <label><span>Thời lượng</span><input type="number" min="1" name="duration_minutes" value="${movie.duration_minutes}" required></label>
                <label><span>Poster URL</span><input type="url" name="poster_url" value="${escapeHtml(movie.poster_url || '')}"></label>
                <label class="span-2"><span>Mô tả</span><textarea name="description" rows="2">${escapeHtml(movie.description || '')}</textarea></label>
                <label><span>Trạng thái</span>
                  <select name="is_active">
                    <option value="1" ${movie.is_active ? 'selected' : ''}>Đang áp dụng</option>
                    <option value="0" ${movie.is_active ? '' : 'selected'}>Tạm ẩn</option>
                  </select>
                </label>
              </div>
              <div class="form-actions">
                <button type="submit">Lưu cập nhật</button>
                <button class="danger-button" type="submit" formaction="/admin/movies/delete" formnovalidate>Xóa phim</button>
              </div>
            </form>
          `).join('')}
        </div>
      ` : renderEmptyState('Chưa có phim nào trong hệ thống.')}
    </section>
  `;

  return renderLayout({
    title: 'Quản lý phim',
    user,
    activeKey: 'admin-movies',
    notice,
    content,
  });
}

function renderRoomsPage({ user, notice, rooms }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Thêm phòng chiếu</h2>
          <p>Khi tạo phòng mới, hệ thống tự sinh danh sách ghế theo hàng và cột.</p>
        </div>
      </div>
      <form method="post" action="/admin/rooms/create" class="grid-form">
        <label><span>Tên phòng</span><input type="text" name="name" required></label>
        <label><span>Số hàng ghế</span><input type="number" min="1" name="total_rows" required></label>
        <label><span>Số ghế mỗi hàng</span><input type="number" min="1" name="seats_per_row" required></label>
        <div class="form-actions span-2">
          <button type="submit">Tạo phòng</button>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách phòng chiếu</h2>
          <p>Nếu thay đổi số hàng hoặc số ghế mỗi hàng, hệ thống sẽ tạo lại sơ đồ ghế khi phòng chưa phát sinh vé.</p>
        </div>
      </div>
      ${rooms.length ? `
        <div class="entity-stack">
          ${rooms.map((room) => `
            <form method="post" action="/admin/rooms/update" class="entity-card">
              <input type="hidden" name="id" value="${room.id}">
              <div class="entity-header">
                <div>
                  <strong>${escapeHtml(room.name)}</strong>
                  <small>${room.seat_count} ghế | ${room.showtime_count} lịch chiếu</small>
                </div>
                <a class="ghost-button" href="/admin/rooms/seats?roomId=${room.id}">Quản lý ghế</a>
              </div>
              <div class="grid-form compact">
                <label><span>Tên phòng</span><input type="text" name="name" value="${escapeHtml(room.name)}" required></label>
                <label><span>Số hàng ghế</span><input type="number" min="1" name="total_rows" value="${room.total_rows}" required></label>
                <label><span>Số ghế mỗi hàng</span><input type="number" min="1" name="seats_per_row" value="${room.seats_per_row}" required></label>
              </div>
              <div class="form-actions">
                <button type="submit">Lưu phòng</button>
                <button class="danger-button" type="submit" formaction="/admin/rooms/delete" formnovalidate>Xóa phòng</button>
              </div>
            </form>
          `).join('')}
        </div>
      ` : renderEmptyState('Chưa có phòng chiếu nào.')}
    </section>
  `;

  return renderLayout({
    title: 'Quản lý phòng và ghế',
    user,
    activeKey: 'admin-rooms',
    notice,
    content,
  });
}

function renderSeatManagementPage({ user, notice, room, seats }) {
  const groupedSeats = groupSeatsByRow(seats);
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>${escapeHtml(room.name)}</h2>
          <p>${room.seat_count} ghế | ${room.total_rows} hàng | ${room.seats_per_row} ghế mỗi hàng</p>
        </div>
        <a class="ghost-button" href="/admin/rooms">Quay lại danh sách phòng</a>
      </div>
      ${renderSeatLegend()}
      <div class="seat-preview">
        <div class="screen-label">Màn hình</div>
        ${Object.entries(groupedSeats).map(([rowLabel, rowSeats]) => `
          <div class="seat-row">
            <span class="row-label">${escapeHtml(rowLabel)}</span>
            ${rowSeats.map((seat) => `
              <span class="seat-box ${seat.status === 'maintenance' ? 'maintenance' : 'available'}">${escapeHtml(seat.seat_code)}</span>
            `).join('')}
          </div>
        `).join('')}
      </div>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Cập nhật trạng thái ghế</h2>
          <p>Đánh dấu ghế bảo trì để staff không thể chọn khi bán vé.</p>
        </div>
      </div>
      <div class="table-wrap">
        <table class="data-table">
          <thead>
            <tr>
              <th>Mã ghế</th>
              <th>Hàng</th>
              <th>Số ghế</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${seats.map((seat) => `
              <tr>
                <td>${escapeHtml(seat.seat_code)}</td>
                <td>${escapeHtml(seat.row_label)}</td>
                <td>${seat.seat_number}</td>
                <td>
                  <form id="seat-form-${seat.id}" method="post" action="/admin/seats/update" class="inline-form">
                    <input type="hidden" name="seat_id" value="${seat.id}">
                    <input type="hidden" name="room_id" value="${room.id}">
                    <select name="status">
                      <option value="active" ${seat.status === 'active' ? 'selected' : ''}>Hoạt động</option>
                      <option value="maintenance" ${seat.status === 'maintenance' ? 'selected' : ''}>Bảo trì</option>
                    </select>
                  </form>
                </td>
                <td>
                  <button type="submit" form="seat-form-${seat.id}">Lưu</button>
                </td>
              </tr>
            `).join('')}
          </tbody>
        </table>
      </div>
    </section>
  `;

  return renderLayout({
    title: `Quản lý ghế - ${room.name}`,
    user,
    activeKey: 'admin-rooms',
    notice,
    content,
  });
}

function renderShowtimesPage({ user, notice, showtimes, movies, rooms, filters }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Bộ lọc lịch chiếu</h2>
          <p>Lọc theo ngày, phim, phòng và trạng thái để quản lý nhanh hơn.</p>
        </div>
      </div>
      <form method="get" action="/admin/showtimes" class="grid-form">
        <label><span>Ngày chiếu</span><input type="date" name="date" value="${escapeHtml(filters.date || '')}"></label>
        <label><span>Phim</span>
          <select name="movieId">
            <option value="">Tất cả phim</option>
            ${movies.map((movie) => `
              <option value="${movie.id}" ${Number(filters.movieId) === movie.id ? 'selected' : ''}>${escapeHtml(movie.title)}</option>
            `).join('')}
          </select>
        </label>
        <label><span>Phòng</span>
          <select name="roomId">
            <option value="">Tất cả phòng</option>
            ${rooms.map((room) => `
              <option value="${room.id}" ${Number(filters.roomId) === room.id ? 'selected' : ''}>${escapeHtml(room.name)}</option>
            `).join('')}
          </select>
        </label>
        <label><span>Trạng thái</span>
          <select name="status">
            <option value="">Tất cả trạng thái</option>
            <option value="scheduled" ${filters.status === 'scheduled' ? 'selected' : ''}>Sắp chiếu</option>
            <option value="open" ${filters.status === 'open' ? 'selected' : ''}>Mở bán</option>
            <option value="closed" ${filters.status === 'closed' ? 'selected' : ''}>Đã đóng</option>
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Lọc lịch chiếu</button>
          <a class="ghost-button" href="/admin/showtimes">Bỏ lọc</a>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Tạo lịch chiếu</h2>
          <p>Admin chọn phim, phòng, ngày giờ và giá vé cơ bản.</p>
        </div>
      </div>
      <form method="post" action="/admin/showtimes/create" class="grid-form">
        <label><span>Phim</span><select name="movie_id" required>${renderMovieOptions(movies)}</select></label>
        <label><span>Phòng</span><select name="room_id" required>${renderRoomOptions(rooms)}</select></label>
        <label><span>Ngày giờ chiếu</span><input type="datetime-local" name="start_time" required></label>
        <label><span>Giá vé cơ bản</span><input type="number" min="1000" step="1000" name="base_price" required></label>
        <label><span>Trạng thái</span>
          <select name="status">
            <option value="scheduled">Sắp chiếu</option>
            <option value="open">Mở bán</option>
            <option value="closed">Đã đóng</option>
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Thêm lịch chiếu</button>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách lịch chiếu</h2>
          <p>Nếu suất chiếu đã bán vé, hệ thống khóa việc đổi phim hoặc phòng.</p>
        </div>
      </div>
      ${showtimes.length ? `
        <div class="entity-stack">
          ${showtimes.map((showtime) => `
            <form method="post" action="/admin/showtimes/update" class="entity-card">
              <input type="hidden" name="id" value="${showtime.id}">
              <div class="entity-header">
                <div>
                  <strong>${escapeHtml(showtime.movie_title)}</strong>
                  <small>${escapeHtml(showtime.room_name)} | ${escapeHtml(formatDateTime(showtime.start_time))}</small>
                </div>
                <span class="status-pill">${escapeHtml(getShowtimeStatusLabel(showtime.status))} | ${showtime.sold_count} vé</span>
              </div>
              <div class="grid-form compact">
                <label><span>Phim</span><select name="movie_id">${renderMovieOptions(movies, showtime.movie_id)}</select></label>
                <label><span>Phòng</span><select name="room_id">${renderRoomOptions(rooms, showtime.room_id)}</select></label>
                <label><span>Ngày giờ</span><input type="datetime-local" name="start_time" value="${escapeHtml(showtime.start_time)}" required></label>
                <label><span>Giá vé</span><input type="number" min="1000" step="1000" name="base_price" value="${showtime.base_price}" required></label>
                <label><span>Trạng thái</span>
                  <select name="status">
                    <option value="scheduled" ${showtime.status === 'scheduled' ? 'selected' : ''}>Sắp chiếu</option>
                    <option value="open" ${showtime.status === 'open' ? 'selected' : ''}>Mở bán</option>
                    <option value="closed" ${showtime.status === 'closed' ? 'selected' : ''}>Đã đóng</option>
                  </select>
                </label>
              </div>
              <div class="form-actions">
                <button type="submit">Lưu lịch chiếu</button>
                <button class="danger-button" type="submit" formaction="/admin/showtimes/delete" formnovalidate>Xóa lịch chiếu</button>
              </div>
            </form>
          `).join('')}
        </div>
      ` : renderEmptyState('Chưa có lịch chiếu nào.')}
    </section>
  `;

  return renderLayout({
    title: 'Quản lý lịch chiếu',
    user,
    activeKey: 'admin-showtimes',
    notice,
    content,
  });
}

function renderUsersPage({ user, notice, users }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Tạo tài khoản staff</h2>
          <p>Admin cấp username, password và số điện thoại cho nhân viên bán vé.</p>
        </div>
      </div>
      <form method="post" action="/admin/users/create" class="grid-form">
        <label><span>Họ tên</span><input type="text" name="full_name" required></label>
        <label><span>Tên đăng nhập</span><input type="text" name="username" required></label>
        <label><span>Mật khẩu</span><input type="password" name="password" required></label>
        <label><span>Số điện thoại</span><input type="text" name="phone"></label>
        <label><span>Trạng thái</span>
          <select name="is_active">
            <option value="1">Đang hoạt động</option>
            <option value="0">Tạm khóa</option>
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Tạo tài khoản</button>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách tài khoản</h2>
          <p>Admin có thể khóa/mở tài khoản và reset mật khẩu staff.</p>
        </div>
      </div>
      ${users.length ? `
        <div class="entity-stack">
          ${users.map((item) => `
            <form method="post" action="/admin/users/update" class="entity-card">
              <input type="hidden" name="id" value="${item.id}">
              <div class="entity-header">
                <div>
                  <strong>${escapeHtml(item.full_name)}</strong>
                  <small>${escapeHtml(item.username)} | ${escapeHtml(getRoleLabel(item.role_name))}</small>
                </div>
                <span class="status-pill">${item.is_active ? 'Đang hoạt động' : 'Tạm khóa'}</span>
              </div>
              <div class="grid-form compact">
                <label><span>Họ tên</span><input type="text" name="full_name" value="${escapeHtml(item.full_name)}" required></label>
                <label><span>Số điện thoại</span><input type="text" name="phone" value="${escapeHtml(item.phone || '')}"></label>
                <label><span>Mật khẩu mới</span><input type="password" name="password" placeholder="Bỏ trống nếu giữ nguyên"></label>
                <label><span>Trạng thái</span>
                  <select name="is_active" ${item.role_name === 'admin' ? 'disabled' : ''}>
                    <option value="1" ${item.is_active ? 'selected' : ''}>Đang hoạt động</option>
                    <option value="0" ${item.is_active ? '' : 'selected'}>Tạm khóa</option>
                  </select>
                </label>
              </div>
              <div class="form-actions">
                <button type="submit">Lưu tài khoản</button>
              </div>
            </form>
          `).join('')}
        </div>
      ` : renderEmptyState('Chưa có tài khoản nào.')}
    </section>
  `;

  return renderLayout({
    title: 'Quản lý tài khoản staff',
    user,
    activeKey: 'admin-users',
    notice,
    content,
  });
}

function renderAdminTicketsPage({ user, notice, tickets, filters, movies, users }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Tra cứu vé</h2>
          <p>Admin xem danh sách vé đã bán theo ngày, mã vé hoặc số điện thoại.</p>
        </div>
      </div>
      <form method="get" action="/admin/tickets" class="grid-form">
        <label><span>Ngày bán</span><input type="date" name="date" value="${escapeHtml(filters.date || '')}"></label>
        <label><span>Mã vé</span><input type="text" name="ticketCode" value="${escapeHtml(filters.ticketCode || '')}" placeholder="VE..."></label>
        <label><span>Số điện thoại</span><input type="text" name="phone" value="${escapeHtml(filters.phone || '')}" placeholder="09..."></label>
        <label><span>Phương thức</span>
          <select name="paymentMethod">
            <option value="">Tất cả</option>
            <option value="cash" ${filters.paymentMethod === 'cash' ? 'selected' : ''}>Tiền mặt</option>
            <option value="transfer" ${filters.paymentMethod === 'transfer' ? 'selected' : ''}>Chuyển khoản</option>
          </select>
        </label>
        <label><span>Trạng thái</span>
          <select name="status">
            <option value="">Tất cả</option>
            <option value="paid" ${filters.status === 'paid' ? 'selected' : ''}>Đã thanh toán</option>
            <option value="cancelled" ${filters.status === 'cancelled' ? 'selected' : ''}>Đã hủy</option>
          </select>
        </label>
        <label><span>Phim</span>
          <select name="movieId">
            <option value="">Tất cả phim</option>
            ${movies.map((movie) => `
              <option value="${movie.id}" ${Number(filters.movieId) === movie.id ? 'selected' : ''}>${escapeHtml(movie.title)}</option>
            `).join('')}
          </select>
        </label>
        <label><span>Nhân viên</span>
          <select name="soldByUserId">
            <option value="">Tất cả nhân viên</option>
            ${users.filter((item) => item.role_name === 'staff').map((item) => `
              <option value="${item.id}" ${Number(filters.soldByUserId) === item.id ? 'selected' : ''}>${escapeHtml(item.full_name)}</option>
            `).join('')}
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Lọc dữ liệu</button>
          <a class="ghost-button" href="/admin/tickets">Bỏ lọc</a>
        </div>
      </form>
    </section>
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách vé đã bán</h2>
          <p>Tổng hợp vé toàn hệ thống, hỗ trợ in vé và hủy vé khi cần.</p>
        </div>
      </div>
      ${renderTicketTable(tickets, { rolePrefix: '/admin', canCancel: true })}
    </section>
  `;

  return renderLayout({
    title: 'Danh sách vé đã bán',
    user,
    activeKey: 'admin-tickets',
    notice,
    content,
  });
}

function renderReportsPage({ user, notice, report }) {
  const stats = [
    { label: 'Tổng số vé', value: String(report.summary.total_tickets || 0), description: 'Toàn bộ vé đã bán trong hệ thống' },
    { label: 'Vé đã hủy', value: String(report.summary.cancelled_tickets || 0), description: 'Các vé đã được hủy để hoàn ghế' },
    { label: 'Tổng doanh thu', value: formatCurrency(report.summary.total_revenue || 0), description: 'Doanh thu cơ bản của rạp' },
    { label: 'Phim bán chạy nhất', value: report.topMovie ? report.topMovie.title : 'Chưa có', description: report.topMovie ? `${report.topMovie.ticket_count} vé` : 'Cần phát sinh giao dịch' },
    { label: 'Nhân viên nổi bật', value: report.topStaff ? report.topStaff.full_name : 'Chưa có', description: report.topStaff ? `${report.topStaff.ticket_count} vé` : 'Chưa có giao dịch' },
  ];

  const content = `
    ${renderStatCards(stats)}

    <section class="panel dual-panel">
      <div>
        <div class="panel-head">
          <div>
            <h2>Doanh thu 7 ngày gần nhất</h2>
            <p>Thống kê cơ bản, để đưa vào phần báo cáo BTL.</p>
          </div>
        </div>
        ${report.dailyRevenue.length ? `
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr><th>Ngày</th><th>Số vé</th><th>Doanh thu</th></tr>
              </thead>
              <tbody>
                ${report.dailyRevenue.map((item) => `
                  <tr>
                    <td>${escapeHtml(formatDate(item.sale_day))}</td>
                    <td>${item.ticket_count}</td>
                    <td>${formatCurrency(item.revenue)}</td>
                  </tr>
                `).join('')}
              </tbody>
            </table>
          </div>
        ` : renderEmptyState('Chưa có doanh thu.')}
      </div>

      <div>
        <div class="panel-head">
          <div>
            <h2>Xếp hạng phim</h2>
            <p>Doanh thu theo phim để đưa vào báo cáo.</p>
          </div>
        </div>
        ${report.movieRanking.length ? `
          <div class="mini-list">
            ${report.movieRanking.map((movie, index) => `
              <div class="mini-item">
                <strong>#${index + 1} ${escapeHtml(movie.title)}</strong>
                <span>${movie.ticket_count} vé</span>
                <small>${formatCurrency(movie.revenue)}</small>
              </div>
            `).join('')}
          </div>
        ` : renderEmptyState('Chưa có phim nào phát sinh doanh thu.')}
      </div>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Xếp hạng nhân viên</h2>
          <p>Thống kê theo nhân viên bán vé để đánh giá hiệu suất.</p>
        </div>
      </div>
      ${report.staffRanking.length ? `
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr><th>Nhân viên</th><th>Username</th><th>Số vé</th><th>Doanh thu</th></tr>
            </thead>
            <tbody>
              ${report.staffRanking.map((item) => `
                <tr>
                  <td>${escapeHtml(item.full_name)}</td>
                  <td>${escapeHtml(item.username)}</td>
                  <td>${item.ticket_count}</td>
                  <td>${formatCurrency(item.revenue)}</td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      ` : renderEmptyState('Chưa có nhân viên nào phát sinh doanh thu.')}
    </section>
  `;

  return renderLayout({
    title: 'Thống kê cơ bản',
    user,
    activeKey: 'admin-reports',
    notice,
    content,
  });
}

function renderStaffSalesPage({ user, notice, showtimes, selectedShowtime, seats }) {
  const groupedSeats = groupSeatsByRow(seats || []);
  const availableCount = seats.filter((seat) => seat.status === 'active' && !Number(seat.is_sold)).length;
  const soldCount = seats.filter((seat) => Number(seat.is_sold)).length;
  const maintenanceCount = seats.filter((seat) => seat.status === 'maintenance').length;

  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Bán vé tại quầy</h2>
          <p>Staff chọn lịch chiếu, xem sơ đồ ghế và tạo vé cho khách ngay tại quầy.</p>
        </div>
      </div>
      <form method="get" action="/staff/sales" class="grid-form">
        <label class="span-2">
          <span>Lịch chiếu</span>
          <select name="showtimeId">
            <option value="">Chọn lịch chiếu</option>
            ${renderShowtimeOptions(showtimes, selectedShowtime?.id)}
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Tải sơ đồ ghế</button>
        </div>
      </form>
    </section>

    ${selectedShowtime ? `
      <section class="panel">
        <div class="panel-head">
          <div>
            <h2>${escapeHtml(selectedShowtime.movie_title)}</h2>
            <p>${escapeHtml(selectedShowtime.room_name)} | ${escapeHtml(formatDateTime(selectedShowtime.start_time))} | ${formatCurrency(selectedShowtime.base_price)}</p>
          </div>
          <div class="chip-row">
            <span class="status-pill">Trống: ${availableCount}</span>
            <span class="status-pill">Đã bán: ${soldCount}</span>
            <span class="status-pill">Bảo trì: ${maintenanceCount}</span>
          </div>
        </div>
        ${renderSeatLegend()}
        <form method="post" action="/staff/sales/create" class="sales-form">
          <input type="hidden" name="showtime_id" value="${selectedShowtime.id}">
          <div class="sales-panel">
            <div class="panel-subtle">
              <div class="screen-label">Màn hình</div>
              <div class="seat-selection">
                ${Object.entries(groupedSeats).map(([rowLabel, rowSeats]) => `
                  <div class="seat-row selection-row">
                    <span class="row-label">${escapeHtml(rowLabel)}</span>
                    ${rowSeats.map((seat) => {
                      const stateClass = Number(seat.is_sold) ? 'sold' : seat.status === 'maintenance' ? 'maintenance' : 'available';
                      const disabled = Number(seat.is_sold) || seat.status === 'maintenance';
                      return `
                        <label class="seat-option ${stateClass}">
                          <input type="checkbox" name="seatIds" value="${seat.id}" ${disabled ? 'disabled' : ''}>
                          <span>${escapeHtml(seat.seat_code)}</span>
                        </label>
                      `;
                    }).join('')}
                  </div>
                `).join('')}
              </div>
            </div>

            <div class="panel-subtle">
              <h3>Thông tin khách hàng</h3>
              <div class="grid-form compact">
                <label><span>Họ tên</span><input type="text" name="customer_name" required></label>
                <label><span>Số điện thoại</span><input type="text" name="phone" required></label>
                <label><span>Email</span><input type="email" name="email"></label>
                <label><span>Thanh toán</span>
                  <select name="payment_method">
                    <option value="cash">Tiền mặt</option>
                    <option value="transfer">Chuyển khoản giả lập</option>
                  </select>
                </label>
              </div>
              <div class="form-actions">
                <button type="submit">Tạo vé và thanh toán</button>
              </div>
            </div>
          </div>
        </form>
      </section>
    ` : `
      <section class="panel">
        ${renderEmptyState('Hãy chọn một lịch chiếu để bắt đầu bán vé.')}
      </section>
    `}
  `;

  return renderLayout({
    title: 'Bán vé tại quầy',
    user,
    activeKey: 'staff-sales',
    notice,
    content,
  });
}

function renderStaffTicketsPage({ user, notice, tickets, filters, movies }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Tra cứu vé đã bán trong ngày</h2>
          <p>Staff tìm theo mã vé hoặc số điện thoại khách hàng.</p>
        </div>
      </div>
      <form method="get" action="/staff/tickets" class="grid-form">
        <label><span>Ngày bán</span><input type="date" name="date" value="${escapeHtml(filters.date || todayKey())}"></label>
        <label><span>Mã vé</span><input type="text" name="ticketCode" value="${escapeHtml(filters.ticketCode || '')}"></label>
        <label><span>Số điện thoại</span><input type="text" name="phone" value="${escapeHtml(filters.phone || '')}"></label>
        <label><span>Phương thức</span>
          <select name="paymentMethod">
            <option value="">Tất cả</option>
            <option value="cash" ${filters.paymentMethod === 'cash' ? 'selected' : ''}>Tiền mặt</option>
            <option value="transfer" ${filters.paymentMethod === 'transfer' ? 'selected' : ''}>Chuyển khoản</option>
          </select>
        </label>
        <label><span>Trạng thái</span>
          <select name="status">
            <option value="">Tất cả</option>
            <option value="paid" ${filters.status === 'paid' ? 'selected' : ''}>Đã thanh toán</option>
            <option value="cancelled" ${filters.status === 'cancelled' ? 'selected' : ''}>Đã hủy</option>
          </select>
        </label>
        <label><span>Phim</span>
          <select name="movieId">
            <option value="">Tất cả phim</option>
            ${movies.map((movie) => `
              <option value="${movie.id}" ${Number(filters.movieId) === movie.id ? 'selected' : ''}>${escapeHtml(movie.title)}</option>
            `).join('')}
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Lọc dữ liệu</button>
          <a class="ghost-button" href="/staff/tickets">Mặc định hôm nay</a>
        </div>
      </form>
    </section>
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Danh sách vé</h2>
          <p>Chỉ hiển thị các vé do staff hiện tại đã xử lý, có thể in hoặc hủy vé.</p>
        </div>
      </div>
      ${renderTicketTable(tickets, { rolePrefix: '/staff', canCancel: true })}
    </section>
  `;

  return renderLayout({
    title: 'Vé đã bán trong ngày',
    user,
    activeKey: 'staff-tickets',
    notice,
    content,
  });
}

function renderLogsPage({ user, notice, logs, users, filters }) {
  const content = `
    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Bộ lọc nhật ký</h2>
          <p>Theo dõi thao tác quản trị và bán vé trong hệ thống.</p>
        </div>
      </div>
      <form method="get" action="/admin/logs" class="grid-form">
        <label><span>Ngày</span><input type="date" name="date" value="${escapeHtml(filters.date || '')}"></label>
        <label><span>Người dùng</span>
          <select name="userId">
            <option value="">Tất cả người dùng</option>
            ${users.map((item) => `
              <option value="${item.id}" ${Number(filters.userId) === item.id ? 'selected' : ''}>${escapeHtml(item.full_name)}</option>
            `).join('')}
          </select>
        </label>
        <label><span>Hành động</span>
          <select name="action">
            <option value="">Tất cả hành động</option>
            <option value="create" ${filters.action === 'create' ? 'selected' : ''}>Tạo mới</option>
            <option value="update" ${filters.action === 'update' ? 'selected' : ''}>Cập nhật</option>
            <option value="delete" ${filters.action === 'delete' ? 'selected' : ''}>Xóa</option>
            <option value="cancel" ${filters.action === 'cancel' ? 'selected' : ''}>Hủy vé</option>
          </select>
        </label>
        <label><span>Đối tượng</span>
          <select name="entityType">
            <option value="">Tất cả</option>
            <option value="movie" ${filters.entityType === 'movie' ? 'selected' : ''}>Phim</option>
            <option value="room" ${filters.entityType === 'room' ? 'selected' : ''}>Phòng</option>
            <option value="seat" ${filters.entityType === 'seat' ? 'selected' : ''}>Ghế</option>
            <option value="showtime" ${filters.entityType === 'showtime' ? 'selected' : ''}>Lịch chiếu</option>
            <option value="user" ${filters.entityType === 'user' ? 'selected' : ''}>Tài khoản</option>
            <option value="ticket" ${filters.entityType === 'ticket' ? 'selected' : ''}>Vé</option>
          </select>
        </label>
        <div class="form-actions span-2">
          <button type="submit">Lọc nhật ký</button>
          <a class="ghost-button" href="/admin/logs">Bỏ lọc</a>
        </div>
      </form>
    </section>

    <section class="panel">
      <div class="panel-head">
        <div>
          <h2>Nhật ký hoạt động</h2>
          <p>Ghi nhận các thao tác quan trọng để trình bày phần kiểm soát hệ thống.</p>
        </div>
      </div>
      ${logs.length ? `
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr><th>Thời gian</th><th>Người dùng</th><th>Hành động</th><th>Đối tượng</th><th>Mô tả</th></tr>
            </thead>
            <tbody>
              ${logs.map((log) => `
                <tr>
                  <td>${escapeHtml(formatDateTime(log.created_at))}</td>
                  <td>${escapeHtml(log.user_name)}<br><small>${escapeHtml(log.username)}</small></td>
                  <td>${escapeHtml(getActionLabel(log.action))}</td>
                  <td>${escapeHtml(log.entity_type)}${log.entity_id ? ` #${log.entity_id}` : ''}</td>
                  <td>${escapeHtml(log.description)}</td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      ` : renderEmptyState('Chưa có nhật ký nào phù hợp bộ lọc.')}
    </section>
  `;

  return renderLayout({
    title: 'Nhật ký hoạt động',
    user,
    activeKey: 'admin-logs',
    notice,
    content,
  });
}

function renderPrintTicketPage({ user, ticket, backPath }) {
  const statusLabel = getTicketStatusLabel(ticket.status);

  return `
    <!DOCTYPE html>
    <html lang="vi">
    <head>
      <meta charset="UTF-8">
      <meta name="viewport" content="width=device-width, initial-scale=1.0">
      <title>In vé - ${escapeHtml(ticket.ticket_code)}</title>
      <link rel="stylesheet" href="/styles.css">
      <style>
        .print-shell { max-width: 860px; margin: 0 auto; padding: 24px; }
        .ticket-print { background: #fffdf8; border: 1px solid #ddd2c1; border-radius: 24px; box-shadow: 0 18px 45px rgba(19,41,61,.12); overflow: hidden; }
        .ticket-head { padding: 24px; background: linear-gradient(135deg, #13293d, #1b3d58); color: #fff; display: flex; justify-content: space-between; gap: 16px; }
        .ticket-body { padding: 24px; display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
        .ticket-meta { padding: 16px; border: 1px solid #ddd2c1; border-radius: 16px; background: #f8f4ec; }
        .ticket-meta strong { display: block; margin-bottom: 6px; }
        .print-actions { margin-top: 16px; display: flex; gap: 12px; flex-wrap: wrap; }
        @media print {
          .print-actions { display: none; }
          body { background: white; }
          .ticket-print { box-shadow: none; border: 0; }
        }
      </style>
    </head>
    <body>
      <main class="print-shell">
        <section class="ticket-print">
          <header class="ticket-head">
            <div>
              <p class="eyebrow" style="color:#f5d2b5">CinemaMini</p>
              <h1 style="margin:0">Vé xem phim</h1>
              <p style="margin:8px 0 0">${escapeHtml(ticket.movie_title)}</p>
            </div>
            <div>
              <span class="status-pill">${escapeHtml(statusLabel)}</span>
            </div>
          </header>
          <div class="ticket-body">
            <div class="ticket-meta">
              <strong>Mã vé</strong>
              <div>${escapeHtml(ticket.ticket_code)}</div>
            </div>
            <div class="ticket-meta">
              <strong>Khách hàng</strong>
              <div>${escapeHtml(ticket.customer_name)}</div>
              <small>${escapeHtml(ticket.customer_phone)}</small>
            </div>
            <div class="ticket-meta">
              <strong>Suất chiếu</strong>
              <div>${escapeHtml(formatDateTime(ticket.start_time))}</div>
            </div>
            <div class="ticket-meta">
              <strong>Phòng / Ghế</strong>
              <div>${escapeHtml(ticket.room_name)} / ${escapeHtml(ticket.seat_code)}</div>
            </div>
            <div class="ticket-meta">
              <strong>Thanh toán</strong>
              <div>${escapeHtml(getPaymentMethodLabel(ticket.payment_method))}</div>
              <small>${formatCurrency(ticket.price)}</small>
            </div>
            <div class="ticket-meta">
              <strong>Nhân viên bán</strong>
              <div>${escapeHtml(ticket.seller_name)}</div>
              <small>${escapeHtml(ticket.seller_username)}</small>
            </div>
          </div>
        </section>
        <div class="print-actions">
          <a class="ghost-button" href="${backPath}">Quay lại</a>
          <button type="button" onclick="window.print()">In vé ngay</button>
        </div>
      </main>
      ${renderDevReloadScript()}
    </body>
    </html>
  `;
}

module.exports = {
  renderAdminDashboardPage,
  renderAdminTicketsPage,
  renderLoginPage,
  renderLogsPage,
  renderMoviesPage,
  renderPrintTicketPage,
  renderReportsPage,
  renderRoomsPage,
  renderSeatManagementPage,
  renderShowtimesPage,
  renderStaffDashboardPage,
  renderStaffSalesPage,
  renderStaffTicketsPage,
  renderUsersPage,
};
