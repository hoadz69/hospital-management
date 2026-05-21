# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**BE-CAT-STAFF-SCHEDULE-01 Catalog staff schedule/assigned-services contract**: Done/Verified server-test 2026-05-21.

Goal:
- Open the backend/gateway contract needed before Clinic Admin doctor weekly schedule and assigned service persistence can become real.
- Persist staff weekly availability and service assignments in Catalog Service under tenant scope, without pushing this into the FE as mock-only persistence.
- Keep API Gateway forward-only; Catalog Service owns schema, repository, validation, and response shape.

Implemented scope:
- Added Catalog-owned relational tables in migration/bootstrap mirror:
  - `catalog.staff_work_schedules`: `id`, `tenant_id`, `staff_id`, `day_of_week`, `start_time`, `end_time`, `is_available`, timestamps; unique `(tenant_id, staff_id, day_of_week)`.
  - `catalog.staff_service_assignments`: `tenant_id`, `staff_id`, `service_id`, timestamps; composite primary key `(tenant_id, staff_id, service_id)` enforces one assignment per service/staff/tenant.
- Extended `StaffMemberEntity` with schedule/assigned-service collections for reads.
- Added Dapper read enrichment and transactional replace for schedule/assignments for one staff member.
- Added handler validation for tenant/staff id, day range `1..7`, required times when available, duplicate day prevention, and tenant-scoped assigned service ids.
- Added tenant-scoped Catalog route `PUT /api/tenants/{tenantId}/catalog/staff/{staffId}/schedule` with body `{ schedule, assignedServices }`.
- Added API Gateway forward route/client method and tests.

Out of scope:
- No appointment conflict detection, holiday exceptions, drag-created blocks, provider calendar integration, service capacity, or realtime schedule updates.
- No FE wiring in this backend slice.
- Server-test migration/runtime smoke is complete; no FE wiring in this backend slice.
- No ACME staging work in this slice.

Likely files/areas:
- `backend/services/catalog-service/src/CatalogService.Domain/Entities/StaffMemberEntity.cs`
- `backend/services/catalog-service/src/CatalogService.Application/Staff/IStaffRepository.cs`
- `backend/services/catalog-service/src/CatalogService.Application/CatalogHandler.cs`
- `backend/services/catalog-service/src/CatalogService.Infrastructure/Persistence/DapperStaffRepository.cs`
- `backend/services/catalog-service/src/CatalogService.Infrastructure/Migrations/0002_*staff_schedule*.sql`
- `infrastructure/postgres/init.sql`
- `backend/services/catalog-service/src/CatalogService.Api/Endpoints/CatalogEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.*Catalog*`
- Catalog/Gateway tests

Acceptance criteria:
- GitNexus impact is run before editing Catalog/Gateway symbols; HIGH/CRITICAL risk must be reported before continuing. PASS: LOW/MEDIUM only before edits.
- Migration is idempotent, tenant-owned, named with lowercase snake_case, has tenant indexes and Vietnamese comments. PASS local SQL shape.
- Staff list/get responses include persisted schedule/assigned service ids. PASS via Dapper enrichment tests/source verification.
- Schedule update validates tenant/staff id, day range `1..7`, non-empty times when available, duplicate days, and service ids are tenant-scoped services. PASS local tests/source verification.
- Update replaces schedule/assignments transactionally for the one staff member. PASS SQL shape/source verification.
- Gateway exposes matching tenant-scoped route and forwards context. PASS ApiGateway tests.
- Tests cover happy path and negatives: missing tenant/header, tenant mismatch, wrong role, missing staff, invalid schedule, and request-body list resilience. PASS local tests and runtime guard smoke.
- Backend restore/build/test pass; no stage/commit/push. PASS.

Verify plan:
```txt
git diff --check
docker compose -f infrastructure\docker\docker-compose.dev.yml config
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
```

Verify snapshot:
```txt
GitNexus status up-to-date.
Impact before edit: CatalogHandler LOW; IStaffRepository MEDIUM; DapperStaffRepository LOW; MapCatalogEndpoints LOW; StaffMemberEntity LOW; ICatalogServiceClient LOW; CatalogServiceClient LOW; MapCatalogGatewayEndpoints LOW.
Worktree already contained most schedule implementation when resumed; this turn verified against current state and added two request-body resilience tests.
Targeted Catalog/ApiGateway tests PASS: CatalogService.Tests 25/25; ApiGateway.Tests 71/71.
git diff --check PASS with LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 266/266.
gitnexus detect-changes --scope all risk critical because full dirty worktree spans 44 files/139 symbols across previous backend/frontend/docs slices; this slice's pre-edit impacts were LOW/MEDIUM.
Runtime follow-up:
- Initial server-test migration apply exposed idempotency issue: assignment table uses composite PK `pk_staff_service_assignments`; redundant unique constraint `ux_staff_service_assignments_tenant_staff_service` does not exist, so its `COMMENT ON CONSTRAINT` failed.
- RED/GREEN added `StaffScheduleMigration_DoesNotCommentMissingRedundantAssignmentUniqueConstraint`; migration and `infrastructure/postgres/init.sql` now comment `pk_staff_service_assignments` and use the composite PK as the uniqueness invariant.
- CatalogService.Tests PASS 26/26; backend build PASS 0 warnings/errors; backend test PASS 267/267; docker compose config PASS; scoped `git diff --check` PASS with LF/CRLF warnings only.
- Catalog Service/API Gateway Release publish+redeploy PASS; migration `0002` apply/verify PASS; gateway smoke PASS create service `201`, create staff `201`, schedule update `200`, get read-back `200`, invalid assigned service `400`, missing tenant `400`, tenant mismatch `403`, wrong role `403`, cleanup PASS.
- Local and remote publish/smoke artifacts cleaned. GitNexus detect risk critical because full dirty worktree spans existing slices; this follow-up touched only Catalog migration/init SQL and SQL-shape test.
```

Current stopping point:
- Backend/gateway contract is server-test verified and ready for FE persistence wiring.
- Next frontend action: wire Clinic Admin doctor schedule/assigned-services persistence to `PUT /api/tenants/{tenantId}/catalog/staff/{staffId}/schedule`.

Previous completed slice:

**BE-CAT-STAFF-UPDATE-01 Catalog staff update contract**: Done/Verified server-test 2026-05-21.

Goal:
- Open the backend/gateway contract needed before Clinic Admin doctor edit/status persistence can become real.
- Reuse the existing `catalog.staff_members` shape and `IStaffRepository.UpdateAsync`; do not add schedule/service-assignment persistence without schema/API scope.
- Keep API Gateway forward-only and tenant-scoped.

Implemented scope:
- Added `CatalogHandler.UpdateStaffAsync(...)` for existing staff fields: `FullName`, `Role`, `Specialization`, `Phone`, `Email`, `Status`.
- Added Catalog Service `PUT /api/tenants/{tenantId}/catalog/staff/{staffId}` with validation mapping and 404 for missing staff.
- Added API Gateway forward route and `ICatalogServiceClient.UpdateStaffAsync(...)` / `CatalogServiceClient.UpdateStaffAsync(...)`.
- Added RED/GREEN tests for handler update, endpoint route/validation, gateway route metadata, and gateway forwarding.

Out of scope:
- No schema migration, schedule table/API, assigned service persistence, staff availability contract, or frontend API client wiring.
- No ACME staging smoke because runtime prerequisites are missing from gitignored env.

Acceptance criteria:
- GitNexus impact is run before editing Catalog/Gateway symbols and risk is acceptable.
- Handler update preserves tenant/id/created-at and returns null without update for missing staff.
- Catalog Service route is tenant-scoped Clinic Admin route and rejects blank staff name before repository update.
- API Gateway exposes matching `PUT /staff/{staffId}` route and forwards tenant/correlation context.
- Backend restore/build/test pass; no stage/commit/push.

Verify snapshot:
```txt
ACME prerequisite check: deploy.local.ps1 has no ACME/challenge/webroot runtime env, so ACME staging smoke remains blocked.
GitNexus status up-to-date.
Impact before edits: CatalogHandler LOW; IStaffRepository LOW; DapperStaffRepository LOW; MapCatalogEndpoints LOW; ICatalogServiceClient LOW; CatalogServiceClient LOW; MapCatalogGatewayEndpoints LOW.
RED: CatalogService.Tests failed on missing UpdateStaffAsync/UpdateStaffRequest.
RED: ApiGateway.Tests failed because PUT /staff/{staffId} was not mapped.
GREEN targeted: CatalogService.Tests filter UpdateStaff|MapCatalogEndpoints PASS 4/4.
GREEN targeted: ApiGateway.Tests filter CatalogUpdateStaffRoute|MapClinicOperationRoutes PASS 2/2.
git diff --check PASS with LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 257/257.
gitnexus detect-changes --scope all risk critical because full dirty worktree spans previous backend/frontend/docs slices; this slice's pre-edit impacts were LOW.
Runtime deploy/smoke PASS: deploy.local.ps1 loaded, SSH PASS, Catalog Service + API Gateway Release publish PASS, server-test smoke containers redeployed/readiness checked, gateway staff create/update/get PASS with 201/200/200, guard negatives PASS missing tenant/header 400, tenant mismatch 403, wrong role 403.
Cleanup PASS: local publish artifact removed; remote upload tarballs/env temp files and fresh runtime backup dirs removed.
```

