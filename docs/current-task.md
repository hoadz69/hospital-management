# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-05-19

File nay la dashboard dieu phoi project. Khong ghi plan chi tiet cua mot lane vao day; chi tro sang `docs/current-task.backend.md`, `docs/current-task.frontend.md` va plan lane tuong ung.

## Customer Gateway + Patients API handoff - 2026-05-19

Trang thai: **Local verified + direct Customer guard hardening / runtime smoke pending env**.

Ket qua ngan:
- Backend: API Gateway forward-only cho Customer Service `/api/tenants/{tenantId}/patients/*`, tenant route guard va Clinic Admin role guard.
- BE-CUST-DIRECT-01: Customer Service direct `/patients/*` routes co tenant metadata, tenant context pipeline, route/header tenant mismatch guard va wrong `X-Clinic-Role` guard; local backend build/test PASS 170/170.
- BE-CAT-DIRECT-01: Catalog Service direct `/catalog/*` routes co tenant metadata, tenant context pipeline, route/header tenant mismatch guard va wrong `X-Clinic-Role` guard; backend tests PASS 175/175.
- BE-BOOK-DIRECT-01: Booking Service direct `/appointments/*` routes co tenant metadata, tenant context pipeline, route/header tenant mismatch guard va wrong `X-Clinic-Role` guard; backend tests PASS 180/180.
- Frontend: Clinic Admin `/patients` dung `clinicOperationsClient.listPatients()` voi real/auto mode va mock fallback; UI hien `API-backed`/`Mock fallback`.
- Verify local: `git diff --check` PASS (LF/CRLF warnings only), backend restore/build/test PASS 97/97, frontend typecheck/build PASS, Vite `/patients` mock smoke PASS.
- GitNexus detect-changes ran, risk HIGH do diff full-stack + docs prompt; affected flows chinh quanh gateway/clinic operations.
- Re-verify 2026-05-19: GitNexus analyze PASS/up-to-date; `git diff --check` PASS (LF/CRLF warnings only); backend restore/build/test PASS 97/97; frontend typecheck/build PASS; Vite `/patients` mock smoke HTTP `200` tren port tam `5199`; `gitnexus detect-changes --scope all` PASS risk LOW cho diff docs/prompt hien tai.
- Figma read-only: inspected Clinic Admin Patients List frame `122:81` trong file `1nbJ5XkrlDgQ3BmzpXzhCC`; khong sua Figma vi blocker hien tai la runtime env, UI frame da co source-of-truth.
- Figma update 2026-05-19: them frame `189:2` `V3 - Clinic Admin · Patients API Handoff States - Codex 2026-05-19` trong page V3 hien co. Frame bao phu Patients API-backed list, loading/empty/error states, detail drawer, create/edit modal, PII/audit guard va runtime blocker notes. Khong tao Figma file moi.

Blocker:
- Runtime smoke qua gateway/server test chua chay vi session hien chua co `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` an toan.
- Sau khi nap `deploy.local.ps1`, `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` present nhung `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL`/`VITE_API_BASE_URL`/`VITE_CLINIC_TENANT_ID` van missing; khong suy luan URL/secret.

## Commit Range Review Fix - 2026-05-18

Trang thai: **Local verified / commit pending**.

Ket qua ngan:
- Reviewed range `9406cc25002987a54ac5fba8b7ec7572d110835b..HEAD` vi commit gan day chua chac hoan thanh.
- Backend fix: sua quote sai trong 3 migration Catalog/Booking/Customer; harden API Gateway Catalog/Booking tenant route mismatch + `X-Clinic-Role` guard; them config URL Catalog/Booking; them 5 gateway HTTP/metadata tests.
- Frontend fix: Public Web CTA dieu huong that, hash nav scroll dung section, invalid booking service query khong unlock buoc tiep, bo nested `<a><button>`, them dependency `vue-router` truc tiep.
- Docs/prompt fix: frontend checkpoint khong con ghi sai Domain DNS/SSL pending; Website CMS persistence ghi dung la Mongo/local verified, runtime smoke pending env; `temp/prompt-full-team.md` audit dung range tu commit moc den HEAD.
- Verify local: backend build PASS, backend test PASS 87/87, frontend typecheck PASS, frontend build PASS, public-web route/behavior smoke PASS, `docker compose config` PASS.
- Blocked: migration apply smoke tren PostgreSQL chua chay lai trong session hien tai. Local `docker compose config` PASS nhung khong phai runtime DB smoke; server-test preflight sau khi nap `deploy.local.ps1` co env SSH va key local hop le nhung SSH bi tu choi xac thuc, dong thoi thieu `API_GATEWAY_URL`/service URL de smoke API an toan. GitNexus impact/detect-changes loi query noi bo `Cannot find property id for n`, da fallback source/test review.

