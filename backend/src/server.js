const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const {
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
} = require('./database');
const {
  clearCookie,
  parseCookies,
  parseFormBody,
  redirect,
  redirectWithMessage,
  setCookie,
  todayKey,
  verifyPassword,
} = require('./utils');
const {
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
} = require('../../frontend/src/views');

const stylePath = path.join(__dirname, '..', '..', 'frontend', 'public', 'styles.css');

initDatabase();

function sendHtml(response, html, statusCode = 200) {
  response.writeHead(statusCode, {
    'Content-Type': 'text/html; charset=utf-8',
  });
  response.end(html);
}

function sendText(response, text, statusCode = 200, contentType = 'text/plain; charset=utf-8') {
  response.writeHead(statusCode, {
    'Content-Type': contentType,
  });
  response.end(text);
}

function sendJson(response, payload, statusCode = 200) {
  response.writeHead(statusCode, {
    'Content-Type': 'application/json; charset=utf-8',
    'Cache-Control': 'no-store',
  });
  response.end(JSON.stringify(payload));
}

function getNotice(url) {
  const message = url.searchParams.get('message');
  const type = url.searchParams.get('type') || 'success';

  return message ? { message, type } : null;
}

function dashboardPath(user) {
  return user?.role_name === 'admin' ? '/admin' : '/staff';
}

function ticketListPath(user) {
  return user?.role_name === 'admin' ? '/admin/tickets' : '/staff/tickets';
}

function requireRole(response, user, roleName) {
  if (!user) {
    redirectWithMessage(response, '/login', 'Vui lòng đăng nhập để tiếp tục.', 'error');
    return false;
  }

  if (user.role_name !== roleName) {
    redirectWithMessage(response, dashboardPath(user), 'Bạn không có quyền truy cập mục này.', 'error');
    return false;
  }

  return true;
}

async function handleFormAction(request, response, handler, paths) {
  const body = await parseFormBody(request);

  try {
    const message = await handler(body);
    const successPath = typeof paths.success === 'function' ? paths.success(body) : paths.success;
    redirectWithMessage(response, successPath, message || 'Cập nhật thành công.');
  } catch (error) {
    const errorPath = typeof paths.error === 'function' ? paths.error(body) : (paths.error || paths.success);
    redirectWithMessage(response, errorPath, error.message || 'Đã xảy ra lỗi.', 'error');
  }
}

function canAccessTicket(user, ticket) {
  if (!user || !ticket) {
    return false;
  }

  return user.role_name === 'admin' || ticket.sold_by_user_id === user.id;
}

function serveStatic(url, response) {
  if (url.pathname !== '/styles.css') {
    return false;
  }

  const css = fs.readFileSync(stylePath, 'utf8');
  sendText(response, css, 200, 'text/css; charset=utf-8');
  return true;
}

function notFound(response) {
  sendHtml(response, '<h1>404 - Không tìm thấy trang</h1>', 404);
}

function serverError(response, error) {
  sendHtml(response, `<h1>500 - Lỗi hệ thống</h1><pre>${error.message}</pre>`, 500);
}

