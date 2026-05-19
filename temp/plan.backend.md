# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-19

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**BE-DOM-DNS-01 deterministic DNS retry clock**: Done/Verified local 2026-05-19.

Done summary:
- RED/GREEN added a configurable `TimeProvider` overload to `TenantDomainOperationsHandler`.
- `RetryDnsAsync` now writes retry timestamps from the configured clock instead of direct `DateTimeOffset.UtcNow`, making audit/test behavior deterministic.
- Targeted handler tests PASS 12/12, TenantService.Tests PASS 29/29, backend restore/build/test PASS 197/197.
- No DNS provider lookup, ACME/SSL issuance, queue/background worker, or runtime smoke was added in this slice.

Next active goal:
- Define the next backend/DevOps slice for DNS verification retry and SSL automation on top of the persisted Tenant Service domain registry.
- Keep Tenant Service as owner of `platform.tenant_domains`; Domain Service/API Gateway stay API-forwarding/contract boundaries, not direct DB readers.
- Move from manual placeholder DNS/SSL state toward a safe automation design that can be implemented in small testable slices.

Why this slice:
- Public resolver persistence and Domain Service management persistence are Done/Verified.
- Dashboard blocker chinh con lai la DNS/SSL automation chua lam.
- DNS/SSL has provider, retry, background work, and security blast radius, so this turn opens a plan gate before runtime code.

Proposed first implementation slice after approval:
- Add an application-owned DNS verification command path that records retry state for a tenant domain without calling a real external provider yet.
- Use an interface/port for DNS provider lookup so production provider integration can come later without changing handler contracts.
- Preserve existing `verify`, `verify-status`, `ssl-status`, and `publish` API behavior; no public resolver contract change unless tests prove a mismatch.

