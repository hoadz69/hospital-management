
## FE-CBC-02 Clinic Admin Catalog service create/update handoff - 2026-05-19

Trang thai: **Local verified / real gateway create smoke pending env**.

Ket qua ngan:
- Mo rong `createClinicOperationsApiClient` va app-level `clinicOperationsClient` voi `createService(request)` va `updateService(serviceId, request)`.
- `createService` goi `POST /api/tenants/{tenantId}/catalog/services` qua `createClinicHttpClient`, gui `X-Tenant-Id` va `X-Clinic-Role` nhu FE-CBC-01.
- `updateService` goi `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}` theo BE-CAT-UPD-01; edit form tren `/services` khong con local-only.
- `ServicesPage.vue` co form them/sua dich vu, load danh sach qua app service chung, khong con mock services inline trong page.
- Mock fallback/offline co `createMockService()` va `updateMockService()` khi API unavailable/fallback enabled.

Verify:
- GitNexus impact `createClinicOperationsApiClient`: LOW, 0 upstream/process affected.
- GitNexus impact `createClinicOperationsClient`: LOW, direct consumers `ServicesPage`, `StaffPage`, `PatientsPage`, `AppointmentsPage`, type-tests.
- `ServicesPage` component name khong resolve thanh symbol GitNexus; da fallback source review.
- RED update handoff: `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck` FAIL dung ly do `updateService` chua ton tai tren app client.
- GREEN update handoff: `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck`: PASS.
- `git diff --check`: PASS, chi co LF/CRLF warnings.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke mock mode: Vite clinic-admin `http://127.0.0.1:5208/services` HTTP `200`; transform `ServicesPage.vue` HTTP `200`; server tam da stop.
- Commit: `640eeb0 feat: wire clinic admin operations frontend` (squashed frontend slice).

Blockers/caveats:
- Real create/update smoke qua gateway khong chay vi session hien chua co `VITE_API_BASE_URL`/`VITE_CLINIC_TENANT_ID` an toan.
- Code create-service da dirty san khi resume; RED rieng cho create-service khong duoc tai hien trong session hien tai. RED/GREEN cho update-service da duoc tai hien bang type-test.
- Khong push.

Next:
- Khi env gateway/tenant GUID du, smoke `/services` real mode voi create service `201`, update service `200`, va list lai thay item persisted/updated.
- Toggle status real van can UX/contract rieng neu muon tach khoi form edit hien tai.

## FE-PAT-01 Clinic Admin Patients real API handoff - 2026-05-19

Trang thai: **Local verified / real gateway smoke pending env**.

Ket qua ngan:
- Clinic Admin `/patients` load danh sach benh nhan qua `clinicOperationsClient.listPatients()` khi real/auto mode co gateway, va giu mock fallback/offline.
- Shared `createClinicOperationsApiClient` them `listPatients()` goi `/api/tenants/{tenantId}/patients/`, map response Customer Service sang `Patient` UI type.
- `PatientsPage.vue` bo mock local inline, dung app service chung va hien badge `API-backed`/`Mock fallback`.
- Mock patients chuyen vao `clinicOperationsMock.ts` de dung chung fallback.

Verify:
- TDD RED frontend: `npm --workspace @clinic-saas/clinic-admin run typecheck` FAIL dung ly do `listPatients` chua ton tai.
- GREEN: `npm --workspace @clinic-saas/clinic-admin run typecheck` PASS.
- Full frontend: `npm run typecheck` PASS; `npm run build` PASS.
- Route smoke mock mode: Vite clinic-admin `/patients` HTTP `200`; `PatientsPage.vue` transform HTTP `200`.
- Backend Customer Gateway local verify cung PASS trong BE-CUST-GW-01; real gateway smoke pending env.
- Re-verify 2026-05-19:
  - `git diff --check`: PASS, chi co LF/CRLF warnings.
  - `cd frontend && npm run typecheck`: PASS.
  - `cd frontend && npm run build`: PASS.
  - Route smoke mock mode: Vite clinic-admin `http://127.0.0.1:5199/patients` HTTP `200`; server tam da stop.
  - Figma read-only inspect: file `1nbJ5XkrlDgQ3BmzpXzhCC`, node `122:81` `V3 - Clinic Admin · Patients List (wireframe)` co search, status/last-visit/tag filters, new patient action, table rows, row view action va annotation ve PII. Khong sua Figma vi slice hien tai la API/runtime handoff, khong phai restyle.
