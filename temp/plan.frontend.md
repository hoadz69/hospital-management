# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-19

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**No active FE slice selected.**

Latest completed slice:
- **FE-PUB-04 Public-web server-test resolver smoke**: Done/Verified 2026-05-19.
- Public-web real mode fallback-disabled was smoked through server-test API Gateway after BE-DOM-ROLLOUT-01, without tenant env override.
- Smoke used `VITE_PUBLIC_TENANT_DOMAIN=<GUID>.clinicos.local`; resolver returned tenant GUID, then Website CMS/Catalog/Staff requests used that resolved tenant.
- Routes `/`, `/services`, `/booking` all showed `API-backed`.
- No frontend source changes were needed in this slice.

FE-PUB-04 verify snapshot 2026-05-19:
```txt
BE ports enabled from deploy.local.ps1; preflight ports PASS including Domain Service 5020.
Local 5018 was occupied by a stale/pre-existing process and returned resolver 500; remote server-test gateway 5005 returned resolver 200.
Used explicit SSH tunnel 5518 -> server-test gateway 5005 to avoid touching the unknown local process.
Direct resolver via 5518 PASS 200 tenant match.
Playwright public-web real mode fallback-disabled PASS: `/`, `/services`, `/booking` showed API-backed.
Network evidence: resolver 200, Website CMS settings/sliders 200, Catalog services/staff 200 with resolved tenant GUID.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Cleanup: Vite 5173 stopped, smoke tunnels stopped, temp logs and Playwright artifacts removed.
```

- **FE-PUB-03 Public tenant resolver wiring**: Done/Verified 2026-05-19.
- Public-web real mode now resolves tenant through `GET /api/public/tenants/resolve?domain=...` when no env tenant override is present, then reuses the resolved tenant id for Website CMS, Catalog/Staff, and Booking API clients.
- `VITE_PUBLIC_TENANT_ID` / `VITE_CLINIC_TENANT_ID` remain explicit dev/test override; mock mode/offline fallback stays available.
- Added a narrow compile guard at `frontend/apps/public-web/src/type-tests/publicWebsiteTenantResolver.type-test.ts` for resolver option/return shape.

FE-PUB-03 verify snapshot 2026-05-19:
```txt
GitNexus impact createPublicWebsiteClient UNKNOWN/not indexed; fallback rg/file read.
RED confirmed: public-web typecheck failed because resolvePublicTenantId export and tenantDomain option were missing.
GREEN: npm --workspace @clinic-saas/public-web run typecheck PASS.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Runtime smoke topology: Domain Service local 5520, API Gateway local 5518 with resolver code, Vite public-web 5173 proxy -> 5518, direct SSH tunnels for Website CMS 5010, Catalog 5030, Booking 5031, Customer 5032. Existing gateway 5018 stayed as pre-existing runtime/tunnel.
Playwright public-web real mode fallback-disabled PASS: `/`, `/services`, `/booking` showed `API-backed`.
Network evidence on `/booking`: resolver `GET /api/public/tenants/resolve?...` 200, Catalog services 200, Catalog staff 200 using resolved tenant GUID.
Cleanup: temporary Vite/local gateway/domain-service/direct service tunnels on 5173/5518/5520/5010/5030/5031/5032 stopped.
```

Completed plan details kept for handoff:

Goal:
- Public-web real mode resolve tenant theo hostname/domain qua gateway contract `GET /api/public/tenants/resolve?domain=...`, thay vi bat buoc `VITE_PUBLIC_TENANT_ID`.
- Van giu `VITE_PUBLIC_TENANT_ID` / `VITE_CLINIC_TENANT_ID` la explicit dev/test override va mock fallback cho offline mode.

Scope:
- `frontend/apps/public-web/src/services/publicWebsiteClient.ts`
- `frontend/apps/public-web/src/type-tests/publicWebsiteTenantResolver.type-test.ts` neu can compile guard RED/GREEN cho resolver shape
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Out of scope:
- Khong sua backend trong slice FE nay.
- Khong doi UI layout cac page public ngoai source/status/error text can thiet.
- Khong tao domain registry persistence, DNS/SSL automation, hay deployment wiring.
- Khong stage/commit/push.

