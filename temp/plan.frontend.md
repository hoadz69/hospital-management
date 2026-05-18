# Kế Hoạch Frontend - Living Active Plan

Ngày cập nhật: 2026-05-18

## Vai Trò File

File này là active plan để agent mới resume frontend mà không phải đọc archive. Không dùng file này làm lịch sử append-only; sau mỗi lượt chỉ cập nhật trạng thái hiện tại, điểm dừng, bước tiếp theo, verify và blocker.

Archive chi tiết: `temp/archive/plan.frontend.history.md`. Chỉ đọc archive khi owner yêu cầu rõ, active plan trỏ tới section cụ thể, hoặc cần bằng chứng debug cũ.

## Current Active Slice

**FE-B6 Done/Verified 2026-05-18: Responsive + route smoke polish. Next: owner chọn slice UI tiếp theo hoặc quay lại FE-B1 khi backend Domain DNS/SSL runtime smoke PASS.**

Kết luận từ handoff hiện tại:

- Frontend không có implementation đang dở. Last completed slice vẫn là Owner Admin Audit Log Drawer mock-first trên `/clinics/:tenantId`.
- Backend đang dở thật là Domain DNS/SSL API runtime smoke pending; đây là blocker cho real API wiring, không phải UI implementation đang dở.
- Mục tiêu owner hiện tại là tiếp tục làm UI càng xa càng tốt theo `/goal`, nên lane chính là Frontend. Backend/DB/Figma không sửa nếu owner không giao rõ.
- Owner đã duyệt plan và yêu cầu bắt đầu implement theo `/goal`.
- Backend Domain DNS/SSL runtime smoke vẫn pending, nên bỏ qua FE-B1 real API handoff và làm UI mock-first theo thứ tự owner giao.

### Current Active Slice Vừa Hoàn Tất

`FE-B2` - Clinic Admin V1 Shell mock-first.

Mục tiêu:

- Dựng shell đầu tiên cho `frontend/apps/clinic-admin` gồm router, sidebar, topbar và dashboard mock-first. Done.
- Tập trung trải nghiệm quản trị theo tenant: lịch hẹn hôm nay, hàng đợi bệnh nhân, trạng thái vận hành, tác vụ nhanh. Done.
- Không gọi backend/API mới, không sửa database/infrastructure/Figma. Done.

Allowed files cho slice này:

```txt
frontend/apps/clinic-admin/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riêng cho `FE-B2`:

- `clinic-admin` dùng Vue Router và route mặc định `/dashboard`; route unknown redirect về dashboard. Done.
- Shell có sidebar/topbar responsive, thể hiện tenant context rõ ràng, không hardcode fallback bảo mật kiểu cross-tenant. Done.
- Dashboard mock-first có các vùng vận hành chính: KPI hôm nay, lịch hẹn, hàng đợi bệnh nhân, trạng thái phòng/dịch vụ và tác vụ nhanh. Done.
- UI có loading/empty/error/success hoặc status surfaces hợp lý bằng state local/mock; không gọi backend thật. Done.
- Không sửa shared UI/API client/store/package dùng chung trong slice này. Done.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chỉ có warning LF/CRLF trên Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite clinic-admin `http://127.0.0.1:5174/dashboard` HTTP 200.

### Current Active Slice Vừa Hoàn Tất

`FE-B3` - Clinic Admin Website Settings mock-first.

Mục tiêu:

- Thêm route `/website` trong `frontend/apps/clinic-admin` cho Clinic Admin quản lý website tenant bằng dữ liệu mock/local state. Done.
- Bao phủ các vùng cốt lõi: nhận diện thương hiệu, hero slider, template/module homepage, domain/publish status. Done.
- Không gọi backend/API mới, không sửa shared UI/API client/store/package dùng chung, không sửa backend/database/infrastructure/Figma. Done.

Allowed files cho slice này:

```txt
frontend/apps/clinic-admin/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riêng cho `FE-B3`:

- Sidebar bật route `/website`; route render qua `ClinicAdminLayout` và không làm hỏng `/dashboard`. Done.
- Website settings page mock-first có brand settings, hero slider list, template/module controls và domain/publish status. Done.
- Có local save/publish state surface cho success/error/loading; không gọi backend thật. Done.
- UI responsive desktop/mobile, không có text/button tràn khỏi container. Done by responsive CSS/typecheck; visual QA chưa chạy vì không phải commit UI lớn.
- Không sửa shared UI/API client/store/package dùng chung trong slice này. Done.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; route smoke `/dashboard` và `/website` nếu dev server sẵn. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chỉ có warning LF/CRLF trên Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite clinic-admin `http://127.0.0.1:5174/dashboard` HTTP 200 và `/website` HTTP 200.