Current stopping point:
- Backend contract is available and server-test verified for staff update/status persistence.
- FE can wire Clinic Admin doctor edit/status persistence to `PUT /api/tenants/{tenantId}/catalog/staff/{staffId}`.
- Schedule save and assigned service persistence remain blocked until explicit schema/API scope.

Previous completed slice:

**BE-DOM-SSL-20 renewal scheduler server-test runtime smoke**: Done/Verified server-test 2026-05-21.

Goal:
- Prove the disabled-by-default `SslRenewalScheduler` can run in server-test runtime when explicitly enabled by gitignored env.
- Keep certificate/key material out of PostgreSQL, queue rows, repo, docs, logs, HTTP responses, and committed config.
- Use the already-proven `FileSystemPem` issuer + `FileSystem` store bridge so this slice validates scheduler claim/enqueue/worker integration without ACME network dependencies.

Implemented scope:
- Re-ran TenantService.Tests on the current worktree before deploy.
- Published current TenantService.Api Release output and redeployed `clinic-saas-tenant-service-smoke`.
- Temporarily started Tenant Service with gitignored runtime env selecting `SslCertificateIssuer.Provider=FileSystemPem`, `SslCertificateStore.Provider=FileSystem`, and `SslRenewalScheduler.Enabled=true`.
- Created a generated smoke tenant through API Gateway, seeded its domain as DNS-verified `issued` with existing opaque certificate reference and due renewal metadata, generated short-lived runtime PEM material, and mounted the runtime material/store root into the container.
- Verified scheduler claim moved the domain through the durable queue, worker issued new material through the store bridge, DB persisted safe metadata and opaque reference only, gateway `/ssl-status` returned `200`, and filesystem store wrote cert/key.
- Cleaned generated tenant/jobs/material dirs, remote upload zip, and local publish artifact; restarted Tenant Service with original disabled SSL env.

Out of scope:
- No source edit, schema migration, real ACME issuance, account key generation, HTTP-01/DNS-01 challenge publication, production runtime enablement, cloud secret manager, or edge/nginx reload.

Acceptance criteria:
- Server-test Tenant Service/API Gateway health pass before smoke and disabled restart health passes after cleanup.
- Scheduler claims a due DNS-verified issued domain with existing certificate reference and durable queue job completes.
- Worker persists `issued` with safe issuer, expiry/not-before/renewal/fingerprint, and opaque reference under `tenant-domains/ssl/{tenant}/{domain}/current`.
- Store writes cert/key under runtime filesystem root; generated material and DB rows are removed after smoke.
- No secret, host/IP, connection string, tenant id, domain id, PEM body, or private key body is written to repo/docs/log.

Verify snapshot:
```txt
deploy.local.ps1 loaded; preflight -SkipPorts PASS, SSH PASS.
TenantService.Tests PASS 84/84.
TenantService.Api publish Release PASS; remote upload PASS.
Smoke script root-cause notes: server host API Gateway port is 5005, not local tunnel convention 5018; PostgreSQL boolean concat output is true/false, not t/f. Both were smoke-script fixes only.
Runtime smoke PASS: create tenant 201; scheduler claimed due issued domain; durable queue completed 1; domain DB state issued; issuer safe match; renewal due future; opaque reference under tenant-domains/ssl/{tenant}/{domain}/current; gateway /ssl-status 200; store cert/key present.
Cleanup PASS: generated smoke tenant/jobs deleted; runtime PEM/store dirs removed; remote zip removed; local publish artifact removed; Tenant Service restarted with disabled env and health 200; no codex-renewal% tenants remain; runtime override env unset.
ACME runtime smoke remains skipped because gitignored account key path, ACME directory/email, HTTP-01 challenge webroot, and public edge routing are not configured.
```

Current stopping point:
- Renewal scheduler runtime path is smoke-proven with safe pre-provisioned FileSystemPem material and FileSystem store.
- Next backend slice should focus on ACME staging prerequisites: runtime account key/directory/email, public HTTP-01 webroot/edge route, then edge/nginx reload after certificate reference changes.

Previous completed slice:

**BE-DOM-SSL-19 ACME HTTP-01 material issuer foundation**: Done/Verified local 2026-05-21.

Goal:
- Add the first real ACME provider path behind `ISslCertificateMaterialIssuer` without committing ACME account keys, provider tokens, challenge material, certificate material, or runtime paths.
- Keep default committed runtime disabled; ACME is selected only by gitignored/runtime config with `SslCertificateIssuer.Provider=AcmeHttp01`.
- Use HTTP-01 webroot challenge publication under a configured runtime absolute root, then pass issued certificate/key material only in memory to the existing store bridge.

Implemented scope:
- Added `Certes` dependency to Tenant Service Infrastructure for ACME protocol support.
- Extended `SslCertificateIssuerOptions` with `AcmeHttp01` allow-list/config fields: directory URL, account email, account key path, and HTTP-01 challenge webroot path.
- Added `AcmeHttp01SslCertificateMaterialIssuer`, testable `IAcmeHttp01Client`, request/result records, and `CertesAcmeHttp01Client`.
- Updated Infrastructure DI to register the Certes-backed ACME client and select `AcmeHttp01SslCertificateMaterialIssuer` only when runtime config explicitly chooses the provider.
- Added RED/GREEN tests for ACME option validation, ACME client delegation, issued material metadata, and safe generic failure when ACME client throws.

Out of scope:
- No committed ACME directory/account key/challenge root runtime config, no real ACME network smoke, no account key generation, no DNS-01 provider, no production enablement, no edge/nginx reload, no schema/route change, and no renewal scheduler runtime enablement.

