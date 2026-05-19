# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-05-19

File nay chi la dashboard tong ngan de resume nhanh. Chi tiet active nam trong:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Archive lanh: `docs/archive/**`, `temp/archive/**`

Khong doc archive trong task thuong ngay, tru khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Snapshot Hien Tai

| Lane | Trang thai ngan | Blocker chinh | Next |
|---|---|---|---|
| Backend/DevOps | Tenant/Owner Plan/Domain/Website CMS/Catalog/Booking/Customer runtime or local verify da co; BE-DOM-PERSIST-01 public resolver persistence bridge Done/Verified tren server-test; BE-DOM-MGMT-PERSIST-01 Done/Verified tren server-test; BE-DOM-DNS-01 deterministic DNS retry clock Done locally | DNS provider/SSL issuance automation chua implement | Chon slice tiep theo: DNS provider port/repository SQL shape hoac runtime smoke neu can |
| Frontend | Clinic Admin modules mock-first Done; BE ports/tunnels bat truoc; FE-PUB-01/02 Done; FE-PUB-03 public tenant resolver wiring Done locally and server-test smoke Done | Public tenant id env van placeholder cho FE smoke co override; resolver van la GUID-subdomain stub | Neu tiep tuc FE, chon slice public staff/detail hoac booking UX polish |
| Docs/Workflow | Token cleanup active docs da toi uu theo `temp/codex-token-workflow-audit.md` | Khong co blocker runtime | Giu active files ngan, khong append history vao plan/current |

Full Team Loop note: FE-PUB-03 is Done/Verified locally and re-smoked through server-test resolver after BE-DOM-ROLLOUT-01. Public-web real mode fallback-disabled now resolves tenant through server-test gateway and loads `/`, `/services`, `/booking` as `API-backed`.

## Verify Gan Nhat