### Deferred Slice Ghi Chú

`FE-WA-10` - Frontend API context hardening + `/goal` execution loop bootstrap.

Lý do chọn trước khi mở rộng toàn bộ UI:

- Roadmap Phase 4+ đánh dấu risk CRITICAL: `httpClient`/request layer còn pattern hardcode `X-Owner-Role: OwnerSuperAdmin`.
- Public Web, Clinic Admin, Booking và Owner Admin đều sẽ cần request context rõ ràng. Làm nền API context trước giúp giảm lặp lại hardcode khi mở rộng UI.
- Scope đủ nhỏ để chạy trong một lượt và verify được bằng `typecheck`/`build`, nhưng có giá trị nền cho các wave UI sau.

Nếu owner muốn bỏ qua hardening để dựng màn ngay, active slice thay thế là `FE-WB-00` Public Website V3 shell mock-first.

### `/goal` Execution Queue

Chạy tuần tự, mỗi slice xong phải cập nhật `temp/plan.frontend.md` + `docs/current-task.frontend.md`, verify rồi mới chuyển slice kế tiếp. Không cố ôm nhiều wave trong một diff.

| Thứ tự | Slice | Mục tiêu | Trạng thái |
|---|---|---|---|
| 0 | Plan gate | Chốt queue, acceptance, verify, allowed files | Done |
| 1 | `FE-B1` Owner Admin Domain DNS/SSL real API handoff | Chỉ làm khi backend Domain DNS/SSL runtime smoke PASS rõ | Skipped/pending backend smoke |
| 2 | `FE-B2` Clinic Admin V1 Shell | Router/layout/sidebar/topbar/dashboard mock-first cho `frontend/apps/clinic-admin` | Done/Verified 2026-05-18 |
| 3 | `FE-B3` Clinic Admin Website Settings | Brand/slider/template/domain settings mock-first trong Clinic Admin | Done/Verified 2026-05-18 |
| 4 | `FE-B4` Public Website V1 tenant-aware homepage | Tenant-aware homepage mock-first cho public web | Done/Verified 2026-05-18 |
| 5 | `FE-B5` Shared UI hardening | Chỉ làm nếu có duplication thật sau B2-B4 | Skipped for now: chưa đủ duplication shared đáng refactor |
| 6 | `FE-B6` Responsive + route smoke polish | Polish responsive/smoke cho routes đã dựng | Done/Verified 2026-05-18 |

### Current Active Slice Vừa Hoàn Tất

`FE-B4` - Public Website V1 tenant-aware homepage.

Mục tiêu:

- Thay placeholder `frontend/apps/public-web` bằng homepage tenant-aware dùng `mockTenant`. Done.
- Trang chủ có visual asset, hero booking CTA, dịch vụ, bác sĩ/đội ngũ, trạng thái domain/tenant và liên hệ. Done.
- Không gọi backend/API mới, không sửa backend/database/infrastructure/Figma. Done.

Allowed files cho slice này:

```txt
frontend/apps/public-web/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riêng cho `FE-B4`:

- Public homepage hiển thị tên/phòng khám/domain từ tenant context mock, không hardcode tenant khác ngoài fixture hiện có. Done.
- First viewport có brand/clinic rõ ràng, visual asset liên quan y tế, CTA đặt lịch và hint của section tiếp theo. Done.
- Có các khối dịch vụ, bác sĩ/đội ngũ, giờ mở cửa/liên hệ và trạng thái website/booking mock-first. Done.
- UI responsive desktop/mobile, không có text/button tràn khỏi container. Done by responsive CSS/typecheck; visual QA chưa chạy vì không phải commit UI lớn.
- Không gọi backend thật, không sửa shared UI/API client/store/package dùng chung trong slice này. Done.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; route smoke public-web `/` nếu dev server sẵn. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chỉ có warning LF/CRLF trên Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite public-web `http://127.0.0.1:5173/` HTTP 200.

Current next decision:

- `FE-B5` chỉ làm nếu thấy duplication thật đủ đáng để kéo lên shared UI. Với diff hiện tại, duplication chủ yếu là layout CSS app-specific, chưa nên refactor shared ngay.
- Next thực dụng: `FE-B6` route smoke polish hoặc owner chọn slice UI tiếp theo.

### Current Active Slice Vừa Hoàn Tất

`FE-B6` - Responsive + route smoke polish.

Mục tiêu:

- Smoke các route UI đã dựng trong lượt này: `clinic-admin /dashboard`, `clinic-admin /website`, `public-web /`. Done.
- Kiểm tra nhanh desktop/mobile bằng CSS/layout review trong source và build; chỉ sửa code nếu thấy lỗi rõ trong route smoke hoặc responsive container. Done, không phát hiện lỗi cần sửa thêm.
- Không mở rộng feature, không gọi backend/API mới, không sửa backend/database/infrastructure/Figma. Done.

Allowed files cho slice này:

```txt
frontend/apps/clinic-admin/src/**
frontend/apps/public-web/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riêng cho `FE-B6`:

- Dev route smoke trả HTTP 200 cho `http://127.0.0.1:5174/dashboard`, `http://127.0.0.1:5174/website`, `http://127.0.0.1:5173/`. PASS 2026-05-18.
- `clinic-admin` và `public-web` có responsive breakpoint cho mobile/tablet; các CTA/list chính có width fallback ở mobile. Done by source review.
- Không phát sinh shared UI/API client/backend changes. Done.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- Route smoke: clinic dashboard HTTP 200, clinic website HTTP 200, public home HTTP 200.
- `git diff --check`: PASS, chỉ có warning LF/CRLF trên Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

### Acceptance Riêng Cho `FE-WA-10`