Acceptance criteria:
- GitNexus impact is run before editing DI/options/provider symbols.
- RED/GREEN proves `AcmeHttp01` options require safe runtime config and issuer maps ACME material into safe in-memory material metadata.
- Failures do not leak runtime account key/challenge paths.
- Default appsettings remain disabled and contain no ACME key path/material.
- Backend restore/build/test, Docker compose config, material scan, and GitNexus detect run.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edit: AddTenantServiceInfrastructure LOW; SslCertificateIssuerOptions UNKNOWN/not indexed; ISslCertificateMaterialIssuer UNKNOWN/not indexed, fallback file scope used.
RED: targeted TenantService tests failed on missing IAcmeHttp01Client/AcmeHttp01CertificateResult/AcmeHttp01CertificateRequest symbols.
GREEN: targeted AcmeHttp01 + SslCertificateIssuerOptions filter PASS 7/7.
TenantService.Tests PASS 84/84.
git diff --check scoped backend SSL/provider files PASS, LF/CRLF warnings only.
Touched production material scan PASS no matches for certificate_body/certificate_pem/private_key/BEGIN certificate/private-key markers.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 253/253.
gitnexus detect-changes --scope all risk critical because full dirty worktree spans previous backend/frontend/docs slices; this slice's pre-edit DI impact was LOW and new ACME symbols were unindexed/fallback file scope.
Runtime ACME smoke skipped because no runtime ACME account key/challenge webroot/edge route is configured in gitignored env yet.
```

Current stopping point:
- Tenant Service can now select a Certes-backed ACME HTTP-01 material issuer via runtime-only config and feed material through the existing store bridge.
- Next backend slice should add a server-test ACME staging smoke plan/config gate only after a gitignored account key path and challenge webroot served by edge/nginx are available, or implement edge/nginx reload after issued references are stored.

Previous completed slice:

**BE-DOM-SSL-18 FileSystemPem + FileSystem server-test runtime smoke**: Done/Verified server-test 2026-05-21.

Goal:
- Prove the current BE-DOM-SSL-14..17 runtime path on server-test: `FileSystemPem` material issuer -> `StoredSslCertificateIssuer` bridge -> `FileSystem` certificate store -> opaque reference metadata persistence.
- Keep certificate/key material out of PostgreSQL, queue rows, repo, docs, logs, HTTP responses, and committed config.
- Return Tenant Service runtime to the original disabled SSL env after smoke.

Implemented scope:
- Published current TenantService.Api worktree Release output and redeployed `clinic-saas-tenant-service-smoke`.
- Temporarily started Tenant Service with gitignored runtime env selecting `SslCertificateIssuer.Provider=FileSystemPem` and `SslCertificateStore.Provider=FileSystem`.
- Generated a short-lived smoke certificate/key on server-test runtime filesystem only, created a generated smoke tenant/domain through API Gateway, marked that smoke domain DNS verified in internal PostgreSQL, called gateway `/ssl-request`, and let the hosted worker process the durable queue.
- Verified DB persisted only safe metadata: `issued` status, safe issuer, expiry/not-before/renewal/fingerprint, and opaque certificate reference that is not a filesystem path or PEM/key material.
- Verified filesystem store wrote cert/key under runtime store root and durable queue completed.
- Cleaned generated tenant row, generated PEM/key/store directories, remote upload zip, and local publish artifact; restarted Tenant Service with original disabled SSL runtime env.

Out of scope:
- No source edit, schema migration, ACME provider/client/package, ACME account key, HTTP/DNS challenge publication, production runtime enablement, cloud secret manager, renewal scheduler runtime enablement, or edge/nginx reload.

Acceptance criteria:
- Server-test Tenant Service/API Gateway health pass before and after smoke.
- Gateway `/ssl-request` returns `200` for DNS-verified smoke domain.
- Worker reaches `ssl_status=issued`, durable queue status `completed`, and store writes cert/key to runtime filesystem.
- Persisted DB metadata remains safe and opaque; no material/path is logged or committed.
- Smoke tenant/material artifacts are cleaned and runtime returns to disabled SSL env.

Verify snapshot:
```txt
deploy.local.ps1 loaded; preflight -SkipPorts PASS, SSH PASS.
git diff --check scoped backend/docs PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 249/249.
TenantService.Api publish Release PASS; server-test redeploy PASS.
Tenant Service/API Gateway health PASS 200/200; disabled restart health PASS 200.
Smoke PASS: create tenant 201, DNS seed 1, /ssl-request 200, issued true, DB safe metadata true, storeWritten true, durable job completed 1, materialCleaned true, dbCleaned 1.
Initial smoke script issue root-caused to docker exec -i consuming stdin and psql update returning not being scalar-stable; rerun used CTE count and passed, no source change needed.
gitnexus detect-changes --scope all risk critical because full dirty worktree spans previous backend/frontend/docs slices.
```

Current stopping point:
- Server-test has proven the FileSystemPem -> FileSystem store bridge path end-to-end with generated/pre-provisioned PEM material and safe cleanup.
- Tenant Service runtime is back on the original disabled SSL env after smoke.
- Next backend slice should implement an actual ACME challenge/provider behind `ISslCertificateMaterialIssuer`, then smoke renewal scheduler behind safe gitignored config.

Latest completed slice:

**BE-DOM-SSL-17 FileSystem PEM material issuer provider**: Done/Verified local 2026-05-21.

Goal:
- Add the first configurable material issuer behind `ISslCertificateMaterialIssuer` so server/runtime can smoke the issuer -> store -> opaque reference path without ACME network automation yet.
- Read pre-provisioned certificate/key PEM from runtime filesystem templates, parse safe expiry/fingerprint metadata, and pass bytes only in-memory to the existing store bridge.
- Keep default runtime disabled until operator/gitignored config explicitly selects `FileSystemPem`.

Implemented scope:
- Added `SslCertificateIssuerOptions` with `Provider=Disabled|FileSystemPem`, `IssuerName`, certificate/key/chain path templates, and renewal lead time.
- Added `FileSystemPemSslCertificateMaterialIssuer` to resolve `{tenantId:N}`/`{domainId:N}` templates, read cert/key/chain files, parse certificate validity/fingerprint, and return safe `SslCertificateMaterialIssuanceResult`.
- Updated Tenant Service DI to bind/validate `SslCertificateIssuer` options and instantiate `FileSystemPemSslCertificateMaterialIssuer` only when explicitly configured.
- Added disabled `SslCertificateIssuer` defaults to production/development appsettings; no material paths are committed.
- Added RED/GREEN tests for options defaults/validation, PEM provider happy path, missing-file safe failure, and DI registration.

Out of scope:
- No real ACME provider/client/package, ACME account key, HTTP/DNS challenge publication, schema migration, route/API change, runtime deploy, edge reload, cloud secret manager, or production config enablement.

Acceptance criteria:
- GitNexus impact is run before editing issuer/DI symbols; new PEM issuer symbols use fallback file scope.
- RED/GREEN proves `FileSystemPem` can read configured PEM files and returns material plus safe metadata.
- Missing PEM files return safe failed metadata without leaking configured paths.
- Default config remains disabled and commits no certificate/key path or material.
- Backend local verify, Docker compose config, material scan, and full backend tests pass.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edit: AddTenantServiceInfrastructure LOW; ISslCertificateIssuer LOW; StoredSslCertificateIssuer UNKNOWN/not indexed, fallback file scope used.
RED: targeted TenantService tests failed on missing SslCertificateIssuerOptions/FileSystemPemSslCertificateMaterialIssuer symbols.
GREEN: targeted FileSystemPem issuer/options/DI filter PASS 6/6.
TenantService.Tests PASS 79/79.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
Runtime touched-file material scan PASS no matches for certificate_body/certificate_pem/private_key/BEGIN certificate patterns.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 248/248.
gitnexus detect-changes --scope all risk critical because full dirty worktree spans previous backend/frontend/docs slices; affected indexed flows include prior Tenant Service domain operation, frontend update, and DI paths.
```

Current stopping point:
- Tenant Service can now be configured in server-test/local runtime to load pre-provisioned PEM material, write it through the existing certificate store, and persist only opaque reference metadata.
- The issuer remains disabled by default in committed config.
- Next backend slice can run a server-test smoke with gitignored `FileSystemPem` + `FileSystem` runtime config, or implement the actual ACME challenge/provider path.

Latest completed slice:

**BE-DOM-SSL-16 issuer material store bridge foundation**: Done/Verified local 2026-05-21.

Summary:
- Tenant Service worker DI now has a store-backed issuer bridge, but the material issuer remains disabled by default.
- Future provider implementations can supply `ISslCertificateMaterialIssuer`; material is stored through the existing store boundary and only opaque reference metadata reaches Application persistence.
- Verify PASS: targeted bridge tests 4/4, TenantService.Tests 74/74, `git diff --check`, Docker compose config, material scan, backend restore/build/test 243/243.

Previous completed slice:

**BE-DOM-SSL-15 SSL renewal scheduler foundation**: Done/Verified local 2026-05-21.

Summary:
- Tenant Service can now schedule due certificate renewals when explicitly enabled, without clearing current certificate references before replacement issuance.
- Scheduler remains disabled by default because the issuer provider is still disabled.
- Verify PASS: targeted scheduler/DI/SQL-shape tests 5/5, TenantService.Tests 70/70, `git diff --check`, Docker compose config, material scan, backend restore/build/test 239/239.

Previous completed slice:

**BE-DOM-SSL-14 filesystem certificate store adapter foundation**: Done/Verified local 2026-05-21.

Summary:
- Tenant Service now has a concrete `FileSystem` certificate store adapter behind `SslCertificateStore` for mounted/runtime paths outside repo/database.
- Defaults remain `Provider=Disabled`; `FileSystem` is allowed only with an absolute `RootPath`, and store writes return opaque references under `ReferencePrefix` without exposing the filesystem root.
- Verify PASS: targeted store tests 9/9, TenantService.Tests 65/65, `git diff --check`, Docker compose config, material scan, backend restore/build/test 234/234.

Previous completed slice:

**BE-DOM-SSL-13 unsupported certificate store provider fail-fast gate**: Done/Verified local 2026-05-20.

Summary:
- Tenant Service now treats `SslCertificateStore.Provider=Disabled` as the only supported certificate store provider until a real external store adapter exists.
- Startup options validation rejects unsupported names such as future Vault/filesystem/cloud providers instead of silently accepting config that cannot store certificate material safely.
- Verify PASS: targeted provider allow-list tests, TenantService.Tests 61/61, `git diff --check`, Docker compose config, production material scan, backend restore/build/test 230/230.

Previous completed slice:

**BE-DOM-RESOLVE-DEFAULT-01 default subdomain public resolver policy**: Done/Verified server-test 2026-05-20.

Goal:
- Fix public tenant resolver blocker where generated/default tenant subdomain returned `403` while its persisted domain stayed `Pending`.
- Keep custom `Pending` domains blocked unless DNS is verified; only platform-owned `DefaultSubdomain` may resolve while pending for an `Active` tenant.

