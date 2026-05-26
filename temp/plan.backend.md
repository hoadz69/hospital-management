# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-26

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**BE-REPORTS-EXPORT-AUDIT-01 - Implemented/source-local/no-test.**

Goal:
- Tạo Report Service provider-free đầu tiên để Clinic Admin Reports ghi nhận export request/audit tenant-scoped trước khi FE tải CSV local.

Why now:
- FE Reports đang chỉ tạo local CSV và ghi local draft card.
- Report Service skeleton đã tồn tại nhưng chưa có project/API/persistence.
- Slice này đóng một gap thấy được mà không cần payment, email, PDF provider, warehouse, BI engine, hoặc runtime seed.

Out of scope:
- Không tạo aggregation query/KPI thật.
- Không tạo PDF/XLSX provider.
- Không tạo background worker delivery.
- Không runtime migration apply/server smoke.
- Không chạy `dotnet test`, `dotnet build`, FE typecheck/build, browser smoke, runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - Product Slice

Clinic Admin bấm `Export CSV` trong Reports. Trước khi tải file local snapshot, FE sẽ gọi API tenant-scoped để ghi một request audit gồm tab, range, format, metric count, file name, requestedBy, auditReason. Nếu API không khả dụng, UI vẫn tải CSV local và hiển thị fallback rõ ràng.

### Slide 2 - Backend Boundary

Report Service sở hữu bảng `report.report_export_requests`. API Gateway chỉ forward request và enforce tenant/Clinic Admin route guard, không đọc database. Shared contract nằm trong `ClinicSaaS.Contracts.Reports` để backend service, Gateway, và FE có shape thống nhất.

### Slide 3 - Persistence Design

Tạo migration:
- `backend/services/report-service/src/ReportService.Infrastructure/Migrations/0001_create_report_export_requests.sql`

Table:
- `id uuid primary key`
- `tenant_id uuid not null`
- `report_key text not null`
- `range_key text not null`
- `format text not null`
- `file_name text not null`
- `metric_count integer not null`
- `status text not null`
- `requested_by text null`
- `audit_reason text not null`
- `correlation_id text null`
- `created_at_utc timestamptz not null`

Index path:
- list latest export audit by tenant: `(tenant_id, created_at_utc desc)`
- operational lookup by tenant/report/range: `(tenant_id, report_key, range_key, created_at_utc desc)`

### Slide 4 - Application Contract

Create:
- `ReportExportRequest`
- `ReportExportResponse`
- `ReportExportListResponse`

Handler:
- Validate `auditReason`, `reportKey`, `rangeKey`, `format`, `fileName`.
- Whitelist report keys: `overview`, `appointments`, `services`, `doctors`, `revenue`, `customers`.
- Whitelist range keys: `week`, `month`, `quarter`, `custom`.
- Whitelist format: `csv`.
- Clamp latest-list limit to 1..25.

### Slide 5 - API Routes

Report Service:
- `POST /api/tenants/{tenantId}/reports/export-requests`
- `GET /api/tenants/{tenantId}/reports/export-requests?limit=5`

API Gateway:
- Forward same routes under `/api/tenants/{tenantId}/reports/export-requests`.
- Require tenant context + Clinic Admin role.
- Forward `X-Correlation-Id`.

### Slide 6 - File Plan

Create backend:
- `backend/shared/contracts/Reports/ReportContracts.cs`
- `backend/services/report-service/src/ReportService.Domain/ReportService.Domain.csproj`
- `backend/services/report-service/src/ReportService.Domain/AssemblyReference.cs`
- `backend/services/report-service/src/ReportService.Application/ReportService.Application.csproj`
- `backend/services/report-service/src/ReportService.Application/DependencyInjection.cs`
- `backend/services/report-service/src/ReportService.Application/Reports/IReportExportRepository.cs`
- `backend/services/report-service/src/ReportService.Application/Reports/ReportExportHandler.cs`
- `backend/services/report-service/src/ReportService.Infrastructure/ReportService.Infrastructure.csproj`
- `backend/services/report-service/src/ReportService.Infrastructure/DependencyInjection.cs`
- `backend/services/report-service/src/ReportService.Infrastructure/Persistence/DapperReportExportRepository.cs`
- `backend/services/report-service/src/ReportService.Infrastructure/Migrations/0001_create_report_export_requests.sql`
- `backend/services/report-service/src/ReportService.Api/ReportService.Api.csproj`
- `backend/services/report-service/src/ReportService.Api/Program.cs`
- `backend/services/report-service/src/ReportService.Api/Endpoints/ReportExportEndpoints.cs`

Modify backend:
- `backend/services/api-gateway/src/ApiGateway.Application/DependencyInjection.cs` only if namespace wiring needs no code change.
- `backend/services/api-gateway/src/ApiGateway.Application/Reports/IReportServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Reports/ReportServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Reports/ReportServiceClientOptions.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/ReportGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Program.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/appsettings.json`
- `backend/ClinicSaaS.Backend.sln` after project files exist.

### Slide 7 - Acceptance

- Report Service has compile-ready Clean Architecture projects and startup.
- Tenant-owned export request persists through repository with parameterized SQL.
- API validates unsupported report/range/format and missing audit reason with 4xx result mapping.
- Gateway remains forward-only and does not query Report DB.
- FE can call Gateway route without changing Reports layout.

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
- Commit message: `feat(reports): audit clinic admin exports`
- Stage only expected source/docs files.
- Do not stage dirty owner metadata `AGENTS.md` / `CLAUDE.md` unless it becomes part of explicit task, which it is not.
- Do not push.

## Full Team Execution Queue

| Order | Slice | Lane | Acceptance | Guard |
|---:|---|---|---|---|
| 1 | `BE-REPORTS-EXPORT-AUDIT-01` | Backend/API/DB | Persist tenant-scoped export audit request. | GitNexus impact + `git diff --check`; no tests/build. |
| 2 | `FE-CAD-REPORTS-EXPORT-AUDIT-WIRE-01` | Frontend/API wiring | Reports export calls audit API before local CSV, with fallback. | Source review + `git diff --check`; no FE build. |
| 3 | `BE-NOTIFICATION-DELIVERY-OUTBOX-01` | Backend/API | Record notification delivery outbox rows without real provider delivery. | GitNexus impact + `git diff --check`; no runtime provider smoke. |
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
- `BE-REPORTS-EXPORT-AUDIT-01` and paired FE wiring are source-local in this loop and pending one-loop commit.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
