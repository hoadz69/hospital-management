# Kế Hoạch Backend/DevOps - Full Team No-Test Long Plan

Ngày cập nhật: 2026-05-28

File này là active long plan cho vòng Full Team hiện tại. Lịch sử dài, lý do cleanup token và backlog cũ nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**Current active slice: `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CANCEL-FILTER-01` implemented/no-test in current loop with paired FE/docs.**

Goal:
- Filter Notification delivery outbox rows by cancel audit presence for Clinic Admin without claiming worker rows, calling providers, or running runtime smoke.

Why now:
- Delivery outbox status/channel/digest/queued-date/event/quiet-hours/source-type/source-id/correlation/actor/last-error/claim/completion/provider-reference/retry filtering is already in place; cancel-state filtering is the next provider-free audit control before Email/SMS/Zalo/In-app provider runtime work.

Out of scope:
- Không tự bật provider/runtime smoke khi no-test override còn hiệu lực.
- Không tạo SMTP/SMS/Zalo/In-app credential, worker claim/send, hoặc provider runtime mutation ngoài read-model filter.

## Last Completed Slice Summary

### Current Slice - Notification Delivery Outbox Cancel Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?cancelState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `provider_payload_json ? 'cancelRequestedAtUtc'` state đã validate `present/absent`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm cancel select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; source-shape `rg cancelState|cancelRequestedAtUtc` confirms query/forward/FE/docs wiring; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Retry Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?retryState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `provider_payload_json ? 'retryRequestedAtUtc'` state đã validate `present/absent`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm retry select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; source-shape `rg retryState|retryRequestedAtUtc` confirms query/forward/FE/docs wiring; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Provider-Reference Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?providerReferenceState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `provider_payload_json ? 'providerReference'` state đã validate `present/absent`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm provider reference select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Completion Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?completionState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `completed_at_utc` state đã validate `completed/open`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm completion select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Claim Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?claimState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `claimed_at_utc` state đã validate `claimed/unclaimed`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm claim-state select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Last-Error Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?lastErrorState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional `last_error` state đã validate `present/absent`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm delivery-error select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Actor Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?deliveryActorId=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional actor id đã validate length <= 128, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm actor-id input cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Correlation Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?deliveryCorrelationId=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional correlation id đã validate length <= 128, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm correlation input cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Source-ID Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?sourceId=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional source id UUID đã validate, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm source-id input cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE query builder; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Source-Type Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?sourceType=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional source type đã validate `test-probe`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm source select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and FE delivery outbox loader; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Quiet-Hours Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?quietHoursState=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional quiet-hours state đã validate `enabled/disabled`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm quiet-hours select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and FE delivery outbox loader; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Event Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?eventId=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional event id đã validate bằng preference event whitelist, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm event select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and FE delivery outbox loader; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Created-Window Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?createdWindow=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional created-window token đã validate `last-30-days/days-31-90/older-than-90-days`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm queued-date select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface/endpoints, shared FE query builder, and FE delivery outbox loader; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Digest Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?digestMode=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional digest token đã validate `realtime/hourly/daily-summary`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm digest select cho provider queue list.
- Verify under owner no-test: GitNexus impact LOW for Notification handler/repository, Gateway Notification client/interface, and shared FE API query builder; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Channel Filter

- Notification Service route: `GET /api/tenants/{tenantId}/notifications/delivery-outbox?channel=`.
- Query boundary: `notification.tenant_notification_delivery_outbox` chỉ đọc bằng `tenant_id = @TenantId` và optional channel token đã validate `in-app/email/sms/zalo-oa`, không claim worker hoặc gọi provider.
- Gateway: forward-only, giữ tenant/Clinic Admin guard, không đọc DB.
- FE: Clinic Admin Notification Preferences thêm channel select cho provider queue list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Notification handler/repository/endpoint, Gateway Notification client/interface/endpoint, and shared FE API client; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Billing Usage Unit Filter

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing?usageUnit=`.
- Query boundary: `billing.usage_snapshots` chỉ đọc bằng `tenant_id = @TenantId` và optional unit token đã validate `users/calls/gb/modules`, không gọi provider/webhook/settlement.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail thêm usage unit select cho usage list.
- Verify under owner no-test: GitNexus impact HIGH for Billing read-model handler due direct test caller surface, LOW for repository and Gateway endpoint/client; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Billing Plan-Change Changed-Window Filter

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing?planChangeWindow=`.
- Query boundary: `billing.plan_changes` chỉ đọc bằng `tenant_id = @TenantId` và optional changed-date window token đã validate `last-30-days/days-31-90/older-than-90-days`, không gọi provider/webhook/settlement.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail thêm plan-change changed-date select cho plan-change list.
- Verify under owner no-test: `git diff --check` scoped PASS with LF/CRLF warnings only; GitNexus impact HIGH for Billing read-model handler due direct test caller surface, LOW for repository and Gateway endpoint/client; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Billing Invoice Issued-Window Filter

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing?invoiceIssuedWindow=`.
- Query boundary: `billing.invoices` chỉ đọc bằng `tenant_id = @TenantId` và optional issued-date window token đã validate `last-30-days/days-31-90/older-than-90-days`, không gọi provider/webhook/settlement.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail thêm invoice issued-date select cho invoice list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact HIGH for Billing read-model handler due direct test caller surface, LOW for repository/endpoint, MEDIUM for Gateway Billing client; `gitnexus detect-changes --scope all` HIGH expected Billing/Gateway/Owner FE/docs slice plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Billing Invoice Amount-Band Filter

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing?invoiceAmountBand=`.
- Query boundary: `billing.invoices` chỉ đọc bằng `tenant_id = @TenantId` và optional amount-band predicate `under-1m/1m-5m/over-5m`, không gọi provider/webhook/settlement.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail thêm invoice amount select cho invoice list.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus impact LOW for Billing read-model handler/repository and Gateway Billing client/interface; `gitnexus detect-changes --scope all` HIGH expected Billing/Gateway/Owner FE/docs slice plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Current Slice - Billing Payment Amount-Band Filter