Implemented scope:
- Extended Tenant Service public resolver read-model with `DomainType`.
- Updated resolver SQL to select `d.domain_type`.
- Updated `TenantDomainOperationsHandler` public-ready policy to allow `Active` tenant + `DefaultSubdomain` + `Pending` domain, while preserving `Active` domain and `dns_status=verified` paths.
- Added RED/GREEN handler and SQL-shape tests.

Out of scope:
- No schema migration, API route/contract shape change, DNS/SSL automation, Domain Service/API Gateway code change, frontend code, or real smoke data logging.

Acceptance criteria:
- GitNexus impact is run before editing resolver handler/repository/read-model symbols.
- RED/GREEN proves pending default subdomain resolves and resolver SQL reads domain type.
- Custom pending domain still requires `dns_status=verified`; suspended domain still returns forbidden.
- Backend restore/build/test and Docker compose config pass.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: TenantDomainOperationsHandler LOW; DapperTenantDomainOperationsRepository LOW; ITenantDomainOperationsRepository LOW; PublicDomainResolution LOW.
RED: targeted TenantService test compile failed because PublicDomainResolution lacked DomainType constructor parameter.
GREEN: targeted TenantDomainOperationsHandlerTests + DapperTenantRepositorySqlShapeTests PASS 26/26.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 229/229.
TenantService.Api publish Release PASS; server-test Tenant Service redeploy PASS.
Server-test health PASS: gateway 200, Tenant Service Docker-network health 200.
Gateway resolver smoke PASS: create tenant 201, default domain stayed Pending, activate tenant 200, resolver 200 with tenant match and Active public status, unknown domain 404.
gitnexus detect-changes --scope all risk high because full dirty worktree spans existing backend/frontend/docs slices; affected resolver flow includes ResolvePublicDomainAsync -> PublicDomainResolution.
```

Current stopping point:
- Resolver runtime blocker is cleared on server-test for generated `DefaultSubdomain` domains.
- Next backend candidate remains SSL external certificate store adapter or renewal scheduler after provider/store strategy is explicit.

Latest completed slice:

**BE-DOM-SSL-12 disabled certificate store config gate**: Done/Verified local 2026-05-20.

Goal:
- Add a narrow disabled-by-default certificate store config gate before any real ACME/provider/store implementation.
- Bind and validate `SslCertificateStore` options with safe provider/reference metadata only.
- Keep certificate body/key material and provider credentials out of appsettings, repo, tests, HTTP responses, queue rows, and PostgreSQL.

Implemented scope:
- Added `TenantService.Infrastructure.Ssl.SslCertificateStoreOptions` with `SectionName=SslCertificateStore`, default `Provider=Disabled`, and `ReferencePrefix=tenant-domains/ssl`.
- Updated Infrastructure DI to bind and validate `SslCertificateStoreOptions` with `ValidateOnStart`.
- Added disabled `SslCertificateStore` sections to Tenant Service production/development appsettings.
- Added RED/GREEN tests for options defaults, config shape, and DI binding.

Out of scope:
- No schema migration, route/API contract, runtime deploy, real ACME/provider integration, certificate body/key material, secure store adapter implementation, renewal scheduler/worker, operator UI, or edge/nginx reload.

Acceptance criteria:
- GitNexus status/impact is run before editing DI/config symbols; no HIGH/CRITICAL pre-edit risk is accepted without warning.
- RED/GREEN proves `SslCertificateStoreOptions` exists with disabled safe defaults.
- DI binds and validates the `SslCertificateStore` section at startup.
- Appsettings contain only disabled provider/reference metadata, not certificate/key material.
- Backend local verify, Docker compose config, and production material scan pass; runtime smoke can be skipped because no route/schema/provider runtime changed.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edit: AddTenantServiceInfrastructure LOW with no direct upstream callers/processes; SslIssuanceQueueOptions LOW as nearby config pattern.
RED: targeted SslCertificateStore tests failed because SslCertificateStoreOptions did not exist.
GREEN: targeted SslCertificateStore filter PASS 4/4 after adding options, DI binding, disabled appsettings section, and config/DI shape tests.
TenantService.Tests PASS 58/58.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
Production touched-file material scan PASS no certificate/private-key body terms.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 227/227.
Runtime smoke skipped because this slice changed only disabled options/config and did not change schema, route, provider runtime, or deploy target.
gitnexus detect-changes --scope all risk medium; affected flow AddTenantServiceInfrastructure -> DateTimeOffsetTypeHandler; dirty also includes pre-existing AGENTS.md/CLAUDE.md metadata changes.
```

Current stopping point:
- Disabled certificate store config gate is local-code verified on top of existing certificate reference metadata and renewal due fallback.
- Next backend slice can implement/wire a real external certificate store adapter behind `SslCertificateStore`, or design the renewal scheduler/worker around existing `ssl_renewal_due_at_utc` after provider/store strategy is explicit.

Latest completed slice:

**BE-DOM-SSL-11 renewal due fallback policy**: Done/Verified local 2026-05-20.

Summary:
- Tenant Service worker computes a safe default renewal due timestamp when an issuer returns `issued` with `ExpiresAt` but leaves `RenewalDueAt` null.
- Provider-supplied `RenewalDueAt` remains authoritative, failed issuance still persists null renewal metadata, and no schema/route/runtime deploy/real ACME/provider/certificate store/certificate body/key material/renewal worker/edge reload was added.
- Verify PASS: targeted handler RED/GREEN, TenantService.Tests 54/54, `git diff --check`, Docker compose config, production material scan, backend restore/build/test 223/223.

Previous completed slice:

**BE-DOM-SSL-10 certificate reference metadata foundation**: Done/Verified server-test 2026-05-20.

Goal:
- Implement the narrow storage-reference foundation approved by Lead after BE-DOM-SSL-09 gate: Tenant Service can persist only opaque certificate reference plus safe metadata after worker issuance.
- Keep certificate body, key material, ACME account key, provider token, DNS provider token, and edge reload secret out of PostgreSQL, durable queue rows, HTTP responses, repo, docs, tests, and logs.
- Preserve disabled issuer mode and avoid adding real ACME/provider/storage runtime yet.

Lead decision used for this slice:
- Production target remains an external secret/certificate store addressed by opaque reference.
- Server-test fallback remains disabled-only until a real store/provider is configured through gitignored runtime settings.
- Renewal metadata is stored on `platform.tenant_domains` as safe scheduling metadata; no renewal worker/event is added yet.

Implemented scope:
- Extended `SslCertificateIssuanceResult` with optional `CertificateReference`, `FingerprintSha256`, `NotBefore`, and `RenewalDueAt` metadata.
- Extended `ITenantDomainOperationsRepository.CompleteSslIssuanceAsync(...)` and handler wiring so only issued results persist safe reference metadata; failed results persist null reference metadata.
- Updated `DapperTenantDomainOperationsRepository` to clear reference metadata when SSL is re-queued and to persist only reference/fingerprint/timestamp metadata on completion.
- Added migration `0005_add_ssl_certificate_reference_metadata.sql` and `infrastructure/postgres/init.sql` mirror with `ssl_certificate_ref`, `ssl_fingerprint_sha256`, `ssl_not_before_utc`, `ssl_renewal_due_at_utc`, plus renewal query index.
- Added RED/GREEN tests for SQL shape, migration shape, handler metadata pass-through, and worker fake issuer result shape.

Out of scope:
- No certificate body/key material, ACME account key, provider token, DNS provider token, secure store implementation, edge/nginx reload, renewal worker, or real ACME call.