Acceptance criteria:
- Public-web real mode co the lay tenant id bang resolver endpoint khi khong co tenant env override.
- Env tenant id override van duoc uu tien cho smoke/dev co san.
- Real mode fallback disabled ma thieu ca baseUrl/domain/tenant override thi surface error ro, khong silently render mock.
- Sau khi resolver thanh cong, Website CMS/Catalog/Booking requests dung tenant id resolved va UI giu `API-backed`.
- Mock mode/offline fallback khong doi hanh vi.

Verify plan:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
Optional smoke neu runtime san sang: public-web real mode fallback-disabled voi Vite proxy -> gateway, domain resolver returns tenant id, `/`, `/services`, `/booking` show API-backed.
```

- **FE-PUB-02 Public Booking submit real API**: Done/Verified 2026-05-19.
- Public-web `/booking` now submits Booking API through gateway when real mode is enabled and fallback is disabled. The page keeps mock fallback for offline/dev mode, but real smoke only passed after API-backed create returned an appointment id.
- Files touched in this slice: `frontend/packages/shared-types/src/booking.ts`, `frontend/packages/api-client/src/clinicOperationsClient.ts`, `frontend/apps/public-web/src/services/publicWebsiteClient.ts`, `frontend/apps/public-web/src/pages/BookingPage.vue`, plus handoff docs.
- **FE-PUB-01 Public Web dynamic read-only handoff**: Done/Verified 2026-05-19.
- Public-web `/`, `/services`, `/booking` now load Website CMS + Catalog/Staff read APIs via app client, show `API-backed` when real mode succeeds, and surface API-backed empty states for generated tenants with no catalog rows.
- Prompt update: FE type-test/compile-guard files are no longer required per daily slice; they are deferred to final FE test sweep unless owner asks.

FE-PUB-02 summary:
- Added `createAppointment` to shared FE API client contract and `publicWebsiteClient`.
- `/booking` derives service/staff names from API-backed selectors, calculates end time from selected slot + service duration, submits source `online`, and shows API success text with appointment id.
- No backend source change; Booking API/gateway POST route already existed.
- Mock fallback still returns a local mock appointment when public-web runs in mock/auto fallback mode.

FE-PUB-02 verify snapshot 2026-05-19:
```txt
GitNexus status up-to-date.
Impact createClinicOperationsApiClient LOW; impact submitBooking LOW; createPublicWebsiteClient not indexed, fallback rg/file read.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
deploy.local.ps1 loaded; SSH PASS; BE ports enabled with local 5018 -> server gateway, and 5006/5010/5030/5031/5032 direct tunnels.
Direct gateway Booking API smoke PASS: seed service/staff, POST appointment, GET appointment, list appointments read-back.
Playwright public-web `/booking` real mode fallback-disabled PASS: UI showed `API-backed`, selected seeded service/staff, submitted patient info, success panel said Booking API created appointment.
Cleanup: Vite 5173 stopped, BE tunnels stopped, Playwright/log artifacts removed.
```

FE-PUB-01 summary:
- Noi `frontend/apps/public-web` tu mock-only sang read-only API-backed homepage/services bang Website CMS + Catalog APIs da co.
- Giu mock fallback/offline/dev mode cho public site, nhung real smoke khong duoc pass bang mock fallback.
- Khong implement booking submit real trong slice nay; booking page chi dung service/staff data read-only neu can.

Why this slice:
- Current FE/BE services, patients, Website CMS runtime handoff da Done/Verified.
- Roadmap Phase 5 ke tiep la Public Website Dynamic; slice nay la buoc hep, doc data truoc khi lam booking write flow.

Scope:
- `frontend/apps/public-web/src/services/publicWebsiteClient.ts` (new)
- `frontend/apps/public-web/src/services/publicWebsiteMock.ts` (new)
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `frontend/apps/public-web/src/pages/BookingPage.vue` only if reusing API-backed services/staff in selectors
- `frontend/packages/api-client/src/public.ts` only if public domain header client needs extension
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong tao booking appointment qua API trong slice nay.
- Khong invent public tenant resolution endpoint moi neu backend chua co contract; dung `VITE_PUBLIC_TENANT_ID` cho real smoke read-only va ghi caveat domain resolution pending.
- Khong commit/stage/push.

Acceptance criteria:
- `/` render clinic brand/contact/hero/slider tu Website CMS settings/sliders khi real mode enabled.
- `/services` render danh sach service tu Catalog API `GET /api/tenants/{tenantId}/catalog/services`.
- UI hien ro `API-backed` khi real data load thanh cong va `Mock fallback` khi dung mock/auto fallback.
- Real mode fallback disabled surface error state, khong silently render mock khi API 4xx/5xx.
- Request tenant-owned gui `X-Tenant-Id` khop route tenant qua existing clinic/public API client layer.
- Khong tao `src/type-tests/*.type-test.ts` trong slice nay; type-test/contract-test FE de den final test sweep khi feature set on dinh.

Verify plan:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
```

Verify snapshot 2026-05-19:
```txt
GitNexus status up-to-date; impact createWebsiteCmsClient/createClinicOperationsApiClient LOW; impact toServiceStatus/toStaffStatus LOW.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
BE ports enabled before client smoke: local listeners PASS on 5018/5006/5010/5030/5031/5032; gateway tunnel corrected local 5018 -> server smoke gateway; API settings/services GET 200.
Playwright public-web real mode fallback disabled: `/` API-backed PASS, `/services` API-backed PASS with empty state, `/booking` API-backed PASS with empty state.
GitNexus detect-changes --scope all PASS, risk low.
Cleanup: Vite 5173 stopped, BE tunnels stopped, Playwright/log artifacts removed.
```

Real smoke plan neu owner duyet implement:
```txt
Load deploy.local.ps1 and enable all BE ports first: gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032.
Run public-web Vite with VITE_PUBLIC_WEBSITE_API_MODE=real, VITE_PUBLIC_WEBSITE_API_FALLBACK=false, VITE_API_BASE_URL=Vite same-origin or gateway proxy, VITE_PUBLIC_TENANT_ID=<real GUID>.
Smoke `/` and `/services`: HTTP 200, UI `API-backed`, Website CMS GET 200, Catalog services GET 200.
Negative: invalid/mismatched tenant returns 4xx/403 and UI error, not mock fallback.
```

Implementation rules:
- Follow existing Vue 3/Vite/TypeScript patterns in `public-web`.
- Prefer existing `createWebsiteCmsClient` and `createClinicOperationsApiClient`; do not duplicate HTTP adapters unless public domain resolution needs a small wrapper.
- Tenant id must come from env/runtime context for real mode; never use `mockTenant.id = "tenant-demo"` for real gateway smoke.
- Khong bat buoc TDD/RED-GREEN bang FE `type-test.ts` trong Full Team Loop hang ngay; uu tien implement nho + typecheck/build + smoke that. Type-test/contract-test FE se lam o dot final test sweep.
- If touching shared API client symbols, run GitNexus impact first; current index is stale, so refresh with `npx gitnexus analyze` before symbol edits or fallback `rg` if GitNexus unavailable.
- Browser/client smoke must enable BE ports from `deploy.local.ps1` first.
- No commit/stage/push unless owner explicitly asks.

Latest completed slice:
- FE-CBC-02 / FE-PAT-01 runtime handoff Done/Verified 2026-05-19.
- Clinic Admin dev smoke must enable BE ports first, then use Vite same-origin proxy `/api` -> gateway `5018`.

Goal:
- Mo rong FE-CBC-01 tu list/read Catalog sang create/update service qua Catalog API `POST /api/tenants/{tenantId}/catalog/services` va `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}`.
- Giu mock fallback/offline/dev mode, nhung khong dung mock de danh dau E2E real.
- Giu status toggle ngoai form edit cho toi khi co UX/contract rieng.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsMock.ts`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Verify snapshot:
```txt
GitNexus impact createClinicOperationsApiClient/createClinicOperationsClient: LOW.
Clinic-admin typecheck PASS after updateService handoff.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Route smoke mock mode: Vite clinic-admin /services HTTP 200; ServicesPage.vue transform HTTP 200.
Commit checkpoint: 640eeb0 feat: wire clinic admin operations frontend.
Real FE smoke 2026-05-19: deploy.local.ps1 loaded for runtime defaults; API proxy/tunnel healthy; Vite real mode fallback disabled; /services UI showed API-backed; create service PASS; update service PASS; reload list read-back PASS.
Latest verify 2026-05-19: git diff --check PASS, cd frontend && npm run typecheck PASS, cd frontend && npm run build PASS.
Port-map correction 2026-05-19: local .NET SDK unavailable, so BE ports were enabled first with SSH tunnels from deploy.local.ps1: gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032. Direct route checks PASS 200. Clinic Admin Vite dev proxy forwards `/api` to gateway 5018; `/services` create/update/reload and `/patients` GET PASS without standalone CORS proxy artifact.
```

Blockers/caveats:
- Real FE smoke used a generated dev tenant GUID for smoke and inserted/updated one dev service row; tenant id/service id not logged.
- Backend Catalog create endpoint creates status `active`; FE does not send status on create.
- Direct browser calls to gateway port 5018 fail CORS; dev client must use same-origin Vite proxy (`VITE_API_BASE_URL` = Vite origin, `VITE_DEV_PROXY_TARGET` = gateway port).

## Next Decision

1. **FE-PUB-04 is Done/Verified**: public-web server-test resolver smoke no longer needs temporary local gateway.
2. **Next FE option**: public staff/detail pages or public booking UX polish, but only after scope/files/acceptance/verify are written.
3. **Backend option**: switch to Domain Service real domain registry persistence if continuing Phase 5 backend.

## Implementation Rules

- Use Vue 3/Vite/TypeScript/Pinia/Vue Router and existing shared UI/API client patterns.
- Tenant context stays in API client/request layer; send `X-Tenant-Id` matching route.
- Real smoke must not silently pass via mock fallback.
- For UI changes, verify desktop/mobile when layout changes; avoid Figma/browser unless visual task or large UI commit requires it.
- No commit/stage/push unless owner explicitly asks.

## Acceptance Criteria For Next Real Smoke

- UI shows `API-backed`, not `Mock fallback`.
- Network path uses configured gateway and tenant GUID.
- Create/update result appears after list reload.
- Failure case with fallback disabled surfaces error instead of mock success.

## Latest Real Smoke

- `/services`: Vite real mode fallback disabled, API proxy/tunnel healthy, UI `API-backed`, create/update/reload read-back PASS.
- `/patients`: Vite real mode fallback disabled, API proxy/tunnel healthy, UI `API-backed`, GET patients `200`, empty state API-backed PASS.
- BE port readiness before client smoke: local listeners PASS on 5018/5006/5010/5030/5031/5032 historically; resolver rollout adds Domain Service `5020` for future public-web resolver smoke. Direct Catalog/Booking/Customer and gateway route checks PASS `200`.
- Latest FE verify: `git diff --check` PASS, `npm run typecheck` PASS, `npm run build` PASS.
- Re-smoke after cleanup 2026-05-19: BE ports enabled first, direct+gateway routes PASS 200, Clinic Admin Vite proxy `/api` -> gateway 5018, `/services` GET 200 API-backed, `/patients` GET 200 API-backed; FE verify and GitNexus detect PASS risk low.

## Archive Index

- Detailed frontend handoff history: `docs/archive/frontend-history-2026-05.md`
- Previous frontend active plan history: `temp/archive/plan.frontend.history.md`
