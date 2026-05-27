# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-27

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-BILLING-REFUND-PROVIDER-WORKER-PREP-01 - Implemented/source-local/no-test.**

Goal:
- Chuẩn bị worker Billing refund provider bằng claim/mark status provider-free, chưa gọi payment provider thật.

Why now:
- Refund provider outbox đã có read/detail/retry/cancel; bước tiếp theo là worker skeleton để future payment provider client có boundary rõ.
- Slice này chỉ thêm port/processor/repository/hosted worker disabled-by-default, không thực thi provider side effect.

Out of scope:
- Không tạo real payment provider client, credentials, webhook, settlement mutation ngoài ledger status hiện có, hoặc provider call thật.
- Không đổi Owner Admin FE.
- Không chạy Billing runtime smoke/PostgreSQL migration apply.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Worker Boundary

Application thêm `BillingRefundProviderProcessor`, work item/result contracts, provider client port và worker repository port riêng để không mở rộng interface operation hiện có.

### Slide 2 - Claim And Status

Dapper worker repository claim một row `queued-provider-free` hoặc `claimed` quá lease, chuyển outbox sang `claimed`, ledger/operation sang `processing`, rồi có path `sent/settled/completed` hoặc `failed` với retry delay.

### Slide 3 - Runtime Guard

Infrastructure đăng ký hosted worker nhưng mặc định disabled. Options validate không cho bật worker khi payment provider thật chưa được cấu hình trong slice sau.

### Slide 4 - Acceptance

- Không sửa `ITenantBillingOperationRequestRepository` do GitNexus impact HIGH; dùng port worker riêng.
- Claim dùng `for update skip locked`, chỉ claim row đủ điều kiện queued/due hoặc lease expired.
- Status updates chỉ chạm Billing-owned tables: `refund_provider_outbox`, `refund_ledger`, `operation_requests`.
- Worker disabled by default và real provider remains out of scope.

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

One loop commit after backend + frontend + docs handoff are source-local:
- Commit message: `feat(billing): prep refund provider worker`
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
- Next active candidate after commit: real Billing payment provider client/config, webhook/settlement, or another provider-free audit/read-model slice.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