Acceptance criteria:
- GitNexus impact is run before editing handler/repository/shared SSL symbols; HIGH/CRITICAL pre-edit risk would block for warning.
- RED/GREEN proves repository/migration use only opaque reference + safe metadata and explicitly reject body/key column names.
- Worker remains the only execution path for issuer calls; HTTP request handler still only persists pending state and enqueues tenant/domain ids.
- Backend verify and Docker compose config pass; runtime smoke is skipped until a storage provider/fallback is explicitly configured.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: TenantDomainOperationsHandler LOW; ITenantDomainOperationsRepository LOW; DapperTenantDomainOperationsRepository LOW; DomainDnsSslStateResponse LOW; ISslCertificateIssuer UNKNOWN/not indexed, fallback file scope used.
RED: targeted TenantService tests failed because CompleteSslIssuanceAsync/SslCertificateIssuanceResult did not yet carry certificate reference metadata.
Targeted GREEN: DapperTenantRepositorySqlShapeTests + TenantDomainOperationsHandlerTests + SslIssuanceWorkerTests PASS 28/28.
TenantService.Tests PASS 53/53.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
Production-file material scan PASS no matches for certificate_pem/certificate_body/pem_body/private_key in touched runtime/migration files.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 222/222.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices.
Server-test preflight PASS; migration 0005 apply PASS with 4 metadata columns and renewal index present.
TenantService.Api publish/redeploy PASS; Docker-network health Tenant Service/API Gateway 200/200. Initial gateway health probe failed only because old alias `api-gateway` is absent; correct DNS name is `clinic-saas-api-gateway-smoke`.
Server-test disabled issuer smoke PASS: create tenant 201, DNS mark verified, /ssl-request 200, domain ssl_status failed with safe disabled-provider message, new reference metadata columns all null, queue completed 1.
Local publish artifact temp/codex-publish cleaned.
```

Current stopping point:
- Storage-reference metadata foundation is local and server-test verified.
- Next backend slice should plan/configure the real external certificate store provider/fallback before ACME issuance, or add renewal scheduling policy if provider remains deferred.

Latest completed slice:

**BE-DOM-SSL-09 secure certificate storage/provider runtime gate**: Done/Lead-decided 2026-05-20.

Gate result:
- Certificate body/key material and provider credentials must stay outside PostgreSQL, queue payloads, repo/docs/tests/logs, and HTTP responses.
- Tenant Service may persist only opaque reference plus safe issuer/expiry/fingerprint/renewal metadata.
- Production provider remains external secret/certificate store by reference; server-test stays disabled-only until explicit provider config exists.

**BE-DOM-SSL-08 durable queue configurable backoff/lease**: Done/Verified local 2026-05-20.

Goal:
- Make durable SSL queue retry/backoff/lease policy configurable before any real ACME/provider work.
- Keep current safe defaults and avoid adding schema, provider credentials, certificate/private key material, secure store, edge reload, or runtime deploy.

Implemented scope:
- Added `SslIssuanceQueueOptions` with safe defaults for `MaxAttempts`, `PollDelay`, `RetryDelay`, and `ProcessingLease`.
- Bound and validated `SslIssuanceQueue` options in Tenant Service Infrastructure DI with `ValidateOnStart`.
- Updated `DapperSslIssuanceQueue` to use options for retry reschedule delay, stale processing lease, max attempts, and poll delay.
- Added safe default config values to Tenant Service appsettings.
- Added RED/GREEN tests for options defaults and source-shape coverage that queue policy comes from options.

Out of scope:
- Real ACME/provider credential, certificate/private key body, secure certificate store, edge/nginx reload, renewal policy, operator UI, schema migration, and runtime deploy.

Acceptance criteria:
- GitNexus impact is run before editing queue/DI symbols; unknown SSL queue symbols fall back to scoped source review.
- RED/GREEN proves queue options exist with safe defaults and DI binds/validates the config section.
- Queue source no longer depends on hardcoded retry/lease/poll constants for durable policy.
- Backend verify and Docker compose config pass or blockers are recorded.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: DapperSslIssuanceQueue UNKNOWN, SslIssuanceBackgroundWorker UNKNOWN because new SSL queue symbols are not indexed; AddTenantServiceInfrastructure LOW. Fallback file scope used for queue source.
RED: targeted TenantService tests failed on missing SslIssuanceQueueOptions.
Targeted GREEN: SslIssuanceQueueOptions + SslIssuanceDurableQueueSqlShapeTests PASS 7/7.
TenantService.Tests PASS 52/52.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 221/221.
Runtime smoke skipped because this slice only moved existing local queue policy to config/defaults and did not change schema or deploy runtime.
```

Current stopping point:
- Durable SSL queue retry/backoff/lease policy is configurable locally with safe defaults and validated startup binding.
- Next backend slice should define secure certificate storage/provider runtime strategy before any real ACME or certificate material work.

Latest completed slice:

**BE-DOM-SSL-07 durable queue retry scheduling + stale recovery**: Done/Verified server-test 2026-05-20.

Goal:
- Prevent durable SSL jobs from getting stuck when the worker retries a job that is still marked `processing`.
- Recover stale `processing` jobs after worker crash/restart before claiming new work.
- Keep retry/dead-letter metadata safe: tenant id, domain id, attempt, safe error code, and timestamps only.

Implemented scope:
- Updated `DapperSslIssuanceQueue.EnqueueAsync(...)` so worker retry (`Attempt > 1`) reschedules an existing `processing` job to `queued` with `RetryDelay`, instead of no-oping because of active-job uniqueness.
- Updated `DapperSslIssuanceQueue.DequeueAsync(...)` to run stale recovery before claiming the next job.
- Stale `processing` jobs older than `ProcessingLease` now requeue with `processing_stale` when attempt is below max; max-attempt stale jobs are dead-lettered with `processing_stale`.
- Added `ix_ssl_issuance_jobs_processing_updated` to migration `0004_create_ssl_issuance_jobs.sql` and mirrored it in `infrastructure/postgres/init.sql`.
- Added RED/GREEN source-shape tests for retry reschedule, stale recovery, and the recovery index.
- Reapplied migration `0004` on server-test, redeployed TenantService.Api, and smoked stale recovery through the running hosted worker.

Out of scope:
- Real ACME/provider credential, certificate/private key body, secure certificate store, edge/nginx reload, renewal policy, operator UI, and configurable runtime backoff/lease options.

Acceptance criteria:
- GitNexus impact is run before editing queue/worker symbols; unknown symbols fall back to scoped source review.
- RED/GREEN proves retry enqueue cannot silently no-op while a job is still `processing`.
- RED/GREEN proves stale `processing` jobs have a recovery/dead-letter SQL path and an index.
- Runtime smoke proves a stale attempt below max is recovered and a max-attempt stale job is dead-lettered.
- Backend verify and Docker compose config pass or blockers are recorded.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: DapperSslIssuanceQueue UNKNOWN, ISslIssuanceQueue UNKNOWN, SslIssuanceBackgroundWorker UNKNOWN because new SSL queue symbols are not indexed; fallback file scope used.
RED: SslIssuanceDurableQueueSqlShapeTests failed on missing RetryDelay, ProcessingLease, and ix_ssl_issuance_jobs_processing_updated.
Targeted GREEN: SslIssuanceDurableQueueSqlShapeTests PASS 5/5.
TenantService.Tests PASS 50/50.
Server-test migration 0004 reapply PASS; expected SSL queue index count 4.
TenantService.Api publish Release PASS; server-test redeploy PASS; Tenant Service/API Gateway Docker-network health 200/200.
Runtime stale recovery smoke PASS: stale processing attempt 1 job completed as attempt 2 with processing_stale marker; stale processing attempt 3 job dead_letter:processing_stale; recovered domain SSL failed with disabled issuer safe message.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 219/219.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices.
```

Current stopping point:
- Durable SSL queue runtime now has basic retry scheduling and stale processing recovery verified on server-test.
- Next backend slice should choose secure certificate storage/provider runtime strategy before real ACME, or make queue backoff/lease settings configurable if keeping infra-only work.

Latest completed slice:

**BE-DOM-SSL-06 durable SSL queue server-test runtime smoke**: Done/Verified server-test 2026-05-20.

Goal:
- Apply Tenant Service migration `0004_create_ssl_issuance_jobs.sql` to server-test PostgreSQL.
- Redeploy current TenantService.Api so runtime uses `DapperSslIssuanceQueue`.
- Smoke `/ssl-request` durable enqueue, worker claim/complete, dead-letter, and tenant/role guards without adding real ACME/provider credentials or certificate/private key material.

Implemented scope:
- Loaded `deploy.local.ps1` in-session and confirmed backend env/SSH with preflight `-SkipPorts`.
- Applied migration `0004` to server-test PostgreSQL; verified `platform.ssl_issuance_jobs` table and expected indexes.
- Published current TenantService.Api Release output and redeployed `clinic-saas-tenant-service-smoke`.
- Smoked API Gateway -> Tenant Service `/ssl-request` with a generated tenant/domain fixture; DB-marked only the smoke domain DNS verified to satisfy issuance precondition.
- Verified durable queue happy path reached `completed` after worker processing with disabled issuer safe `failed` metadata.
- Verified guard negatives and a forced invalid queued job dead-lettered as `domains.validation`.

Out of scope:
- Real ACME/provider credential, certificate/private key body, secure certificate store, edge/nginx reload, renewal policy, operator UI, delayed retry/backoff scheduler, and stale `processing` recovery.

Acceptance criteria:
- Migration exists on server-test before Tenant Service worker polls the table.
- `/ssl-request` returns `pending` and creates a durable queue job.
- Worker claims and completes a valid queued job without storing certificate/private key/provider secret.
- Invalid queued work can move to `dead_letter` with a safe reason.
- Missing tenant, tenant mismatch, and wrong role guards remain verified.

Verify snapshot:
```txt
GitNexus status up-to-date.
No source symbol was edited in this runtime slice, so no new GitNexus symbol impact was required.
preflight -SkipPorts PASS for backend env/SSH; VITE_CLINIC_TENANT_ID remains PLACEHOLDER and was not needed for this backend slice.
Server-test PostgreSQL pre-check: platform.ssl_issuance_jobs missing.
Migration 0004 apply PASS; table has 10 columns and 3 expected indexes.
TenantService.Api publish Release PASS; server-test redeploy PASS; Tenant Service/API Gateway Docker-network health 200/200.
First smoke attempt FAIL: SQL JSON quoting did not mark DNS verified, so /ssl-request returned 400. Root cause was command quoting only; reran with heredoc SQL.
Gateway durable SSL smoke PASS: create tenant 201, DNS_MARK verified, /ssl-request 200, response pending, queue completed, domain SSL failed with disabled issuer safe message, missing tenant 400, tenant mismatch 403, wrong owner role 403, forced invalid queued job dead_letter:domains.validation.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 217/217.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices.
```

Current stopping point:
- BE-DOM-SSL-06 is server-test runtime verified. Durable queue schema exists and current Tenant Service runtime can enqueue, claim, complete, and dead-letter safe SSL jobs.
- Next backend slice should add stale `processing` recovery / retry scheduling before real ACME/provider work.

Latest completed slice:

**BE-DOM-SSL-05 durable SSL issuance queue foundation**: Done/Verified local 2026-05-20.

Goal:
- Move SSL issuance queue from process-local only toward PostgreSQL-backed durable queue semantics.
- Add claim/complete/dead-letter contract so jobs can survive process restart once migration is applied.
- Keep certificate/private key/provider credentials out of queue schema, logs, docs, and tests.

Implemented scope:
- Extended `ISslIssuanceQueue` with `CompleteAsync(...)` so workers can acknowledge successful processing.
- Added `DapperSslIssuanceQueue` behind the existing Application queue port; runtime DI now registers `ISslIssuanceQueue` as the Dapper queue.
- Added `0004_create_ssl_issuance_jobs.sql` migration with tenant/domain FKs, queued/processing/completed/dead_letter status constraint, active-job uniqueness, worker claim index, and audit index.
- Mirrored migration `0004` into `infrastructure/postgres/init.sql` for local Docker bootstrap parity.
- Updated `SslIssuanceBackgroundWorker` to call `CompleteAsync(...)` after successful processing while retaining retry/dead-letter behavior from BE-DOM-SSL-04.
- Added RED/GREEN tests for worker completion, migration SQL shape, Dapper queue `FOR UPDATE SKIP LOCKED` claim SQL, and DI runtime binding.

Out of scope:
- Applying migration to server-test/local database, runtime smoke, delayed exponential backoff, stale processing job recovery, operator UI, real ACME/provider credentials, certificate/private key storage, secure certificate store, and edge reload.

Acceptance criteria:
- GitNexus impact is run before editing queue/worker/DI/persistence symbols.
- RED/GREEN proves worker success completes a queue item and runtime DI no longer uses process-local queue.
- Migration and SQL shape contain only safe metadata: tenant id, domain id, status, attempt, safe error code, and timestamps.
- Backend verify and Docker compose config pass or blockers are recorded.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: AddTenantServiceInfrastructure LOW, IPostgreSqlConnectionFactory LOW; SslIssuanceBackgroundWorker/ISslIssuanceQueue not indexed so fallback source scope used.
RED: targeted SslIssuance tests failed on missing queue completion API before implementation.
Targeted GREEN: FullyQualifiedName~SslIssuance PASS 15/15.
TenantService.Tests PASS 48/48.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 217/217.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices; direct pre-edit BE-DOM-SSL-05 symbol impacts were LOW/UNKNOWN.
```