- Không còn cấu hình role owner bị hardcode trực tiếp trong `frontend/apps/owner-admin/src/services/*Client.ts`; role/header source phải đi qua factory/config rõ ràng.
- Không đổi API path/contract hiện có của Tenant API và Owner Plan API.
- Owner Admin vẫn chạy được mock fallback khi backend không sẵn sàng.
- `frontend/packages/api-client` giữ boundary package: không import router, Pinia, app store, env/storage trực tiếp từ app.
- Nếu sửa symbol trong shared API client/service, trước khi code phải chạy GitNexus impact theo `AGENTS.md`.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`.

### Acceptance Mặc Định Cho Các Slice UI Sau

- Route trong scope render không crash ở desktop/mobile.
- Có loading, empty, error và success/conflict state nếu flow có dữ liệu hoặc action.
- Mock-first được phép cho UI mới, nhưng không dùng mock để đánh dấu E2E thật khi backend có thể smoke.
- Không sửa backend/database/infrastructure/Figma nếu owner không giao rõ.
- Mỗi slice chỉ chạm allowed frontend areas đã liệt kê trong file này.

## Last Stopping Point

- Phase 3 Owner Admin Tenant Slice: Done/Verified.
- A5 shared UI foundation: Done/Verified.
- A5 adoption vào Owner Admin: Done/Verified.
- A9 `/plans` API wiring: Done/Verified.
- A7 state surfaces: Done/Verified ngay 2026-05-13.
- A6 Owner Admin V3 visual polish: Done/Verified ngay 2026-05-13.
- Owner Admin Domain DNS Retry + SSL Pending UI mock-first: Done/Verified ngay 2026-05-13.
- Owner Admin Tenant Lifecycle Confirm Modal mock-first: Done/Verified ngay 2026-05-13.
- Owner Admin Audit Log Drawer mock-first: Done/Verified ngay 2026-05-13.
- FE real API smoke: PASS có caveat owner-plan backend vẫn là contract stub.
- Không có frontend implementation đang dở.

## Progress Snapshot

| Hạng mục | Trạng thái | Ghi chú |
|---|---|---|
| Phase 3 tenant routes | Done/Verified | Đã smoke với Tenant API persistence thật qua PostgreSQL. |
| A5 shared UI | Done/Verified | `KPITile`, `ModuleChips`, `PlanBadge`, `EmptyState`, `DomainStateRow`, `CommandPalette`, `TenantSwitcher`; boundary check PASS. |
| A5 adoption | Done/Verified | Dashboard/Clinics/Clinic detail/Create wizard đã dùng shared display components phù hợp. |
| A9 `/plans` | Done/Verified | Page dùng `planCatalogClient`, mock fallback còn giữ, bulk-change dùng BE A.2 payload. |
| A7 state surfaces | Done/Verified | Thêm shared `StatePanel`; adopt loading/error surface cho Dashboard, Clinics, Clinic detail, Create wizard, Plans catalog. |
| A6 visual polish | Done/Verified | Thống nhất V3 page heading surface, KPI/card/table density, hover/focus polish, create wizard preview, Plan Catalog cards/matrix và StatePanel accent rail cho 5 route chính. |
| Domain DNS Retry + SSL Pending UI | Done/Verified | `/clinics/:tenantId` có mock-first domain operations panel, DNS record table, retry verify local state, SSL pending pipeline, loading/empty/error/success states. |
| Tenant Lifecycle Confirm Modal | Done/Verified | `/clinics/:tenantId` modal confirm activate/suspend/archive/restore, reason bắt buộc cho suspend/archive, local loading/success/error state. |
| Audit Log Drawer | Done/Verified | `/clinics/:tenantId` có drawer audit mock-first, timeline lifecycle/domain/plan/mock events, filter type/actor/date và loading/empty/error states. |
| Wave A tiếp theo | Chưa chốt | Cần owner/Lead chọn slice mới trước khi code. |

## Known Touched / Resume Files

Các file này là ngữ cảnh thật từ A5/A9, chỉ đọc khi task mới liên quan trực tiếp:

```txt
frontend/apps/owner-admin/src/pages/PlanModuleCatalogPage.vue
frontend/apps/owner-admin/src/pages/DashboardPage.vue
frontend/apps/owner-admin/src/pages/ClinicsPage.vue
frontend/apps/owner-admin/src/pages/ClinicDetailPage.vue
frontend/apps/owner-admin/src/pages/CreateClinicPage.vue
frontend/apps/owner-admin/src/components/CreateTenantWizard.vue
frontend/apps/owner-admin/src/components/DomainDnsRetryState.vue
frontend/apps/owner-admin/src/components/SslPendingState.vue
frontend/apps/owner-admin/src/components/TenantAuditLogDrawer.vue
frontend/apps/owner-admin/src/components/TenantDetailDrawer.vue
frontend/apps/owner-admin/src/components/TenantLifecycleConfirmModal.vue
frontend/apps/owner-admin/src/components/TenantTable.vue
frontend/apps/owner-admin/src/services/planCatalogClient.ts
frontend/apps/owner-admin/src/services/planCatalogMock.ts
frontend/packages/api-client/src/ownerPlanCatalogClient.ts
frontend/packages/shared-types/src/ownerPlanCatalog.ts
frontend/packages/ui/src/components/KPITile.vue
frontend/packages/ui/src/components/ModuleChips.vue
frontend/packages/ui/src/components/PlanBadge.vue
frontend/packages/ui/src/components/EmptyState.vue
frontend/packages/ui/src/components/DomainStateRow.vue
frontend/packages/ui/src/components/StatePanel.vue
frontend/packages/ui/src/components/CommandPalette.vue
frontend/packages/ui/src/components/TenantSwitcher.vue
frontend/packages/ui/src/index.ts
```

## Allowed Areas Khi Có Slice Mới

Chỉ mở rộng các vùng này khi active slice mới đã ghi rõ scope:

```txt
frontend/apps/owner-admin/src/pages/**
frontend/apps/owner-admin/src/components/**
frontend/apps/owner-admin/src/layouts/**
frontend/packages/ui/src/components/**
frontend/packages/api-client/src/**
frontend/packages/shared-types/src/**
frontend/packages/design-tokens/src/v3/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Không sửa backend, database, infrastructure hoặc Figma nếu owner không giao rõ.

## Acceptance Criteria

Trước khi implement slice mới, phải bổ sung acceptance criteria riêng cho slice đó vào file này. Default tối thiểu:

- UI/route trong scope render không crash.
- `typecheck` và `build` PASS nếu sửa frontend code.
- Không đổi route/API/store/business behavior ngoài scope.
- Mock fallback chỉ là dev/offline fallback, không dùng để đánh dấu E2E Done.
- Shared UI component không import router, Pinia, API client, app store, env/storage.
- Task visual/restyle lớn phải có visual QA/screenshot khi owner yêu cầu hoặc trước commit UI lớn.

FE A7 acceptance đã hoàn tất:

- Shared `StatePanel` nằm trong `frontend/packages/ui`, không import router/Pinia/API/env/storage.
- Owner Admin loading/error surfaces dùng tone thống nhất cho `/dashboard`, `/clinics`, `/clinics/create`, `/clinics/:tenantId`, `/plans`.
- Không đổi API contract, route, store hoặc backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.

FE A6 acceptance đã hoàn tất:

- `/dashboard`, `/clinics`, `/clinics/create`, `/clinics/:tenantId`, `/plans` có V3 visual polish nhất quán cho page heading, KPI/card/table/state surface.
- `StatePanel` giữ shared UI boundary và có accent rail/box shadow nhẹ; không import router/Pinia/API/env/storage.
- Không đổi API contract, route, store hoặc backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.

Owner Admin Domain DNS Retry + SSL Pending UI acceptance đã hoàn tất:

- `/clinics/:tenantId` có domain operations panel mock-first với DNS Retry card, SSL Pending card, DNS record table, retry verify action.
- DNS/SSL loading, empty, error và success states dùng local UI state; không gọi backend mới.
- Không đổi route/API contract thật/store/backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5185/clinics/tenant-river-eye` mock mode HTTP 200; Playwright render DNS retry queue, retry success state và SSL pending pipeline PASS.

Owner Admin Tenant Lifecycle Confirm Modal acceptance đã hoàn tất:

- `/clinics/:tenantId` có modal confirm cho activate/suspend/archive/restore theo status hiện tại.
- Modal hiển thị tenant name, slug, current status, target status, impact list và preview copy.
- Suspend/archive bắt buộc reason tối thiểu 8 ký tự; confirm disabled khi invalid.
- Modal có loading/success/error state bằng local UI state; status tenant đổi local sau mock confirm, không gọi backend lifecycle API mới.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5186/clinics/tenant-aurora-dental` mock mode HTTP 200; Playwright mở Suspend modal, confirm disabled khi thiếu reason, nhập reason, confirm thành công và status local đổi sang Suspended.

Owner Admin Audit Log Drawer acceptance đã hoàn tất:

- `/clinics/:tenantId` có nút mở `TenantAuditLogDrawer`, không tạo route mới.
- Drawer hiển thị mock timeline cho lifecycle, domain, plan và mock source events; lifecycle local action có thể đẩy thêm event vào đầu timeline.
- Filter event type, actor và date range hoạt động trong UI local.
- Loading, empty và error state có surface bằng `StatePanel`; không gọi backend audit API.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5187/clinics/tenant-aurora-dental` mock mode HTTP 200; Playwright mở Audit log drawer, render 4 mock events và filter `Domain` còn 1 event.

## Verify Plan

Docs-only/no-code:

```txt
git diff --check
```

Frontend code:

```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
```

Route/API smoke chỉ chạy khi task đổi route, UI behavior hoặc API flow:

```txt
/dashboard
/clinics
/clinics/create
/clinics/{tenantId thật hoặc fixture}
/plans
```

## Blockers / Caveats

- Owner-plan endpoints chạy qua backend/gateway thật nhưng implementation vẫn là contract stub BE A.2/A.3.
- Owner-plan persistence/schema cần Backend/DB approval riêng; frontend không tự chuyển stub thành persistence.
- Domain DNS Retry + SSL Pending hiện là UI mock-first local state; backend DNS/SSL retry API cần contract riêng trước khi nối thật.
- Tenant lifecycle modal hiện là mock-first local state; backend lifecycle/audit reason API cần contract riêng trước khi nối thật.
- Audit Log Drawer hiện là mock-first local state; backend audit API và query filter contract cần duyệt riêng trước khi nối thật.
- Wave A step tiếp theo sau Audit Log Drawer chưa chốt; không code frontend mới nếu chưa có prompt/action trigger cụ thể.

## Archive Index

- Full frontend plan history trước cleanup: `temp/archive/plan.frontend.history.md`.
- Full frontend current-task history trước cleanup: `docs/archive/frontend-history-2026-05.md`.
- A5 completion evidence: archive section `23. A5 Completion Bundle`.
- A9 `/plans` evidence: archive section `27. Wave A Step A9`.
