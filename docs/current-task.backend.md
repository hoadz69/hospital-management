# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-05-19

File nay chi giu trang thai Backend/DevOps hien tai de resume nhanh. Chi tiet plan active nam trong `temp/plan.backend.md`. History cu nam trong `docs/archive/backend-history-2026-05.md` va `temp/archive/plan.backend.history.md`; khong doc archive mac dinh.

## Active State

- **BE-DOM-MGMT-PERSIST-01 Domain Service tenant management persistence bridge**: Done/Verified 2026-05-19. Domain Service management bridge delegates to Tenant Service persisted registry; server-test runtime smoke now verifies create tenant, list/register/read-back/status/publish and guard negatives through API Gateway after Tenant Service/API Gateway redeploy.
- **BE-DOM-PERSIST-01 Public domain resolver persistence bridge**: Done/Verified 2026-05-19. Tenant Service now resolves public domains from owned `platform.tenant_domains`; Domain Service calls Tenant Service over HTTP via `ITenantDomainResolverClient`; API Gateway remains forward-only. Server-test Tenant Service + Domain Service redeployed; gateway resolver smoke PASS `200/400/404/403`.
- **BE-DOM-ROLLOUT-01 Domain Service server-test deploy/preflight wiring**: Done/Verified 2026-05-19. Added `DOMAIN_SERVICE_URL` and Domain Service port `5020` to runtime preflight/bootstrap docs; bootstrap updated gitignored `deploy.local.ps1`; deployed Domain Service smoke container and redeployed API Gateway smoke container with `DOMAIN_SERVICE_URL`; gateway resolver smoke PASS happy `200`, missing domain `400`, unknown domain `404`.
- **BE-DOM-RESOLVE-01 Public Domain Resolver contract/runtime path**: Done/Verified 2026-05-19. Added Domain Service public resolver stub and API Gateway public forwarding route for `GET /api/public/tenants/resolve?domain=...`; local runtime smoke PASS for happy `200`, missing domain `400`, unknown domain `404`. No DB migration/persistence/SSL/DNS automation in this first slice.
- **BE-WCMS-RUNTIME-02 Website CMS write/guard re-smoke**: Done/Verified 2026-05-19. Gateway settings PUT/GET read-back PASS, publish/history PASS; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- **BE-CUS-RUNTIME-02 Customer patients gateway smoke**: Done/Verified 2026-05-19. Gateway Customer patients create/get/list read-back PASS; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- **BE-CAT-STAFF-RUNTIME-01 Catalog staff gateway smoke**: Done/Verified 2026-05-19. Gateway Catalog staff create/get/list read-back PASS; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- **BE-BKG-RUNTIME-02 Booking gateway guard smoke**: Done/Verified 2026-05-19. Gateway Booking create/get/list read-back PASS; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- **BE-MONGO-DIRECT-01**: Done/Verified 2026-05-19. `deploy.local.ps1` load du deploy/service/Mongo env, SSH PASS, Mongo container `clinic-saas-mongodb` RUNNING trong `clinic-saas-network`, insert/read-back smoke doc PASS trong `clinic_saas_cms_dev.codex_smoke_checks`.
- **Direct route guard hardening**: Customer/Catalog/Booking direct tenant + role guard parity Done/Verified. Backend test latest checkpoint PASS 180/180 theo slice Booking.
- **Website CMS**: Mongo persistence + gateway forward-only Done; E2E runtime re-smoke 2026-05-19 PASS qua server test. BE-WCMS-13/14/15 HTTP guard hardening Done local tests PASS.
- **Catalog/Booking/Customer runtime**: Booking gateway smoke PASS lich su; Customer `/patients` gateway PASS after API Gateway redeploy; Catalog services create/update gateway PASS after Catalog Service redeploy.
- **Domain DNS/SSL**: Tenant Service persistence + API Gateway forward-only Done; DB/runtime smoke PASS lich su.
- **Owner Plan**: PostgreSQL persistence + gateway forward-only PASS DB/runtime lich su.

## Verify Snapshot