- Figma update 2026-05-19: them frame `189:2` `V3 - Clinic Admin · Patients API Handoff States - Codex 2026-05-19` vao page `UI Redesign V3 - 2026-05-10`. Screenshot/metadata MCP tra ve OK; frame gom list API-backed, loading/empty/error, detail drawer, create/edit modal, PII/audit guard, runtime blocker. Khong tao file Figma moi.

Next:
- Khi API Gateway runtime co `CUSTOMER_SERVICE_URL`, smoke `/patients` real mode qua gateway/server test voi tenant GUID hop le va `VITE_CLINIC_OPERATIONS_API_FALLBACK=false`.
- Re-check env 2026-05-19 sau khi nap `deploy.local.ps1`: `API_GATEWAY_URL`, `CUSTOMER_SERVICE_URL`, `VITE_API_BASE_URL`, `VITE_CLINIC_TENANT_ID` missing; real smoke van pending.

## FE-CA-05 Clinic Admin Billing mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them route `/billing` cho Clinic Admin bang mock data, vi backend Billing/payment chua co runtime contract san sang.
- BillingPage co KPI doanh thu/cong no/payment/refund, invoice table search/filter/action local, payment method reconciliation va aging outstanding.
- Sidebar co nav item `Thanh toan`; router export `billingRoutePath` de type-test guard.
- Khong goi backend/API moi, khong sua backend/database/infrastructure/Figma.

Verify:
- GitNexus re-index PASS; impact `router`, `clinicAdminChildRoutes`, `billingRoutePath`, `navItems`: LOW, 0 direct upstream/process affected. `BillingPage`/`ClinicAdminLayout` component name khong resolve thanh symbol rieng, da fallback source review.
- TDD RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` FAIL dung ly do router chua export `billingRoutePath`.
- `npm --workspace @clinic-saas/clinic-admin run typecheck`: PASS.
- `git diff --check`: PASS, chi co LF/CRLF warnings.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite clinic-admin `http://127.0.0.1:5198/billing` HTTP 200; transform `BillingPage.vue` HTTP 200; server da stop.
- `gitnexus detect-changes --scope all`: PASS, risk LOW.

Files touched:
- frontend/apps/clinic-admin/src/pages/BillingPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue
- frontend/apps/clinic-admin/src/type-tests/billingRoute.type-test.ts (new)
- docs/current-task.frontend.md
- temp/plan.frontend.md

Next: Neu tiep tuc mock-first Clinic Admin, chon slice van hanh con thieu nhu inventory/pharmacy hoac notifications; neu backend Billing/API san sang thi wire API that theo contract va giu mock fallback.

## FE-WA-13 real E2E re-smoke - 2026-05-18

Trang thai: **PASS qua backend Website CMS runtime moi**.

Ket qua ngan:
- Backend Website CMS runtime smoke qua server test da PASS: settings GET/PUT persisted, publish/history, tenant mismatch `403`, wrong clinic role `403`.
- Clinic Admin `/website` real mode qua SSH tunnel + local CORS proxy smoke HTTP `200`.
- Browser render `API-backed`, hien domain runtime persisted `runtime-smoke.clinicos.local`, khong render `Mock fallback`.
- Console chi co favicon 404; proxy/Vite/tunnel artifacts da cleanup, khong stage/commit.

## FE-PW-01 Public Website Router + Booking Flow mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them Vue Router cho public-web: `/` (HomePage), `/services` (ServicesPage), `/booking` (BookingPage).
- HomePage tach tu App.vue thanh page component, nav dung RouterLink.
- ServicesPage: danh muc 6 dich vu voi gia/thoi luong, link dat lich tung dich vu.
- BookingPage: booking flow 3 buoc (chon dich vu/bac si -> chon ngay/gio -> thong tin benh nhan), xac nhan thanh cong, reset.
- App.vue chi con RouterView, main.ts dung router.
- UI responsive, dung shared components.
- Khong goi backend/API moi.