Likely files/areas:
- `backend/services/domain-service/src/DomainService.Application/Domains/**`
- `backend/services/domain-service/src/DomainService.Api/Endpoints/DomainEndpoints.cs`
- `backend/services/domain-service/src/DomainService.Infrastructure/**`
- `backend/services/domain-service/tests/DomainService.Tests/**`
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantDomainOperationsRepository.cs`
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- `backend/shared/contracts/Domains/DomainContracts.cs` only if existing DTOs cannot express retry/SSL state
- Runtime docs/scripts only if a required env/port changes

Out of scope until a later slice:
- Real DNS provider credentials, public IP/host, ACME account setup, certificate private key storage, production edge/nginx changes, Cloudflare integration, queue/Kafka rollout, and destructive schema rewrites.
- No secrets, real provider token, IP, connection string, private key, or real customer domain in repo/docs/logs.
- No frontend UI changes in this first backend planning gate.

Implementation rules:
- Run GitNexus impact before editing each runtime symbol.
- Use TDD for handler/client/repository behavior before production code.
- Do not use fire-and-forget work in request handlers; background/retry work must be explicit via hosted service/queue design if introduced.
- Tenant-owned routes keep tenant context and route/header mismatch guards.
- Provider integration must be behind an Application-owned port; external responses must be null-checked and mapped to structured domain errors.
- Persist retry/verification state transactionally when multiple DB operations are required.

Acceptance criteria for first code slice:
- DNS verify request records deterministic verification/retry state for the requested tenant domain.
- Verify-status and ssl-status return persisted state, including retry count/status message/last checked timestamp when available.
- Missing tenant, tenant mismatch, wrong role, unknown domain, duplicate/conflict, and upstream/provider unavailable paths are covered by tests or smoke.
- Existing public resolver and domain management tests remain green.
- Runtime smoke, when env is available, proves list/register/verify/status through API Gateway plus guard negatives without using real secrets.

Implementation checklist after approval:
1. Refresh GitNexus and run impact before each runtime edit:
   - `gitnexus status`; if stale, run `npx gitnexus analyze`.
   - `gitnexus impact TenantDomainOperationsHandler --direction upstream`.
   - `gitnexus impact ITenantDomainOperationsRepository --direction upstream`.
   - `gitnexus impact DapperTenantDomainOperationsRepository --direction upstream`.
   - `gitnexus impact DomainContractStubHandler --direction upstream` if Domain Service behavior changes.
2. TDD RED for Tenant Service application behavior:
   - Modify `backend/services/tenant-service/tests/TenantService.Tests/TenantDomainOperationsHandlerTests.cs`.
   - Add/adjust tests around `RetryDnsAsync_ExistingDomain_ReturnsUpdatedState` so fake repository proves `LastCheckedAt`, `NextRetryAt`, `RetryCount`, `DnsStatus`, and record message are deterministic.
   - Add a negative test for empty `domainId` returning `domains.validation` and no repository update.
   - Run: `dotnet test backend/services/tenant-service/tests/TenantService.Tests/TenantService.Tests.csproj --no-restore --filter TenantDomainOperationsHandlerTests`.
   - Expected before code if current behavior is insufficient: FAIL on the new assertion/test.
3. Minimal Tenant Service implementation:
   - Modify `backend/services/tenant-service/src/TenantService.Application/Domains/TenantDomainOperationsHandler.cs`.
   - Keep `RetryDelay = TimeSpan.FromMinutes(2)` unless owner changes retry tolerance.
   - Do not add background worker or provider call in this slice.
   - Preserve validation through `ValidateTenantAndDomainId`.
4. Repository persistence test/shape check:
   - Modify or add tests under `backend/services/tenant-service/tests/TenantService.Tests/`.
   - Cover SQL shape for `DapperTenantDomainOperationsRepository.RetryDnsAsync`: updates `retry_count`, `last_checked_at_utc`, `next_retry_at_utc`, `dns_status`, `status_message`, and `dns_records` without exposing secrets.
   - If a SQL-shape test is easier than DB integration in local Windows, keep it narrow and deterministic.
5. Minimal repository implementation:
   - Modify `backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantDomainOperationsRepository.cs`.
   - Keep SQL parameterized through Dapper `CommandDefinition`.
   - Return `DomainDnsSslStateResponse` through existing `ToResponse`.
   - Keep query tenant-scoped with `where d.tenant_id = @TenantId and d.id = @DomainId`.
6. Domain Service contract pass-through check:
   - Modify `backend/services/domain-service/tests/DomainService.Tests/DomainContractStubHandlerTests.cs` only if the response/status contract changes.
   - Expected behavior: `DomainContractStubHandler.VerifyDomainAsync` continues to validate tenant scope and delegates to `ITenantDomainManagementClient.VerifyDomainAsync`.
   - No API Gateway direct DB access.
7. Targeted verification:
   - `C:\Program Files\dotnet\dotnet.exe test backend/services/tenant-service/tests/TenantService.Tests/TenantService.Tests.csproj --no-restore`.
   - `C:\Program Files\dotnet\dotnet.exe test backend/services/domain-service/tests/DomainService.Tests/DomainService.Tests.csproj --no-restore`.
   - Add ApiGateway targeted test only if route/client contract changes.
8. Full verification before commit:
   - `git diff --check`.
   - `C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln`.
   - `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`.
   - `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`.
   - `gitnexus detect-changes --scope all`.
9. Commit split after code:
   - Commit 1 backend tests/application/repository only: `feat(backend): persist dns retry state`.
   - Commit 2 docs handoff only if verification/runtime smoke updates current task files.

Verify plan:
```txt
git diff --check
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Local tool caveat:
- On the latest Windows verify, `D:\tools\dotnet\dotnet.exe` was absent; use `C:\Program Files\dotnet\dotnet.exe` on this machine unless `D:\tools` is restored.

Next decision:
- Choose next DNS/SSL slice: provider port + repository SQL-shape hardening, or server-test runtime smoke for the deterministic retry path.

Latest completed slice:
**BE-DOM-MGMT-PERSIST-01 Domain Service tenant management persistence bridge**: Done/Verified 2026-05-19.

Goal:
- Replace the remaining tenant-scoped Domain Service management stubs with persisted Tenant Service domain registry calls.
- Keep API Gateway forward-only and keep Tenant Service as owner of `platform.tenant_domains`.
- Preserve the public resolver path that was completed in BE-DOM-PERSIST-01.

Why this slice:
- Public resolver persistence is Done/Verified, but tenant-scoped Domain Service routes still return Wave A stub data for list/register/verify/status/publish.
- Phase 5 needs domain management to read/write persisted records before DNS/SSL automation can be meaningful.
- This is narrower than DNS/SSL automation: it only bridges existing Domain Service contract routes to persisted Tenant Service operations.

