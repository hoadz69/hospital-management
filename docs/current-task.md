# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-06 (review vong 2)

Dashboard tong ngan de resume. Chi tiet active:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Progress UI/Figma tracked: `docs/project-progress.md`
- Visual Project Overview Dashboard: `docs/overview/hospital_management_overview.html` (nhúng trực tiếp tại `owner-admin /overview`)
- Roadmap dài hạn: `docs/roadmap/clinic-saas-roadmap.md`
- Cold archive: `docs/archive/**`, `temp/archive/**`

Khong doc archive trong task thuong ngay, tru khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Snapshot

| Lane | Trang thai ngan | Blocker chinh | Next |
|---|---|---|---|
| Backend/DevOps | **100% GREEN** — Đủ 13/13 `.NET 9` Microservices Clean Architecture (thêm `RealtimeGateway` SignalR + `NotificationService.Tests` + `ReportService.Tests`), 68 projects build 0 warning/0 error, **655/655 unit tests PASS**. Đã tạo `infrastructure/scripts/apply-migrations.ps1` (36 SQL) + hỗ trợ `SSH_PORT`. | Docker local tắt & server SSH cổng 22 đang từ chối kết nối (cần cấu hình `SSH_PORT` hoặc bật Docker để chạy migration runtime); external providers giữ tắt mặc định. | Chạy `apply-migrations.ps1` lên DB runtime khi có Docker/SSH, sau đó bật dần Phase 8 external providers. |
| Frontend & Figma V3 | **GREEN build, 92.5% tracker** — 3 Apps (`52` trang Vue 3) + 5 packages đạt `typecheck` & `build` **0 lỗi**. Owner `/overview`, `/domains`, `/billing` dùng API thật; `/templates`, `/monitoring`, `/audit-logs`, `/settings` là bản xem trước. Figma Page `65:2` tổng **95 frames**, tracker `49/53`. | Chưa chạy live E2E browser smoke với DB thật do Docker/SSH offline (UI chạy ngay bằng Mock Fallback). | Chạy E2E browser smoke khi API Gateway + DB online. |
| Docs / Git / Overview | Đã đồng bộ toàn bộ roadmap, lane plans, `project-progress.md`, `figma-v3-missing-frames-spec.md`, tích hợp `docs/overview/hospital_management_overview.html`, chia 4 commits chuẩn và đồng bộ nhánh `main` == `agentv3`. | Chưa `git push` lên GitHub theo guardrail mặc định (chờ owner lệnh push). | Khi owner duyệt, chạy `git push origin agentv3 main`. |

## Verify Gan Nhat

- **2026-12-06 `REVIEW-ROUND-2`** (sửa lỗi thật + ghi trung thực):
  - **DB runner**: `apply-migrations.ps1` sửa lỗi restore cluster dump (`-ResetDatabase`, lọc `CREATE/ALTER ROLE` + `\restrict`), thêm `-RestoreMongoArchivePath`, bỏ hard-check 36 file; dry-run 3 kịch bản PASS.
  - **Realtime**: chặn `public.tenant` subscribe kênh nội bộ, `JoinTenantChannelAsync` bắt buộc trùng tenant kết nối; `dotnet build` 0 warning/0 error, `dotnet test` **655/655 PASS** (RealtimeGateway 13).
  - **Owner Admin**: `/domains` + `/billing` bỏ dữ liệu giả trộn vào API thật, gọi API domain/billing thật; 4 trang `/templates`, `/monitoring`, `/audit-logs`, `/settings` gắn nhãn "Bản xem trước" (chưa có API owner). Tracker điều chỉnh **49/53 = 92.5%**.
  - **Figma**: +2 frame (Owner Global Template Library, Annotation nguồn dữ liệu), đặt tên `127:2`, cập nhật TOC `104:2` → 95 frames.
  - **Tri thức**: `docs/setup/local-development.md`, `docs/setup/troubleshooting.md`, `docs/architecture/service-boundaries.md`, `rules/database-rules.md`, `docs/agents/frontend-agent.md`, `docs/overview/README.md`, `scripts/docs/sync-overview.ps1`.

- **2026-12-05 `FULL-TEAM-SYNC-AND-V3-UPGRADE`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (68 projects, 0 warnings, 0 errors)**; `dotnet test --no-build` **PASS (13/13 test projects, 653/653 tests Passed, 0 Failed)**.
  - **Database/Scripts**: `infrastructure/scripts/apply-migrations.ps1 -Mode LocalDocker -DryRun` **PASS (36/36 SQL migrations ordered)**; `preflight.ps1` & `bootstrap-databases.ps1` hỗ trợ `SSH_PORT`.
  - **Frontend**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors, cả 3 apps `clinic-admin`, `owner-admin`, `public-web`)**.
  - **Figma V3**: Vẽ mới & kiểm tra ảnh trực quan **15 frames** (`347:2`, `347:54`, `347:74`, `348:2`, `348:78`, `348:145`, `348:209`, `348:254`, `349:2`, `349:108`, `349:189`, `350:2`, `350:82`, `350:120`, `350:166`) trên file `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` (tổng **93 frames**).
  - **Overview Dashboard**: Cập nhật đồng bộ ở `docs/overview/hospital_management_overview.html`, `frontend/apps/owner-admin/public/hospital_management_overview.html` và artifact `hospital_management_overview.html`.