Verify:
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

Files touched:
- frontend/apps/public-web/src/router/index.ts (new)
- frontend/apps/public-web/src/pages/HomePage.vue (new, tach tu App.vue)
- frontend/apps/public-web/src/pages/ServicesPage.vue (new)
- frontend/apps/public-web/src/pages/BookingPage.vue (new)
- frontend/apps/public-web/src/App.vue (simplified to RouterView)
- frontend/apps/public-web/src/main.ts (added router)

Next: Frontend Clinic Admin + Public Web da hoan chinh mock-first. Tiep theo co the la backend Catalog/Booking Service persistence hoac FE wire real API khi backend san sang.

## FE-CA-04 Clinic Admin Reports mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them route `/reports` (ReportsPage) trong clinic-admin router.
- Sidebar bat nav item Bao cao (tat ca nav items da enabled).
- ReportsPage: dashboard bao cao voi KPI metrics (tuan/thang), bang doanh thu theo dich vu voi progress bar, hieu suat nhan su cards, mock data.
- UI responsive, dung shared components (MetricCard, StatusPill, StatePanel).
- Khong goi backend/API moi.

Verify:
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

Files touched:
- frontend/apps/clinic-admin/src/pages/ReportsPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue

Next: Clinic Admin shell hoan chinh tat ca modules mock-first. Tiep theo co the la Public Website booking flow hoac backend Catalog Service persistence.

## FE-CA-03 Clinic Admin Patients mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them shared types `patient.ts` trong `@clinic-saas/shared-types`: `Patient`, `PatientStatus`, `PatientGender`, `MedicalNote`, request/response types.
- Them route `/patients` (PatientsPage) trong clinic-admin router.
- Sidebar bat nav item Benh nhan.
- PatientsPage: grid card benh nhan voi search, filter status, thong tin lien lac, lich su kham, ghi chu y khoa, mock 5 patients.
- UI responsive, dung shared components.
- Khong goi backend/API moi.

Verify:
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

Files touched:
- frontend/packages/shared-types/src/patient.ts (new)
- frontend/packages/shared-types/src/index.ts
- frontend/apps/clinic-admin/src/pages/PatientsPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue

Next: FE-CA-04 Reports mock-first hoac owner chon slice khac.

## FE-CA-02 Clinic Admin Appointments mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them shared types `booking.ts` trong `@clinic-saas/shared-types`: `Appointment`, `AppointmentStatus`, `BookingSource`, `TimeSlot`, request/response types.
- Them route `/appointments` (AppointmentsPage) trong clinic-admin router.
- Sidebar bat nav item Lich hen.
- AppointmentsPage: danh sach lich hen theo ngay voi summary bar, filter status, action chuyen trang thai (bat dau kham, hoan tat, huy), mock 6 appointments.
- UI responsive, dung shared components (AppButton, StatusPill, StatePanel, EmptyState).
- Khong goi backend/API moi, khong sua database/infrastructure/Figma.

Verify:
- `git diff --check`: PASS (LF/CRLF warnings only).
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

Files touched:
- frontend/packages/shared-types/src/booking.ts (new)
- frontend/packages/shared-types/src/index.ts
- frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue

Next: FE-CA-03 Patients mock-first hoac owner chon slice khac.

## FE-CA-01 Clinic Admin Services & Staff Catalog mock-first - 2026-05-18

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them shared types catalog.ts trong @clinic-saas/shared-types: ClinicService, StaffMember, ServiceCategory, StaffRole, WorkSchedule, response/request types.
- Them route /services (ServicesPage) va /staff (StaffPage) trong clinic-admin router.
- Sidebar bat 2 nav items moi: Dich vu, Nhan su.
- ServicesPage: grid card dich vu voi search, filter category, toggle status, mock 5 services.
- StaffPage: grid card nhan su voi search, filter role, lich lam viec, mock 5 staff members.
- UI responsive, dung shared components (AppButton, StatusPill, StatePanel, EmptyState).
- Khong goi backend/API moi, khong sua database/infrastructure/Figma.

