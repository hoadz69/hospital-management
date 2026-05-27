# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-27

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**No active implementation slice. Last completed: `BE/FE-BILLING-PAYMENT-RECEIPT-DETAIL-01` committed/no-test.**

Goal:
- Chọn slice backend kế tiếp: Billing webhook/settlement, notification provider runtime config/smoke khi owner cho phép tests, hoặc một provider-free audit/read-model slice nhỏ khác.

Why now:
- Billing payment receipt detail vừa hoàn tất và đã commit; plan này đang ở điểm dừng sạch cho lựa chọn slice tiếp theo.

Out of scope:
- Không tự bật provider/runtime smoke khi no-test override còn hiệu lực.
- Không tạo payment provider credential, webhook callback hoặc settlement mutation nếu chưa chọn slice đó.

## Last Completed Slice Summary

### Current Slice - Payment Receipt Detail

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing/payments/{paymentId}`.
- Query boundary: `billing.payments` chỉ đọc bằng `tenant_id = @TenantId and id = @PaymentId`, không gọi provider/payment webhook.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail gọi payment detail API khi `payment.id` là UUID và render receipt detail inline.
- Verify under owner no-test: `git diff --check`; GitNexus impact LOW; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Slide 1 - Backend Contract

`POST /api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/retry` đưa non-refund `failed/cancelled` operation intent về `queued`.

### Slide 2 - Query Boundary

Billing repository update `billing.operation_requests` với `tenant_id = @TenantId and id = @OperationId`, chỉ cho non-refund `failed/cancelled`; API Gateway chỉ forward.

### Slide 3 - Frontend Wiring

Owner Admin Billing Detail thêm `Retry intent` trên row non-refund `failed/cancelled`, cập nhật row/selected detail, clear metadata cũ và refresh operation list/summary.

### Slide 4 - Acceptance

- Billing Service route validates Owner + tenant/operation GUID + reason/requestedBy, rejects refund operations, and only requeues matching tenant-owned failed/cancelled non-refund operation.
- API Gateway route same path forwards body without DB access.
- FE shared/app clients expose retry and Tenant Billing Detail renders retry action while preserving list/filter/summary/detail/metadata/refund ledger/provider queue behavior.
- Không secret/API key trong repo/docs/log.

### Slide 5 - Verify Plan Under Owner No-Test Override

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

### Slide 6 - Commit Plan

One loop commit after backend + docs handoff are source-local:
- Commit message: `feat(billing): retry billing operation intents`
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
| 5 | `BE/FE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-01` | Backend + Frontend | Done/committed: publish-history marks restorable snapshots and FE blocks unsafe rollback. | GitNexus impact + `git diff --check`; no tests/build. |
| 6 | `BE/FE-WCMS-PUBLISH-AUDIT-HISTORY-READ-01` | Backend + Frontend | Done/committed: export/rollback audit read-model routes and UI panel. | GitNexus impact + `git diff --check`; no tests/build. |
| 7 | `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-READ-01` | Backend + Frontend | Done/committed: delivery outbox read-model route and Notification Preferences queue panel. | GitNexus impact + `git diff --check`; no tests/build. |
| 8 | `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-READ-01` | Backend + Frontend | Done source-local: refund provider outbox read-model route and Owner Billing provider queue panel. | GitNexus impact + `git diff --check`; no tests/build. |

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
- `BE-BILLING-REFUND-PROVIDER-READY-01` committed at `2cc49ef`.
- `BE/FE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-01` committed at `74a992a`.
- `BE/FE-WCMS-PUBLISH-AUDIT-HISTORY-READ-01` committed at `0a58d81`.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-READ-01` committed at `08ae315`.
- `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-READ-01` committed at `72cc3dc`.
- `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-DETAIL-01` committed in latest loop.
- `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-RETRY-01` committed in latest loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-RETRY-01` committed in current loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-DETAIL-01` committed in current loop.
- `BE/FE-CAD-REPORTS-EXPORT-AUDIT-DETAIL-01` committed in current loop.
- `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-CANCEL-01` committed in current loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CANCEL-01` committed in current loop.
- `BE-BILLING-REFUND-PROVIDER-WORKER-PREP-01` implemented source-local/no-test in current loop.
- `BE-NOTIFICATION-DELIVERY-WORKER-PREP-01` implemented source-local/no-test in current loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-SUMMARY-01` implemented source-local/no-test in current loop.
- `BE-NOTIFICATION-DELIVERY-SMTP-PROVIDER-CONFIG-01` implemented source-local/no-test in current loop.
- `BE-BILLING-REFUND-HTTP-PROVIDER-CONFIG-01` implemented source-local/no-test in current loop.
- `BE-NOTIFICATION-DELIVERY-INAPP-PROVIDER-01` implemented source-local/no-test in current loop.
- `BE-BILLING-REFUND-PROVIDER-OUTBOX-SUMMARY-01` implemented source-local/no-test in current loop.
- `FE-OA-BILLING-REFUND-PROVIDER-OUTBOX-SUMMARY-WIRE-01` implemented/committed/no-test in current loop.
- `BE-NOTIFICATION-DELIVERY-SMS-ZALO-HTTP-PROVIDER-CONFIG-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-REFUND-LEDGER-SUMMARY-01` committed at `d61b35b`.
- `BE/FE-BILLING-REFUND-LEDGER-DETAIL-01` committed at `1db72cb`.
- `BE/FE-BILLING-OPERATION-DETAIL-01` committed/no-test.
- `BE/FE-BILLING-OPERATION-SUMMARY-01` committed/no-test.
- `BE/FE-BILLING-OPERATION-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-OPERATION-CANCEL-01` committed/no-test.
- `BE/FE-BILLING-OPERATION-METADATA-01` committed at `9f5606c`.
- `BE/FE-BILLING-OPERATION-RETRY-01` committed/no-test.
- `BE/FE-BILLING-PAYMENT-RECEIPT-DETAIL-01` committed/no-test.
- Next active candidate after commit: Billing webhook/settlement, notification provider runtime config/smoke when owner allows tests, or another provider-free audit/read-model slice.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
