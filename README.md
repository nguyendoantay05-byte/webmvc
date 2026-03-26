# CinemaMini

CinemaMini là bản MVP của hệ thống quản lý rạp chiếu phim nội bộ, giới hạn đúng phạm vi BTL:

- `Admin`: đăng nhập, quản lý phim, phòng, ghế, lịch chiếu, staff, vé đã bán và thống kê cơ bản
- `Staff`: đăng nhập, xem lịch chiếu, bán vé tại quầy, chọn ghế còn trống, tra cứu vé đã bán trong ngày

## Chức năng nổi bật

- Chặn trùng lịch chiếu theo phòng, có tính thêm 15 phút dọn phòng
- Hủy vé và hoàn ghế để có thể bán lại cho khách khác
- In vé đơn giản để demo thao tác tại quầy
- Lọc nâng cao cho lịch chiếu, vé đã bán và nhật ký hoạt động
- Thống kê theo ngày, theo phim và theo nhân viên
- Nhật ký hoạt động `activity_logs` để theo dõi các thao tác quan trọng

## Stack

- Backend: Node.js thuần (`http`, `node:sqlite`, `crypto`)
- Database demo local: SQLite tự khởi tạo trong `data/cinema-mini.db`
- Database để viết báo cáo / chuyển sang MySQL: `database/schema-mysql.sql`
- Frontend: server-rendered HTML + CSS thuần

## Cấu trúc thư mục

- `backend/src`: logic server, database, utils
- `frontend/src`: render HTML giao diện
- `frontend/public`: CSS và tài nguyên giao diện
- `src`: lớp tương thích để các lệnh chạy cũ vẫn hoạt động

## Chạy dự án

Cần Node.js `>= 24`.

Chế độ theo dõi file và tự reload:

```bash
node scripts/dev.js
```

Chế độ chạy bình thường:

```bash
node src/server.js
```

Mở trình duyệt tại URL được in ra ở terminal.
Nếu cổng `3000` đang bận, hệ thống sẽ tự chuyển sang `3001`, `3002`, ...

Khi chạy `node scripts/dev.js`:

- server tự restart khi bạn sửa file trong `backend/`, `frontend/`, `src/` hoặc `public/`
- trình duyệt sẽ tự reload sau khi server khởi động lại
- cổng được giữ cố định trong suốt phiên làm việc để bạn dễ theo dõi

Tài khoản mẫu:

- Admin: `admin` / `admin123`
- Staff: `staff01` / `staff123`

## Các bảng dữ liệu chính

- `roles`
- `users`
- `movies`
- `rooms`
- `seats`
- `showtimes`
- `customers`
- `tickets`
- `payments`
- `sessions`
- `activity_logs`

## Ghi chú BTL

- Bản demo local dùng SQLite để khởi động nhanh, không cần cài thêm package.
- Thiết kế quan hệ và bảng dữ liệu đã được viết sẵn theo mô hình có thể chuyển sang MySQL.
- Nếu muốn reset dữ liệu demo, xóa file `data/cinema-mini.db` rồi chạy lại server.
