# CinemaMini

CinemaMini hiện đã được tách lại theo đúng kiểu:

- `backend/`
- `frontend/`
- `.gitignore`
- `README.md`

## Cấu trúc chính

- `backend/src`: server, database, utils
- `backend/scripts`: script dev auto-reload
- `backend/data`: file SQLite local
- `backend/database`: schema MySQL để viết báo cáo
- `backend/package.json`: script chạy backend
- `frontend/src`: render HTML giao diện
- `frontend/public`: CSS giao diện

## Cách chạy

Chạy chế độ dev:

```bash
cd backend
npm run dev
```

Chạy bình thường:

```bash
cd backend
npm start
```

Nếu không dùng `npm`, bạn cũng có thể chạy trực tiếp từ thư mục gốc:

```bash
node backend/scripts/dev.js
```

hoặc:

```bash
node backend/src/server.js
```

Mở trình duyệt tại URL được in ra ở terminal.
Nếu cổng `3000` đang bận, hệ thống sẽ tự chuyển sang `3001`, `3002`, ...

## Tài khoản mẫu

- Admin: `admin` / `admin123`
- Staff: `staff01` / `staff123`

## Ghi chú

- Database demo local nằm ở `backend/data/cinema-mini.db`
- Schema MySQL nằm ở `backend/database/schema-mysql.sql`
- Khi chạy `npm run dev` hoặc `node backend/scripts/dev.js`, server sẽ tự restart và trình duyệt tự reload khi bạn sửa file trong `backend/` hoặc `frontend/`
