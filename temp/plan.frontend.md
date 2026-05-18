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

Full Team checkpoint 2026-05-18:
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke mock HTTP 200: clinic-admin `/website`, owner-admin `/clinics`, public-web `/`.
- Vite server tam tren port 5197-5199 da stop sau smoke.
- Website CMS end-to-end real smoke van doi BE-WCMS-01 runtime smoke PASS; backend runtime hien blocked do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.

- Full frontend plan history trước cleanup: `temp/archive/plan.frontend.history.md`.
- Full frontend current-task history trước cleanup: `docs/archive/frontend-history-2026-05.md`.
- A5 completion evidence: archive section `23. A5 Completion Bundle`.
- A9 `/plans` evidence: archive section `27. Wave A Step A9`.
## Current Active Slice Override - 2026-05-18

**FE-B1 Done/Verified 2026-05-18: Owner Admin Domain DNS/SSL real API handoff.** Backend Domain DNS/SSL runtime smoke da PASS qua server test; `/clinics/:tenantId` da wire API that voi mock fallback dev/offline.

Goal:
- Thay local mock-only flow trong `/clinics/:tenantId` Domain DNS/SSL panel bang Tenant API that khi backend runtime/API san sang.
- Giu mock fallback/offline/dev mode thong qua `tenantClient` fallback hien co; khong dung mock de danh dau E2E Done neu API that smoke duoc.
- Khong mo them UI route hoac backend contract moi.

Scope:
- Them type/client methods cho `GET /api/tenants/{tenantId}/domains`, `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry`, `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status`.
- Wire `ClinicDetailPage.vue` domain operations state tu API response that.
- Giu `DomainDnsRetryState.vue` va `SslPendingState.vue` interface hien co neu co the; chi sua khi can map state/label.

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong lam DNS resolver/ACME/background worker.
- Khong lam `TenantDetailDrawer` hoac Dashboard domain widgets real API trong slice nay tru khi can de compile.
- Khong xu ly `FE-WA-10` hardening trong cung diff, ngoai viec khong them hardcode moi.

Allowed files:
```txt
frontend/apps/owner-admin/src/pages/ClinicDetailPage.vue
frontend/apps/owner-admin/src/services/tenantClient.ts
frontend/apps/owner-admin/src/type-tests/**
frontend/packages/api-client/src/tenantClient.ts
frontend/packages/shared-types/src/tenant.ts
docs/current-task.frontend.md
temp/plan.frontend.md
docs/current-task.md
```

Acceptance:
- `TenantClient` co method list/retry/get SSL status cho Domain DNS/SSL API.
- `/clinics/:tenantId` load domain operations tu real API khi `VITE_TENANT_API_MODE=real|auto` va backend available; fallback mock/local state khi API fail va fallback enabled.
- Retry DNS row goi `POST /dns-retry`, update local panel tu response that, va surface loading/success/error.
- SSL pending panel doc state tu response/list that thay vi mock ACME rows khi API co data.
- Request tenant-owned data gui `X-Tenant-Id` khop route tenant thong qua client layer.
- Khong doi Tenant API/Owner Plan API path hien co.
- Type-test compile guard cho API client domain methods pass sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; route/API smoke `/clinics/{tenantId}` voi gateway that neu Vite/env kha dung.

Impact/GitNexus:
- `createTenantClient` impact LOW, 0 upstream consumers detected.
- `createOwnerHttpClient` impact LOW, 2 direct consumers (`createTenantClient`, `createOwnerPlanCatalogClient`); khong sua neu khong can.

Verify snapshot 2026-05-18:
- TDD RED: `cd frontend && npm run typecheck` FAIL dung ly do `DomainDnsSslState`/3 TenantClient methods chua ton tai.
- GREEN: `cd frontend && npm run typecheck` PASS.
- `cd frontend && npm run build` PASS.
- Backend/API smoke that qua SSH tunnel: API Gateway health `200`, Domain API `200`.
- Vite Owner Admin real mode route smoke: `/clinics/{tenantId}` HTTP `200` voi `VITE_API_BASE_URL` tro tunnel gateway va `VITE_TENANT_API_MODE=real`.

