# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE/FE-WCMS-PUBLISH-AUDIT-HISTORY-READ-01 - Implemented/source-local/no-test.**

Goal:
- Expose read-model audit gần nhất cho Website CMS publish-history export và rollback/restore để Clinic Admin thấy các thao tác đã ghi nhận sau khi export/rollback.

Why now:
- Website CMS export/rollback/restore API đã ghi audit intent, nhưng UI chưa có read-model ngắn để xác nhận thao tác gần nhất.
- Slice trước đã guard restore eligibility; bước này bổ sung visibility cho audit history mà không đổi mutation route.

Out of scope:
- Không đổi Mongo schema.
- Không thêm rollback/export worker.
- Không đổi restore/export mutation behavior.
- Không chạy Website CMS runtime smoke/Mongo transaction smoke.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Backend Read Model

Website CMS Service thêm `GET /publish-history/export-requests` và `GET /publish-history/rollback-requests`, trả list DTO tenant-scoped với limit clamp `1..25`.

### Slide 2 - Gateway Forwarding

API Gateway forward hai route read-model qua `IWebsiteCmsServiceClient`, giữ role/permission WebsiteCmsRead và correlation header như các route Website CMS khác.

### Slide 3 - Frontend Panel

Shared FE type/API adapter/mock expose export/rollback history lists. Clinic Admin Publish History tải hai list này, merge/sort, và hiển thị panel `Recent audit` cạnh diff/restore status.

### Slide 4 - Acceptance

- Export audit list và rollback/restore audit list trả dữ liệu tenant-scoped, newest-first, limit clamp.
- Gateway forward-only, không query Mongo trực tiếp.
- FE giữ fallback/mock khi runtime API không khả dụng.
- Export/rollback/restore mutation route hiện có không đổi.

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
- Commit message: `feat(wcms): surface publish audit history`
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
| 6 | `BE/FE-WCMS-PUBLISH-AUDIT-HISTORY-READ-01` | Backend + Frontend | Done source-local: export/rollback audit read-model routes and UI panel. | GitNexus impact + `git diff --check`; no tests/build. |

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
- `BE/FE-WCMS-PUBLISH-AUDIT-HISTORY-READ-01` is source-local in this loop and pending one-loop commit.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