Verify:
- `git diff --check`: PASS (LF/CRLF warnings only).
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

Files touched:
- frontend/packages/shared-types/src/catalog.ts (new)
- frontend/packages/shared-types/src/index.ts
- frontend/apps/clinic-admin/src/pages/ServicesPage.vue (new)
- frontend/apps/clinic-admin/src/pages/StaffPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue

Next: FE-CA-02 Appointments/Booking mock-first hoac owner chon slice khac.

# Current Task Frontend - Active Dashboard

## Latest Update - 2026-05-18

- FE-REVIEW-01 Public Web commit range audit fixes: **Local verified / commit pending**.
- Public Web fixes: hero/contact CTA now navigate to `/booking` or `tel:`, hash nav scrolls to sections, invalid `?service=` query resets booking service and keeps Step 1 disabled, service cards no longer nest button inside link, `public-web` declares `vue-router` dependency directly.
- Verify FE-REVIEW-01: `git diff --check` PASS, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS, Vite public-web route/behavior smoke PASS for `/`, `/services`, `/booking?service=svc-999`; only favicon 404 console noise.
- FE-WA-13 Clinic Admin Website Settings API handoff: **Done/Verified**.
- `/website` da load/save/publish qua Website CMS client tenant-scoped voi mock fallback; shared `websiteCms` types va `createWebsiteCmsClient` dung `createClinicHttpClient`/`X-Tenant-Id`, khong goi `/api/templates` global owner-scoped.
- Verify FE-WA-13: TDD RED typecheck FAIL dung ly do missing Website CMS client/types/app service; sau implement clinic-admin typecheck PASS, `npm run typecheck` PASS, `npm run build` PASS, route smoke `/website` mock mode HTTP `200`, gateway real smoke settings `200`/tenant mismatch `403`, Vite real route smoke `/website` HTTP `200`, GitNexus detect-changes risk `medium`.
- Real smoke FE-WA-13 dung SSH tunnel toi API Gateway server test, lay tenant GUID that tu `/api/tenants`; khong ghi host/key/token/IP vao docs.
- FE-WA-12 ClinicDetail lifecycle confirm real Tenant API handoff: **Done/Verified**.
- `/clinics/:tenantId` lifecycle confirm da goi `tenantClient.updateTenantStatus` qua `tenantLifecycleClient`, thay local-only timer; success replace `TenantDetail` tu API/fallback, append audit local event, error giu modal mo va khong doi status local.
- Verify FE-WA-12: TDD RED typecheck FAIL dung ly do missing `tenantLifecycleClient`; sau implement owner-admin typecheck PASS, `npm run typecheck` PASS, `npm run build` PASS, route smoke `/clinics/tenant-aurora-dental` mock mode HTTP `200`.
- Caveat FE-WA-12: backend lifecycle reason/audit API chua co contract, nen reason chi dung trong UI message/local audit event.
- FE-WA-11 TenantDetailDrawer Domain DNS/SSL real state handoff: **Done/Verified**.
- `/clinics` drawer fetch Domain DNS/SSL state bang `tenantClient.listTenantDomainDnsSslStates` khi chon tenant, truyen state vao `TenantDetailDrawer`, va DNS retry trong drawer goi `tenantClient.retryTenantDomainDns`.
- Verify FE-WA-11: TDD RED typecheck FAIL dung ly do missing drawer props/emits; sau implement owner-admin typecheck PASS, `npm run typecheck` PASS, `npm run build` PASS, route smoke `/clinics` mock mode HTTP `200`.
- Dashboard Domain aggregate chua lam trong slice nay de khong invent API contract/N+1 behavior khi chua co strategy ro.
- FE-WA-10 Owner Admin API context hardening: **Done/Verified**.
- Owner Admin service clients khong con truyen literal `ownerRole: "OwnerSuperAdmin"` truc tiep; role/header context di qua `ownerApiContext` voi env override `VITE_OWNER_API_ROLE`.
- Verify FE-WA-10: TDD RED `npm run typecheck` FAIL dung ly do missing `ownerApiContext`; sau implement `npm --workspace @clinic-saas/owner-admin run typecheck` PASS, `npm run typecheck` PASS, `npm run build` PASS, route smoke mock mode `/clinics/tenant-aurora-dental` HTTP `200`.
- Next hop le: mo rong real Domain DNS/SSL data sang Dashboard/TenantDetailDrawer neu can integration tiep, hoac chon slice UI/API tiep theo tu roadmap/source-of-truth.
- FE-B1 Owner Admin Domain DNS/SSL real API handoff: **Done/Verified**.
- Backend Domain DNS/SSL runtime smoke da PASS qua server test, nen `/clinics/:tenantId` da wire 3 API that:
  - `GET /api/tenants/{tenantId}/domains`
  - `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry`
  - `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status`