Last stopping point:
- FE-B1 da wire `TenantClient` domain operations, shared types, mock fallback va `ClinicDetailPage.vue` domain panel API state.
- Backend caveat van giu: API hien persist DNS/SSL operational state, chua co DNS resolver/ACME/background worker.

Next step:
1. Neu tiep tuc integration: mo rong real Domain DNS/SSL data sang Dashboard/TenantDetailDrawer neu can, hoac FE-WA-10 API context hardening de bo hardcode owner role trong app service.
2. Neu uu tien UI moi: chon slice UI tiep theo tu roadmap; Figma chi can khi restyle/visual handoff lon.

## Current Active Slice - 2026-05-18 - FE-WA-10

**FE-WA-10 - Owner Admin API context hardening (Done/Verified 2026-05-18).**

Goal:
- Dua owner API role/header context ra khoi cac service client entrypoint cua Owner Admin de cac API client dung chung mot factory/config ro rang.
- Giu nguyen Tenant API, Owner Plan API va Domain DNS/SSL API paths hien co.
- Giu mock fallback/offline/dev mode; khong dung mock de danh dau E2E Done khi API that co the smoke.

Scope:
- Them Owner Admin API context helper trong `frontend/apps/owner-admin/src/services/`.
- Wire `tenantClient.ts` va `planCatalogClient.ts` sang helper nay thay vi hardcode `OwnerSuperAdmin` truc tiep.
- Them type-test compile guard cho helper va API client options.

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong doi auth/JWT/RBAC thuc te.
- Khong doi route/UI layout hoac API contract.
- Khong mo rong Domain DNS/SSL data sang Dashboard/TenantDetailDrawer trong slice nay.

Allowed files:
```txt
frontend/apps/owner-admin/src/services/ownerApiContext.ts
frontend/apps/owner-admin/src/services/tenantClient.ts
frontend/apps/owner-admin/src/services/planCatalogClient.ts
frontend/apps/owner-admin/src/type-tests/ownerApiContext.type-test.ts
docs/current-task.frontend.md
temp/plan.frontend.md
docs/current-task.md
```

Acceptance:
- Khong con literal `ownerRole: "OwnerSuperAdmin"` trong `frontend/apps/owner-admin/src/services/*Client.ts`.
- Owner API role/header source di qua `ownerApiContext` helper va co env override `VITE_OWNER_API_ROLE` cho smoke/runtime.
- `tenantClient` van gui tenant-owned Domain DNS/SSL request voi `X-Tenant-Id` khop route tenant qua API client layer.
- `frontend/packages/api-client` khong import router, Pinia, app store, env/storage truc tiep.
- Type-test compile guard FAIL truoc khi helper ton tai va PASS sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`.

Blockers/caveats:
- Header role hien van la placeholder contract de backend smoke truoc khi co real auth/JWT; khong coi day la production auth.
- Neu backend chuyen sang JWT/RBAC that, `ownerApiContext` se la diem thay the header shim.

Verify snapshot 2026-05-18:
- GitNexus impact truoc khi code: `createOwnerHttpClient` LOW, 2 direct consumers; `createTenantClient` LOW, 0 upstream consumers.
- TDD RED: `cd frontend && npm run typecheck` FAIL dung ly do missing `../services/ownerApiContext`.
- GREEN hẹp: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` PASS.
- Full verify: `git diff --check` PASS voi LF/CRLF warnings; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS.
- Route smoke: Vite owner-admin mock mode `http://127.0.0.1:5192/clinics/tenant-aurora-dental` HTTP 200.

Last stopping point:
- Da them `ownerApiContext` helper, wire `tenantClient.ts` va `planCatalogClient.ts` sang helper, va them compile guard `ownerApiContext.type-test.ts`.
- Literal `ownerRole: "OwnerSuperAdmin"` khong con nam trong `frontend/apps/owner-admin/src/services/*Client.ts`; default role placeholder chi con trong helper de duy tri backend smoke contract hien tai.

