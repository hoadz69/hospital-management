# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ đã chuyển sang `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-CAT-STAFF-SCHEDULE-AUDIT-01 — Implemented/source-local/no-test.**

Goal:
- Ghi audit provider-free khi Clinic Admin cập nhật lịch làm việc và danh sách dịch vụ được gán cho nhân sự, trong cùng transaction với thao tác thay thế schedule/assignment.

Why now:
- FE-only local draft work đã tạm dừng.
- Catalog staff schedule already writes tenant-owned data but only updates current state.
- Audit persistence closes a visible operational gap without SMTP/SMS/Zalo/payment/ACME provider dependency.

Scope:
- `backend/services/catalog-service/src/CatalogService.Infrastructure/Migrations/0003_create_staff_schedule_audit_logs.sql`
- `backend/services/catalog-service/src/CatalogService.Application/Staff/IStaffRepository.cs`
- `backend/services/catalog-service/src/CatalogService.Application/CatalogHandler.cs`
- `backend/services/catalog-service/src/CatalogService.Infrastructure/Persistence/DapperStaffRepository.cs`
- `backend/services/catalog-service/src/CatalogService.Api/Endpoints/CatalogEndpoints.cs`
- Docs/handoff after source-local implementation.

Out of scope:
- No FE wiring in this first backend slice.
- No API Gateway route/client change unless strictly required, because Gateway already forwards `PUT /catalog/staff/{staffId}/schedule` body.
- No notification fan-out, availability conflict engine, booking eligibility recalculation, public cache invalidation, seed data, runtime migration apply, or server smoke.
- No FE/BE tests/build/typecheck per owner instruction.

Acceptance criteria:
- Migration creates tenant-owned `catalog.staff_schedule_audit_logs` with `tenant_id`, `staff_id`, action metadata, requested actor, audit reason, correlation id, and UTC timestamp.
- Migration has Vietnamese SQL comments and indexes for `tenant_id/staff_id/created_at_utc`.
- Application builds a normalized audit entry when replacing staff schedule.
- Repository writes schedule rows, service assignments, staff updated timestamp, and audit row in one DB transaction.
- Existing clients that do not send `auditReason` remain compatible through safe default reason.
- Endpoint can accept optional `auditReason` and `requestedBy` in the existing schedule request body.

Verify:
```txt
GitNexus impact LOW for CatalogHandler, DapperStaffRepository, and CatalogEndpoints.
GitNexus impact MEDIUM for IStaffRepository because handler/repository/DI/tests import the interface directly.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all HIGH because expected Catalog endpoint/handler/repository flows changed and AGENTS/CLAUDE GitNexus metadata is already dirty.
```

Skipped by instruction:
- `dotnet test`
- `dotnet build`
- backend runtime smoke
- FE typecheck/build/browser smoke

Commit plan:
- Current backend slice is already committed at `0e641fc`.
- Current one-loop commit is now the paired frontend staff schedule audit wiring plus handoff docs.
- Do not push.

## Full Team Execution Queue

| Order | Slice | Lane | Acceptance | Guard |
|---:|---|---|---|---|
| 1 | `BE-CAT-STAFF-SCHEDULE-AUDIT-01` | Backend/DB | Staff schedule replacement creates audit row in same transaction. | GitNexus impact + `git diff --check`; no tests/build. |
| 2 | `FE-CAT-STAFF-SCHEDULE-AUDIT-WIRE-01` | Frontend | Clinic Admin sends explicit audit reason/requestedBy while preserving existing schedule UI and fallback. | Source review + `git diff --check`; no FE build. |
| 3 | `BE-REPORTS-EXPORT-AUDIT-01` | Backend/API | Persist provider-free report export request/audit rows for Clinic Admin Reports. | GitNexus impact + `git diff --check`; no tests/build. |
| 4 | `BE-NOTIFICATION-DELIVERY-OUTBOX-01` | Backend/API | Record notification delivery outbox rows without real provider delivery. | GitNexus impact + `git diff --check`; no runtime provider smoke. |
| 5 | `BE-BILLING-REFUND-PROVIDER-READY-01` | Backend/API | Extend refund ledger toward provider worker readiness without calling payment provider. | GitNexus impact + `git diff --check`; no payment smoke. |
| 6 | `BE-WCMS-PUBLISH-RESTORE-RUNTIME-READY-01` | Backend/DevOps docs | Document/prepare safe seeded restore cleanup path before future runtime smoke. | Docs/source review only. |

## Implementation Rules

- Tenant-owned data must always filter/write by tenant id.
- Clinic Admin remains tenant-scoped; Owner cross-tenant only where explicit.
- API Gateway must remain forward-only and must not query service DBs.
- Raw SQL must be parameterized.
- Multi-row writes must have explicit transaction boundary.
- No secret, IP, connection string, token, or private key in repo/docs/log.
- No push.
- No screenshot/log/generated artifact in commit.

## Current Stopping Point

- Active plan cleanup completed on 2026-05-26.
- `BE-CAT-STAFF-SCHEDULE-AUDIT-01` source-local implementation was committed at `0e641fc`.
- `FE-CAT-STAFF-SCHEDULE-AUDIT-WIRE-01` is source-local and pending the current owner-requested one-loop commit.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
