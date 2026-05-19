# Káº¿ Hoáº¡ch Frontend - Living Active Plan

Ngay cap nhat: 2026-05-19

## Vai TrÃ² File

File nÃ y lÃ  active plan Ä‘á»ƒ agent má»›i resume frontend mÃ  khÃ´ng pháº£i Ä‘á»c archive. KhÃ´ng dÃ¹ng file nÃ y lÃ m lá»‹ch sá»­ append-only; sau má»—i lÆ°á»£t chá»‰ cáº­p nháº­t tráº¡ng thÃ¡i hiá»‡n táº¡i, Ä‘iá»ƒm dá»«ng, bÆ°á»›c tiáº¿p theo, verify vÃ  blocker.

Archive chi tiáº¿t: `temp/archive/plan.frontend.history.md`. Chá»‰ Ä‘á»c archive khi owner yÃªu cáº§u rÃµ, active plan trá» tá»›i section cá»¥ thá»ƒ, hoáº·c cáº§n báº±ng chá»©ng debug cÅ©.

## Current Active Slice

**FE-CBC-02 - Clinic Admin Catalog service create/update handoff (Local verified / real gateway create/update smoke pending env 2026-05-19).**

Goal:
- Mo rong FE-CBC-01 tu list/read Catalog sang create/update service qua Catalog API da co contract `POST` va `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}`.
- Giu mock fallback/offline/dev mode, khong dung mock de danh dau E2E real.
- Giu status toggle ngoai form edit la UI local cho toi khi co UX/contract rieng.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsMock.ts`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`
- Docs checkpoint frontend/dashboard/plan.

Acceptance:
- `createClinicOperationsApiClient.createService()` POST dung route tenant-scoped va body khop backend `CreateServiceRequest`: `name`, `category`, `description`, `durationMinutes`, `price`, `currency`.
- `createClinicOperationsApiClient.updateService()` PUT dung route tenant-scoped theo `serviceId` va body khop backend `UpdateServiceRequest`: `name`, `category`, `description`, `durationMinutes`, `price`, `currency`, `status`.
- App-level `clinicOperationsClient.createService()` goi real API khi co config va fallback sang `createMockService()` khi auto/mock/fallback enabled.
- App-level `clinicOperationsClient.updateService()` goi real API khi co config va fallback sang `updateMockService()` khi auto/mock/fallback enabled.
- `/services` co form them/sua dich vu, validate ten bat buoc, them/cap nhat item trong list sau khi API/app service thanh cong.
- `ServicesPage.vue` load qua `clinicOperationsClient.listServices()`, khong con mock services inline rieng trong page.
- UI khong hien copy ky thuat ve API/mock trong form; badge `API-backed`/`Mock fallback` van giu nhu cac route handoff khac.
- Type-test compile guard cover `createService` va `updateService`.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, route smoke `/services`.

Verify snapshot 2026-05-19:
```txt
GitNexus impact createClinicOperationsApiClient: LOW, 0 upstream/process affected.
GitNexus impact createClinicOperationsClient: LOW, direct consumers ServicesPage/StaffPage/PatientsPage/AppointmentsPage/type-tests.
ServicesPage component name khong resolve thanh GitNexus symbol; fallback source review.
cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck: PASS.
RED update handoff: cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck FAIL dung ly do Property 'updateService' does not exist.
GREEN update handoff: cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck PASS.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Route smoke mock mode: Vite clinic-admin http://127.0.0.1:5208/services HTTP 200; transform ServicesPage.vue HTTP 200; server tam da stop.
Commit: 640eeb0 feat: wire clinic admin operations frontend (squashed frontend slice).
```

Blockers/caveats:
- Real gateway create/update smoke pending vi session hien thieu `VITE_API_BASE_URL` va `VITE_CLINIC_TENANT_ID` an toan.
- Code create-service da dirty san khi resume; RED rieng cho create-service khong duoc tai hien trong session hien tai. RED/GREEN cho update-service da duoc tai hien bang type-test.
- Backend Catalog create endpoint luon tao status `active`; FE khong gui status khi create.

Next step:
1. Khi env du, smoke real mode `/services`: create service tra `201`, update service tra `200`, list services sau create/update co item persisted, fallback disabled khong swallow loi.
2. Neu tiep tuc Catalog mutations: thiet ke UX/contract toggle status rieng neu khong muon di qua form edit.
3. Neu tiep tuc Patients: smoke `/patients` real mode sau khi Customer Gateway runtime env du.

## Previous Active Slice

**FE-PAT-01 - Clinic Admin Patients real API handoff (Local verified / real gateway smoke pending env 2026-05-19).**

Goal:
- Noi Clinic Admin `/patients` vao Customer API qua gateway tenant-scoped khi BE-CUST-GW-01 san sang.
- Giu mock fallback/offline/dev mode, khong dung mock de danh dau E2E real.
- Dung chung `clinicOperationsClient` va `createClinicHttpClient` de gui `X-Tenant-Id` khop route.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsMock.ts`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`
- Docs checkpoint frontend/dashboard/plan.

Acceptance:
- `createClinicOperationsApiClient.listPatients()` goi `/api/tenants/{tenantId}/patients/` va map response sang `PatientListResponse`.
- App-level `clinicOperationsClient.listPatients()` tra `{ items, source }`, fallback mock neu auto/mock mode hoac API fail va fallback enabled.
- `/patients` load data qua app service, hien `API-backed`/`Mock fallback`, loading/error state van hoat dong.
- Type-test compile guard FAIL truoc khi `listPatients` ton tai va PASS sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, route smoke `/patients`.