async function routeAdmin(request, response, url, user, notice) {
  if (request.method === 'GET' && url.pathname === '/admin') {
    sendHtml(response, renderAdminDashboardPage({ user, notice, data: getAdminDashboardData() }));
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/movies') {
    sendHtml(response, renderMoviesPage({ user, notice, movies: listMovies() }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/movies/create') {
    await handleFormAction(request, response, (body) => {
      const movieId = createMovie(body);
      createActivityLog(user.id, 'create', 'movie', movieId, `Thêm phim "${body.title}".`);
      return 'Thêm phim thành công.';
    }, { success: '/admin/movies' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/movies/update') {
    await handleFormAction(request, response, (body) => {
      const movieId = updateMovie(body);
      createActivityLog(user.id, 'update', 'movie', movieId, `Cập nhật phim "${body.title}".`);
      return 'Cập nhật phim thành công.';
    }, { success: '/admin/movies' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/movies/delete') {
    await handleFormAction(request, response, (body) => {
      deleteMovie(Number(body.id));
      createActivityLog(user.id, 'delete', 'movie', Number(body.id), `Xóa phim ID ${body.id}.`);
      return 'Xóa phim thành công.';
    }, { success: '/admin/movies' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/rooms') {
    sendHtml(response, renderRoomsPage({ user, notice, rooms: listRooms() }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/rooms/create') {
    await handleFormAction(request, response, (body) => {
      const roomId = createRoom(body);
      createActivityLog(user.id, 'create', 'room', roomId, `Tạo phòng "${body.name}".`);
      return 'Tạo phòng thành công.';
    }, { success: '/admin/rooms' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/rooms/update') {
    await handleFormAction(request, response, (body) => {
      const roomId = updateRoom(body);
      createActivityLog(user.id, 'update', 'room', roomId, `Cập nhật phòng "${body.name}".`);
      return 'Cập nhật phòng thành công.';
    }, { success: '/admin/rooms' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/rooms/delete') {
    await handleFormAction(request, response, (body) => {
      deleteRoom(Number(body.id));
      createActivityLog(user.id, 'delete', 'room', Number(body.id), `Xóa phòng ID ${body.id}.`);
      return 'Xóa phòng thành công.';
    }, { success: '/admin/rooms' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/rooms/seats') {
    const roomId = Number(url.searchParams.get('roomId'));
    const room = getRoomById(roomId);

    if (!room) {
      redirectWithMessage(response, '/admin/rooms', 'Không tìm thấy phòng chiếu.', 'error');
      return;
    }

    sendHtml(response, renderSeatManagementPage({
      user,
      notice,
      room,
      seats: listSeatsByRoom(roomId),
    }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/seats/update') {
    await handleFormAction(request, response, (body) => {
      updateSeatStatus(Number(body.seat_id), body.status);
      createActivityLog(user.id, 'update', 'seat', Number(body.seat_id), `Cập nhật trạng thái ghế #${body.seat_id} thành ${body.status}.`);
      return 'Cập nhật ghế thành công.';
    }, {
      success: (body) => `/admin/rooms/seats?roomId=${body.room_id}`,
      error: (body) => `/admin/rooms/seats?roomId=${body.room_id}`,
    });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/showtimes') {
    const filters = {
      date: url.searchParams.get('date') || '',
      movieId: url.searchParams.get('movieId') || '',
      roomId: url.searchParams.get('roomId') || '',
      status: url.searchParams.get('status') || '',
    };
    sendHtml(response, renderShowtimesPage({
      user,
      notice,
      showtimes: listShowtimes(filters),
      movies: listMovies(),
      rooms: listRooms(),
      filters,
    }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/showtimes/create') {
    await handleFormAction(request, response, (body) => {
      const showtimeId = createShowtime(body);
      createActivityLog(user.id, 'create', 'showtime', showtimeId, `Tạo lịch chiếu cho phim ID ${body.movie_id} ở phòng ID ${body.room_id}.`);
      return 'Thêm lịch chiếu thành công.';
    }, { success: '/admin/showtimes' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/showtimes/update') {
    await handleFormAction(request, response, (body) => {
      const showtimeId = updateShowtime(body);
      createActivityLog(user.id, 'update', 'showtime', showtimeId, `Cập nhật lịch chiếu ID ${showtimeId}.`);
      return 'Cập nhật lịch chiếu thành công.';
    }, { success: '/admin/showtimes' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/showtimes/delete') {
    await handleFormAction(request, response, (body) => {
      deleteShowtime(Number(body.id));
      createActivityLog(user.id, 'delete', 'showtime', Number(body.id), `Xóa lịch chiếu ID ${body.id}.`);
      return 'Xóa lịch chiếu thành công.';
    }, { success: '/admin/showtimes' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/users') {
    sendHtml(response, renderUsersPage({ user, notice, users: listUsers() }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/users/create') {
    await handleFormAction(request, response, (body) => {
      const createdUserId = createStaffUser(body);
      createActivityLog(user.id, 'create', 'user', createdUserId, `Tạo tài khoản staff "${body.username}".`);
      return 'Tạo tài khoản staff thành công.';
    }, { success: '/admin/users' });
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/users/update') {
    await handleFormAction(request, response, (body) => {
      const updatedUserId = updateUser(body);
      createActivityLog(user.id, 'update', 'user', updatedUserId, `Cập nhật tài khoản ID ${updatedUserId}.`);
      return 'Cập nhật tài khoản thành công.';
    }, { success: '/admin/users' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/tickets') {
    const filters = {
      date: url.searchParams.get('date') || '',
      ticketCode: url.searchParams.get('ticketCode') || '',
      phone: url.searchParams.get('phone') || '',
      paymentMethod: url.searchParams.get('paymentMethod') || '',
      status: url.searchParams.get('status') || '',
      movieId: url.searchParams.get('movieId') || '',
      soldByUserId: url.searchParams.get('soldByUserId') || '',
    };

    sendHtml(response, renderAdminTicketsPage({
      user,
      notice,
      filters,
      tickets: listTickets(filters),
      movies: listMovies(),
      users: listUsers(),
    }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/admin/tickets/cancel') {
    await handleFormAction(request, response, (body) => {
      const ticket = cancelTicket(body.ticket_code, user.id, body.cancel_reason);
      createActivityLog(user.id, 'cancel', 'ticket', ticket.id, `Hủy vé ${ticket.ticket_code}.`);
      return `Hủy vé ${ticket.ticket_code} thành công.`;
    }, { success: '/admin/tickets' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/tickets/print') {
    const ticket = getTicketByCode(url.searchParams.get('code'));

    if (!ticket) {
      redirectWithMessage(response, '/admin/tickets', 'Không tìm thấy vé để in.', 'error');
      return;
    }

    sendHtml(response, renderPrintTicketPage({
      user,
      ticket,
      backPath: '/admin/tickets',
    }));
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/reports') {
    sendHtml(response, renderReportsPage({
      user,
      notice,
      report: getReportData(),
    }));
    return;
  }

  if (request.method === 'GET' && url.pathname === '/admin/logs') {
    const filters = {
      date: url.searchParams.get('date') || '',
      userId: url.searchParams.get('userId') || '',
      action: url.searchParams.get('action') || '',
      entityType: url.searchParams.get('entityType') || '',
    };

    sendHtml(response, renderLogsPage({
      user,
      notice,
      logs: listActivityLogs(filters),
      users: listUsers(),
      filters,
    }));
    return;
  }

  notFound(response);
}

async function routeStaff(request, response, url, user, notice) {
  if (request.method === 'GET' && url.pathname === '/staff') {
    sendHtml(response, renderStaffDashboardPage({
      user,
      notice,
      data: getStaffDashboardData(user.id),
    }));
    return;
  }

  if (request.method === 'GET' && url.pathname === '/staff/sales') {
    const showtimes = listShowtimeOptions();
    const selectedShowtimeId = Number(url.searchParams.get('showtimeId'));
    const selectedShowtime = selectedShowtimeId ? getShowtimeById(selectedShowtimeId) : null;
    const seats = selectedShowtime ? getShowtimeSeatMap(selectedShowtime.id) : [];

    sendHtml(response, renderStaffSalesPage({
      user,
      notice,
      showtimes,
      selectedShowtime,
      seats,
    }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/staff/sales/create') {
    await handleFormAction(request, response, (body) => {
      const tickets = createSale({
        showtimeId: Number(body.showtime_id),
        seatIds: body.seatIds,
        customerName: body.customer_name,
        phone: body.phone,
        email: body.email,
        paymentMethod: body.payment_method,
        soldByUserId: user.id,
      });

      createActivityLog(
        user.id,
        'create',
        'ticket',
        tickets[0]?.id,
        `Bán ${tickets.length} vé cho lịch chiếu ID ${body.showtime_id}: ${tickets.map((ticket) => ticket.ticketCode).join(', ')}.`,
      );

      return `Tạo ${tickets.length} vé thành công: ${tickets.map((ticket) => ticket.ticketCode).join(', ')}`;
    }, {
      success: (body) => `/staff/sales?showtimeId=${body.showtime_id}`,
      error: (body) => `/staff/sales?showtimeId=${body.showtime_id}`,
    });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/staff/tickets') {
    const filters = {
      date: url.searchParams.get('date') || todayKey(),
      ticketCode: url.searchParams.get('ticketCode') || '',
      phone: url.searchParams.get('phone') || '',
      paymentMethod: url.searchParams.get('paymentMethod') || '',
      status: url.searchParams.get('status') || '',
      movieId: url.searchParams.get('movieId') || '',
    };

    sendHtml(response, renderStaffTicketsPage({
      user,
      notice,
      filters,
      tickets: listTickets(filters, { soldByUserId: user.id }),
      movies: listMovies(),
    }));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/staff/tickets/cancel') {
    await handleFormAction(request, response, (body) => {
      const ticket = getTicketByCode(body.ticket_code);

      if (!ticket || !canAccessTicket(user, ticket)) {
        throw new Error('Bạn không có quyền hủy vé này.');
      }

      const cancelledTicket = cancelTicket(body.ticket_code, user.id, body.cancel_reason);
      createActivityLog(user.id, 'cancel', 'ticket', cancelledTicket.id, `Hủy vé ${cancelledTicket.ticket_code}.`);
      return `Hủy vé ${cancelledTicket.ticket_code} thành công.`;
    }, { success: '/staff/tickets' });
    return;
  }

  if (request.method === 'GET' && url.pathname === '/staff/tickets/print') {
    const ticket = getTicketByCode(url.searchParams.get('code'));

    if (!ticket || !canAccessTicket(user, ticket)) {
      redirectWithMessage(response, '/staff/tickets', 'Bạn không có quyền in vé này.', 'error');
      return;
    }

    sendHtml(response, renderPrintTicketPage({
      user,
      ticket,
      backPath: '/staff/tickets',
    }));
    return;
  }

  notFound(response);
}

async function handleRequest(request, response) {
  const url = new URL(request.url, `http://${request.headers.host}`);

  if (serveStatic(url, response)) {
    return;
  }

  if (request.method === 'GET' && url.pathname === '/__dev-status') {
    sendJson(response, {
      buildId: process.env.DEV_BUILD_ID || 'production',
      devReload: process.env.DEV_RELOAD === '1',
    });
    return;
  }

  const cookies = parseCookies(request);
  const user = getSessionUser(cookies.cinema_session);
  const notice = getNotice(url);

  if (request.method === 'GET' && url.pathname === '/') {
    redirect(response, user ? dashboardPath(user) : '/login');
    return;
  }

  if (request.method === 'GET' && url.pathname === '/login') {
    if (user) {
      redirect(response, dashboardPath(user));
      return;
    }

    sendHtml(response, renderLoginPage(notice));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/login') {
    const body = await parseFormBody(request);
    const account = getUserByUsername(body.username);

    if (!account || !account.is_active || !verifyPassword(body.password, account.password_hash)) {
      redirectWithMessage(response, '/login', 'Sai tên đăng nhập hoặc mật khẩu.', 'error');
      return;
    }

    const token = createSession(account.id);
    setCookie(response, 'cinema_session', token, { maxAge: 60 * 60 * 8 });
    redirect(response, dashboardPath(account));
    return;
  }

  if (request.method === 'POST' && url.pathname === '/logout') {
    deleteSession(cookies.cinema_session);
    clearCookie(response, 'cinema_session');
    redirectWithMessage(response, '/login', 'Đăng xuất thành công.');
    return;
  }

  if (url.pathname.startsWith('/admin')) {
    if (!requireRole(response, user, 'admin')) {
      return;
    }

    await routeAdmin(request, response, url, user, notice);
    return;
  }

  if (url.pathname.startsWith('/staff')) {
    if (!requireRole(response, user, 'staff')) {
      return;
    }

    await routeStaff(request, response, url, user, notice);
    return;
  }

  notFound(response);
}

function createApp() {
  return http.createServer((request, response) => {
    handleRequest(request, response).catch((error) => {
      serverError(response, error);
    });
  });
}

function startServer(startPort = Number(process.env.PORT || 3000), maxAttempts = 10) {
  const maxPort = startPort + Math.max(0, Number(maxAttempts || 0));

  function listenOnPort(port) {
    const server = createApp();

    server.once('error', (error) => {
      if (error.code === 'EADDRINUSE' && port < maxPort) {
        const nextPort = port + 1;
        console.warn(`Cổng ${port} đang được sử dụng, thử cổng ${nextPort}...`);
        listenOnPort(nextPort);
        return;
      }

      console.error(`Không thể khởi động server: ${error.message}`);
      process.exitCode = 1;
    });

    server.listen(port, () => {
      console.log(`CinemaMini is running at http://localhost:${port}`);
    });

    return server;
  }

  return listenOnPort(startPort);
}

if (require.main === module) {
  startServer();
}

module.exports = {
  createApp,
  startServer,
};
