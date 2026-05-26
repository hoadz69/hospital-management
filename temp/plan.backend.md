# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-BILLING-REFUND-PROVIDER-READY-01 - Implemented/source-local/no-test.**

Goal:
- Tạo refund provider outbox provider-free cho Billing Service để refund operation request queue một intent payment-provider an toàn mà chưa gọi provider thật.

Why now:
- Billing refund operation request và refund ledger đã có persistence.
- Payment provider worker cần hàng chờ tenant-scoped trước khi có credential/provider runtime thật.
- Slice này đóng provider-readiness gap mà không cần payment reversal, webhook, settlement mutation hoặc worker.

Out of scope:
- Không tạo worker claim/send.
- Không gọi payment provider thật.
- Không xử lý webhook/settlement.
- Không thêm FE wiring mới.
- Không runtime migration apply/server smoke.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Product Slice

Owner Admin gửi refund request cho một invoice. Hệ thống vẫn ghi operation-intent và refund ledger như hiện tại, đồng thời queue một provider outbox row an toàn để payment-provider worker slice sau có hàng chờ tenant-scoped.

### Slide 2 - Backend Boundary

Billing Service sở hữu bảng `billing.refund_provider_outbox`. API Gateway không cần route mới trong slice này; route refund request hiện có vẫn là entrypoint và Billing Service tự ghi outbox trong transaction. Không service nào khác đọc DB Billing trực tiếp.

### Slide 3 - Persistence Design

Tạo migration:
- `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0005_create_billing_refund_provider_outbox.sql`

Table:
- `id uuid primary key`
- `tenant_id uuid not null`
- `operation_request_id uuid not null`
- `refund_ledger_id uuid not null`
- `invoice_id uuid not null`
- `provider_payload_json jsonb not null`
- `status text not null`
- `provider_reference text null`
- `attempt_count integer not null`
- `next_attempt_at_utc timestamptz null`
- `created_at_utc timestamptz not null`
- `updated_at_utc timestamptz not null`
- `claimed_at_utc timestamptz null`
- `completed_at_utc timestamptz null`
- `last_error text null`

Index path:
- worker claim path: `(tenant_id, status, next_attempt_at_utc, created_at_utc)` where status is queued.
- tenant ops history: `(tenant_id, created_at_utc desc)`.
- trace from refund ledger: `(refund_ledger_id)`.

### Slide 4 - Application Contract

No shared API contract change. `TenantBillingOperationRequest` remains unchanged; handler already validates tenant, invoice id, requestedBy, and reason. Repository now materializes one refund provider outbox row after ledger creation using safe payload derived from persisted operation/ledger data.

### Slide 5 - API Routes

Existing route only:
- Billing Service `POST /api/owner/tenants/{tenantId}/billing/refund-requests`
- API Gateway already forwards the same route and enforces Owner Super Admin guard.

### Slide 6 - File Plan

Create backend:
- `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0005_create_billing_refund_provider_outbox.sql`

Modify backend:
- `backend/services/billing-service/src/BillingService.Infrastructure/Persistence/DapperTenantBillingOperationRequestRepository.cs`

### Slide 7 - Acceptance

- Migration creates tenant-owned refund provider outbox table with FK/unique/status/attempt constraints and worker query indexes.
- Refund request persistence inserts one provider-free outbox row in the same transaction as operation request and refund ledger writes.
- Existing refund ledger list/read behavior remains unchanged.
- No payment provider call, webhook handling, worker, or Gateway DB access is added.

### Slide 8 - Verify Plan Under Owner No-Test Override

Run allowed checks only:
- `git diff --check`
- `gitnexus status`
- `gitnexus impact` before modifying existing symbols.
- `gitnexus detect-changes --scope all` before commit if available.

Skipped by instruction:
- `dotnet test`
- `dotnet build`
- migration apply
- backend runtime smoke
- FE typecheck/build/browser smoke

### Slide 9 - Commit Plan

One loop commit after backend + frontend + docs handoff are source-local:
- Commit message: `feat(billing): queue refund provider outbox`
- Stage only expected source/docs files.
- Do not stage dirty owner metadata `AGENTS.md` / `CLAUDE.md` unless it becomes part of explicit task, which it is not.
- Do not push.

## Full Team Execution Queue

| Order | Slice | Lane | Acceptance | Guard |
|---:|---|---|---|---|
| 1 | `BE-REPORTS-EXPORT-AUDIT-01` | Backend/API/DB | Persist tenant-scoped export audit request. | GitNexus impact + `git diff --check`; no tests/build. |
| 2 | `FE-CAD-REPORTS-EXPORT-AUDIT-WIRE-01` | Frontend/API wiring | Reports export calls audit API before local CSV, with fallback. | Source review + `git diff --check`; no FE build. |
| 3 | `BE-NOTIFICATION-DELIVERY-OUTBOX-01` | Backend/API | Done source-local: record notification delivery outbox rows without real provider delivery. | GitNexus impact + `git diff --check`; no runtime provider smoke. |
| 4 | `BE-BILLING-REFUND-PROVIDER-READY-01` | Backend/API | Done source-local: queue refund provider outbox without calling payment provider. | GitNexus impact + `git diff --check`; no payment smoke. |
| 5 | `BE-WCMS-PUBLISH-RESTORE-RUNTIME-READY-01` | Backend/DevOps docs | Document/prepare safe seeded restore cleanup path before future runtime smoke. | Docs/source review only. |

## Implementation Rules

- Tenant-owned data must always filter/write by tenant id.
- Clinic Admin remains tenant-scoped; Owner cross-tenant only where explicit.
- API Gateway must remain forward-only and must not query service DBs.
- Raw SQL must be parameterized.
- Multi-row writes must have explicit transaction boundary when more than one write exists.
- No secret, IP, connection string, token, or private key in repo/docs/log.
- No push.
- No screenshot/log/generated artifact in commit.

## Current Stopping Point

- `BE-CAT-STAFF-SCHEDULE-AUDIT-01` committed at `0e641fc`.
- `FE-CAT-STAFF-SCHEDULE-AUDIT-WIRE-01` committed at `1c51bcf`.
- `BE-REPORTS-EXPORT-AUDIT-01` and paired FE wiring committed at `b51dd81`.
- `BE-NOTIFICATION-DELIVERY-OUTBOX-01` committed at `0aeda2a`.
- `BE-BILLING-REFUND-PROVIDER-READY-01` is source-local in this loop and pending one-loop commit.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