Current stopping point:
- BE-DOM-SSL-05 is local verified at code/schema-shape level. Runtime now expects migration `0004` before Tenant Service worker can query `platform.ssl_issuance_jobs`.
- Next backend slice should apply/deploy migration to server-test and smoke `/ssl-request` enqueue + worker claim/complete/dead-letter path, or add stale processing job recovery before deployment.

Latest completed slice:

**BE-DOM-SSL-04 SSL worker retry/dead-letter boundary**: Done/Verified local 2026-05-20.

Goal:
- Add a narrow retry/dead-letter boundary to the existing in-process SSL issuance worker after BE-DOM-SSL-03.
- Keep retry metadata safe: tenant id, domain id, attempt count, and safe reason only.
- Do not add durable queue storage, ACME credentials, certificate/private key material, secure certificate store, edge reload, or runtime deploy in this slice.

Implemented scope:
- Extended `SslIssuanceWorkItem` with `Attempt` metadata defaulting to `1`.
- Added `SslIssuanceDeadLetterItem` and `ISslIssuanceQueue.DeadLetterAsync(...)` as an Application-owned queue boundary.
- Updated `InMemorySslIssuanceQueue` to keep an in-process dead-letter queue for diagnostics/tests.
- Updated `SslIssuanceBackgroundWorker.ProcessOneAsync(...)` so transient exceptions requeue attempts 1-2 and attempt 3 dead-letters with safe exception type; handler validation failures dead-letter with safe error code.
- Added RED/GREEN tests for requeue and dead-letter behavior.

Out of scope:
- Durable queue/table/Redis/Kafka, retry backoff scheduling, process-restart recovery, provider credential setup, certificate body/private key storage, secure certificate store, nginx/edge reload, and server-test runtime deploy.

Acceptance criteria:
- GitNexus impact is run before editing worker/queue/DI/handler symbols.
- RED/GREEN tests prove transient worker failure requeues with incremented attempt and max-attempt failure goes to dead-letter.
- Queue/dead-letter payloads contain no provider secret, certificate body, or private key.
- Backend verify commands pass or blockers are recorded.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: TenantDomainOperationsHandler LOW, AddTenantServiceInfrastructure LOW; SslIssuanceBackgroundWorker/ISslIssuanceQueue not indexed so fallback source scope used.
RED: targeted SslIssuanceWorkerTests failed on missing SslIssuanceWorkItem.Attempt, 3-arg constructor, and InMemorySslIssuanceQueue.TryDequeueDeadLetter.
Targeted GREEN: SslIssuanceWorkerTests PASS 5/5.
TenantService.Tests PASS 45/45.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 214/214.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices; direct pre-edit BE-DOM-SSL-04 symbol impacts were LOW/UNKNOWN.
```

Current stopping point:
- BE-DOM-SSL-04 is local verified. The current worker now has a safe in-memory retry/dead-letter boundary, but it is still process-local and non-durable.
- Next SSL slice should choose durable queue/retry persistence or secure certificate storage/provider runtime strategy before adding real ACME credentials or server-test deploy.

Latest completed slice:

**BE-DOM-SSL-03 SSL issuance queue + hosted worker boundary**: Done/Verified local 2026-05-20.

Goal:
- Add a safe background execution boundary for SSL issuance requests after BE-DOM-SSL-02.
- Keep HTTP request handlers from running ACME/provider work directly; they only persist pending state and enqueue a small tenant/domain job.
- Keep the worker local/in-memory for this slice; no real ACME provider, certificate body/private key, distributed queue, retry scheduler, or edge reload.

Implemented scope:
- Added Tenant Service Application `ISslIssuanceQueue` and `SslIssuanceWorkItem` carrying only tenant/domain ids.
- Added Infrastructure `InMemorySslIssuanceQueue` backed by `Channel<T>`.
- Added `SslIssuanceBackgroundWorker` hosted service that creates a DI scope and calls `TenantDomainOperationsHandler.ProcessPendingSslIssuanceAsync(...)` per queued item.
- Wired tenant/internal `/ssl-request` routes to enqueue only after pending-state persistence succeeds; no `Task.Run` and no direct `ISslCertificateIssuer` call in endpoint code.
- Registered queue singleton and hosted worker in Tenant Service Infrastructure DI.
- Added TDD coverage for queue enqueue/dequeue, worker scoped handler execution, and source scan proving endpoint enqueue/no `Task.Run`.

Out of scope:
- Durable queue/Kafka/Redis, retry backoff/dead-letter persistence, real ACME/provider credentials, secure certificate storage implementation, certificate/private key material, nginx/edge reload, and server-test runtime deploy.

Acceptance criteria:
- GitNexus impact is run before editing DI/handler/endpoint symbols.
- RED/GREEN tests prove the queue carries only tenant/domain ids and the worker invokes `ProcessPendingSslIssuanceAsync(...)`.
- Request path never uses `Task.Run` and does not call `ISslCertificateIssuer`.
- Backend verify commands pass or blockers are recorded.

Verify plan:
```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe test backend\services\tenant-service\tests\TenantService.Tests\TenantService.Tests.csproj --filter "FullyQualifiedName~SslIssuance"
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Current stopping point:
- BE-DOM-SSL-03 is local verified. Tenant Service now has a safe in-process background boundary for SSL pending work, but it is not a production durable queue.
- Next SSL slice should decide durable queue/retry/dead-letter and secure certificate storage/provider runtime strategy before adding real ACME credentials.