- FE giu mock fallback/offline/dev mode trong `tenantClient`; route detail hien badge `API-backed` khi co state that.
- Verify: TDD RED typecheck FAIL dung ly do missing methods; sau implement `npm run typecheck` PASS, `npm run build` PASS, API tunnel smoke `200`, route `/clinics/{tenantId}` real mode HTTP `200`.
- Next hop le: FE-WA-10 API context hardening de bo hardcode owner role trong app service, hoac mo rong Domain API state sang Dashboard/TenantDetailDrawer neu owner uu tien integration.

Ngay cap nhat: 2026-05-19

## Vai tro file

File nay chi giu trang thai active cua frontend lane. Lich su chi tiet da chuyen sang `docs/archive/frontend-history-2026-05.md`.

Archive la cold storage: khong doc trong task thuong ngay, khong dua vao default reading list cua Lead/Frontend/Backend Agent. Chi doc archive khi owner yeu cau ro, file active tro toi section cu the, hoac can bang chung debug cu.

## Active State

- FE-PAT-01 Clinic Admin Patients real API handoff: Local verified / real gateway smoke pending env ngay 2026-05-19.
- FE-CBC-01 Clinic Admin Catalog/Booking real API handoff: Done/Verified ngay 2026-05-18.
- FE-WA-13 Clinic Admin Website Settings API handoff: Done/Verified ngay 2026-05-18.
- FE-CA-05 Clinic Admin Billing mock-first: Done/Verified ngay 2026-05-18.
- FE-WA-12 ClinicDetail lifecycle confirm real Tenant API handoff: Done/Verified ngay 2026-05-18.
- FE-WA-10 Owner Admin API context hardening: Done/Verified ngay 2026-05-18.
- FE-WA-11 TenantDetailDrawer Domain DNS/SSL real state handoff: Done/Verified ngay 2026-05-18.
- FE-B1 Owner Admin Domain DNS/SSL real API handoff: Done/Verified ngay 2026-05-18.
- FE-B2 Clinic Admin V1 Shell mock-first: Done/Verified ngay 2026-05-18.
- FE-B3 Clinic Admin Website Settings mock-first: Done/Verified ngay 2026-05-18.
- FE-B4 Public Website V1 tenant-aware homepage: Done/Verified ngay 2026-05-18.
- FE-B6 Responsive + route smoke polish: Done/Verified ngay 2026-05-18.
- Backend Domain DNS/SSL DB/runtime smoke da PASS lich su qua server test; FE-B1 real API handoff da Done/Verified. FE-B5 shared hardening chua lam vi chua du duplication shared dang refactor; next la owner chon slice UI/API tiep theo hoac wire real Catalog/Booking khi backend runtime smoke san sang.
- Phase 3 Owner Admin Tenant Slice: Done/Verified.
- FE real API smoke qua server test: PASS co caveat owner-plan API hien van la contract-stub backend implementation.
- Tenant slices da smoke qua Tenant API persistence that tren PostgreSQL.
- Phase 4 Wave A / Owner Admin V3 foundation: FE A5-A9 Done/Verified; FE A7 state surfaces Done/Verified; FE A6 Owner Admin V3 visual polish Done/Verified ngay 2026-05-13.
- Owner Admin Domain DNS Retry + SSL Pending UI mock-first: Done/Verified ngay 2026-05-13 tren `/clinics/:tenantId`.
- Owner Admin Tenant Lifecycle Confirm Modal mock-first: Done/Verified ngay 2026-05-13 tren `/clinics/:tenantId`.
- Owner Admin Audit Log Drawer mock-first: Done/Verified ngay 2026-05-13 tren `/clinics/:tenantId`.
- Khong commit/stage/push neu owner chua yeu cau ro.