Scope:
- Domain Service Application/API/Infrastructure domain contract flow:
  - `backend/services/domain-service/src/DomainService.Application/Domains/**`
  - `backend/services/domain-service/src/DomainService.Api/Endpoints/DomainEndpoints.cs`
  - `backend/services/domain-service/src/DomainService.Infrastructure/**`
- Tenant Service domain operations contract/repository only if required to support Domain Service management calls:
  - `backend/services/tenant-service/src/TenantService.Api/Endpoints/TenantDomainOperationsEndpoints.cs`
  - `backend/services/tenant-service/src/TenantService.Application/Domains/**`
  - `backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantDomainOperationsRepository.cs`
- Shared domain contracts only if existing DTOs cannot express persisted list/register/verify/status/publish behavior:
  - `backend/shared/contracts/Domains/DomainContracts.cs`
- Tests:
  - `backend/services/domain-service/tests/DomainService.Tests/**`
  - `backend/services/tenant-service/tests/TenantService.Tests/**`
- Docs handoff:
  - `docs/current-task.md`
  - `docs/current-task.backend.md`
  - `temp/plan.backend.md`

Out of scope:
- No DNS provider integration, ACME/SSL issuance, queue/background worker, Redis cache, or public edge routing changes.
- No destructive schema change, no dropping/truncating data, and no direct DB access from API Gateway.
- No frontend UI changes unless a compile-time contract break requires a tiny follow-up plan.
- No commit/stage/push.

Known impact before code:
- `gitnexus status` PASS/up-to-date on 2026-05-19.
- `gitnexus impact DomainContractStubHandler --direction upstream` risk LOW, direct callers 0, affected processes 0.
- Additional impact checks are still required before editing each concrete runtime symbol, especially `MapDomainEndpoints`, `TenantDomainOperationsHandler`, `ITenantDomainOperationsRepository`, and `DapperTenantDomainOperationsRepository`.

Progress:
- TDD RED/GREEN local 2026-05-19: added `DomainDnsSslStateResponse.IsPrimary` and carried persisted `d.is_primary` through Tenant Service repository/API mapping so Domain Service management list/get do not lose primary state.
- TDD RED/GREEN local 2026-05-19: Domain Service HTTP client now maps Tenant Service duplicate-domain `409` to `domains.conflict` instead of upstream unavailable.
- Full backend local verify PASS 194/194. API Gateway Domain endpoints also fixed `[FromServices]` binding for `IDomainServiceClient` after full test exposed Minimal API body inference.
- Server-test runtime smoke Done 2026-05-19 after Tenant Service/API Gateway redeploy.
- Runtime smoke exposed and fixed two integration gaps: Tenant create default-domain insert now includes DNS/SSL required columns from migration `0003`, and API Gateway Domain client now forwards tenant context + ClinicAdmin role into Domain Service.

Implementation rules:
- Use TDD: add/adjust failing tests for Domain Service management behavior before production code.
- Domain Service must call Tenant Service through Application-owned HTTP/client ports; do not inject Tenant Service repository or read its DB directly.
- Tenant-owned routes must require tenant context and reject route/header mismatch.
- Owner Super Admin remains explicit for Tenant Service internal/operations routes; Domain Service Clinic Admin-facing contract must not create cross-tenant access.
- Register/list/get/verify/status/publish must return structured errors: validation 400, conflict 409, not found 404, tenant mismatch/forbidden 403, upstream unavailable 503.
- Keep the public resolver endpoint platform-scope and unchanged unless tests prove a contract mismatch.

Acceptance criteria:
- Domain Service list/get no longer returns generated `11111111-...` stub data; it returns persisted domain records from Tenant Service for the requested tenant.
- Domain Service register creates or forwards creation into the persisted domain registry and maps duplicate domain to `409`.
- Domain Service verify/status/publish reflect persisted DNS/SSL/domain state or an explicit persisted placeholder state, not generated dummy values.
- Negative tests cover missing/invalid domain input, empty tenant/domain ids where applicable, tenant mismatch, not found, conflict, forbidden, and upstream unavailable.
- Existing public resolver tests remain green and prove the resolver still reaches persisted Tenant Service lookup.
- Runtime smoke, if env is available, verifies list/register/read-back/status through API Gateway or Domain Service route plus tenant mismatch/role guard negatives.