Done summary:
- RED targeted test failed on missing `TenantService.Infrastructure.Ssl` queue/worker namespace.
- First GREEN attempt exposed DI constructor selection gap: worker used the disabled issuer because handler lacked a DNS+issuer constructor; added constructor so scoped DI can inject `ISslCertificateIssuer`.
- In-memory queue is intentionally process-local and not durable; this is a worker boundary slice only.
- No certificate/private key body, provider token, account key, domain secret, host/IP, or connection string was added to source/docs/tests.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: AddTenantServiceInfrastructure LOW, TenantDomainOperationsHandler LOW; RequestSslIssuanceAsync method target not indexed.
RED: targeted TenantService tests failed on missing TenantService.Infrastructure.Ssl namespace/types.
Targeted GREEN: FullyQualifiedName~SslIssuance PASS 10/10.
TenantService.Tests PASS 43/43.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 212/212.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices; direct pre-edit BE-DOM-SSL-03 symbol impacts were LOW/UNKNOWN.
```

Latest completed slice:

**BE-DOM-SSL-02 ACME/provider orchestration boundary**: Done/Verified local 2026-05-20.

Goal:
- Add an Application-owned SSL issuer/provider port and worker-callable orchestration method after BE-DOM-SSL-01.
- Keep HTTP `/ssl-request` behavior as pending-state only; it must not call ACME/provider code or start background work.
- Persist only safe SSL metadata (`ssl_status`, `ssl_issuer`, `expires_at_utc`, `status_message`) and keep certificate/private key material outside repository/docs/logs/tests.

Implemented scope:
- Added Tenant Service Application-owned `ISslCertificateIssuer` port with request/result metadata and disabled default issuer.
- Added `TenantDomainOperationsHandler.ProcessPendingSslIssuanceAsync(...)` as a worker-callable boundary; no HTTP endpoint maps this method.
- Preserved `/ssl-request` pending-only behavior and added regression coverage proving it does not invoke the issuer provider.
- Added repository persistence for worker result metadata only: `ssl_status`, `ssl_issuer`, `expires_at_utc`, `status_message`.
- Registered the disabled issuer in Tenant Service Infrastructure DI.
- Added TDD coverage for pending+verified success, non-pending validation/no issuer call, metadata-only SQL shape, and endpoint metadata fake updates.

Out of scope:
- Real ACME account registration, provider credentials/tokens, private key/certificate body handling, edge/nginx reload, queue/channel implementation, hosted service scheduling, and runtime deploy.
- API Gateway/frontend/Figma changes.

Acceptance criteria:
- GitNexus impact is run before touching handler/repository/DI symbols.
- RED/GREEN proves request handler keeps pending-only behavior and does not invoke the SSL issuer.
- RED/GREEN proves a separate worker-callable Application method calls the issuer port only for DNS `verified` + SSL `pending` state and persists safe result metadata.
- Repository SQL does not add certificate/private key persistence.
- Backend verify commands pass or blockers are recorded.

Verify plan:
```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe test backend\services\tenant-service\tests\TenantService.Tests\TenantService.Tests.csproj --filter "FullyQualifiedName~TenantDomainOperationsHandlerTests|FullyQualifiedName~DapperTenantRepositorySqlShapeTests"
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Done summary:
- RED targeted tests failed on missing `ISslCertificateIssuer`, `SslCertificateIssuanceRequest`, and `SslCertificateIssuanceResult`.
- GREEN implementation keeps request handlers free of ACME/provider calls and exposes a separate Application method intended for a future hosted worker.
- No certificate/private key body, provider token, account key, domain secret, host/IP, or connection string was added to source/docs/tests.
- No migration was needed because existing SSL metadata columns cover this boundary.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edits: TenantDomainOperationsHandler LOW, ITenantDomainOperationsRepository LOW, DapperTenantDomainOperationsRepository LOW, MapTenantDomainOperationsEndpoints LOW, AddTenantServiceInfrastructure LOW.
RED: targeted TenantService tests failed on missing ISslCertificateIssuer/SslCertificateIssuanceRequest/SslCertificateIssuanceResult.
Targeted GREEN: TenantDomainOperationsHandlerTests + DapperTenantRepositorySqlShapeTests PASS 22/22.
TenantService.Tests PASS 40/40.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 209/209.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices; BE-DOM-SSL-02 direct symbol impacts were LOW before edit.
```

Current stopping point:
- BE-DOM-SSL-02 is local verified. It creates the orchestration seam for a future worker/provider but does not perform real ACME issuance.
- Next SSL slice should choose a real secure certificate storage/runtime strategy before adding hosted scheduling or provider credentials.

Latest completed slice:

**BE-DOM-SSL-01 SSL issuance pending-state boundary**: Done/Verified server-test 2026-05-20.

Goal:
- Define the first safe SSL/ACME automation slice after DNS retry is verified.
- Keep the slice boundary explicit before adding provider code, certificate storage, renewal logic, or background execution.
- Prevent request handlers from starting certificate issuance fire-and-forget.

Implemented scope:
- Added Tenant Service request path to mark SSL state `pending` only after DNS is `verified`.
- Added public tenant-scoped and internal Tenant Service routes at `/domains/{domainId}/ssl-request` with `DomainsWrite`; no ACME/provider call is made.
- Added API Gateway forward route for tenant-scoped `/domains/{domainId}/ssl-request` so FE/Owner Admin can use the gateway path instead of direct Tenant Service.
- Added repository persistence for safe SSL metadata only: `ssl_status`, `ssl_issuer = null`, `expires_at_utc = null`, and `status_message`.
- Added TDD coverage for verified DNS success, unverified DNS validation, route metadata, and SQL shape proving no certificate/private key persistence.

Done summary:
- RED targeted test failed because `TenantDomainOperationsHandler.RequestSslIssuanceAsync` did not exist.
- GREEN implementation validates tenant/domain ids, loads persisted domain state, requires DNS `verified`, and persists only `ssl_status=pending` plus safe status message.
- Request handlers do not call ACME/provider code and do not start background work.
- No migration was needed because existing DNS/SSL columns already cover this pending-state boundary.
- No secret, host/IP, connection string, certificate body, or private key was added.
- Current TenantService.Api and ApiGateway.Api were published/redeployed to server-test; gateway smoke passed happy path and guard negatives.

Out of scope until separate approval:
- Real ACME account registration, real provider token/credentials, private key material, nginx/edge reload, public IP/domain values, destructive schema changes, and production certificate deployment.
- Frontend changes and Figma changes.
- Any fire-and-forget `Task.Run` from HTTP endpoints or application handlers.

Likely files/areas if implementation is approved:
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/**` only if metadata schema extension is required and approved
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- Runtime scripts/docs only if env names or deployment behavior changes.

Acceptance criteria:
- GitNexus impact is run before editing `TenantDomainOperationsHandler`, repository interfaces, repository implementations, DI, endpoint maps, or any shared contract.
- TDD RED/GREEN covers SSL pending/success/failure metadata mapping before production code.
- Certificate/private key material is represented only through secure boundary names and is never serialized into repo docs/logs/tests.
- Tenant guard negatives remain covered: missing tenant, tenant mismatch, wrong role, unknown domain.
- DNS verified/pending states are respected; SSL issuance cannot proceed for an unknown domain or invalid tenant context.
- Request handlers do not call ACME/provider code directly and do not launch background work directly.

Verify snapshot:
```txt
GitNexus impact before edits: TenantDomainOperationsHandler LOW, ITenantDomainOperationsRepository LOW, DapperTenantDomainOperationsRepository LOW, MapTenantDomainOperationsEndpoints LOW.
RED: targeted RequestSslIssuanceAsync tests failed on missing handler method.
Targeted GREEN: 4/4 PASS for handler success/validation, route metadata, and SQL shape.
git diff --check PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 205/205.
TenantService.Api and ApiGateway.Api publish Release PASS; server-test redeploy PASS.
Gateway /ssl-request smoke PASS: health 200, create tenant 201, ssl-request 200, sslSafe YES, missing tenant 400, tenant mismatch 403, wrong owner role 403, unknown domain 404, DNS-not-verified 400.
gitnexus detect-changes --scope all pending after docs update; expected high/critical because full dirty worktree spans DNS/SSL runtime/docs symbols.
```

Current stopping point:
- BE-DOM-SSL-01 is server-test verified for pending-state only.
- Smoke inserted a generated dev tenant/domain and mutated only that generated fixture for DNS verified/unverified checks; ids are intentionally not logged.
- Real ACME issuance, certificate storage, renewal worker, and edge/nginx reload remain out of scope until a separate slice.