## Latest Verify Snapshot

- FE-CBC-01 Catalog/Booking real API handoff checkpoint 2026-05-18:
  - Scope: wire Clinic Admin `/services`, `/staff`, `/appointments` sang Catalog/Booking API qua gateway that, giu mock fallback.
  - GitNexus impact `createClinicHttpClient`: LOW, direct consumer `createWebsiteCmsClient`; `clinicApiContext`: LOW.
  - TDD RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` FAIL dung ly do missing `../services/clinicOperationsClient`.
  - GREEN: them `createClinicOperationsApiClient`, app service `clinicOperationsClient`, mock fallback, type-test compile guard.
  - Runtime smoke qua SSH tunnel + local CORS proxy: `/services`, `/staff`, `/appointments` render `API-backed`; console hien tai chi co favicon 404, CORS loi cu den tu attempt port 5201 da cleanup.
  - `git diff --check`: PASS, chi co LF/CRLF warnings.
  - `cd frontend && npm run typecheck`: PASS.
  - `cd frontend && npm run build`: PASS.
- `git diff --check`: PASS ngay 2026-05-18 cho FE-WA-12, chi co warning LF/CRLF tren Windows.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-18 cho FE-WA-12.
- `cd frontend && npm run build`: PASS ngay 2026-05-18 cho FE-WA-12.
- Route smoke FE-WA-12: Vite owner-admin mock mode `http://127.0.0.1:5194/clinics/tenant-aurora-dental` HTTP 200.
- `git diff --check`: PASS ngay 2026-05-18 cho FE-WA-10, chi co warning LF/CRLF tren Windows.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-18 cho FE-WA-10.
- `cd frontend && npm run build`: PASS ngay 2026-05-18 cho FE-WA-10.
- Route smoke FE-WA-10: Vite owner-admin mock mode `http://127.0.0.1:5192/clinics/tenant-aurora-dental` HTTP 200.
- `git diff --check`: PASS ngay 2026-05-18 cho FE-WA-11, chi co warning LF/CRLF tren Windows.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-18 cho FE-WA-11.
- `cd frontend && npm run build`: PASS ngay 2026-05-18 cho FE-WA-11.
- Route smoke FE-WA-11: Vite owner-admin mock mode `http://127.0.0.1:5193/clinics` HTTP 200.
- `git diff --check`: PASS ngay 2026-05-18 cho FE-WA-13, chi co warning LF/CRLF tren Windows.
- `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck`: PASS ngay 2026-05-18 cho FE-WA-13.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-18 cho FE-WA-13.
- `cd frontend && npm run build`: PASS ngay 2026-05-18 cho FE-WA-13.
- Route smoke FE-WA-13: Vite clinic-admin mock mode `http://127.0.0.1:5195/website` HTTP 200.
- Gateway API real smoke FE-WA-13: health HTTP 200, `GET /api/tenants/{tenantId}/website/settings` HTTP 200, tenant mismatch HTTP 403 qua SSH tunnel.
- Route smoke FE-WA-13 real mode: Vite clinic-admin `http://127.0.0.1:5196/website` HTTP 200 voi `VITE_WEBSITE_CMS_API_MODE=real`, `VITE_WEBSITE_CMS_API_FALLBACK=false`, va `VITE_CLINIC_TENANT_ID` GUID that.
- `gitnexus detect_changes --scope all`: PASS ngay 2026-05-18, risk `medium`, affected processes chu yeu tu dirty owner-admin slice truoc.
- Full Team checkpoint 2026-05-18: `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS; route smoke mock HTTP 200 cho clinic-admin `/website`, owner-admin `/clinics`, public-web `/`. Vite server tam da stop sau smoke.
- `git diff --check`: PASS ngay 2026-05-18 cho FE-B2, chá»‰ cÃ³ warning LF/CRLF trÃªn Windows.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-18 cho FE-B2/FE-B3/FE-B4.
- `cd frontend && npm run build`: PASS ngay 2026-05-18 cho FE-B2/FE-B3/FE-B4.
- Route smoke má»›i nháº¥t: Vite clinic-admin `http://127.0.0.1:5174/dashboard` HTTP 200 vÃ  `/website` HTTP 200; public-web `http://127.0.0.1:5173/` HTTP 200. Rerun PASS trong FE-B6.
- `git diff --check`: PASS ngay 2026-05-13 cho Audit Log Drawer, chi co canh bao LF/CRLF cua git tren Windows va dirty ngoai scope.
- `cd frontend && npm run typecheck`: PASS ngay 2026-05-13 cho Audit Log Drawer.
- `cd frontend && npm run build`: PASS ngay 2026-05-13 cho Audit Log Drawer.
- Route smoke moi nhat: Vite owner-admin mock mode `http://127.0.0.1:5187/clinics/tenant-aurora-dental` HTTP 200; Playwright mo Audit log drawer, render 4 mock events lifecycle/domain/plan/mock, filter `Domain` con 1 event. Console chi co favicon 404 khong lien quan.
- Route smoke truoc do: Vite owner-admin mock mode `http://127.0.0.1:5186/clinics/tenant-aurora-dental` HTTP 200; Playwright mo modal Suspend, confirm disabled khi thieu reason, nhap reason, confirm thanh cong va status doi local sang Suspended. Console chi co favicon 404 khong lien quan.
- Route smoke truoc do: Vite owner-admin mock mode `http://127.0.0.1:5185/clinics/tenant-river-eye` HTTP 200; Playwright render DNS retry queue, click Retry chuyen success state, click SSL Pending render SSL pipeline. Console chi co favicon 404 khong lien quan.
- Route smoke gan nhat: `/plans`, `/dashboard`, `/clinics`, `/clinics/create`, `/clinics/{tenantId that}` 200 qua FE real API smoke.
- Browser/API smoke xac nhan `/plans` goi `/api/owner/*`; clinic routes goi `/api/tenants` va `/api/tenants/{tenantId}` qua gateway that.