Verify plan:
```txt
git diff --check
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
```

Runtime smoke plan after implementation:
```txt
. .\deploy.local.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/preflight.ps1 -SkipPorts
Enable gateway/domain-service/tenant-service ports.
GET /api/tenants/{tenantId}/domains => 200 persisted list
POST /api/tenants/{tenantId}/domains => 201 persisted create/read-back
GET /api/tenants/{tenantId}/domains/{domainId} => 200 persisted record
POST /api/tenants/{tenantId}/domains/{domainId}/verify => 200 or accepted persisted verify state
GET /api/tenants/{tenantId}/domains/{domainId}/verify-status => 200 persisted state
GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status => 200 persisted state
POST /api/tenants/{tenantId}/publish => 200 persisted primary domain status
Negative guards: missing tenant/header expected 4xx, tenant mismatch 403, wrong role 403.
```

Next decision:
- Choose next backend slice: DNS/SSL automation planning, public website hardening, or another roadmap item owner prioritizes.

BE-DOM-MGMT-PERSIST-01 verify snapshot:
```txt
GitNexus impact DapperTenantRepository LOW, DomainServiceClient LOW.
RED/GREEN: DapperTenantRepositorySqlShapeTests failed before default-domain insert included dns_status/dns_records/last_checked_at_utc/retry_count/ssl_status/status_message, then PASS.
RED/GREEN: DomainServiceClientTests failed before tenant/ClinicAdmin headers were forwarded, then PASS.
TenantService.Tests PASS 28/28; ApiGateway.Tests PASS 67/67.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 196/196.
TenantService.Api and ApiGateway.Api published/redeployed to server-test.
Gateway smoke through explicit 5518 -> server-test gateway tunnel PASS: health 200, tenant create 201, domain list/register/get/list/verify/verify-status/ssl-status/publish 200/201, registered read-back/list/publish/isPrimary flags true, missing tenant 400, tenant mismatch 403, wrong role 403, duplicate domain 409.
Smoke inserted temporary dev tenants/domains; tenant/domain ids are intentionally not logged.
```

Latest completed slice:
- **BE-DOM-PERSIST-01 Public domain resolver persistence bridge**: Done/Verified 2026-05-19.
- Tenant Service owns persisted lookup on `platform.tenant_domains.normalized_domain_name`; Domain Service calls Tenant Service through `ITenantDomainResolverClient`; API Gateway remains forward-only on `GET /api/public/tenants/resolve?domain=...`.
- Public-ready rule for this MVP: tenant status `Active` and either domain status `Active` or DNS status `verified`; suspended/unpublished domain returns `403`.
- Added `CLINICSAAS_TENANT_SERVICE_BASE_URL` to runtime preflight/bootstrap; gitignored `deploy.local.ps1` was updated by bootstrap.
- Server-test Tenant Service and Domain Service were published/redeployed; smoke fixture was temporary fake data and cleaned after verification.

BE-DOM-PERSIST-01 verify snapshot:
```txt
GitNexus impact LOW for TenantDomainOperationsHandler, ITenantDomainOperationsRepository, DapperTenantDomainOperationsRepository, MapTenantDomainOperationsEndpoints, DomainContractStubHandler, MapDomainEndpoints.
TDD RED: missing PublicDomainResolution and ITenantDomainResolverClient; DNS-verified public domain case failed before record carried DnsStatus.
Targeted tests PASS: Tenant Domain Operations 10/10, DomainContractStubHandler 5/5 then full-suite 6/6, ApiGateway PublicTenantResolver 2/2.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 190/190.
preflight.ps1 -SkipPorts PASS for deploy/service/Mongo env including CLINICSAAS_TENANT_SERVICE_BASE_URL PRESENT; SSH PASS; VITE_CLINIC_TENANT_ID PLACEHOLDER.
bootstrap-databases.ps1 -Target All PASS; Mongo/Postgres containers Up; deploy.local.ps1 gitignored updated.
Server-test Tenant Service and Domain Service health PASS after redeploy.
Gateway resolver smoke PASS with temporary safe fixture: persisted DNS-verified domain 200 with tenant match, missing query 400, unknown domain 404, suspended domain 403; fixture cleaned.
gitnexus detect-changes --scope all PASS but risk CRITICAL because full dirty worktree spans 37 files/92 symbols across prior backend/frontend/docs changes plus this slice.
Local publish artifacts and temporary smoke scripts removed; remote /tmp publish zips removed.
```