- Branch verify 2026-05-19 after commit split: `git diff --check origin/agentv3..HEAD` PASS; `gitnexus detect-changes --scope all` reported no dirty changes; backend restore/build/test PASS with `C:\Program Files\dotnet\dotnet.exe`, build 0 warnings/errors, test 196/196; frontend `npm run typecheck` PASS and `npm run build` PASS; worktree clean, branch ahead 13.
- BE-DOM-DNS-01 local 2026-05-19: GitNexus impact LOW for `TenantDomainOperationsHandler`, `ITenantDomainOperationsRepository`, `DapperTenantDomainOperationsRepository`; RED failed because `TenantDomainOperationsHandler` lacked a `TimeProvider` constructor; GREEN adds configurable clock for `RetryDnsAsync`; targeted TenantDomainOperationsHandler tests PASS 12/12, TenantService.Tests PASS 29/29, backend restore/build/test PASS 197/197; GitNexus detect risk HIGH due tenant domain operation flows.
- Mongo direct runtime 2026-05-19: SSH PASS, `clinic-saas-mongodb` RUNNING trong `clinic-saas-network`, insert/read-back `clinic_saas_cms_dev.codex_smoke_checks` PASS.
- Website CMS E2E runtime 2026-05-19: gateway health/system `200`, settings GET/PUT/read-back `200`, publish/history `200`, missing tenant `400`, tenant mismatch/wrong role `403`.
- Website CMS write/guard re-smoke 2026-05-19: local gateway tunnel ready; settings PUT `200`, GET read-back `200`, publish `200`, publish-history `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Customer Patients gateway 2026-05-19: initial gateway runtime missed route/env (`404`), redeployed API Gateway publish current code with `CUSTOMER_SERVICE_URL`, then list/create/get/list PASS and missing tenant `400`, tenant mismatch/wrong role `403`.
- Customer patients re-smoke 2026-05-19: local gateway tunnel ready; patient create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Catalog services gateway 2026-05-19: initial update `405` proved old Catalog runtime missing PUT; redeployed Catalog Service current code, then list/create/update/get/list PASS and missing tenant `400`, tenant mismatch/wrong role `403`.
- Catalog staff gateway 2026-05-19: local gateway tunnel ready; staff create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- Booking gateway guard smoke 2026-05-19: local gateway tunnel ready; appointment create `201`, get `200`, list read-back `200`; missing tenant `400`, tenant mismatch `403`, wrong role `403`.
- BE-DOM-RESOLVE-01 2026-05-19: TDD RED/GREEN; DomainService resolver tests PASS 3/3, ApiGateway public resolver tests PASS 2/2; backend restore/build/test PASS 185/185; local runtime smoke temporary ports 5518/5520 PASS happy `200`, missing `400`, unknown `404`; GitNexus detect PASS risk HIGH due full dirty worktree scope.
- BE-DOM-ROLLOUT-01 2026-05-19: `preflight.ps1` now checks `DOMAIN_SERVICE_URL` and Domain Service port `5020`; `bootstrap-databases.ps1` writes `DOMAIN_SERVICE_URL` to gitignored `deploy.local.ps1`; bootstrap PASS and preflight `-SkipPorts` shows `DOMAIN_SERVICE_URL PRESENT`, SSH PASS; server-test Domain Service/API Gateway redeployed, health `200/200`, gateway resolver PASS happy `200`, missing `400`, unknown `404`; backend restore/build/test PASS 185/185; GitNexus detect PASS risk HIGH due full dirty worktree.
- BE-DOM-PERSIST-01 2026-05-19: Tenant Service resolve-by-domain persistence bridge + Domain Service HTTP client Done; server-test Tenant Service/Domain Service redeployed; gateway resolver smoke PASS persisted happy `200`, missing `400`, unknown `404`, suspended `403`; backend restore/build/test PASS 190/190; GitNexus detect PASS risk CRITICAL due full dirty worktree spanning prior slices.
- BE-DOM-MGMT-PERSIST-01 local 2026-05-19: TDD RED/GREEN added `DomainDnsSslStateResponse.IsPrimary` so internal/domain management list/get preserve persisted primary state; Domain Service HTTP client now maps Tenant Service `409` duplicate domain to `domains.conflict`; fixed API Gateway Domain route DI binding for `IDomainServiceClient`; `git diff --check` PASS, backend restore/build/test PASS 194/194; preflight `-SkipPorts` PASS env/SSH; GitNexus detect PASS risk CRITICAL due full dirty worktree.
- BE-DOM-MGMT-PERSIST-01 server-test 2026-05-19: RED/GREEN fixed Tenant create default-domain insert to include DNS/SSL required columns and API Gateway Domain client to forward tenant context + ClinicAdmin role into Domain Service; backend restore/build/test PASS 196/196; Tenant Service and API Gateway redeployed; gateway tunnel smoke PASS health `200`, create tenant `201`, domain list/register/get/list/verify/verify-status/ssl-status/publish `200/201`, read-back flags true, missing tenant `400`, tenant mismatch `403`, wrong role `403`, duplicate domain `409`.
- Backend local latest handoff: build/test route guard slices PASS theo lane backend; xem `docs/current-task.backend.md`.
- Frontend latest handoff: BE ports local 5018/5006/5010/5030/5031/5032 enabled via `deploy.local.ps1` SSH tunnels before client smoke; Clinic Admin Vite proxy -> gateway `5018`; `/services` real FE fallback-disabled create/update/reload PASS; `/patients` real FE fallback-disabled GET `200` PASS; typecheck/build PASS.
- Re-smoke sau cleanup: BE ports enabled first, direct+gateway routes PASS `200`, Clinic Admin Vite proxy `/services` + `/patients` GET `200` API-backed, FE verify PASS, GitNexus detect risk low.
- FE-PUB-01 public-web 2026-05-19: BE ports enabled first; gateway Website CMS settings and Catalog services GET `200`; public-web `/`, `/services`, `/booking` real mode fallback-disabled showed `API-backed`; generated smoke tenant had empty catalog rows, UI showed API-backed empty states; typecheck/build PASS; GitNexus detect risk low.
- FE-PUB-02 public booking submit 2026-05-19: BE ports enabled first; direct gateway Booking API create/get/list PASS after seeding one dev service/staff; Playwright `/booking` real mode fallback-disabled showed `API-backed` and success panel confirmed Booking API created appointment; typecheck/build PASS.
- FE-PUB-03 public tenant resolver 2026-05-19: RED/GREEN public-web compile guard PASS; `git diff --check`, FE typecheck/build PASS; Playwright `/`, `/services`, `/booking` real mode fallback-disabled showed `API-backed`; network `/booking` resolver `200`, Catalog services/staff `200` with resolved tenant GUID; local temp processes/tunnels stopped.
- FE-PUB-04 public-web server-test resolver smoke 2026-05-19: BE ports enabled from `deploy.local.ps1`; local `5018` was occupied by a stale/pre-existing process so smoke used explicit gateway tunnel `5518 -> server-test gateway`; resolver direct `200` tenant match; Playwright `/`, `/services`, `/booking` real mode fallback-disabled all showed `API-backed`; network resolver `200`, Website CMS `200`, Catalog services/staff `200` with resolved tenant GUID; FE typecheck/build PASS; temp Vite/tunnels/logs/Playwright artifacts cleaned.
- Docs token cleanup verify da chay: `git diff --check -- docs/current-task.md docs/current-task.backend.md docs/current-task.frontend.md temp/plan.backend.md temp/plan.frontend.md` PASS, chi co LF/CRLF warnings tren Windows.

## Guardrail Ngan

- Khong commit/stage/push neu owner chua yeu cau ro.
- Khong ghi secret, IP server that, connection string that, token, SSH key vao repo/docs/log.
- Runtime server test dung `deploy.local.ps1` da gitignore; phai load trong cung PowerShell command/session truoc khi ket luan env thieu.
- `clinic_dev` trong Mongo URI la user; host Mongo noi bo la phan sau `@`, hien la `clinic-saas-mongodb`, khong phai `DEPLOY_HOST`.