## Active Blockers / Caveats

- FE-WA-13 real gateway smoke da PASS qua SSH tunnel; real mode van can tenant GUID hop le tu env/auth context, fixture `mockTenant.id` chi dung mock.
- Backend lifecycle reason/audit API chua co contract; FE-WA-12 chi gui status qua `updateTenantStatus`, reason chi nam trong UI message/local audit event.
- Owner-plan endpoints chay qua gateway/backend that nhung implementation hien tai van la contract stub theo BE A.2/A.3, chua persistence DB that.
- Neu can ket luan E2E that cho owner-plan persistence, phai doi backend persistence/schema plan-module duoc duyet rieng.
- Khong dung mock/stub de danh dau E2E Done khi server test co the chay API that.
- Domain DNS Retry + SSL Pending hien la UI mock-first local state, khong co backend/server/API contract that.
- Tenant Lifecycle Confirm Modal hien update status bang local UI state cho lifecycle action, khong goi backend lifecycle API moi.
- Audit Log Drawer hien dung mock events/local UI state, khong goi backend audit API moi.

## Next Step

1. Neu tiep tuc Patients real API: chay real gateway smoke `/patients` sau khi BE-CUST-GW-01 co runtime env `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL`.
2. Neu tiep tuc Catalog/Booking integration: route `/services`, `/staff`, `/appointments` da API-backed qua gateway; tiep theo co the la create/edit form real API cho service/staff/appointment neu backend contract du.
3. Neu tiep tuc lifecycle integration: can backend contract cho lifecycle reason/audit persistence truoc khi noi that reason/audit.
4. Verify toi thieu sau slice: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`.
5. Khong doc archive tru khi can bang chung lich su cu the; A6/A7, Domain DNS Retry + SSL Pending UI, Tenant Lifecycle Confirm Modal va Audit Log Drawer hien da Done/Verified.

## Archive Index

- Full frontend current-task history truoc cleanup: `docs/archive/frontend-history-2026-05.md`.
- Full frontend plan history truoc cleanup: `temp/archive/plan.frontend.history.md`.