## Backend Catalog/Booking/Customer Runtime - 2026-05-18

Trang thai: **DB/runtime smoke PASS qua server test**.

Ket qua ngan:
- Catalog Service + Booking Service + Customer Service smoke containers da chay tren server test.
- Catalog qua API Gateway PASS: create service `201`, list services `200`, create staff `201`.
- Booking qua API Gateway PASS: create appointment `201`, list by date `200`, tenant mismatch `403`, wrong clinic role `403`.
- Customer Service direct smoke PASS sau khi redeploy publish hien tai: create patient `201`, list patients `200`.
- Fix runtime: Dapper write params cho Booking/Customer convert `DateOnly`/`TimeOnly` sang DB-safe `DateTime`/`TimeSpan`.
- Verify local: backend restore PASS, build PASS 0 warning/error, test PASS 91/91, `git diff --check` PASS voi LF/CRLF warnings, GitNexus detect risk medium quanh Booking/Customer flows.

## Frontend Catalog/Booking API Handoff - 2026-05-18

Trang thai: **Done/Verified qua gateway server test**.

Ket qua ngan:
- Clinic Admin `/services` va `/staff` load Catalog API qua gateway, co mock fallback.
- Clinic Admin `/appointments` load Booking API qua gateway va status action goi PATCH booking status, co mock fallback.
- Shared API client moi `createClinicOperationsApiClient` dung `createClinicHttpClient` va `X-Tenant-Id` khop route tenant.
- Real-mode smoke qua SSH tunnel + local CORS proxy: `/services`, `/staff`, `/appointments` render `API-backed`.
- Verify frontend: `git diff --check` PASS voi LF/CRLF warnings; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS.
- FE-CBC-02 2026-05-19: `/services` them form create/update service qua `clinicOperationsClient.createService()` va `updateService()` -> `POST/PUT /api/tenants/{tenantId}/catalog/services`, mock fallback/offline, bo mock services inline trong page. Local verify PASS: clinic-admin typecheck, full frontend typecheck/build, route smoke `/services` HTTP `200` va transform `ServicesPage.vue` HTTP `200` tren port tam `5208`. Squash commits: backend `701cdaa`, frontend `640eeb0`. Real create/update smoke pending env `VITE_API_BASE_URL`/`VITE_CLINIC_TENANT_ID`.

## Backend Domain DNS/SSL API - 2026-05-18

Trang thai: **DB/runtime smoke PASS qua server test**.

Ket qua ngan:
- Owner da go Domain blocker cho scope toi thieu de FE thay mock.
- Domain Service hien van scaffold/stub; backend implement trong Tenant Service vi da co `platform.tenant_domains`.
- API Gateway forward-only cho 3 endpoint, khong truy DB:
  - `GET /api/tenants/{tenantId}/domains`
  - `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry`
  - `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status`
- Response item co `domainId`, `domainName`, `dnsStatus`, `dnsRecords`, `lastCheckedAt`, `retryCount`, `nextRetryAt`, `sslStatus`, `sslIssuer`, `expiresAt`, `message`.
- Persistence implemented bang migration `0003_add_tenant_domain_dns_ssl_state.sql` + Dapper/Npgsql repository trong Tenant Service; migration 0003 da apply tren DB smoke runtime.
- Verify local: `git diff --check` PASS voi LF/CRLF warnings; restore/build/test bang `D:\tools\dotnet\dotnet.exe` PASS 35/35.
- Runtime smoke qua gateway server test PASS sau khi redeploy Tenant Service + API Gateway smoke containers tu publish hien tai:
  - list domains `200`, body `{ items: [...] }` co field DNS/SSL.
  - dns retry `200`, retry count persisted.
  - ssl status `200`.
  - tenant mismatch `403`, wrong role `403`, missing domain `400`.