Verify snapshot 2026-05-19:
```txt
TDD RED: npm --workspace @clinic-saas/clinic-admin run typecheck FAIL vi Property 'listPatients' does not exist.
GREEN hep: npm --workspace @clinic-saas/clinic-admin run typecheck PASS.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Route smoke mock mode: Vite clinic-admin /patients HTTP 200; PatientsPage.vue transform HTTP 200.
Re-verify 2026-05-19: git diff --check PASS; cd frontend && npm run typecheck PASS; cd frontend && npm run build PASS.
Route smoke re-check 2026-05-19: Vite clinic-admin http://127.0.0.1:5199/patients HTTP 200; server tam da stop.
Figma read-only 2026-05-19: inspected file 1nbJ5XkrlDgQ3BmzpXzhCC node 122:81 V3 - Clinic Admin Patients List wireframe; search/filter/table/action/PII annotation da co source-of-truth, khong sua Figma trong API/runtime handoff slice.
Figma update 2026-05-19: added frame 189:2 `V3 - Clinic Admin · Patients API Handoff States - Codex 2026-05-19` tren page `UI Redesign V3 - 2026-05-10`; get_screenshot va get_metadata OK. Frame bao phu API-backed list, loading/empty/error/fallback-off, detail drawer, create/edit modal, PII/audit guard va runtime blocker notes.
```

Blockers/caveats:
- Real gateway smoke pending vi BE-CUST-GW-01 runtime chua co `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` trong shell.
- Re-check env 2026-05-19 sau khi nap `deploy.local.ps1`: `API_GATEWAY_URL`, `CUSTOMER_SERVICE_URL`, `VITE_API_BASE_URL`, `VITE_CLINIC_TENANT_ID` missing; khong the smoke real `/patients` voi fallback disabled.
- Backend Customer route gateway local verified, chua ket luan E2E runtime den khi gateway/server test smoke PASS.

Next step:
1. Khi gateway runtime co Customer route, smoke real mode `/patients` voi `VITE_CLINIC_OPERATIONS_API_MODE=real`, `VITE_CLINIC_OPERATIONS_API_FALLBACK=false`, tenant GUID hop le.
2. Neu tiep tuc Catalog/Booking, wire create/edit service/staff/appointment theo contract hien co.

## Previous Active Slice

**FE-CBC-01 - Clinic Admin Catalog/Booking real API handoff (Done/Verified 2026-05-18).**

Goal:
- Noi cac route Clinic Admin `/services`, `/staff`, `/appointments` sang backend Catalog/Booking da runtime smoke PASS qua server test.
- Giu mock fallback/offline/dev mode; khong dung mock de danh dau E2E that.
- Khong wire `/patients` qua Customer Service trong slice nay vi Customer chua co API Gateway route.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/packages/api-client/src/index.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsMock.ts`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`
- Docs checkpoint frontend/dashboard/plan.

Acceptance:
- `/services` load Catalog services qua gateway khi `VITE_CLINIC_OPERATIONS_API_MODE=real`; UI hien `API-backed`.
- `/staff` load Catalog staff qua gateway khi real mode; UI hien `API-backed`.
- `/appointments` load Booking appointments theo date qua gateway khi real mode; UI hien `API-backed`.
- Appointment status action goi Booking PATCH status qua app client, fallback mock neu duoc enable.
- Tenant-owned request dung `createClinicHttpClient`, gui `X-Tenant-Id` khop route va `X-Clinic-Role` tu clinic context.
- Mock fallback/offline mode van typecheck/build.

Verify snapshot 2026-05-18:
```txt
GitNexus impact createClinicHttpClient: LOW, direct consumer createWebsiteCmsClient.
GitNexus impact clinicApiContext: LOW.
TDD RED: npm --workspace @clinic-saas/clinic-admin run typecheck FAIL vi missing ../services/clinicOperationsClient.
GREEN: npm --workspace @clinic-saas/clinic-admin run typecheck PASS.
Runtime route smoke real mode qua SSH tunnel + local CORS proxy:
  /services render API-backed.
  /staff render API-backed.
  /appointments render API-backed.
  Console hien tai chi co favicon 404; CORS loi cu den tu attempt port 5201 da cleanup.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
```

Blockers/caveats:
- Customer Service da runtime smoke direct PASS nhung chua co API Gateway route, nen `/patients` chua wire real API qua gateway.
- Catalog Service backend hien co create/list/get nhung UI form create/edit trong slice nay chua wire real mutation, de tranh mo rong UX/contract ngoai scope.
- Local CORS proxy chi la smoke artifact va da cleanup, khong stage/commit.

Next step:
1. Neu tiep tuc Catalog/Booking: wire create/edit service/staff/appointment theo contract hien co va test tenant/role negative.
2. Neu tiep tuc Patients: them Customer Gateway route/hardening truoc, sau do FE `/patients` real API handoff.

## Previous Active Slice

**FE-CA-05 - Clinic Admin Billing mock-first (Done/Verified 2026-05-18).**

Goal:
- Ve truoc module thanh toan/doi soat cho Clinic Admin bang mock data khi backend billing/payment chua san sang.
- Cho Clinic Admin co man hinh theo doi invoice, payment, outstanding balance va cashflow trong tenant hien tai.
- Khong goi backend/API moi, khong sua backend/database/infrastructure/Figma.