- Billing Service route: `GET /api/owner/tenants/{tenantId}/billing?paymentAmountBand=`.
- Query boundary: `billing.payments` chỉ đọc bằng `tenant_id = @TenantId` và optional amount-band predicate `under-1m/1m-5m/over-5m`, không gọi provider/webhook/settlement.
- Gateway: forward-only, giữ Owner Super Admin guard, không đọc DB.
- FE: Owner Admin Tenant Billing Detail thêm payment amount select cho payment list.
- Verify under owner no-test: `git diff --check` PASS; GitNexus impact LOW for Billing read-model handler/repository and Gateway Billing client/interface; FE/BE tests/build/typecheck/browser/runtime smoke skipped.

### Slide 1 - Backend Contract

`GET /api/tenants/{tenantId}/notifications/delivery-outbox?channel=` lọc provider queue list provider-free cho Clinic Admin.

### Slide 2 - Query Boundary

Notification repository đọc `notification.tenant_notification_delivery_outbox` với `tenant_id = @TenantId` và optional channel token đã validate; API Gateway chỉ forward và không đọc DB.

### Slide 3 - Frontend Wiring

Clinic Admin Notification Preferences thêm select channel cho provider queue rows và refresh delivery outbox API-backed.

### Slide 4 - Acceptance

- Notification Service route validates tenant scope and rejects unsupported delivery outbox channel.
- API Gateway forwards `channel` plus `limit/status` and correlation without DB access.
- FE shared/app clients expose delivery outbox query and Notification Preferences filters provider queue by channel while preserving summary, payload inspect, retry/cancel, test-probe and preference behavior.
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
- Commit message: `feat(notifications): filter delivery outbox channels`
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
- `BE/FE-BILLING-INVOICE-DETAIL-01` committed/no-test.
- `BE/FE-BILLING-PLAN-CHANGE-DETAIL-01` committed/no-test.
- `BE/FE-BILLING-USAGE-DETAIL-01` committed/no-test.
- `BE/FE-BILLING-REFUND-LEDGER-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-REFUND-PROVIDER-OUTBOX-LIST-FILTER-01` committed/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-PAYMENT-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-INVOICE-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-PLAN-CHANGE-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-USAGE-METRIC-LIST-FILTER-01` committed/no-test.
- `BE/FE-BILLING-USAGE-LIMIT-STATE-FILTER-01` committed/no-test.
- `BE/FE-BILLING-PLAN-CHANGE-FROM-PLAN-FILTER-01` committed at `42c7e95`/no-test.
- `BE/FE-BILLING-PAYMENT-METHOD-FILTER-01` committed at `1b0ec22`/no-test.
- `BE/FE-BILLING-PLAN-CHANGE-REASON-FILTER-01` committed at `18bff7c`/no-test.
- `BE/FE-BILLING-PLAN-CHANGE-DIRECTION-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-INVOICE-DUE-STATE-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-PAYMENT-WINDOW-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-PAYMENT-AMOUNT-BAND-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-INVOICE-AMOUNT-BAND-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-INVOICE-ISSUED-WINDOW-FILTER-01` implemented/committed/no-test in current loop.
- `BE/FE-BILLING-PLAN-CHANGE-WINDOW-FILTER-01` implemented/no-test in current loop.
- `BE/FE-BILLING-USAGE-UNIT-FILTER-01` implemented/no-test in current loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CHANNEL-FILTER-01` implemented/no-test in current loop.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-DIGEST-FILTER-01` committed at `ee681a1`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CREATED-WINDOW-FILTER-01` committed at `e45ffb5`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-EVENT-FILTER-01` committed at `1154a45`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-QUIET-HOURS-FILTER-01` committed at `f1dc0cc`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-SOURCE-TYPE-FILTER-01` committed at `0495833`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-SOURCE-ID-FILTER-01` committed at `8787fc6`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CORRELATION-FILTER-01` committed at `1589e1f`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-ACTOR-FILTER-01` committed at `59b8d10`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-LAST-ERROR-FILTER-01` committed at `f4f90e3`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CLAIM-FILTER-01` committed at `c068403`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-COMPLETION-FILTER-01` committed at `d726552`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-PROVIDER-REFERENCE-FILTER-01` committed at `c5cbd26`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-RETRY-FILTER-01` committed at `c7f80ff`/no-test.
- `BE/FE-NOTIFICATION-DELIVERY-OUTBOX-CANCEL-FILTER-01` implemented/no-test in current loop.
- Next active candidate after commit: Billing webhook/settlement, notification provider runtime config/smoke when owner allows tests, or another provider-free audit/read-model slice.
- Current dirty unrelated metadata remains pre-existing `AGENTS.md`/`CLAUDE.md`.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