- Local `docker` khong co trong PATH; server test runtime da dung `deploy.local.ps1` env va khong ghi secret/IP/key vao docs.
- Current re-check 2026-05-18: historical Domain PASS o tren khong bi ha trang thai. BE-WCMS-01 local build/test hien PASS; runtime smoke moi bi chan vi sau khi nap `deploy.local.ps1` van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL` va `CLINICSAAS_WEBSITE_CMS_MONGODB`.

## Backend Website CMS Persistence - 2026-05-18

Trang thai: **DB/runtime smoke PASS qua server test**.

Ket qua ngan:
- WebsiteCmsService da thay handler contract/stub bang `WebsiteCmsHandler` + `IWebsiteCmsRepository`.
- MongoDB persistence implemented cho `website_settings`, `website_sliders`, `website_pages`, `website_publish_history`.
- API Gateway `/api/tenants/{tenantId}/website/*` da forward-only sang WebsiteCmsService, propagate `X-Tenant-Id` va `X-Correlation-Id`.
- Local verify bang `D:\tools\dotnet\dotnet.exe` trong checkpoint truoc: restore PASS, build PASS 0 warning/error, test PASS 41/41.
- Runtime smoke 2026-05-18 qua server test PASS: MongoDB + WebsiteCmsService smoke container, API Gateway forward-only, settings GET/PUT persisted, publish/history, tenant mismatch `403`, wrong clinic role `403`.
- FE-WA-13 real re-smoke PASS: Clinic Admin `/website` real mode qua SSH tunnel + local CORS proxy render `API-backed`, khong render `Mock fallback`.
- Full Team checkpoint 2026-05-18: GitNexus status up-to-date; backend restore/build/test PASS 41/41; frontend typecheck/build PASS; route smoke mock PASS cho clinic-admin `/website`, owner-admin `/clinics`, public-web `/`; Website CMS runtime smoke van BLOCKED do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- BE-WCMS-02 hardening 2026-05-18: TDD fix page key whitespace normalization trong `WebsiteCmsHandler`; backend test PASS 42/42; runtime smoke van pending env.
- BE-WCMS-03 hardening 2026-05-18: TDD validation null `brandColors` trong `UpsertSettingsAsync`; backend test PASS 43/43; runtime smoke van pending env.
- BE-WCMS-04 hardening 2026-05-18: TDD validation null `contactInfo` trong `UpsertSettingsAsync`; backend test PASS 44/44; runtime smoke van pending env.
- BE-WCMS-05 hardening 2026-05-18: TDD validation null `seoMeta` trong `UpsertSettingsAsync`; backend test PASS 45/45; runtime smoke van pending env.
- BE-WCMS-06 hardening 2026-05-18: TDD validation null `sections` trong `UpsertPageAsync`; backend test PASS 46/46; runtime smoke van pending env.
- BE-WCMS-07 hardening 2026-05-18: TDD validation negative `order` trong `UpsertSliderAsync`; backend test PASS 47/47; runtime smoke van pending env.
- BE-WCMS-08 hardening 2026-05-18: Website CMS gateway client route coverage cho sliders/pages/publish-history; backend test PASS 50/50; runtime smoke van pending env.
- BE-WCMS-09 hardening 2026-05-18: TDD validation null request/body cho settings/slider/page trong `WebsiteCmsHandler`; backend test PASS 53/53; runtime smoke van pending env.
- BE-WCMS-10 hardening 2026-05-18: API Gateway Website CMS route metadata + HTTP-layer tenant guard tests; target PASS 4/4, backend test PASS 57/57; runtime smoke van pending env.
- BE-WCMS-11 hardening 2026-05-18: WebsiteCmsService route metadata + HTTP-layer tenant guard tests; target PASS 4/4, backend test PASS 61/61; runtime smoke van pending env.
- BE-WCMS-12 hardening 2026-05-18: API Gateway Website CMS `X-Clinic-Role` sai tra `403` va khong forward; target PASS 5/5, backend test PASS 62/62; runtime smoke van pending env.
- BE-WCMS-13 hardening 2026-05-19: API Gateway Website CMS non-settings HTTP forward coverage cho sliders/pages/publish/publish-history; RED fake client `NotSupportedException`, GREEN target PASS 9/9, endpoint tests PASS 14/14, backend test PASS 106/106; squashed into `701cdaa`; runtime smoke khong chay trong slice test-only.
- BE-WCMS-14 hardening 2026-05-19: API Gateway Website CMS non-settings guard parity cho missing tenant, tenant mismatch va wrong clinic role; target PASS 36/36, backend build/test PASS 138/138; squashed into `701cdaa`; runtime smoke pending env.
- BE-WCMS-15 hardening 2026-05-19: WebsiteCmsService direct non-settings role guard parity; RED wrong role forward vao handler, GREEN target PASS 27/27, endpoint metadata PASS 31/31, backend build/test PASS 165/165; squashed into `701cdaa`; runtime smoke pending env.

Chi tiet lane: `docs/current-task.backend.md`, `temp/plan.backend.md`.

## Backend Owner Plan Persistence PASS - 2026-05-13

Trang thai: **PASS DB that**. Backend/DevOps da thay owner-plan contract stub bang PostgreSQL persistence trong Tenant Service va API Gateway forward-only.

Ket qua ngan:
- FE inventory: FE real client hien goi Tenant APIs va Owner Plan APIs.
- DB/migration: apply `0002_add_owner_plan_module_persistence.sql` tren server test; seed 3 plans, 12 modules, 36 entitlement rows; backfill 7 tenant assignments; audit table san sang.
- Runtime: publish lai Tenant Service va API Gateway len runtime smoke, PostgreSQL container van khong publish public port.
- API smoke qua gateway that: plans/modules/assignments 200; bulk-change 200 `accepted-db`; re-GET thay plan persisted khop DB; audit row tang 1.
- Negative: ClinicAdmin 403, invalid payload 400, missing assignment 404.

## Workstream Dang Chay Song Song

| Workstream | Task file | Plan file | Trang thai ngan | Buoc tiep theo |
|---|---|---|---|---|
| Backend/DevOps | `docs/current-task.backend.md` | `temp/plan.backend.md` | Tenant APIs DB that; Owner Plan APIs DB that; Domain DNS/SSL DB/runtime smoke PASS; BE-WCMS-01 DB/runtime smoke PASS; BE-WCMS-14/15 route guard hardening Done; BE-CAT-UPD-01 Catalog update local verified + HTTP validation hardening; Customer Gateway local verified | Smoke Website CMS/Customer/Catalog runtime khi co URL env an toan; Mongo integration can Docker daemon |
| Frontend | `docs/current-task.frontend.md` | `temp/plan.frontend.md` | FE-CA-01~05 Clinic Admin full modules mock-first Done; FE-CBC-01 Catalog/Booking real API handoff Done; FE-CBC-02 service create/update local verified; FE-PAT-01 Patients real API handoff local verified | Smoke `/patients` real mode sau khi Customer Gateway runtime PASS, hoac smoke `/services` create/update real mode khi env du |
| DevOps | `temp/plan.devops.md` | `temp/plan.devops.md` | Server test/dev smoke la runtime chinh cho backend/DB/API smoke khi local Docker offline | Dung `deploy.local.ps1`/env local, khong ghi secret/IP/key vao repo/docs |
| Database | `docs/current-task.backend.md` | `temp/plan.backend.md` | Tenant Service PostgreSQL 0001 + owner-plan 0002 da apply server test; domain 0003 da apply server test | Migration tiep theo phai idempotent, SQL-first, Dapper/Npgsql, khong EF migrations |

## Server Test Runtime Rule

- Runtime chinh cho backend/DB/API smoke la server test/dev smoke do owner cung cap qua `DEPLOY_HOST`, `DEPLOY_USER`, `SSH_KEY_PATH` trong shell/session hoac `deploy.local.ps1` da ignore.
- Neu local Windows thieu Docker/.NET hoac Docker daemon khong chay, khong coi do la blocker backend; chuyen sang SSH/SCP va chay PostgreSQL, Tenant Service, API Gateway, API smoke tren server test.
- FE real API smoke tro Vite proxy toi API Gateway that tren server test hoac qua SSH tunnel.
- Stub chi dung fallback cuoi cung cho contract path; khong dung de danh dau E2E Done khi server test chay duoc API that.
- Khong ghi private key, token, secret, IP server that hoac connection string that vao repo/docs/log.

## Guardrail Chung

- Khong sua source code neu task chi la docs/task management.
- Khong sua Figma neu owner khong yeu cau.
- Khong commit/stage/push neu owner chua yeu cau ro.
- Khong stage/commit screenshot/log/generated artifacts.
- Dashboard chi ghi tong quan; chi tiet active nam trong lane files.
