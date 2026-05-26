# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-01 - Implemented/source-local/no-test.**

Goal:
- Đánh dấu publish snapshot nào được phép restore để runtime/UI không rollback vào bản LIVE hiện tại hoặc snapshot thiếu dữ liệu restore.

Why now:
- Website CMS restore API và FE rollback wiring đã có, nhưng runtime smoke/cleanup cần biết snapshot nào an toàn để restore.
- `restore_eligibility_snapshot` đã có trong diff; publish-history list cần cùng tín hiệu ngắn để UI guard trước khi gọi restore.

Out of scope:
- Không đổi Mongo schema.
- Không chạy restore runtime smoke/Mongo transaction smoke.
- Không thêm rollback worker hoặc cleanup tool.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Backend Contract

`WebsitePublishHistoryItem` thêm `CanRestore`. Website CMS repository tính `CanRestore = index > 0 && HasRestorableSnapshot(document)` trên danh sách publish-history đã sort newest-first.

### Slide 2 - Frontend Guard

Shared FE type/API adapter/mock và Clinic Admin Publish History dùng `canRestore`; nút Rollback bị disabled nếu snapshot là LIVE hoặc backend đánh dấu không restorable.

### Slide 3 - Acceptance

- Publish-history list trả tín hiệu restore eligibility tenant-scoped.
- LIVE/latest snapshot không được FE gọi restore.
- Snapshot thiếu settings/pages/sliders snapshot không được FE gọi restore.
- Restore API hiện có không đổi route/body.

### Slide 4 - Verify Plan Under Owner No-Test Override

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

### Slide 5 - Commit Plan

One loop commit after backend + frontend + docs handoff are source-local:
- Commit message: `feat(wcms): guard publish restore eligibility`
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
| 5 | `BE/FE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-01` | Backend + Frontend | Done source-local: publish-history marks restorable snapshots and FE blocks unsafe rollback. | GitNexus impact + `git diff --check`; no tests/build. |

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
- `BE/FE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-01` is source-local in this loop and pending one-loop commit.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