- BE-DOM-PERSIST-01 2026-05-19: GitNexus impact LOW for `TenantDomainOperationsHandler`, `ITenantDomainOperationsRepository`, `DapperTenantDomainOperationsRepository`, `MapTenantDomainOperationsEndpoints`, `DomainContractStubHandler`, `MapDomainEndpoints`. RED confirmed missing `PublicDomainResolution` and `ITenantDomainResolverClient`. Targeted tests PASS: Tenant Domain Operations 10/10, DomainContractStubHandler 5/5 then 6/6 after full build, ApiGateway PublicTenantResolver 2/2. `git diff --check` PASS, LF/CRLF warnings only. Backend restore PASS, build PASS 0 warnings/errors, full backend test PASS 190/190. `preflight.ps1 -SkipPorts` PASS for service env including `CLINICSAAS_TENANT_SERVICE_BASE_URL PRESENT`, SSH PASS, `VITE_CLINIC_TENANT_ID PLACEHOLDER`. `bootstrap-databases.ps1 -Target All` PASS and updated gitignored `deploy.local.ps1`. Published/redeployed TenantService.Api and DomainService.Api on server-test; health PASS. Gateway resolver smoke with temporary safe fixture PASS: persisted DNS-verified domain `200` with tenant match, missing domain query `400`, unknown domain `404`, suspended domain `403`; smoke fixture cleaned. `gitnexus detect-changes --scope all` PASS but risk CRITICAL because full dirty worktree spans 37 files/92 symbols across prior backend/frontend/docs changes plus this slice.
- BE-DOM-MGMT-PERSIST-01 local 2026-05-19: GitNexus impact LOW for `DomainContractStubHandler`, `MapDomainEndpoints`, `TenantDomainOperationsHandler`, `DapperTenantDomainOperationsRepository`, `MapPhase4ContractEndpoints`, `DomainDnsSslStateResponse`; impact HIGH for `DapperTenantDomainOperationsRepository.ToResponse` because it feeds retry/status endpoint flows. TDD RED confirmed missing `DomainDnsSslStateResponse.IsPrimary` and wrong `409` mapping to `domains.upstream_unavailable`; GREEN targeted tests PASS. DomainService.Tests PASS 7/7, TenantService.Tests PASS 27/27, ApiGateway.Tests PASS 66/66. `git diff --check` PASS with LF/CRLF warnings only. `C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln` PASS; build PASS 0 warnings/errors; full backend test PASS 194/194. `deploy.local.ps1` loaded then `preflight.ps1 -SkipPorts` PASS for service env/SSH, `VITE_CLINIC_TENANT_ID PLACEHOLDER`. `gitnexus detect-changes --scope all` PASS but risk CRITICAL because full dirty worktree spans prior backend/frontend/docs slices plus this slice.
- BE-DOM-MGMT-PERSIST-01 server-test 2026-05-19: initial gateway smoke exposed two runtime gaps: Tenant Service create default-domain insert missed NOT NULL DNS/SSL columns from migration `0003`, and API Gateway `DomainServiceClient` did not forward tenant/ClinicAdmin context to Domain Service. TDD RED/GREEN added `DapperTenantRepositorySqlShapeTests` and `DomainServiceClientTests`; TenantService.Tests PASS 28/28, ApiGateway.Tests PASS 67/67; `git diff --check` PASS with LF/CRLF warnings only; backend restore PASS, build PASS 0 warnings/errors, full backend test PASS 196/196. Published/redeployed TenantService.Api and ApiGateway.Api on server-test. Gateway smoke through explicit tunnel PASS: health `200`, tenant create `201`, domains list/register/get/list/verify/verify-status/ssl-status/publish `200/201`, registered read-back/list/publish/isPrimary flags true, missing tenant `400`, tenant mismatch `403`, wrong role `403`, duplicate domain `409`.
- BE-DOM-ROLLOUT-01 2026-05-19: GitNexus status up-to-date; impact `preflight` UNKNOWN/not indexed, script/doc-only fallback. `bootstrap-databases.ps1 -Target All` PASS with Mongo/Postgres containers Up and gitignored `deploy.local.ps1` updated; `preflight.ps1 -SkipPorts` shows `DOMAIN_SERVICE_URL PRESENT`, SSH PASS, `VITE_CLINIC_TENANT_ID PLACEHOLDER`. Published DomainService.Api and ApiGateway.Api current code; uploaded to server-test; backed up runtime dirs; recreated `clinic-saas-domain-service-smoke` with network alias `domain-service` and `clinic-saas-api-gateway-smoke` with `DOMAIN_SERVICE_URL`; health PASS `200/200`. Gateway resolver smoke PASS: happy `200` tenant match, missing `400`, unknown `404`. `git diff --check` PASS; backend restore/build/test PASS 185/185. `gitnexus detect-changes --scope all` PASS but risk HIGH due full dirty worktree.
- BE-DOM-RESOLVE-01 2026-05-19: GitNexus impact LOW for touched symbols; RED confirmed missing resolver symbols; targeted tests PASS DomainService 3/3 and ApiGateway 2/2; `git diff --check` PASS; backend restore/build PASS; backend test PASS 185/185; local runtime smoke on temporary ports 5518/5520 PASS happy `200`, missing `400`, unknown `404`; temp processes stopped. `gitnexus detect-changes --scope all` PASS but risk HIGH because full dirty worktree includes prior FE-PUB/docs changes plus this backend resolver.
- Website CMS write/guard re-smoke 2026-05-19: `deploy.local.ps1` loaded, SSH PASS, local gateway `5018` tunneled to server gateway, service ports ready; settings PUT `200`, GET read-back `200`, publish `200`, publish-history `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Customer patients gateway smoke 2026-05-19: `deploy.local.ps1` loaded, SSH PASS, local gateway `5018` tunneled to server gateway, service ports ready; patient create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Catalog staff gateway smoke 2026-05-19: `deploy.local.ps1` loaded, SSH PASS, local gateway `5018` tunneled to server gateway, service ports ready; staff create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Booking gateway guard smoke 2026-05-19: `deploy.local.ps1` loaded, SSH PASS, local gateway `5018` tunneled to server gateway, service ports ready; seeded one dev service/staff in generated smoke tenant; appointment create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/preflight.ps1 -SkipPorts`: deploy/Mongo/service env PRESENT, SSH PASS, `VITE_CLINIC_TENANT_ID` PLACEHOLDER.
- Mongo direct smoke: PASS `{ inserted: true, readBack: true }`; latest marker `codex-mongo-smoke-2026-05-19T07:15:01.035Z`.
- Website CMS E2E smoke: gateway health/system `200`; settings GET before/PUT/GET after `200` with read-back; publish/history `200`; missing tenant `400`; tenant mismatch `403`; wrong role `403`.
- Customer Patients gateway smoke: initial `404` proved old gateway runtime missing route/env; publish/redeploy API Gateway PASS; list before `200`, create `201`, get `200`, list after `200`, missing tenant `400`, tenant mismatch/wrong role `403`.
- Catalog services gateway smoke: initial update `405` proved old Catalog runtime missing PUT; publish/redeploy Catalog Service PASS; list before `200`, create `201`, update `200`, get `200`, list after `200`, missing tenant `400`, tenant mismatch/wrong role `403`.
- Frontend real FE smoke follow-up: BE ports enabled first via SSH tunnels from `deploy.local.ps1` (gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032); `/services` fallback-disabled PASS create/update/reload read-back; `/patients` fallback-disabled PASS GET `200` with API-backed empty state.
- Re-smoke 2026-05-19: direct Catalog/Booking/Customer and gateway routes PASS `200` after all BE ports were enabled; Clinic Admin Vite proxy smoke PASS `/services` and `/patients` GET `200`.
- Latest backend route guard full test checkpoint: restore/build/test PASS 180/180; `git diff --check` PASS with LF/CRLF warnings only.
- Latest GitNexus detect on route guard slice: PASS but risk HIGH because endpoint maps affect direct persistence flows; no open production source edit from Mongo smoke.