Latest completed slice:
- **BE-DOM-ROLLOUT-01 Domain Service server-test deploy/preflight wiring**: Done/Verified 2026-05-19.
- Added `DOMAIN_SERVICE_URL` to `scripts/runtime/preflight.ps1` required env list and Domain Service port `5020` to preflight port checks.
- Added `DOMAIN_SERVICE_URL` update to `scripts/runtime/bootstrap-databases.ps1` so gitignored `deploy.local.ps1` can carry resolver runtime config.
- Updated server bootstrap/session/playbook docs with Domain Service env/port.
- Published current DomainService.Api and ApiGateway.Api, uploaded to server-test, backed up runtime dirs, recreated Domain Service smoke container with network alias `domain-service`, and recreated API Gateway smoke container with `DOMAIN_SERVICE_URL`.
- Resolver path remains contract stub only; real domain registry persistence remains future work.

BE-DOM-ROLLOUT-01 verify snapshot:
```txt
GitNexus status up-to-date; impact preflight UNKNOWN/not indexed, script/doc-only fallback.
bootstrap-databases.ps1 -Target All PASS; Mongo/Postgres containers Up; deploy.local.ps1 gitignored updated.
preflight.ps1 -SkipPorts PASS for deploy/service/Mongo env including DOMAIN_SERVICE_URL PRESENT; SSH PASS; VITE_CLINIC_TENANT_ID PLACEHOLDER.
dotnet publish DomainService.Api PASS; dotnet publish ApiGateway.Api PASS.
Server-test Domain Service and API Gateway health PASS 200/200 after redeploy.
Gateway resolver smoke PASS: happy 200 tenant match, missing domain 400, unknown domain 404.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 185/185.
gitnexus detect-changes --scope all PASS but risk HIGH because full dirty worktree includes previous FE/backend/docs runtime changes.
Local publish artifacts under temp/codex-publish removed; remote /tmp publish zips removed.
```

- **BE-DOM-RESOLVE-01 Public Domain Resolver contract/runtime path**: Done/Verified 2026-05-19.
- Added shared `ResolveDomainResponse`, Domain Service public resolver stub, API Gateway public resolver forwarding route, Domain Service typed gateway client, and RED/GREEN tests.
- Contract path: `GET /api/public/tenants/resolve?domain={domainOrHost}`. Current stub resolves safe full-GUID subdomains like `{tenantId:N}.clinicos.local`; persistence/domain registry remains out of scope.

BE-DOM-RESOLVE-01 verify snapshot:
```txt
GitNexus status up-to-date.
Impact DomainContractStubHandler LOW; MapDomainEndpoints LOW; MapPhase4ContractEndpoints LOW; ITenantServiceClient LOW.
RED confirmed: DomainContractStubHandler.ResolveDomain missing; ApiGateway.Application.Domains.IDomainServiceClient missing.
Targeted GREEN: DomainService ResolveDomain tests PASS 3/3; ApiGateway PublicTenantResolver tests PASS 2/2.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 185/185.
deploy.local.ps1 preflight -SkipPorts: deploy/service/Mongo env PRESENT, SSH PASS, VITE_CLINIC_TENANT_ID PLACEHOLDER.
Local runtime smoke with temporary ports 5518/5520 PASS: happy 200 tenant match, missing domain 400, unknown domain 404; temp processes stopped.
GitNexus detect-changes --scope all PASS but risk HIGH because dirty worktree includes prior FE-PUB/docs changes plus backend resolver runtime symbols.
```

Completed plan details kept for handoff:

Goal:
- Mo mot slice hep cho Phase 5 Public Website Dynamic: public website co duong resolve tenant theo domain/subdomain truoc khi FE bo phu thuoc vao `VITE_PUBLIC_TENANT_ID`.
- Slice nay chi chot contract + gateway/domain-service runtime path; chua lam persistence PostgreSQL/Redis va chua automation SSL/DNS.