Scope:
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue` (new)
- `frontend/apps/clinic-admin/src/router/index.ts`
- `frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue`
- `frontend/apps/clinic-admin/src/type-tests/billingRoute.type-test.ts` (new)
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance:
- Sidebar co route `Thanh toan` tro toi `/billing`; route render qua `ClinicAdminLayout`.
- Billing page mock-first co KPI doanh thu, cong no, payment success rate va refunds/cancellations.
- Co bang invoice/receipt gan day voi search, filter status va action local mark paid/remind/cancel co loading/success/error state.
- Co panel doi soat payment methods va aging outstanding de nhin nhanh van hanh thu ngan.
- UI responsive desktop/mobile, khong co text/button tran khoi container.
- Khong goi backend/API moi; mock data chi dung local state va khong danh dau E2E that.
- Type-test compile guard FAIL truoc khi page/route ton tai va PASS sau implementation.
- Verify toi thieu: `git diff --check`, `cd frontend && npm --workspace @clinic-saas/clinic-admin run typecheck`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, route smoke `/billing` neu dev server kha dung.

GitNexus:
- `npx gitnexus analyze`: PASS, index refreshed.
- `npx gitnexus impact "Const:frontend/apps/clinic-admin/src/router/index.ts:router" -d upstream --include-tests`: LOW, 0 direct upstream/process affected.
- `npx gitnexus impact clinicAdminChildRoutes -d upstream --include-tests`: LOW, 0 direct upstream/process affected.
- `npx gitnexus impact billingRoutePath -d upstream --include-tests`: LOW, 0 direct upstream/process affected.
- `npx gitnexus impact "Const:frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue:navItems" -d upstream --include-tests`: LOW, 0 direct upstream/process affected.
- `BillingPage`/`ClinicAdminLayout` component name khong resolve thanh symbol rieng; fallback source review `router/index.ts`, `ClinicAdminLayout.vue`, existing Clinic Admin pages.

Next step:
1. Neu tiep tuc Clinic Admin mock-first: chon slice vận hành con thieu tiep theo nhu inventory/pharmacy hoac notifications, lap acceptance rieng truoc khi code.
2. Neu backend Catalog/Booking/Billing runtime san sang, wire API that theo contract va giu mock fallback dev/offline.

Verify snapshot 2026-05-18:
```txt
TDD RED: npm --workspace @clinic-saas/clinic-admin run typecheck FAIL dung ly do router chua export billingRoutePath.
GREEN: npm --workspace @clinic-saas/clinic-admin run typecheck PASS.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Vite route smoke 127.0.0.1:5198/billing: HTTP 200.
Vite transform smoke /src/pages/BillingPage.vue: HTTP 200.
gitnexus detect-changes --scope all: PASS, risk LOW.
```

Last stopping point:
- Da them `BillingPage.vue` mock-first voi KPI thanh toan, invoice table search/filter/action local, payment methods reconciliation va aging outstanding.
- Da them sidebar item `Thanh toan`, route `/billing`, va compile guard `billingRoute.type-test.ts`.
- Khong goi backend/API moi; mock state chi nam trong Clinic Admin app.

**FE-REVIEW-01 - Public Web commit range audit fixes (Local verified / commit pending 2026-05-18).**

Goal:
- Sua loi behavior tu review range `9406cc25002987a54ac5fba8b7ec7572d110835b..HEAD` truoc khi tiep tuc UI/API moi.

Scope:
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `frontend/apps/public-web/src/pages/BookingPage.vue`
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `frontend/apps/public-web/src/router/index.ts`
- `frontend/apps/public-web/package.json`
- `frontend/package-lock.json`
- Docs checkpoint frontend.

Acceptance:
- CTA chinh tren Home dieu huong den `/booking`; call CTA dung `tel:`.
- Hash nav `/#doctors`/`/#contact` scroll dung section.
- `/booking?service=<invalid>` khong duoc unlock Step 1 khi chua chon service hop le.
- Services card khong render nested interactive `<a><button>`.
- `public-web` khai bao `vue-router` truc tiep trong package dependency.

Verify snapshot 2026-05-18:
```txt
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Vite public-web smoke on 127.0.0.1:5197:
  / CTA -> /booking: PASS.
  /#doctors scrollY > 0: PASS.
  /booking?service=svc-999 keeps service empty and Step 1 disabled: PASS.
  /services nested a button count = 0: PASS.
```

Next step:
1. Neu tiep tuc FE/BE integration: wire Public Web booking/catalog real API chi khi backend Catalog/Booking runtime smoke/env san sang.
2. Neu tiep tuc UI moi: chon slice tu roadmap/current-task va lap acceptance rieng truoc khi code.

## Previous Active Slice

**FE-B6 Done/Verified 2026-05-18: Responsive + route smoke polish. Next: owner chon slice UI/API tiep theo hoac wire real Catalog/Booking khi backend runtime smoke san sang.**

Káº¿t luáº­n tá»« handoff hiá»‡n táº¡i:

- Frontend khong co implementation dang do sau FE-B6/FE-CA/FE-PW mock-first slices.
- Backend Domain DNS/SSL DB/runtime smoke da PASS lich su qua server test; FE-B1 real API handoff da Done/Verified.
- Backend Website CMS da co Mongo persistence + gateway forward local verified; runtime smoke van pending env URL/Mongo hop le.
- Catalog/Booking backend vua duoc scaffold + local build/test PASS; runtime smoke pending env, FE wire real API chi lam khi contract/runtime san sang.