## Blockers / Caveats

- BE-DOM-PERSIST-01 smoke inserted temporary fake resolver tenants/domains and cleaned them after smoke; tenant ids/domain ids are not logged.
- BE-DOM-MGMT-PERSIST-01 smoke inserted temporary dev tenants/domains; tenant/domain ids are intentionally not logged.
- DNS/SSL automation remains out of scope; resolver trusts persisted `tenant_domains.status = Active` or `dns_status = verified` with active tenant.
- Website CMS re-smoke wrote settings and publish history for a generated smoke tenant; tenant id is not logged.
- Customer patients smoke inserted one dev patient row for a generated smoke tenant; tenant id and record id are not logged.
- Catalog staff smoke inserted one dev staff row for a generated smoke tenant; tenant id and record id are not logged.
- Booking gateway smoke inserted dev service/staff/appointment rows for a generated smoke tenant; tenant id and record ids are not logged.
- FE `/services` and `/patients` real smoke follow-up is now verified; future Clinic Admin dev smoke should keep BE tunnels up first and use Vite same-origin proxy to gateway `5018`.
- Do not replace Docker-internal Mongo host `clinic-saas-mongodb` with `DEPLOY_HOST` unless intentionally publishing/tunneling Mongo. Current architecture keeps DB internal.
- No commit/stage/push unless owner asks.

## Next

1. Choose the next backend slice: DNS/SSL automation planning, public website hardening, or another roadmap item owner prioritizes.
2. If preparing commit split later: run `gitnexus detect-changes --scope all` first, then stage with pathspec only if owner asks.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token workflow audit: `temp/codex-token-workflow-audit.md`