Why this slice:
- FE-PUB-01/02 da wire Website CMS, Catalog/Staff va Booking API bang tenant GUID env.
- Roadmap Phase 5 con gap lon nhat la tenant resolution theo domain/subdomain.
- Lam backend resolver truoc giup FE-PUB-03 co contract that de dung thay vi tiep tuc hardcode tenant env trong public site.

Scope:
- Backend contract/API: `backend/shared/contracts/Domains/**`, `backend/services/domain-service/**`, `backend/services/api-gateway/**`.
- Tests: `backend/services/domain-service/tests/**`, `backend/services/api-gateway/tests/**`.
- Docs handoff: `docs/current-task.md`, `docs/current-task.backend.md`, `docs/current-task.frontend.md`, `temp/plan.backend.md`, `temp/plan.frontend.md`.

Out of scope:
- Khong tao DB schema/migration moi trong slice nay.
- Khong hardcode domain/tenant that, secret, IP server, connection string.
- Khong sua public-web UI cho den khi BE resolver contract pass.
- Khong SSL provisioning, DNS retry automation, Cloudflare Worker/nginx edge config.
- Khong commit/stage/push.

Proposed contract:
```txt
GET /api/public/tenants/resolve?domain={domainOrHost}

200: { tenantId, domainName, normalizedDomainName, status, isPrimary }
400: domain query missing/invalid
404: domain unknown/not published
403: tenant/domain suspended or not public
```

Implementation rules:
- Tenant-owned data van phai fail ro rang neu context invalid; public resolver la platform/public lookup nen khong duoc fallback sang hardcoded tenant.
- Neu dung stub tam thoi, stub chi duoc map domain co format an toan/duoc derive tu request va phai ghi ro la contract stub trong response/test docs.
- API Gateway forward-only khi goi Domain Service; khong doc DB truc tiep trong gateway.
- Truoc khi sua symbol runtime, chay GitNexus impact cho symbol lien quan va report risk ngan.
- Neu chon persistence o buoc sau, phai doc `rules/database-rules.md` va them migration/index idempotent.

Acceptance criteria:
- Domain Service co test RED/GREEN cho valid domain resolve, missing/invalid domain, unknown domain, suspended/unpublished guard neu contract chon cover.
- API Gateway co route metadata/forwarding test cho public resolver path va khong yeu cau `X-Tenant-Id`.
- Runtime smoke qua gateway neu env san sang: resolve domain hop le tra `200`, missing domain tra `400`, unknown tra `404`; report khong ghi host/IP/secret.
- Active docs noi ro FE-PUB-03 chi duoc bat dau sau khi BE-DOM-RESOLVE-01 pass hoac owner chap nhan stub fallback.

Verify plan:
```txt
git diff --check
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
```

Runtime smoke plan neu code duoc implement:
```txt
. .\deploy.local.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/preflight.ps1 -SkipPorts
Enable gateway/domain-service tunnel or local services.
GET /api/public/tenants/resolve?domain=<safe-test-domain> => 200
GET /api/public/tenants/resolve => 400
GET /api/public/tenants/resolve?domain=unknown.invalid => 404
```

- **BE-WCMS-RUNTIME-02 Website CMS write/guard re-smoke**: Done/Verified 2026-05-19.
- Gateway Website CMS runtime was verified through server test: settings PUT `200`, settings GET read-back `200`, publish `200`, publish-history `200`, missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- No backend source changes were needed; this slice only verified runtime/API behavior and updated handoff docs.
- **BE-CUS-RUNTIME-02 Customer patients gateway smoke**: Done/Verified 2026-05-19.
- Gateway Customer patients runtime was verified through server test: create patient `201`, get `200`, list read-back `200`, missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- No backend source changes were needed; this slice only verified runtime/API behavior and updated handoff docs.
- **BE-CAT-STAFF-RUNTIME-01 Catalog staff gateway smoke**: Done/Verified 2026-05-19.
- Gateway Catalog staff runtime was verified through server test: create staff `201`, get `200`, list read-back `200`, missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- No backend source changes were needed; this slice only verified runtime/API behavior and updated handoff docs.
- **BE-BKG-RUNTIME-02 Booking gateway guard smoke**: Done/Verified 2026-05-19.
- Gateway Booking runtime was verified through server test: create appointment `201`, get `200`, list read-back `200`, missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- No backend source changes were needed; this slice only verified runtime/API behavior and updated handoff docs.
- BE-CAT-SVC-RUNTIME-01 Done/Verified 2026-05-19.
- FE services/patients follow-up smoke Done after enabling all BE ports from `deploy.local.ps1`.