Latest completed slice before this:

**BE-DOM-DNS-05 server-test DNS retry runtime smoke**: Done/Verified server-test 2026-05-20.

Done summary:
- Published current TenantService.Api Release output and redeployed `clinic-saas-tenant-service-smoke` on server-test.
- Verified Tenant Service and API Gateway health from inside Docker network with curl container.
- Gateway smoke created a safe generated tenant/domain, listed domains, retried DNS, and read SSL/status back.
- Generated domain was intentionally non-public; `SystemDnsVerificationProvider` mapped lookup failure to safe persisted `failed` DNS/record snapshot with message.
- Guard negatives passed: missing tenant `400`, tenant mismatch `403`, wrong owner role `403`, unknown domain `404`.
- Tenant/domain ids, host/IP, connection strings, tokens, and secrets were not logged.
- Local publish artifact was cleaned and remote `/tmp` upload zip was removed by deploy script.

Verify snapshot:
```txt
deploy.local.ps1 loaded; preflight -SkipPorts: service env PRESENT, SSH PASS, VITE_CLINIC_TENANT_ID PLACEHOLDER.
TenantService.Api publish Release PASS.
server-test Tenant Service redeploy PASS.
Docker-network health: Tenant Service 200, API Gateway 200.
Gateway DNS retry smoke PASS: create tenant 201, list domains 200, retry DNS 200, ssl-status 200.
Provider snapshot read-back PASS: retry dnsStatus failed, record status failed, retry message present, status message read-back present.
Negative guards PASS: missing tenant 400, tenant mismatch 403, wrong owner role 403, unknown domain 404.
```

Next active goal:
- Plan SSL/ACME issuance adapter separately: certificate storage, renewal/failure persistence, background execution boundary, and no private key/secret in repo/docs/log.
- Keep DNS retry as verified baseline; do not add fire-and-forget work from request handlers.

Likely files/areas for next slice:
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/**`
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- Runtime scripts/docs only if env or service deployment changes.

Latest completed slice before this:

**BE-DOM-DNS-04 System DNS lookup adapter**: Done/Verified local 2026-05-20.

Done summary:
- RED/GREEN added `SystemDnsVerificationProviderTests` with fake DNS lookup; no test depends on network.
- Tenant Service Infrastructure now implements `SystemDnsVerificationProvider` behind `IDnsVerificationProvider`.
- Adapter uses injectable `IDnsLookupClient`; production `SystemDnsLookupClient` uses `System.Net.Dns` and does not need provider secrets/tokens.
- CNAME canonical/alias match maps to `verified`; mismatch maps to `propagating`; lookup exceptions map to safe `failed` record snapshot and message.
- Infrastructure DI registers `IDnsLookupClient` and `IDnsVerificationProvider`; handler has a provider constructor so runtime uses adapter when Infrastructure is loaded.
- Targeted adapter tests PASS 2/2, TenantService.Tests PASS 33/33, backend restore/build/test PASS 201/201.
- `gitnexus detect-changes --scope all` risk high because DNS retry and DI touch 14 indexed flows; no runtime smoke was run because no safe generated test domain/tenant fixture was created in this slice.

Previous next active goal:
- Run a server-test runtime smoke for the current DNS retry path with a safe generated tenant/domain, or plan SSL/ACME issuance adapter separately.
- Runtime smoke must load `deploy.local.ps1`, use API Gateway/Tenant Service route, verify happy path plus missing tenant/header, tenant mismatch, wrong role, and avoid logging tenant ids/domain ids/secrets.
- SSL/ACME work remains out of scope until a separate slice defines certificate storage, renewal, failure persistence, and background execution.

Likely files/areas for next slice:
- Runtime smoke scripts/commands only if smoke is chosen.
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/**`
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- Runtime docs/scripts only if a required env changes.

Acceptance criteria for next slice:
- If runtime smoke: register/read-back/retry/status prove DNS retry persists provider snapshot through API Gateway and tenant guard negatives pass.
- If SSL plan/code: no private keys/secrets in repo; adapter is behind Application-owned port; no fire-and-forget from request handler.
- Existing public resolver/domain management tests remain green.

Verify plan:
```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Latest completed slice before this:

**BE-DOM-DNS-03 DNS verification provider port**: Done/Verified local 2026-05-20.

Done summary:
- RED/GREEN added an Application-owned `IDnsVerificationProvider` port plus `DnsVerificationRequest`/`DnsVerificationResult`.
- `TenantDomainOperationsHandler.RetryDnsAsync` now loads the current domain state, asks the provider port for a normalized DNS verification snapshot, then passes that snapshot to repository persistence.
- The default provider is an internal pending/propagating implementation; it does not call real DNS, use provider credentials, start background work, or change public API contracts.
- `DapperTenantDomainOperationsRepository.RetryDnsAsync` now persists `dns_status`, `dns_records`, and `status_message` from provider result through parameterized JSONB.
- Targeted provider test PASS 1/1, TenantService.Tests PASS 31/31, backend restore/build/test PASS 199/199.
- `gitnexus detect-changes --scope all` risk high because the `RetryDnsAsync` contract touches 13 indexed flows; blast radius is limited to Tenant Service DNS retry persistence and test fakes in this slice.

Previous next active goal:
- Choose either a real DNS lookup adapter behind `IDnsVerificationProvider` or a server-test runtime smoke for the persisted retry path.
- Real adapter must not commit provider secrets/IPs/tokens and must map external failures to structured provider-unavailable/domain errors.
- Keep ACME/SSL issuance, certificate storage, queue/background worker, and production edge/nginx changes out of scope until separately planned.

Likely files/areas for next slice:
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/**`
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- Runtime scripts/docs only if a required env changes.

Acceptance criteria for next slice:
- DNS lookup adapter stays behind `IDnsVerificationProvider`; request handler does not call external DNS directly.
- Provider unavailable, verified, propagating, unknown domain, tenant guard, and wrong role paths are covered by tests or API smoke.
- Existing public resolver and domain management tests remain green.

Verify plan:
```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Latest completed slice before this:

**BE-DOM-DNS-02 DNS retry record snapshot hardening**: Done/Verified local 2026-05-20.

Done summary:
- RED/GREEN added a SQL-shape regression test for `DapperTenantDomainOperationsRepository.RetryDnsAsync`.
- `RetryDnsAsync` now rebuilds the persisted CNAME `dns_records` snapshot on retry instead of preserving a stale existing JSON array.
- Retry state remains tenant-scoped and parameterized: `retry_count`, `last_checked_at_utc`, `next_retry_at_utc`, `dns_status`, `status_message`, and DNS record status now update together.
- Targeted SQL-shape tests PASS 2/2, TenantService.Tests PASS 30/30, backend restore/build/test PASS 198/198.
- No DNS provider lookup, ACME/SSL issuance, queue/background worker, runtime smoke, or public contract change was added in this slice.

Previous next active goal:
- Define the next DNS/SSL slice: add an Application-owned DNS provider lookup port with fake provider tests, or run server-test runtime smoke for the persisted retry path.
- Keep Tenant Service as owner of `platform.tenant_domains`; Domain Service/API Gateway stay API-forwarding/contract boundaries, not direct DB readers.
- Do not introduce real provider credentials, ACME account setup, certificate storage, or background workers until the provider-port contract is explicitly planned.

Likely files/areas for next slice:
- `backend/services/tenant-service/src/TenantService.Application/Domains/**`
- `backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantDomainOperationsRepository.cs`
- `backend/services/tenant-service/tests/TenantService.Tests/**`
- `backend/services/domain-service/tests/DomainService.Tests/**` only if Domain Service contract pass-through changes.

Acceptance criteria for next slice:
- Provider lookup behavior is behind an Application-owned port and test fake; request handler does not call external DNS directly.
- Missing tenant, tenant mismatch, wrong role, unknown domain, provider unavailable, and verified/propagating paths are covered by targeted tests or smoke.
- Existing public resolver and domain management tests remain green.

Verify plan:
```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Latest completed slice before this:

**BE-DOM-DNS-01 deterministic DNS retry clock**: Done/Verified local 2026-05-19.

Done summary:
- RED/GREEN added a configurable `TimeProvider` overload to `TenantDomainOperationsHandler`.
- `RetryDnsAsync` now writes retry timestamps from the configured clock instead of direct `DateTimeOffset.UtcNow`, making audit/test behavior deterministic.
- Targeted handler tests PASS 12/12, TenantService.Tests PASS 29/29, backend restore/build/test PASS 197/197.
- No DNS provider lookup, ACME/SSL issuance, queue/background worker, or runtime smoke was added in this slice.

Previous next active goal:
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
