# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-20

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**BE-DOM-SSL-11 renewal due fallback policy**: Done/Verified local 2026-05-20.

Goal:
- Add a narrow renewal scheduling fallback after the certificate-reference metadata foundation: when an issuer returns `issued` with `ExpiresAt` but leaves `RenewalDueAt` null, Tenant Service should persist a safe default renewal due timestamp.
- Keep provider-supplied `RenewalDueAt` authoritative.
- Preserve failed issuance behavior with null renewal metadata and avoid adding schema, routes, runtime deploy, real ACME/provider, certificate store, renewal worker, or edge reload.

Implemented scope:
- Updated `TenantDomainOperationsHandler.ProcessPendingSslIssuanceAsync(...)` so issued results without provider renewal metadata persist `ExpiresAt - 14 days` into existing `ssl_renewal_due_at_utc`.
- Kept provider-provided renewal due values unchanged.
- Kept failed issuance results clearing/nulling reference metadata and renewal metadata.
- Added/updated targeted handler tests for the fallback, provider override, and failed-result null behavior.

Out of scope:
- No schema migration, route/API contract, runtime deploy, real ACME/provider integration, certificate body/key material, secure store provider, renewal scheduler/worker, operator UI, or edge/nginx reload.

Acceptance criteria:
- GitNexus impact is run before editing the handler; no HIGH/CRITICAL pre-edit risk is accepted without warning.
- RED/GREEN proves issued-with-expiry/no-renewal persists `ExpiresAt - 14 days`.
- Provider-supplied renewal due remains authoritative.
- Failed issuance does not persist renewal due metadata.
- Backend local verify, Docker compose config, and material scan pass; runtime smoke can be skipped because no runtime config/route/schema changed.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact before edit: TenantDomainOperationsHandler MEDIUM with 12 direct test callers and no HIGH/CRITICAL warning; SslCertificateIssuanceResult UNKNOWN/not indexed, fallback file scope used.
RED: targeted handler test failed because issued result without provider RenewalDueAt persisted null.
GREEN: targeted TenantDomainOperationsHandlerTests PASS 19/19 after adding ExpiresAt - 14 days fallback while preserving provider-supplied renewal due and failed-result null metadata.
TenantService.Tests PASS 54/54.
git diff --check PASS, LF/CRLF warnings only.
docker compose -f infrastructure\docker\docker-compose.dev.yml config PASS.
Touched-file material scan PASS no certificate/private-key body terms.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore PASS, 0 warnings/errors.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build PASS 223/223.
Runtime smoke skipped because this slice changed only local worker metadata policy and did not change schema, route, runtime config, or deploy target.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices.
```

Current stopping point:
- Renewal due fallback policy is local-code verified on top of existing certificate reference metadata.
- Next backend slice should plan/configure the real external certificate store provider/fallback before ACME issuance, or design the renewal scheduler/worker around existing `ssl_renewal_due_at_utc` after provider/store strategy is explicit.

Latest completed slice:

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