BE-WCMS-RUNTIME-02 summary:
- Loaded `deploy.local.ps1`, verified SSH, and enabled local tunnels for gateway/services.
- Used local gateway `5018` mapped to server gateway runtime, with service ports 5006/5010/5030/5031/5032 ready.
- Verified Website CMS settings write/read-back plus publish/history through API Gateway.
- Verified tenant/role guard negatives: missing tenant/header `400`, route/header tenant mismatch `403`, wrong `X-Clinic-Role` `403`.
- Smoke data IDs are intentionally not written to docs.

BE-WCMS-RUNTIME-02 verify snapshot:
```txt
deploy.local.ps1 loaded; SSH PASS; local listeners PASS on 5018/5006/5010/5030/5031/5032.
Gateway Website CMS smoke PASS: settings PUT 200, settings GET read-back 200, publish 200, publish-history 200.
Negative guards PASS: missing tenant 400, tenant mismatch 403, wrong role 403.
```

BE-CUS-RUNTIME-02 summary:
- Loaded `deploy.local.ps1`, verified SSH, and enabled local tunnels for gateway/services.
- Used local gateway `5018` mapped to server gateway runtime, with service ports 5006/5010/5030/5031/5032 ready.
- Verified Customer patients create/get/list read-back through API Gateway.
- Verified tenant/role guard negatives: missing tenant/header `400`, route/header tenant mismatch `403`, wrong `X-Clinic-Role` `403`.
- Smoke data IDs are intentionally not written to docs.

BE-CUS-RUNTIME-02 verify snapshot:
```txt
deploy.local.ps1 loaded; SSH PASS; local listeners PASS on 5018/5006/5010/5030/5031/5032.
Gateway Customer patients smoke PASS: create 201, get 200, list read-back 200.
Negative guards PASS: missing tenant 400, tenant mismatch 403, wrong role 403.
```

BE-CAT-STAFF-RUNTIME-01 summary:
- Loaded `deploy.local.ps1`, verified SSH, and enabled local tunnels for gateway/services.
- Used local gateway `5018` mapped to server gateway runtime, with service ports 5006/5010/5030/5031/5032 ready.
- Verified Catalog staff create/get/list read-back through API Gateway.
- Verified tenant/role guard negatives: missing tenant/header `400`, route/header tenant mismatch `403`, wrong `X-Clinic-Role` `403`.
- Smoke data IDs are intentionally not written to docs.

BE-CAT-STAFF-RUNTIME-01 verify snapshot:
```txt
deploy.local.ps1 loaded; SSH PASS; local listeners PASS on 5018/5006/5010/5030/5031/5032.
Gateway Catalog staff smoke PASS: create 201, get 200, list read-back 200.
Negative guards PASS: missing tenant 400, tenant mismatch 403, wrong role 403.
```

BE-BKG-RUNTIME-02 summary:
- Loaded `deploy.local.ps1`, verified SSH, and enabled local tunnels for gateway/services.
- Used local gateway `5018` mapped to server gateway runtime, with service ports 5006/5010/5030/5031/5032 ready.
- Seeded one dev catalog service/staff in a generated smoke tenant, then verified Booking appointment create/get/list read-back through API Gateway.
- Verified tenant/role guard negatives: missing tenant/header `400`, route/header tenant mismatch `403`, wrong `X-Clinic-Role` `403`.
- Smoke data IDs are intentionally not written to docs.

BE-BKG-RUNTIME-02 verify snapshot:
```txt
deploy.local.ps1 loaded; SSH PASS; local listeners PASS on 5018/5006/5010/5030/5031/5032.
Gateway Booking smoke PASS: create 201, get 200, list read-back 200.
Negative guards PASS: missing tenant 400, tenant mismatch 403, wrong role 403.
```

