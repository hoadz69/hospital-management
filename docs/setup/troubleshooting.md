# Troubleshooting

- Docker port bận: dừng service đang chiếm port hoặc sửa `infrastructure/docker/docker-compose.dev.yml`.
- Frontend workspace không resolve được package local: chạy `npm install` trong `frontend/`.
- Không đưa secret production thật vào repo.

## Database

- `apply-migrations.ps1` báo `pg_dumpall cluster dump ... Re-run with -ResetDatabase`: backup chứa `CREATE ROLE`/`CREATE DATABASE`, phải chạy kèm `-ResetDatabase` (DB đích sẽ bị drop rồi nạp lại).
- psql báo lỗi `\restrict`/`\unrestrict`: backup được tạo bằng pg_dump mới hơn psql trong container. Runner đã tự lọc 2 meta-command này; nếu restore thủ công thì xóa các dòng đó.
- `PostgreSQL container 'clinic-saas-postgres' is not running`: bật Docker Desktop rồi chạy `.\infrastructure\scripts\dev-up.ps1`.
- `Services with SQL migrations are missing from the dependency order list`: thêm service mới vào `$orderedServices` trong runner (xem `rules/database-rules.md`).

## SSH / server test

- SSH cổng 22 bị `Connection refused` nhưng host vẫn ping được: server có thể dùng cổng SSH khác hoặc `sshd`/firewall đang chặn. Đặt `$env:SSH_PORT` (hoặc trong `deploy.local.ps1`) rồi chạy lại `scripts/runtime/preflight.ps1`. Không ghi host/cổng thật vào docs/log.

## Realtime (SignalR)

- Kết nối WebSocket từ trình duyệt không gửi được header `X-Tenant-Id`, nên hub sẽ trả 400 thiếu tenant context. Cần truyền tenant qua JWT (`accessTokenFactory`) và bật đọc token ở pipeline trước khi nối frontend (xem `docs/architecture/service-boundaries.md`).

## Shell

- Mỗi lệnh PowerShell in cảnh báo thiếu `tools\kiro-rotator\kiro-profile.ps1`: lỗi profile cá nhân của máy, vô hại; exit code của lệnh vẫn chính xác.