Next step:
1. Neu tiep tuc integration: mo rong real Domain DNS/SSL state sang Dashboard/TenantDetailDrawer hoac flow Owner Admin lien quan.
2. Neu uu tien UI/API moi: chon slice tiep theo tu roadmap/source-of-truth va lap acceptance rieng truoc khi code.

## Current Active Slice - 2026-05-18 - FE-WA-11

**FE-WA-11 - TenantDetailDrawer Domain DNS/SSL real state handoff (Done/Verified 2026-05-18).**

Goal:
- Mo rong 3 Domain DNS/SSL endpoint da PASS backend runtime sang `TenantDetailDrawer` trong route `/clinics`, de drawer khong con chi hien mock fallback khi backend/domain API san sang.
- Giu behavior hien co cua `/clinics/:tenantId` da Done/Verified, khong doi API contract hoac backend.

Scope:
- `ClinicsPage.vue` load domain DNS/SSL state bang `tenantClient.listTenantDomainDnsSslStates(selectedTenantId)` sau khi chon tenant.
- `TenantDetailDrawer.vue` nhan domain state/list loading/error/retry props va render `DomainDnsRetryState`/`SslPendingState` tu data that khi co.
- Drawer retry DNS emit len parent; parent goi `tenantClient.retryTenantDomainDns(tenantId, domainId)` va upsert state tra ve.
- Giu mock fallback/offline/dev mode qua `tenantClient`; neu API fail, drawer surface error va van co fallback rows tu tenant detail.

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong them API aggregate moi cho Dashboard.
- Khong mo rong public/clinic-admin app.
- Khong refactor shared UI component neu khong can de compile.

Allowed files:
```txt
frontend/apps/owner-admin/src/components/TenantDetailDrawer.vue
frontend/apps/owner-admin/src/pages/ClinicsPage.vue
frontend/apps/owner-admin/src/type-tests/tenantDetailDrawerDomainOps.type-test.ts
docs/current-task.frontend.md
temp/plan.frontend.md
docs/current-task.md
```

Acceptance:
- Khi chon tenant trong `/clinics`, parent fetch `listTenantDomainDnsSslStates` cho tenant do va truyen state vao drawer.
- Drawer domain operations panel dung real `DomainDnsSslState[]` neu co; fallback tu `TenantDetail.domains` khi API fail/empty.
- Retry DNS trong drawer goi `retryTenantDomainDns`, update row tu response va co loading/success/error surface.
- Tenant-owned request tiep tuc di qua `tenantClient`, giu `X-Tenant-Id` khop route tenant trong package API client.
- Khong doi Tenant API path/response contract hien co.
- TDD compile guard FAIL truoc khi props/emits moi co mat va PASS sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, route smoke owner-admin `/clinics` va drawer route lien quan neu dev server kha dung.

Blockers/caveats:
- Dashboard aggregate Domain DNS/SSL real state chua lam trong slice nay vi can query nhieu tenant hoac API aggregate rieng; khong invent contract.
- Domain API hien persist operational state, chua co DNS resolver/ACME/background worker.

Verify snapshot 2026-05-18:
- GitNexus impact truoc khi code: `selectTenant` LOW; `handleDomainAction` LOW; component name `TenantDetailDrawer` khong duoc index thanh symbol rieng.
- TDD RED: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` FAIL dung ly do `domainStates` prop va `retryDomainDns` emit chua ton tai.
- GREEN hep: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` PASS.
- Full verify: `git diff --check` PASS voi LF/CRLF warnings; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS.
- Route smoke: Vite owner-admin mock mode `http://127.0.0.1:5193/clinics` HTTP 200.

Last stopping point:
- `ClinicsPage.vue` fetch `tenantClient.listTenantDomainDnsSslStates` khi chon tenant va truyen state/loading/error/retry vao `TenantDetailDrawer`.
- `TenantDetailDrawer.vue` render `DomainDnsRetryState`/`SslPendingState` tu real `DomainDnsSslState[]` neu co, fallback tu `TenantDetail.domains` neu API empty/fail.
- Drawer DNS retry emit len parent; parent goi `tenantClient.retryTenantDomainDns` va upsert response theo `domainId`.