Goal:
- Verify Catalog services create/update qua API Gateway server test sau khi FE-CBC-02 local handoff da xong.
- Neu Catalog runtime thieu `PUT`, redeploy Catalog Service publish current code giu connection string env.
- Verify list/create/update/get/list read-back va tenant/role negative guards.
- Khong ghi tenant id, host/IP, password hay connection string that vao docs/log.

Scope:
- Runtime/server test API Gateway + CatalogService + PostgreSQL qua SSH.
- Docs handoff: `docs/current-task.md`, `docs/current-task.backend.md`, `temp/plan.backend.md`.

Verify snapshot:
```txt
preflight.ps1: deploy.local.ps1 LOADED; deploy/Mongo/service URLs PRESENT; local ports CLOSED; SSH PASS.
Initial Catalog gateway smoke: list/create worked but update returned 405; Catalog direct PUT also 405, proving old Catalog runtime missing PUT.
Published CatalogService.Api current code locally with dotnet publish PASS; uploaded to server; backed up runtime; recreated catalog container preserving ConnectionStrings__CatalogDb; health via list route PASS.
Catalog gateway smoke after redeploy: list before 200, create 201 CREATED YES, update 200 UPDATED YES, get 200 READBACK YES, list after 200 LIST_READBACK YES.
Negative guards: missing X-Tenant-Id 400, route/header tenant mismatch 403, wrong X-Clinic-Role 403.
Frontend follow-up smoke 2026-05-19: BE ports enabled first via SSH tunnels from deploy.local.ps1 (gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032); direct route checks PASS 200; `/services` fallback-disabled PASS create/update/reload read-back; `/patients` fallback-disabled PASS GET 200 API-backed empty state.
Re-smoke after cleanup 2026-05-19: all BE ports enabled first; direct Catalog/Booking/Customer and gateway route checks PASS 200; Clinic Admin Vite proxy smoke PASS `/services` and `/patients` GET 200.
```

Blockers/caveats:
- Smoke inserted/updated one dev catalog service row for an internal smoke tenant id; tenant id and service id are not logged.
- Local publish artifact and remote `/tmp` smoke artifacts cleaned.
- Khong ghi host/IP/password/connection string that vao docs.

## Next Decision

1. **BE-DOM-PERSIST-01 is Done/Verified on server-test**: API Gateway public resolver now reaches persisted `platform.tenant_domains` through Domain Service -> Tenant Service.
2. **Frontend follow-up available**: public-web can be smoked against server-test persistence resolver without GUID-subdomain stub dependency.
3. **Backend follow-up available**: replace remaining tenant-scoped Domain Service management stubs with persisted contract, or plan DNS/SSL automation separately.

## Implementation Rules

- Load `deploy.local.ps1` in the same PowerShell command/session before runtime smoke.
- Resolver smoke needs API Gateway plus Domain Service; local/server-test port checklist now includes Domain Service `5020`.
- DB services stay internal to `clinic-saas-network`; do not expose Mongo/Postgres public.
- API Gateway remains forward-only; no direct DB access from gateway.
- Tenant-owned reads/writes require tenant context and tenant mismatch negative checks.
- No commit/stage/push unless owner explicitly asks.

## Likely Files / Areas

- Runtime scripts: `scripts/runtime/preflight.ps1`, `scripts/runtime/bootstrap-databases.ps1`
- Resolver runtime: `backend/services/domain-service/**`, `backend/services/api-gateway/**`
- Website CMS service/gateway if E2E smoke fails: `backend/services/website-cms-service/**`, `backend/services/api-gateway/**`
- Catalog/Customer runtime if smoke fails: `backend/services/catalog-service/**`, `backend/services/customer-service/**`, `backend/services/api-gateway/**`

## Acceptance Criteria For Next Runtime Smoke

- Happy path returns expected 2xx and persisted data can be read back.
- Tenant mismatch returns `403`; missing tenant/header returns expected 4xx; wrong clinic role returns `403`.
- Smoke report masks host/IP/password/connection strings.
- Active docs stay under concise dashboard/plan size; archive only distilled history if needed.

## Archive Index

- Detailed backend handoff history: `docs/archive/backend-history-2026-05.md`
- Previous backend active plan history: `temp/archive/plan.backend.history.md`
