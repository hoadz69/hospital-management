# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-NOTIFICATION-DELIVERY-OUTBOX-01 - Implemented/source-local/no-test.**

Goal:
- Tạo delivery outbox provider-free cho Notification Service để test-probe queue một delivery intent theo từng channel mà chưa gọi Email/SMS/Zalo provider.

Why now:
- Notification preferences/test-probe đã có persistence và in-app materialization.
- Provider worker cần hàng chờ tenant-scoped trước khi có SMTP/SMS/Zalo runtime config thật.
- Slice này đóng provider-readiness gap mà không cần gọi provider thật hoặc bật background worker.

Out of scope:
- Không tạo worker claim/send.
- Không gọi Email/SMS/Zalo provider thật.
- Không thêm FE wiring mới.
- Không runtime migration apply/server smoke.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Product Slice

Clinic Admin bấm test notification trong Notification Preferences. Hệ thống vẫn ghi probe/audit như hiện tại, đồng thời queue delivery intent provider-free cho từng channel đã chọn để worker/provider slice sau có hàng chờ tenant-scoped.

### Slide 2 - Backend Boundary

Notification Service sở hữu bảng `notification.tenant_notification_delivery_outbox`. API Gateway không cần route mới trong slice này; route test-probe hiện có vẫn là entrypoint và Notification Service tự ghi outbox trong transaction. Không service nào khác đọc DB Notification trực tiếp.

### Slide 3 - Persistence Design

Tạo migration:
- `backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0004_create_tenant_notification_delivery_outbox.sql`

Table:
- `id uuid primary key`
- `tenant_id uuid not null`
- `source_type text not null`
- `source_id uuid not null`
- `event_id text not null`
- `event_label text not null`
- `channel text not null`
- `digest_mode text not null`
- `quiet_hours_enabled boolean not null`
- `provider_payload_json jsonb not null`
- `status text not null`
- `actor_id text null`
- `correlation_id text null`
- `created_at_utc timestamptz not null`
- `claimed_at_utc timestamptz null`
- `completed_at_utc timestamptz null`
- `last_error text null`

Index path:
- worker claim path: `(tenant_id, channel, status, created_at_utc)` where status is queued.
- tenant ops history: `(tenant_id, created_at_utc desc)`.
- trace from source probe: `(tenant_id, source_type, source_id)`.

### Slide 4 - Application Contract

No shared API contract change. `RegisterTenantNotificationTestProbeRequest` remains unchanged; handler already validates event/channel/digest/audit reason. Repository now materializes one delivery outbox row per normalized channel using the validated probe response.

### Slide 5 - API Routes

Existing route only:
- Notification Service `POST /api/tenants/{tenantId}/notifications/test-probes`
- API Gateway already forwards the same route and enforces tenant/Clinic Admin guard.

### Slide 6 - File Plan

Create backend:
- `backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0004_create_tenant_notification_delivery_outbox.sql`

Modify backend:
- `backend/services/notification-service/src/NotificationService.Infrastructure/Persistence/DapperTenantNotificationRepository.cs`

### Slide 7 - Acceptance

- Migration creates tenant-owned outbox table with channel/event/digest/status constraints and worker query indexes.
- Test-probe persistence inserts one provider-free outbox row per selected channel in the same transaction as probe and audit writes.
- Existing in-app inbox materialization remains unchanged.
- No provider worker, provider delivery call, or Gateway DB access is added.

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
- Commit message: `feat(notifications): queue delivery outbox probes`
- Stage only expected source/docs files.
- Do not stage dirty owner metadata `AGENTS.md` / `CLAUDE.md` unless it becomes part of explicit task, which it is not.
- Do not push.

## Full Team Execution Queue

| Order | Slice | Lane | Acceptance | Guard |
|---:|---|---|---|---|
| 1 | `BE-REPORTS-EXPORT-AUDIT-01` | Backend/API/DB | Persist tenant-scoped export audit request. | GitNexus impact + `git diff --check`; no tests/build. |
| 2 | `FE-CAD-REPORTS-EXPORT-AUDIT-WIRE-01` | Frontend/API wiring | Reports export calls audit API before local CSV, with fallback. | Source review + `git diff --check`; no FE build. |
| 3 | `BE-NOTIFICATION-DELIVERY-OUTBOX-01` | Backend/API | Done source-local: record notification delivery outbox rows without real provider delivery. | GitNexus impact + `git diff --check`; no runtime provider smoke. |
| 4 | `BE-BILLING-REFUND-PROVIDER-READY-01` | Backend/API | Extend refund ledger toward provider worker readiness without calling payment provider. | GitNexus impact + `git diff --check`; no payment smoke. |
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
- `BE-NOTIFICATION-DELIVERY-OUTBOX-01` is source-local in this loop and pending one-loop commit.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