### Current Active Slice Vá»«a HoÃ n Táº¥t

`FE-B2` - Clinic Admin V1 Shell mock-first.

Má»¥c tiÃªu:

- Dá»±ng shell Ä‘áº§u tiÃªn cho `frontend/apps/clinic-admin` gá»“m router, sidebar, topbar vÃ  dashboard mock-first. Done.
- Táº­p trung tráº£i nghiá»‡m quáº£n trá»‹ theo tenant: lá»‹ch háº¹n hÃ´m nay, hÃ ng Ä‘á»£i bá»‡nh nhÃ¢n, tráº¡ng thÃ¡i váº­n hÃ nh, tÃ¡c vá»¥ nhanh. Done.
- KhÃ´ng gá»i backend/API má»›i, khÃ´ng sá»­a database/infrastructure/Figma. Done.

Allowed files cho slice nÃ y:

```txt
frontend/apps/clinic-admin/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riÃªng cho `FE-B2`:

- `clinic-admin` dÃ¹ng Vue Router vÃ  route máº·c Ä‘á»‹nh `/dashboard`; route unknown redirect vá» dashboard. Done.
- Shell cÃ³ sidebar/topbar responsive, thá»ƒ hiá»‡n tenant context rÃµ rÃ ng, khÃ´ng hardcode fallback báº£o máº­t kiá»ƒu cross-tenant. Done.
- Dashboard mock-first cÃ³ cÃ¡c vÃ¹ng váº­n hÃ nh chÃ­nh: KPI hÃ´m nay, lá»‹ch háº¹n, hÃ ng Ä‘á»£i bá»‡nh nhÃ¢n, tráº¡ng thÃ¡i phÃ²ng/dá»‹ch vá»¥ vÃ  tÃ¡c vá»¥ nhanh. Done.
- UI cÃ³ loading/empty/error/success hoáº·c status surfaces há»£p lÃ½ báº±ng state local/mock; khÃ´ng gá»i backend tháº­t. Done.
- KhÃ´ng sá»­a shared UI/API client/store/package dÃ¹ng chung trong slice nÃ y. Done.
- Verify tá»‘i thiá»ƒu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chá»‰ cÃ³ warning LF/CRLF trÃªn Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite clinic-admin `http://127.0.0.1:5174/dashboard` HTTP 200.

### Current Active Slice Vá»«a HoÃ n Táº¥t

`FE-B3` - Clinic Admin Website Settings mock-first.

Má»¥c tiÃªu:

- ThÃªm route `/website` trong `frontend/apps/clinic-admin` cho Clinic Admin quáº£n lÃ½ website tenant báº±ng dá»¯ liá»‡u mock/local state. Done.
- Bao phá»§ cÃ¡c vÃ¹ng cá»‘t lÃµi: nháº­n diá»‡n thÆ°Æ¡ng hiá»‡u, hero slider, template/module homepage, domain/publish status. Done.
- KhÃ´ng gá»i backend/API má»›i, khÃ´ng sá»­a shared UI/API client/store/package dÃ¹ng chung, khÃ´ng sá»­a backend/database/infrastructure/Figma. Done.

Allowed files cho slice nÃ y:

```txt
frontend/apps/clinic-admin/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riÃªng cho `FE-B3`:

- Sidebar báº­t route `/website`; route render qua `ClinicAdminLayout` vÃ  khÃ´ng lÃ m há»ng `/dashboard`. Done.
- Website settings page mock-first cÃ³ brand settings, hero slider list, template/module controls vÃ  domain/publish status. Done.
- CÃ³ local save/publish state surface cho success/error/loading; khÃ´ng gá»i backend tháº­t. Done.
- UI responsive desktop/mobile, khÃ´ng cÃ³ text/button trÃ n khá»i container. Done by responsive CSS/typecheck; visual QA chÆ°a cháº¡y vÃ¬ khÃ´ng pháº£i commit UI lá»›n.
- KhÃ´ng sá»­a shared UI/API client/store/package dÃ¹ng chung trong slice nÃ y. Done.
- Verify tá»‘i thiá»ƒu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; route smoke `/dashboard` vÃ  `/website` náº¿u dev server sáºµn. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chá»‰ cÃ³ warning LF/CRLF trÃªn Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite clinic-admin `http://127.0.0.1:5174/dashboard` HTTP 200 vÃ  `/website` HTTP 200.

### Deferred Slice Ghi ChÃº

`FE-WA-10` - Frontend API context hardening + `/goal` execution loop bootstrap.

LÃ½ do chá»n trÆ°á»›c khi má»Ÿ rá»™ng toÃ n bá»™ UI:

- Roadmap Phase 4+ Ä‘Ã¡nh dáº¥u risk CRITICAL: `httpClient`/request layer cÃ²n pattern hardcode `X-Owner-Role: OwnerSuperAdmin`.
- Public Web, Clinic Admin, Booking vÃ  Owner Admin Ä‘á»u sáº½ cáº§n request context rÃµ rÃ ng. LÃ m ná»n API context trÆ°á»›c giÃºp giáº£m láº·p láº¡i hardcode khi má»Ÿ rá»™ng UI.
- Scope Ä‘á»§ nhá» Ä‘á»ƒ cháº¡y trong má»™t lÆ°á»£t vÃ  verify Ä‘Æ°á»£c báº±ng `typecheck`/`build`, nhÆ°ng cÃ³ giÃ¡ trá»‹ ná»n cho cÃ¡c wave UI sau.