Next step:
1. Neu tiep tuc integration Domain: can nhac Dashboard aggregate nhung chi lam khi co contract/strategy ro de tranh goi N tenant khong can thiet.
2. Neu uu tien UI/API moi: chon slice tiep theo tu roadmap/source-of-truth va lap acceptance rieng truoc khi code.

## Current Active Slice - 2026-05-18 - FE-WA-12

**FE-WA-12 - ClinicDetail lifecycle confirm real Tenant API handoff (Done/Verified 2026-05-18).**

Goal:
- Thay local-only lifecycle confirm trong `/clinics/:tenantId` bang Tenant API `updateTenantStatus` da co, de Owner Admin detail page khong danh dau lifecycle Done bang mock khi backend API that san sang.
- Giu modal UX hien co: reason validation, loading/success/error state, audit local event sau khi API thanh cong.

Scope:
- Them helper app-layer nho cho Owner Admin lifecycle status mapping/call Tenant API.
- Wire `ClinicDetailPage.vue` `confirmLifecycle` sang helper thay vi `window.setTimeout` local-only.
- Giu `TenantLifecycleConfirmModal.vue` interface hien co neu co the.

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong them audit API/reason API moi; reason chi dung UI message/local audit event trong slice nay.
- Khong doi Tenant API path/payload; payload van la `{ status }` theo `TenantClient.updateTenantStatus`.
- Khong doi `/clinics` drawer lifecycle trong cung slice.

Allowed files:
```txt
frontend/apps/owner-admin/src/services/tenantLifecycleClient.ts
frontend/apps/owner-admin/src/pages/ClinicDetailPage.vue
frontend/apps/owner-admin/src/type-tests/tenantLifecycleClient.type-test.ts
docs/current-task.frontend.md
temp/plan.frontend.md
docs/current-task.md
```

Acceptance:
- `confirmLifecycle` tren `/clinics/:tenantId` goi Tenant API status update qua `tenantClient.updateTenantStatus`.
- Thanh cong: `tenant` local duoc replace bang `TenantDetail` tra ve tu API/fallback, modal success state van hien, local audit event duoc append.
- Loi API: modal giu mo va surface error message, khong doi status local.
- Mock fallback/offline/dev mode van hoat dong qua `tenantClient`; khong dung mock de danh dau E2E neu backend/API that smoke duoc.
- TDD compile guard FAIL truoc khi helper ton tai va PASS sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, route smoke owner-admin `/clinics/tenant-aurora-dental`.

Blockers/caveats:
- Backend lifecycle reason/audit API chua co contract; reason chua persist backend trong slice nay.
- Real auth/JWT chua co; request context van theo current owner header shim.

Verify snapshot 2026-05-18:
- GitNexus impact truoc khi code: `confirmLifecycle` LOW; helper moi trong app-layer nho.
- TDD RED: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` FAIL dung ly do missing `../services/tenantLifecycleClient`.
- GREEN hep: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` PASS.
- Full verify: `git diff --check` PASS voi LF/CRLF warnings; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS.
- Route smoke: Vite owner-admin mock mode `http://127.0.0.1:5194/clinics/tenant-aurora-dental` HTTP 200.

Last stopping point:
- Da them `tenantLifecycleClient` helper de map action `activate/suspend/archive/restore` sang Tenant API status payload.
- `ClinicDetailPage.vue` `confirmLifecycle` da goi `applyTenantLifecycleAction(tenantClient, tenantId, action)`, replace `TenantDetail` tu API/fallback khi thanh cong, append local audit event, va surface error neu API loi.
- `TenantLifecycleConfirmModal.vue` interface giu nguyen; backend reason/audit persistence chua lam vi chua co contract.

