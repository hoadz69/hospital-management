# Local Development

Tài liệu khởi chạy local cho Clinic SaaS. Không ghi host/IP/key/mật khẩu thật vào file này; cấu hình máy nằm trong `deploy.local.ps1` (gitignore).

## 1. Frontend (chạy được ngay, không cần Docker)

```powershell
npm --prefix frontend install
npm --prefix frontend run dev:public    # Public Website  -> http://localhost:5173
npm --prefix frontend run dev:clinic    # Clinic Admin    -> http://localhost:5174
npm --prefix frontend run dev:owner     # Owner Admin     -> http://localhost:5175
npm --prefix frontend run dev:overview  # Owner Admin + dashboard toàn cảnh -> http://localhost:5175/overview
```

- Không đặt `VITE_API_BASE_URL` thì `tenantClient` dùng mock fallback; các client không có mock (vd owner billing) sẽ báo lỗi rõ ràng và trang hiển thị "Dữ liệu mẫu offline".
- Verify trước khi commit: `npm --prefix frontend run typecheck` và `npm --prefix frontend run build`.

## 2. Hạ tầng local (Docker Desktop)

```powershell
.\infrastructure\scripts\dev-up.ps1     # PostgreSQL 16, MongoDB 7, Redis 7, Kafka 3.7
.\infrastructure\scripts\dev-down.ps1
```

Container mặc định: `clinic-saas-postgres` (DB `clinic_saas_dev`), `clinic-saas-mongodb` (DB `clinic_saas_cms_dev`), `clinic-saas-redis`, `clinic-saas-kafka`.

## 3. Database: migrations + restore backup

Runner duy nhất: `infrastructure/scripts/apply-migrations.ps1` (chạy toàn bộ SQL migrations idempotent theo thứ tự `tenant → identity → template → catalog → booking → customer → billing → notification → report`).

```powershell
# Kiểm tra thứ tự + backup, không đụng DB
.\infrastructure\scripts\apply-migrations.ps1 -DryRun

# DB trống: chỉ chạy migrations
.\infrastructure\scripts\apply-migrations.ps1

# Dựng lại dữ liệu thật từ backup rồi nối migrations mới hơn backup
.\infrastructure\scripts\apply-migrations.ps1 `
  -RestoreBackupPath "d:\project\database\backup_postgres.sql" -ResetDatabase `
  -RestoreMongoArchivePath "d:\project\database\backup_mongo.tar.gz"

# Chạy trên server qua SSH (đọc DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH/SSH_PORT từ deploy.local.ps1)
.\infrastructure\scripts\apply-migrations.ps1 -Mode RemoteSsh
```

- `-ResetDatabase` sẽ DROP database đích: chỉ dùng cho môi trường dev/test.
- Restore Mongo hiện chỉ hỗ trợ `-Mode LocalDocker`; mật khẩu Mongo được đọc bên trong container.

## 4. Backend

```powershell
& "C:\Program Files\dotnet\dotnet.exe" build backend/ClinicSaaS.Backend.sln
& "C:\Program Files\dotnet\dotnet.exe" test backend/ClinicSaaS.Backend.sln --no-build
```

Smoke qua API Gateway cần chạy đủ: API Gateway `:5018`, Tenant `:5006`, Website CMS `:5010`, Catalog `:5030`, Booking `:5031`, Customer `:5032` (xem `AGENTS.md` mục Server Test Runtime Rule). Trước smoke phải nạp `. .\deploy.local.ps1`.

## 5. Dashboard toàn cảnh dự án

Nguồn duy nhất: `docs/overview/hospital_management_overview.html`. Sau khi sửa, đồng bộ sang Owner Admin bằng `.\scripts\docs\sync-overview.ps1` (xem `docs/overview/README.md`).