Náº¿u owner muá»‘n bá» qua hardening Ä‘á»ƒ dá»±ng mÃ n ngay, active slice thay tháº¿ lÃ  `FE-WB-00` Public Website V3 shell mock-first.

### `/goal` Execution Queue

Cháº¡y tuáº§n tá»±, má»—i slice xong pháº£i cáº­p nháº­t `temp/plan.frontend.md` + `docs/current-task.frontend.md`, verify rá»“i má»›i chuyá»ƒn slice káº¿ tiáº¿p. KhÃ´ng cá»‘ Ã´m nhiá»u wave trong má»™t diff.

| Thá»© tá»± | Slice | Má»¥c tiÃªu | Tráº¡ng thÃ¡i |
|---|---|---|---|
| 0 | Plan gate | Chá»‘t queue, acceptance, verify, allowed files | Done |
| 1 | `FE-B1` Owner Admin Domain DNS/SSL real API handoff | Wire 3 Domain DNS/SSL endpoint da PASS backend runtime | Done/Verified 2026-05-18 |
| 2 | `FE-B2` Clinic Admin V1 Shell | Router/layout/sidebar/topbar/dashboard mock-first cho `frontend/apps/clinic-admin` | Done/Verified 2026-05-18 |
| 3 | `FE-B3` Clinic Admin Website Settings | Brand/slider/template/domain settings mock-first trong Clinic Admin | Done/Verified 2026-05-18 |
| 4 | `FE-B4` Public Website V1 tenant-aware homepage | Tenant-aware homepage mock-first cho public web | Done/Verified 2026-05-18 |
| 5 | `FE-B5` Shared UI hardening | Chá»‰ lÃ m náº¿u cÃ³ duplication tháº­t sau B2-B4 | Skipped for now: chÆ°a Ä‘á»§ duplication shared Ä‘Ã¡ng refactor |
| 6 | `FE-B6` Responsive + route smoke polish | Polish responsive/smoke cho routes Ä‘Ã£ dá»±ng | Done/Verified 2026-05-18 |

### Current Active Slice Vá»«a HoÃ n Táº¥t

`FE-B4` - Public Website V1 tenant-aware homepage.

Má»¥c tiÃªu:

- Thay placeholder `frontend/apps/public-web` báº±ng homepage tenant-aware dÃ¹ng `mockTenant`. Done.
- Trang chá»§ cÃ³ visual asset, hero booking CTA, dá»‹ch vá»¥, bÃ¡c sÄ©/Ä‘á»™i ngÅ©, tráº¡ng thÃ¡i domain/tenant vÃ  liÃªn há»‡. Done.
- KhÃ´ng gá»i backend/API má»›i, khÃ´ng sá»­a backend/database/infrastructure/Figma. Done.

Allowed files cho slice nÃ y:

```txt
frontend/apps/public-web/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riÃªng cho `FE-B4`:

- Public homepage hiá»ƒn thá»‹ tÃªn/phÃ²ng khÃ¡m/domain tá»« tenant context mock, khÃ´ng hardcode tenant khÃ¡c ngoÃ i fixture hiá»‡n cÃ³. Done.
- First viewport cÃ³ brand/clinic rÃµ rÃ ng, visual asset liÃªn quan y táº¿, CTA Ä‘áº·t lá»‹ch vÃ  hint cá»§a section tiáº¿p theo. Done.
- CÃ³ cÃ¡c khá»‘i dá»‹ch vá»¥, bÃ¡c sÄ©/Ä‘á»™i ngÅ©, giá» má»Ÿ cá»­a/liÃªn há»‡ vÃ  tráº¡ng thÃ¡i website/booking mock-first. Done.
- UI responsive desktop/mobile, khÃ´ng cÃ³ text/button trÃ n khá»i container. Done by responsive CSS/typecheck; visual QA chÆ°a cháº¡y vÃ¬ khÃ´ng pháº£i commit UI lá»›n.
- KhÃ´ng gá»i backend tháº­t, khÃ´ng sá»­a shared UI/API client/store/package dÃ¹ng chung trong slice nÃ y. Done.
- Verify tá»‘i thiá»ƒu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; route smoke public-web `/` náº¿u dev server sáºµn. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- `git diff --check`: PASS, chá»‰ cÃ³ warning LF/CRLF trÃªn Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke: Vite public-web `http://127.0.0.1:5173/` HTTP 200.

Current next decision:

- `FE-B5` chá»‰ lÃ m náº¿u tháº¥y duplication tháº­t Ä‘á»§ Ä‘Ã¡ng Ä‘á»ƒ kÃ©o lÃªn shared UI. Vá»›i diff hiá»‡n táº¡i, duplication chá»§ yáº¿u lÃ  layout CSS app-specific, chÆ°a nÃªn refactor shared ngay.
- Next thá»±c dá»¥ng: `FE-B6` route smoke polish hoáº·c owner chá»n slice UI tiáº¿p theo.

### Current Active Slice Vá»«a HoÃ n Táº¥t

`FE-B6` - Responsive + route smoke polish.

Má»¥c tiÃªu:

- Smoke cÃ¡c route UI Ä‘Ã£ dá»±ng trong lÆ°á»£t nÃ y: `clinic-admin /dashboard`, `clinic-admin /website`, `public-web /`. Done.
- Kiá»ƒm tra nhanh desktop/mobile báº±ng CSS/layout review trong source vÃ  build; chá»‰ sá»­a code náº¿u tháº¥y lá»—i rÃµ trong route smoke hoáº·c responsive container. Done, khÃ´ng phÃ¡t hiá»‡n lá»—i cáº§n sá»­a thÃªm.
- KhÃ´ng má»Ÿ rá»™ng feature, khÃ´ng gá»i backend/API má»›i, khÃ´ng sá»­a backend/database/infrastructure/Figma. Done.

Allowed files cho slice nÃ y:

```txt
frontend/apps/clinic-admin/src/**
frontend/apps/public-web/src/**
docs/current-task.frontend.md
temp/plan.frontend.md
```

Acceptance riÃªng cho `FE-B6`:

- Dev route smoke tráº£ HTTP 200 cho `http://127.0.0.1:5174/dashboard`, `http://127.0.0.1:5174/website`, `http://127.0.0.1:5173/`. PASS 2026-05-18.
- `clinic-admin` vÃ  `public-web` cÃ³ responsive breakpoint cho mobile/tablet; cÃ¡c CTA/list chÃ­nh cÃ³ width fallback á»Ÿ mobile. Done by source review.
- KhÃ´ng phÃ¡t sinh shared UI/API client/backend changes. Done.
- Verify tá»‘i thiá»ƒu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`. PASS 2026-05-18.

Verify snapshot 2026-05-18:

- Route smoke: clinic dashboard HTTP 200, clinic website HTTP 200, public home HTTP 200.
- `git diff --check`: PASS, chá»‰ cÃ³ warning LF/CRLF trÃªn Windows.
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.

### Acceptance RiÃªng Cho `FE-WA-10`

- KhÃ´ng cÃ²n cáº¥u hÃ¬nh role owner bá»‹ hardcode trá»±c tiáº¿p trong `frontend/apps/owner-admin/src/services/*Client.ts`; role/header source pháº£i Ä‘i qua factory/config rÃµ rÃ ng.
- KhÃ´ng Ä‘á»•i API path/contract hiá»‡n cÃ³ cá»§a Tenant API vÃ  Owner Plan API.
- Owner Admin váº«n cháº¡y Ä‘Æ°á»£c mock fallback khi backend khÃ´ng sáºµn sÃ ng.
- `frontend/packages/api-client` giá»¯ boundary package: khÃ´ng import router, Pinia, app store, env/storage trá»±c tiáº¿p tá»« app.
- Náº¿u sá»­a symbol trong shared API client/service, trÆ°á»›c khi code pháº£i cháº¡y GitNexus impact theo `AGENTS.md`.
- Verify tá»‘i thiá»ƒu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`.

### Acceptance Máº·c Äá»‹nh Cho CÃ¡c Slice UI Sau

- Route trong scope render khÃ´ng crash á»Ÿ desktop/mobile.
- CÃ³ loading, empty, error vÃ  success/conflict state náº¿u flow cÃ³ dá»¯ liá»‡u hoáº·c action.
- Mock-first Ä‘Æ°á»£c phÃ©p cho UI má»›i, nhÆ°ng khÃ´ng dÃ¹ng mock Ä‘á»ƒ Ä‘Ã¡nh dáº¥u E2E tháº­t khi backend cÃ³ thá»ƒ smoke.
- KhÃ´ng sá»­a backend/database/infrastructure/Figma náº¿u owner khÃ´ng giao rÃµ.
- Má»—i slice chá»‰ cháº¡m allowed frontend areas Ä‘Ã£ liá»‡t kÃª trong file nÃ y.

## Last Stopping Point

- Phase 3 Owner Admin Tenant Slice: Done/Verified.
- A5 shared UI foundation: Done/Verified.
- A5 adoption vÃ o Owner Admin: Done/Verified.
- A9 `/plans` API wiring: Done/Verified.
- A7 state surfaces: Done/Verified ngay 2026-05-13.
- A6 Owner Admin V3 visual polish: Done/Verified ngay 2026-05-13.
- Owner Admin Domain DNS Retry + SSL Pending UI mock-first: Done/Verified ngay 2026-05-13.
- Owner Admin Tenant Lifecycle Confirm Modal mock-first: Done/Verified ngay 2026-05-13.
- Owner Admin Audit Log Drawer mock-first: Done/Verified ngay 2026-05-13.
- FE real API smoke: PASS cÃ³ caveat owner-plan backend váº«n lÃ  contract stub.
- KhÃ´ng cÃ³ frontend implementation Ä‘ang dá»Ÿ.

## Progress Snapshot

| Háº¡ng má»¥c | Tráº¡ng thÃ¡i | Ghi chÃº |
|---|---|---|
| Phase 3 tenant routes | Done/Verified | ÄÃ£ smoke vá»›i Tenant API persistence tháº­t qua PostgreSQL. |
| A5 shared UI | Done/Verified | `KPITile`, `ModuleChips`, `PlanBadge`, `EmptyState`, `DomainStateRow`, `CommandPalette`, `TenantSwitcher`; boundary check PASS. |
| A5 adoption | Done/Verified | Dashboard/Clinics/Clinic detail/Create wizard Ä‘Ã£ dÃ¹ng shared display components phÃ¹ há»£p. |
| A9 `/plans` | Done/Verified | Page dÃ¹ng `planCatalogClient`, mock fallback cÃ²n giá»¯, bulk-change dÃ¹ng BE A.2 payload. |
| A7 state surfaces | Done/Verified | ThÃªm shared `StatePanel`; adopt loading/error surface cho Dashboard, Clinics, Clinic detail, Create wizard, Plans catalog. |
| A6 visual polish | Done/Verified | Thá»‘ng nháº¥t V3 page heading surface, KPI/card/table density, hover/focus polish, create wizard preview, Plan Catalog cards/matrix vÃ  StatePanel accent rail cho 5 route chÃ­nh. |
| Domain DNS Retry + SSL Pending UI | Done/Verified | `/clinics/:tenantId` cÃ³ mock-first domain operations panel, DNS record table, retry verify local state, SSL pending pipeline, loading/empty/error/success states. |
| Tenant Lifecycle Confirm Modal | Done/Verified | `/clinics/:tenantId` modal confirm activate/suspend/archive/restore, reason báº¯t buá»™c cho suspend/archive, local loading/success/error state. |
| Audit Log Drawer | Done/Verified | `/clinics/:tenantId` cÃ³ drawer audit mock-first, timeline lifecycle/domain/plan/mock events, filter type/actor/date vÃ  loading/empty/error states. |
| Wave A tiáº¿p theo | ChÆ°a chá»‘t | Cáº§n owner/Lead chá»n slice má»›i trÆ°á»›c khi code. |

## Known Touched / Resume Files

CÃ¡c file nÃ y lÃ  ngá»¯ cáº£nh tháº­t tá»« A5/A9, chá»‰ Ä‘á»c khi task má»›i liÃªn quan trá»±c tiáº¿p:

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

## Allowed Areas Khi CÃ³ Slice Má»›i

Chá»‰ má»Ÿ rá»™ng cÃ¡c vÃ¹ng nÃ y khi active slice má»›i Ä‘Ã£ ghi rÃµ scope:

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

KhÃ´ng sá»­a backend, database, infrastructure hoáº·c Figma náº¿u owner khÃ´ng giao rÃµ.

## Acceptance Criteria

TrÆ°á»›c khi implement slice má»›i, pháº£i bá»• sung acceptance criteria riÃªng cho slice Ä‘Ã³ vÃ o file nÃ y. Default tá»‘i thiá»ƒu:

- UI/route trong scope render khÃ´ng crash.
- `typecheck` vÃ  `build` PASS náº¿u sá»­a frontend code.
- KhÃ´ng Ä‘á»•i route/API/store/business behavior ngoÃ i scope.
- Mock fallback chá»‰ lÃ  dev/offline fallback, khÃ´ng dÃ¹ng Ä‘á»ƒ Ä‘Ã¡nh dáº¥u E2E Done.
- Shared UI component khÃ´ng import router, Pinia, API client, app store, env/storage.
- Task visual/restyle lá»›n pháº£i cÃ³ visual QA/screenshot khi owner yÃªu cáº§u hoáº·c trÆ°á»›c commit UI lá»›n.

FE A7 acceptance Ä‘Ã£ hoÃ n táº¥t:

- Shared `StatePanel` náº±m trong `frontend/packages/ui`, khÃ´ng import router/Pinia/API/env/storage.
- Owner Admin loading/error surfaces dÃ¹ng tone thá»‘ng nháº¥t cho `/dashboard`, `/clinics`, `/clinics/create`, `/clinics/:tenantId`, `/plans`.
- KhÃ´ng Ä‘á»•i API contract, route, store hoáº·c backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.

FE A6 acceptance Ä‘Ã£ hoÃ n táº¥t:

- `/dashboard`, `/clinics`, `/clinics/create`, `/clinics/:tenantId`, `/plans` cÃ³ V3 visual polish nháº¥t quÃ¡n cho page heading, KPI/card/table/state surface.
- `StatePanel` giá»¯ shared UI boundary vÃ  cÃ³ accent rail/box shadow nháº¹; khÃ´ng import router/Pinia/API/env/storage.
- KhÃ´ng Ä‘á»•i API contract, route, store hoáº·c backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.

Owner Admin Domain DNS Retry + SSL Pending UI acceptance Ä‘Ã£ hoÃ n táº¥t:

- `/clinics/:tenantId` cÃ³ domain operations panel mock-first vá»›i DNS Retry card, SSL Pending card, DNS record table, retry verify action.
- DNS/SSL loading, empty, error vÃ  success states dÃ¹ng local UI state; khÃ´ng gá»i backend má»›i.
- KhÃ´ng Ä‘á»•i route/API contract tháº­t/store/backend behavior.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5185/clinics/tenant-river-eye` mock mode HTTP 200; Playwright render DNS retry queue, retry success state vÃ  SSL pending pipeline PASS.

Owner Admin Tenant Lifecycle Confirm Modal acceptance Ä‘Ã£ hoÃ n táº¥t:

- `/clinics/:tenantId` cÃ³ modal confirm cho activate/suspend/archive/restore theo status hiá»‡n táº¡i.
- Modal hiá»ƒn thá»‹ tenant name, slug, current status, target status, impact list vÃ  preview copy.
- Suspend/archive báº¯t buá»™c reason tá»‘i thiá»ƒu 8 kÃ½ tá»±; confirm disabled khi invalid.
- Modal cÃ³ loading/success/error state báº±ng local UI state; status tenant Ä‘á»•i local sau mock confirm, khÃ´ng gá»i backend lifecycle API má»›i.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5186/clinics/tenant-aurora-dental` mock mode HTTP 200; Playwright má»Ÿ Suspend modal, confirm disabled khi thiáº¿u reason, nháº­p reason, confirm thÃ nh cÃ´ng vÃ  status local Ä‘á»•i sang Suspended.

Owner Admin Audit Log Drawer acceptance Ä‘Ã£ hoÃ n táº¥t:

- `/clinics/:tenantId` cÃ³ nÃºt má»Ÿ `TenantAuditLogDrawer`, khÃ´ng táº¡o route má»›i.
- Drawer hiá»ƒn thá»‹ mock timeline cho lifecycle, domain, plan vÃ  mock source events; lifecycle local action cÃ³ thá»ƒ Ä‘áº©y thÃªm event vÃ o Ä‘áº§u timeline.
- Filter event type, actor vÃ  date range hoáº¡t Ä‘á»™ng trong UI local.
- Loading, empty vÃ  error state cÃ³ surface báº±ng `StatePanel`; khÃ´ng gá»i backend audit API.
- `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build` PASS.
- Smoke route `http://127.0.0.1:5187/clinics/tenant-aurora-dental` mock mode HTTP 200; Playwright má»Ÿ Audit log drawer, render 4 mock events vÃ  filter `Domain` cÃ²n 1 event.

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

Route/API smoke chá»‰ cháº¡y khi task Ä‘á»•i route, UI behavior hoáº·c API flow:

```txt
/dashboard
/clinics
/clinics/create
/clinics/{tenantId tháº­t hoáº·c fixture}
/plans
```

## Blockers / Caveats

- Owner-plan endpoints cháº¡y qua backend/gateway tháº­t nhÆ°ng implementation váº«n lÃ  contract stub BE A.2/A.3.
- Owner-plan persistence/schema cáº§n Backend/DB approval riÃªng; frontend khÃ´ng tá»± chuyá»ƒn stub thÃ nh persistence.
- Domain DNS Retry + SSL Pending hiá»‡n lÃ  UI mock-first local state; backend DNS/SSL retry API cáº§n contract riÃªng trÆ°á»›c khi ná»‘i tháº­t.
- Tenant lifecycle modal hiá»‡n lÃ  mock-first local state; backend lifecycle/audit reason API cáº§n contract riÃªng trÆ°á»›c khi ná»‘i tháº­t.
- Audit Log Drawer hiá»‡n lÃ  mock-first local state; backend audit API vÃ  query filter contract cáº§n duyá»‡t riÃªng trÆ°á»›c khi ná»‘i tháº­t.
- Wave A step tiáº¿p theo sau Audit Log Drawer chÆ°a chá»‘t; khÃ´ng code frontend má»›i náº¿u chÆ°a cÃ³ prompt/action trigger cá»¥ thá»ƒ.

## Archive Index

Full Team checkpoint 2026-05-18:
- `cd frontend && npm run typecheck`: PASS.
- `cd frontend && npm run build`: PASS.
- Route smoke mock HTTP 200: clinic-admin `/website`, owner-admin `/clinics`, public-web `/`.
- Vite server tam tren port 5197-5199 da stop sau smoke.
- Website CMS end-to-end real smoke van doi BE-WCMS-01 runtime smoke PASS; backend runtime hien blocked do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.

- Full frontend plan history trÆ°á»›c cleanup: `temp/archive/plan.frontend.history.md`.
- Full frontend current-task history trÆ°á»›c cleanup: `docs/archive/frontend-history-2026-05.md`.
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
- GREEN háº¹p: `cd frontend && npm --workspace @clinic-saas/owner-admin run typecheck` PASS.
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
- Backend Website CMS da co Mongo persistence + gateway forward local verified; chua danh dau E2E Done vi runtime smoke Website CMS con pending env.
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
- Backend Website CMS da co Mongo persistence + gateway forward local verified; E2E runtime smoke van pending env nen chua danh dau runtime Done.
- Template registry global `/api/templates` van owner/platform scope, khong duoc goi trong Clinic Admin.

Next step:
1. Neu tiep tuc Website CMS end-to-end: can runtime smoke backend Website CMS qua gateway/server test khi co env URL/Mongo hop le.
2. Neu tiep tuc UI/API moi: chon slice tiep theo tu roadmap/current-task va lap acceptance rieng truoc khi code.

## FE-CA-01 - Clinic Admin Services & Staff Catalog mock-first (Done/Verified 2026-05-18)

Goal:
- Them route /services va /staff trong clinic-admin voi UI mock-first cho quan ly dich vu va nhan su phong kham.
- Khong goi backend/API moi, khong sua shared UI/API client/store/package dung chung ngoai shared-types export.

Scope:
- frontend/packages/shared-types/src/catalog.ts (new)
- frontend/packages/shared-types/src/index.ts
- frontend/apps/clinic-admin/src/pages/ServicesPage.vue (new)
- frontend/apps/clinic-admin/src/pages/StaffPage.vue (new)
- frontend/apps/clinic-admin/src/router/index.ts
- frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue
- docs/current-task.frontend.md
- temp/plan.frontend.md

Verify snapshot 2026-05-18:
- git diff --check: PASS (LF/CRLF warnings only).
- cd frontend && npm run typecheck: PASS.
- cd frontend && npm run build: PASS.

Next step:
1. FE-CA-02 Appointments/Booking mock-first: them route /appointments voi UI lich hen mock-first.
2. Hoac owner chon slice khac tu roadmap.
