# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-05-18

File nay la dashboard dieu phoi project. Khong ghi plan chi tiet cua mot lane vao day; chi tro sang `docs/current-task.backend.md`, `docs/current-task.frontend.md` va plan lane tuong ung.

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

Trang thai: **Implementation Done / local verified, runtime smoke pending env**.

Ket qua ngan:
- WebsiteCmsService da thay handler contract/stub bang `WebsiteCmsHandler` + `IWebsiteCmsRepository`.
- MongoDB persistence implemented cho `website_settings`, `website_sliders`, `website_pages`, `website_publish_history`.
- API Gateway `/api/tenants/{tenantId}/website/*` da forward-only sang WebsiteCmsService, propagate `X-Tenant-Id` va `X-Correlation-Id`.
- Local verify bang `D:\tools\dotnet\dotnet.exe`: restore PASS, build PASS 0 warning/error, test PASS 41/41.
- Docker compose config blocked local vi `docker` khong co trong PATH; runtime smoke Website CMS can gateway/service URL va Mongo env hop le.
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
| Backend/DevOps | `docs/current-task.backend.md` | `temp/plan.backend.md` | Tenant APIs DB that; Owner Plan APIs DB that; Domain DNS/SSL DB/runtime smoke PASS lich su qua server test; BE-WCMS-01 local verified PASS, BE-WCMS-12 endpoint/gateway route hardening PASS, runtime smoke pending env | Runtime smoke Website CMS qua server test khi co `API_GATEWAY_URL`/`WEBSITE_CMS_URL`/Mongo env hop le; sau do FE-WA-13 co the smoke E2E that |
| Frontend | `docs/current-task.frontend.md` | `temp/plan.frontend.md` | FE-B1 Domain DNS/SSL real API handoff Done/Verified; FE-WA-10 API context hardening Done/Verified; FE-WA-11 TenantDetailDrawer Domain DNS/SSL real state Done/Verified; FE-WA-12 ClinicDetail lifecycle confirm real Tenant API handoff Done/Verified; FE-WA-13 Clinic Admin Website Settings API handoff Done/Verified mock smoke | FE-WA-13 real E2E smoke can chay sau khi BE-WCMS-01 runtime smoke PASS va co `VITE_API_BASE_URL`/`VITE_CLINIC_TENANT_ID` GUID hop le |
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