Next step:
1. Neu tiep tuc lifecycle integration: can backend contract cho lifecycle reason/audit persistence truoc khi noi that reason/audit.
2. Neu tiep tuc Domain integration: Dashboard aggregate can contract/strategy ro de tranh N+1 call hoac invent endpoint.
3. Neu uu tien UI/API moi: chon slice tiep theo tu roadmap/source-of-truth va lap acceptance rieng truoc khi code.

## Current Active Slice - 2026-05-18 - FE-WA-13

**FE-WA-13 - Clinic Admin Website Settings API handoff (Done/Verified 2026-05-18).**

Goal:
- Noi route Clinic Admin `/website` tu mock-only local state sang Website CMS contract/stub tenant-scoped dang co, de Phase 4.3/4.4 tien gan hon end-to-end.
- Giu mock fallback/offline/dev mode, nhung khong dung mock de danh dau E2E that neu backend/gateway real smoke duoc.
- Khong goi `/api/templates` global trong Clinic Admin vi endpoint nay hien yeu cau OwnerSuperAdmin/platform scope.

Recommended Full Team agents:
- Lead Agent: dieu phoi scope va approval gate.
- Architect Agent: giu boundary Clinic Admin tenant-scoped, khong owner-scoped.
- Frontend Agent: implement app-layer service + API client + UI wiring.
- QA Agent: typecheck/build/route smoke, real-mode tenant mismatch negative neu co gateway/env.
- Documentation Agent: cap nhat dashboard/plan/checkpoint.

Scope:
- Them Website CMS shared types cho settings, sliders, publish response, publish history neu can UI surface.
- Them `websiteCmsClient` trong `frontend/packages/api-client` dung `createClinicHttpClient`, gui `X-Tenant-Id` khop route tenant.
- Them app-level `clinicApiContext` de resolve `tenantId`, `clinicRole`, `baseUrl`, mode/fallback tu env; default mock tenant id chi dung mock mode.
- Them `websiteSettingsClient` va mock fallback trong `frontend/apps/clinic-admin/src/services/`.
- Wire `WebsiteSettingsPage.vue` load settings/sliders, save draft bang `PUT /website/settings`, publish bang `POST /website/publish`, va surface loading/success/error.
- Giu UI hien co cua `/website` neu co the; chi sua copy/state can thiet de phan biet `API-backed` vs `Mock fallback`.

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong lam persistence that cho Website CMS; backend hien la contract/stub.
- Khong goi global `/api/templates` owner-scoped trong Clinic Admin.
- Khong implement template apply/preview neu chua co clinic-scoped contract ro va UX action rieng.
- Khong noi Public Website dynamic trong slice nay.

Allowed files:
```txt
frontend/apps/clinic-admin/src/pages/WebsiteSettingsPage.vue
frontend/apps/clinic-admin/src/services/clinicApiContext.ts
frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts
frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts
frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts
frontend/packages/api-client/src/websiteCmsClient.ts
frontend/packages/api-client/src/index.ts
frontend/packages/shared-types/src/websiteCms.ts
frontend/packages/shared-types/src/index.ts
docs/current-task.frontend.md
temp/plan.frontend.md
docs/current-task.md
```

Acceptance:
- `/website` load website settings va sliders qua Website CMS client khi `VITE_WEBSITE_CMS_API_MODE=real|auto` va backend/gateway available.
- Mock/offline fallback van render du page trong dev mode, nhung real mode/fallback disabled khong swallow 403 tenant mismatch.
- Save draft goi `PUT /api/tenants/{tenantId}/website/settings` voi payload contract `UpsertWebsiteSettingsRequest`.
- Publish action goi `POST /api/tenants/{tenantId}/website/publish` va hien version/status tra ve.
- Request tenant-owned gui `X-Tenant-Id` khop route tenant qua `createClinicHttpClient`; khong dung owner API context/header.
- Khong doi backend contract/path hien co.
- TDD compile guard FAIL truoc khi `createWebsiteCmsClient`/app client ton tai va PASS sau implementation.

Verify plan:
```txt
git diff --check
cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck
cd frontend && npm run typecheck
cd frontend && npm run build
```

Route/API smoke neu dev server/gateway kha dung:
```txt
VITE_WEBSITE_CMS_API_MODE=mock -> /website HTTP 200
VITE_WEBSITE_CMS_API_MODE=real|auto + tenant GUID hop le -> /website HTTP 200
Tenant mismatch negative qua gateway -> 403, khong fallback im lang trong real mode/fallback disabled
```

Impact/GitNexus pre-check can chay truoc implement:
- `createHttpClient` impact da kiem tra 2026-05-18: LOW, direct consumers `createPublicHttpClient`, `createOwnerHttpClient`, `createClinicHttpClient`; khong sua `createHttpClient` neu khong can.
- Truoc khi sua shared API client/export moi, chay impact cho `createClinicHttpClient` va `index.ts` exports neu GitNexus resolve duoc.

Blockers/caveats:
- `mockTenant.id = "tenant-demo"` khong phai GUID; real mode can `VITE_CLINIC_TENANT_ID` GUID hop le tu runtime/auth context, khong dung fixture mock cho gateway route `{tenantId:guid}`.
- Backend Website CMS hien la contract/stub gateway/service, chua DB/Mongo persistence; khong danh dau persistence Done.
- Template registry global `/api/templates` dang platform/OwnerSuperAdmin scope; Clinic Admin template library can clinic-scoped contract rieng neu muon wire that.

Verify snapshot 2026-05-18:
- GitNexus impact truoc khi code: `createClinicHttpClient` LOW, 0 upstream consumers; API client `index.ts` LOW, 0 upstream consumers.
- TDD RED: `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck` FAIL dung ly do missing `WebsiteCmsClient`, `WebsitePublishResponse`, `WebsiteSettings`, `WebsiteSlider`, `createWebsiteCmsClient`, va `../services/websiteSettingsClient`.
- GREEN hep: `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck` PASS.
- Full verify: `git diff --check` PASS voi LF/CRLF warnings; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS.
- Route smoke mock mode: Vite clinic-admin `http://127.0.0.1:5195/website` HTTP 200.
- Gateway API real smoke qua SSH tunnel: health HTTP 200; `GET /api/tenants/{tenantId}/website/settings` HTTP 200 voi tenant GUID that; tenant mismatch HTTP 403.
- Route smoke real mode: Vite clinic-admin `http://127.0.0.1:5196/website` HTTP 200 voi `VITE_WEBSITE_CMS_API_MODE=real`, `VITE_WEBSITE_CMS_API_FALLBACK=false`, `VITE_API_BASE_URL` tro tunnel gateway, va `VITE_CLINIC_TENANT_ID` GUID that.
- `gitnexus detect_changes --scope all`: PASS, risk `medium`; affected processes duoc report chu yeu la dirty owner-admin process tu slice truoc.

Last stopping point:
- Da them shared `websiteCms` types va export trong `frontend/packages/shared-types`.
- Da them `createWebsiteCmsClient` trong `frontend/packages/api-client`, dung `createClinicHttpClient`, route `/api/tenants/{tenantId}/website/*`, va support `PUT` trong `httpClient`.
- Da them app-layer `clinicApiContext`, `websiteSettingsClient`, `websiteSettingsMock` cho Clinic Admin.
- `WebsiteSettingsPage.vue` load settings/sliders, save draft qua `PUT /website/settings`, publish qua `POST /website/publish`, va hien `API-backed`/`Mock fallback` state.

Blocker/caveat sau implement:
- Real gateway smoke da PASS qua SSH tunnel; khong ghi host/key/token/IP vao docs.
- Real mode can tenant GUID hop le vi fixture `mockTenant.id` khong phai GUID.
- Backend Website CMS van la contract/stub, chua DB/Mongo persistence; khong danh dau persistence Done.
- Template registry global `/api/templates` van owner/platform scope, khong duoc goi trong Clinic Admin.

Next step:
1. Neu tiep tuc Website CMS end-to-end: can backend persistence/Mongo spec rieng cho settings/sliders/pages.
2. Neu tiep tuc UI/API moi: chon slice tiep theo tu roadmap/current-task va lap acceptance rieng truoc khi code.
