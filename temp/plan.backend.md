# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-26

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**BE-NOTIFICATION-TEST-PROBE-HISTORY-READ-01 — Implemented/source-local/no-test.**

Goal:
- Let Clinic Admin read recent provider-free notification test probe audit rows before real delivery providers exist.

Scope:
- Shared Notification test-probe list response contract.
- Notification Service repository read from `notification.tenant_notification_test_probes`.
- Notification Service route `GET /api/tenants/{tenantId}/notifications/test-probes?limit=...`.
- API Gateway forward-only route/client for the same path.
- No FE wiring, Email/SMS/Zalo provider delivery, worker dispatch, seed data, runtime migration apply, runtime smoke, or FE/BE test/build in this slice.

Acceptance criteria:
- Application clamps requested limit to 1..25.
- Query filters by tenant, orders newest-first, returns provider-free probe rows, and includes total count.
- Gateway forwards tenant id, optional limit, Clinic Admin role, and correlation id without DB access.
- Existing test-probe POST behavior remains unchanged.

Verify:
```txt
GitNexus detect-changes before code commit was CRITICAL because full worktree was dirty across Billing/Clinic Operations/Notification/Template/docs metadata.
Staged commit scope included only Notification Service/Gateway/shared notification contract files.
git diff --check PASS with LF/CRLF warnings only.
FE/BE tests/build/runtime migration apply skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented and paired FE history wiring now exists. Runtime proof later needs Notification migration applied and seeded test probe rows.

**BE-BIL-REFUND-LEDGER-01 — Implemented/source-local/no-test.**

Goal:
- Turn Owner Admin refund operation-intent into a provider-free Billing refund ledger row that future payment/provider workers can process.

Scope:
- Shared billing refund ledger response contracts.
- Billing Service refund operation write path now inserts `billing.refund_ledger` in the same DB transaction.
- Billing Service read route `GET /api/owner/tenants/{tenantId}/billing/refund-ledger?limit=...`.
- API Gateway forward-only route/client for the same path.
- Migration `0004_create_billing_refund_ledger.sql`.
- No FE wiring, payment provider reversal, webhook, settlement mutation, seed data, runtime migration apply, or FE/BE test/build in this slice.

Acceptance criteria:
- Refund operation still requires invoice id, reason, and requestedBy.
- Refund operation insert and refund ledger insert share one transaction.
- Ledger is tenant-owned, indexed by tenant/created time, tenant/status, and tenant/invoice.
- Ledger captures requested amount from `billing.invoices` when that read model row exists and leaves it null otherwise.
- Gateway forwards tenant id, optional limit, Owner role, and correlation id without DB access.

Verify:
```txt
GitNexus impact LOW for TenantBillingOperationHandler, ITenantBillingOperationRequestRepository, DapperTenantBillingOperationRequestRepository, MapTenantBillingEndpoints, MapOwnerBillingGatewayEndpoints, IBillingServiceClient, and BillingServiceClient.
git diff --check PASS with LF/CRLF warnings only.
FE/BE tests/build/runtime migration apply skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime proof later needs Billing migration 0004 applied and a seeded refund operation/invoice row.

**BE-CAD-PATIENT-DETAIL-ACCESS-AUDIT-READ-01 — Implemented/source-local/no-test.**

Goal:
- Let Clinic Admin see recent profile-access audit rows for the selected patient after access audit persistence is wired.

Scope:
- Customer Service Application read handler/repository port.
- Dapper read from `customer.patient_profile_access_audit_logs`.
- Customer endpoint `GET /api/tenants/{tenantId}/patients/{patientId}/profile-accesses?limit=...`.
- API Gateway forward route/client.
- No FE/BE tests, build, runtime migration apply, seeded API smoke, cross-patient export, or Owner audit console.

Acceptance criteria:
- Read path confirms the patient exists in the same tenant before returning audit rows.
- Limit is clamped 1..50 in Application.
- Query filters by tenant and patient, orders newest-first, and uses the index from migration 0009.
- Gateway forwards tenant id, patient id, limit, and correlation id without DB access.

Verify:
```txt
GitNexus impact LOW for Customer/Gateway backend symbols.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/runtime migration apply skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime proof later needs Customer migration 0009 and seeded profile-access audit rows.

**BE-CAD-PATIENT-DETAIL-ACCESS-AUDIT-01 — Implemented/source-local/no-test.**

Goal:
- Persist an explicit Clinic Admin profile-access audit when a patient detail pane is opened, without making `GET /patients/{patientId}` stateful.

Scope:
- Customer Service Application handler/repository port.
- Dapper insert into new `customer.patient_profile_access_audit_logs`.
- Customer endpoint `POST /api/tenants/{tenantId}/patients/{patientId}/profile-accesses`.
- API Gateway forward route/client.
- No FE/BE tests, build, runtime migration apply, seeded API smoke, or audit list read-model in this slice.

Acceptance criteria:
- Audit write validates tenant id, patient id, section, and non-empty audit reason.
- Repository confirms patient exists in tenant before writing audit via Application flow.
- Migration is tenant-owned, indexed by tenant/patient/created time, and uses Vietnamese SQL comments.
- Gateway forwards body, tenant id, patient id, and correlation id without DB access.
- Patient detail GET remains read-only.

Verify:
```txt
GitNexus impact LOW for CustomerHandler, IPatientRepository, DapperPatientRepository, MapCustomerEndpoints, MapCustomerGatewayEndpoints, ICustomerServiceClient, and CustomerServiceClient.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/runtime migration apply skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime proof later needs Customer migration 0009 applied and a seeded patient detail read through Gateway.

**BE-CAD-APPOINTMENTS-CONFLICT-GUARD-01 — Implemented/source-local.**

Goal:
- Prevent Clinic Admin from creating overlapping appointments for the same staff member in the same tenant/date.

Scope:
- Booking Service Application validation for `startTime < endTime`.
- Booking Service repository conflict read against `booking.appointments`.
- Booking Service create endpoint maps conflict validation to `400`.
- Focused handler/endpoint/repository tests.
- No schema migration, provider availability engine, FE change, runtime seeded smoke, or full backend gate.

Files touched:
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingHandlerTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/DapperAppointmentRepositoryTests.cs`

Acceptance criteria:
- Create appointment rejects invalid time ranges before insert.
- Create appointment rejects a same-tenant/same-staff/same-date overlap before insert.
- Conflict query uses tenant id, staff id, date, start/end parameters and overlap predicate `start_time < @EndTime AND end_time > @StartTime`.
- Cancelled/no-show appointments do not block a new slot.
- Booking API returns `400` for create validation/conflict errors instead of leaking a `500`.

Verify:
```txt
GitNexus impact LOW for BookingHandler, DapperAppointmentRepository, BookingEndpoints; MEDIUM for IAppointmentRepository because handler/endpoints/DI/tests import it directly.
TDD RED confirmed missing HasStaffTimeConflictAsync repository contract.
Focused BookingService.Tests PASS 35/35.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL because full worktree is dirty across previous Booking/Gateway/FE/docs slices plus AGENTS/CLAUDE metadata; expected scope for this slice is Booking create conflict guard only.
Full backend build/test, FE typecheck/build, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local verified. Runtime smoke later should seed one active appointment, prove overlap `400`, prove adjacent slot `201`, and cleanup.

**BE-CAD-APPOINTMENTS-STATUS-AUDIT-TIMELINE-READ-01 — Implemented/source-local.**

Goal:
- Let Clinic Admin read the appointment status audit timeline that is already written by `BE-CAD-APPOINTMENTS-STATUS-AUDIT-01`.

Scope:
- Booking Service Application limit clamp and repository read port.
- Booking Service Dapper query against `booking.appointment_status_audit_logs`.
- Booking Service read-only endpoint `GET /api/tenants/{tenantId}/appointments/{appointmentId}/status-audit`.
- API Gateway forward-only route/client for the same path.
- Focused handler/endpoint/repository/Gateway tests.
- No FE appointment detail timeline UI, runtime migration apply, seeded audit data, or runtime API smoke.

Files touched:
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingHandlerTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/DapperAppointmentRepositoryTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Acceptance criteria:
- Booking endpoint returns audit rows for the route tenant and appointment.
- Application rejects empty tenant/appointment ids and clamps `limit` to 1..50.
- Dapper query filters by `tenant_id` and `appointment_id`, orders newest-first, and limits rows.
- API Gateway forwards tenant id, appointment id, limit, and correlation id without relaxing tenant/Clinic Admin guard.

Verify:
```txt
GitNexus impact LOW for BookingHandler, BookingEndpoints, DapperAppointmentRepository, BookingGatewayEndpoints, BookingServiceClient, and IBookingServiceClient; MEDIUM for IAppointmentRepository because repository/handler/tests import it directly.
BookingService focused tests PASS 31/31.
ApiGateway focused tests PASS 22/22.
git diff --check PASS with LF/CRLF warnings only.
Full backend build/test, FE typecheck/build, and runtime API smoke skipped by owner no-test instruction; no seeded appointment audit runtime dataset prepared.
```

Current stopping point:
- Source-local verified. FE appointment detail/status timeline wiring and runtime smoke remain future slices.

**BE-CAD-APPOINTMENTS-STATUS-AUDIT-01 — Implemented/source-local.**

Goal:
- Make Clinic Admin appointment status updates auditable instead of a bare status mutation.

Scope:
- Booking Service Application validation and audit entry construction.
- Booking Service Dapper repository transaction that updates appointment status and inserts audit row.
- SQL migration for `booking.appointment_status_audit_logs`.
- Focused handler/endpoint/repository tests.
- No audit timeline read API, workflow state machine, notification fan-out, runtime migration apply, seed data, or runtime API smoke.

Files touched:
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0005_create_appointment_status_audit_logs.sql`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingHandlerTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/DapperAppointmentRepositoryTests.cs`

Acceptance criteria:
- `PATCH /api/tenants/{tenantId}/appointments/{appointmentId}/status` requires non-empty `auditReason`.
- Unsupported appointment status returns `400`.
- Repository writes appointment status update and audit insert in one transaction.
- Audit table is tenant-owned and indexed by tenant/appointment/created time for a future timeline read API.

Verify:
```txt
GitNexus impact LOW for Booking UpdateStatusAsync and Dapper UpdateAsync paths.
TDD RED confirmed missing handler overload/audit entry/repository method.
BookingService focused tests PASS 28/28.
git diff --check PASS with LF/CRLF warnings only.
Full backend build/test, runtime migration/API smoke skipped by owner no-test instruction; no seeded appointment runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Ready for commit split after GitNexus detect.

**BE-CAD-APPOINTMENTS-SERVER-FILTER-01 — Implemented/source-local.**

Goal:
- Move Clinic Admin appointment calendar staff/service/status filters from local-only state into the Booking appointment list API.

Scope:
- Booking Service appointment list handler/repository/API endpoint.
- API Gateway Booking forward route/client/test stub.
- Focused tests for filter forwarding, invalid status guard, and Dapper parameters.
- No schema/index migration, cursor pagination, conflict-window read model, appointment detail/audit timeline, seed data, or runtime API smoke.

Files touched:
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingHandlerTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/DapperAppointmentRepositoryTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Acceptance criteria:
- Booking list `GET /api/tenants/{tenantId}/appointments` accepts optional `staffId`, `serviceId`, and `status`.
- Date and range list paths apply the filters inside tenant-scoped Dapper queries.
- Unsupported status returns `400` before repository access.
- API Gateway forwards the filter query params without relaxing tenant/Clinic Admin guards.

Verify:
```txt
GitNexus impact LOW for Booking handler/repository/Gateway booking client symbols.
BookingService focused tests PASS 25/25.
ApiGateway focused tests PASS 21/21.
git diff --check PASS with LF/CRLF warnings only.
Full backend build/test, FE typecheck/build, and runtime API smoke skipped by owner no-test instruction; no seeded appointment runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Ready for commit split after GitNexus detect.

**BE-WCMS-PUBLISH-DIFF-SETTINGS-ROWS-01 — Implemented/source-local.**

Goal:
- Surface persisted brand asset, SEO, brand color, contact, social link, homepage module, and navigation settings in Website CMS publish-history diff rows.

Scope:
- Website CMS Mongo repository diff formatting only.
- Source guard test for diff row keys/formatter coverage.
- No shared contract change, Mongo document/schema change, restore mutation, frontend change, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`

Acceptance criteria:
- Publish diff includes `brand_assets_snapshot` row from settings snapshot logo/favicon/OG state.
- Publish diff includes `seo_meta_snapshot` row from settings snapshot SEO title/description/keyword state.
- Publish diff includes `brand_colors_snapshot`, `contact_info_snapshot`, and `social_links_snapshot` rows from settings snapshot content.
- Publish diff includes `homepage_modules_snapshot` row from settings snapshot modules.
- Publish diff includes `navigation_items_snapshot` row from settings snapshot navigation items.
- Existing settings/pages/sliders diff rows remain unchanged.

Verify:
```txt
GitNexus impact MEDIUM for MongoWebsiteCmsRepository; HIGH for publish diff formatter path because it is reachable from Website CMS diff endpoint, but change is read-only formatting.
RED confirmed missing settings diff row keys for brand assets, SEO, brand colors, contact, social links, homepage modules, and navigation.
WebsiteCmsService.Tests PASS 73/73.
git diff --check scoped PASS with LF/CRLF warnings only.
Runtime Mongo smoke skipped: no seeded publish snapshot runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Runtime proof remains grouped with later Website CMS publish snapshot/diff/restore smoke.

**BE-WCMS-PUBLISH-DIFF-PAGE-SECTIONS-01 — Implemented/source-local.**

Goal:
- Surface page section composition in Website CMS publish-history diff rows.

Scope:
- Website CMS Mongo repository diff formatting only.
- Extend the existing source guard test for diff row key/formatter coverage.
- No shared contract change, Mongo document/schema change, restore mutation, frontend change, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`

Acceptance criteria:
- Publish diff includes `page_sections_snapshot` row from page snapshots.
- Formatter summarizes section count across pages and top component types.
- Existing settings/pages/sliders diff rows remain unchanged.

Verify:
```txt
GitNexus impact HIGH for FormatPagesSnapshot and CRITICAL for WebsitePageDocument because page snapshots are reachable from publish/restore/upsert flows; change is read-only formatting and does not modify document/schema/restore logic.
RED confirmed missing page section diff row key.
WebsiteCmsService.Tests PASS 73/73.
git diff --check scoped PASS with LF/CRLF warnings only.
Runtime Mongo smoke skipped: no seeded publish snapshot runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Runtime proof remains grouped with later Website CMS publish snapshot/diff/restore smoke.

**BE-WCMS-PUBLISH-DIFF-SLIDER-DETAILS-01 — Implemented/source-local.**

Goal:
- Surface slider media/CTA coverage and persisted order in Website CMS publish-history diff rows.

Scope:
- Website CMS Mongo repository diff formatting only.
- Extend the existing source guard test for diff row key/formatter coverage.
- No shared contract change, Mongo document/schema change, restore mutation, frontend change, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`

Acceptance criteria:
- Publish diff includes `slider_media_snapshot` row from slider snapshots.
- Publish diff includes `slider_order_snapshot` row from slider snapshots.
- Existing settings/pages/sliders diff rows remain unchanged.

Verify:
```txt
GitNexus impact HIGH for FormatSlidersSnapshot and CRITICAL for WebsiteSliderDocument because slider snapshots are reachable from publish/restore/upsert/delete flows; change is read-only formatting and does not modify document/schema/restore logic.
RED confirmed missing slider media/order diff row keys.
WebsiteCmsService.Tests PASS 73/73.
git diff --check scoped PASS with LF/CRLF warnings only.
Runtime Mongo smoke skipped: no seeded publish snapshot runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Runtime proof remains grouped with later Website CMS publish snapshot/diff/restore smoke.

**BE-WCMS-PUBLISH-DIFF-RESTORE-ELIGIBILITY-01 — Implemented/source-local.**

Goal:
- Surface restore eligibility in Website CMS publish-history diff rows.

Scope:
- Website CMS Mongo repository diff formatting only.
- Extend the existing source guard test for diff row key/formatter coverage.
- No shared contract change, Mongo document/schema change, restore mutation, frontend change, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`

Acceptance criteria:
- Publish diff includes `restore_eligibility_snapshot` row.
- Row reports missing publish history, missing restorable snapshot, or counts of settings/pages/sliders available to restore.
- Existing restore API behavior remains unchanged.

Verify:
```txt
GitNexus impact HIGH for HasRestorableSnapshot because it is reachable from restore endpoint; change adds a read-only formatter row and does not change restore logic.
RED confirmed missing restore eligibility diff row key.
WebsiteCmsService.Tests PASS 73/73.
git diff --check scoped PASS with LF/CRLF warnings only.
Runtime Mongo smoke skipped: no seeded publish snapshot runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Runtime proof remains grouped with later Website CMS publish snapshot/diff/restore smoke.

**BE-WCMS-PUBLISH-DIFF-INVENTORY-01 — Implemented/source-local.**

Goal:
- Surface high-level snapshot inventory in Website CMS publish-history diff rows.

Scope:
- Website CMS Mongo repository diff formatting only.
- Extend the existing source guard test for diff row key/formatter coverage.
- No shared contract change, Mongo document/schema change, restore mutation, frontend change, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`

Acceptance criteria:
- Publish diff includes `snapshot_inventory` row.
- Row summarizes settings/pages/sliders snapshot counts.
- Existing restore API behavior remains unchanged.

Verify:
```txt
RED confirmed missing snapshot inventory diff row key.
WebsiteCmsService.Tests PASS 73/73.
git diff --check scoped PASS with LF/CRLF warnings only.
Runtime Mongo smoke skipped: no seeded publish snapshot runtime dataset prepared.
```

Current stopping point:
- Source-local verified. Five Website CMS diff slices are ready for commit split after GitNexus detect.

**BE-WCMS-NAVIGATION-SETTINGS-01 — Implemented/no-test per owner override.**

Goal:
- Persist navigation menu visibility/order as part of tenant-scoped Website CMS settings so Builder Menu Content visibility toggles can move beyond local handoff.

Scope:
- Website CMS shared settings contracts + handler validation + Mongo `website_settings` document.
- Tenant logo metadata worker preserves navigation settings when it updates logo URL through the settings contract.
- No standalone navigation endpoint, deep nested menu model, publish diff expansion, background worker, runtime Mongo smoke, build, or tests.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/tenant-service/src/TenantService.Infrastructure/Onboarding/WebsiteCmsOnboardingLogoMetadataClient.cs`

Acceptance criteria:
- Settings response can return ordered `NavigationItems`.
- Settings update can persist item key/label/order/level/nav/footer/hidden flags.
- Older clients that omit `NavigationItems` do not wipe existing navigation configuration.
- Logo metadata worker forwards existing navigation settings when writing logo metadata.

Verify:
```txt
GitNexus impact LOW for UpsertWebsiteSettingsRequest, WebsiteSettingsDocument, and navigation page handler.
git diff --check PASS with LF/CRLF warnings only.
Build/tests/runtime smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Publish diff/audit rows and deeper nested menu persistence remain future slices.

**BE-WCMS-HOMEPAGE-MODULE-SETTINGS-01 — Implemented/no-test per owner override.**

Goal:
- Persist homepage module visibility/order as part of tenant-scoped Website CMS settings so Clinic Admin module toggles can move beyond local handoff.

Scope:
- Website CMS shared settings contracts + handler validation + Mongo `website_settings` document.
- Tenant logo metadata worker preserves module settings when it updates logo URL through the settings contract.
- No standalone module endpoint, publish diff expansion, background worker, runtime Mongo smoke, build, or tests.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/tenant-service/src/TenantService.Infrastructure/Onboarding/WebsiteCmsOnboardingLogoMetadataClient.cs`

Acceptance criteria:
- Settings response can return ordered `HomepageModules`.
- Settings update can persist module key/label/order/isEnabled.
- Older clients that omit `HomepageModules` do not wipe existing module configuration.
- Logo metadata worker forwards existing module settings when writing logo metadata.

Verify:
```txt
GitNexus impact LOW for UpsertWebsiteSettingsRequest, WebsiteSettingsResponse, WebsiteSettingsDocument.
git diff --check scoped PASS with LF/CRLF warnings only.
Build/tests/runtime smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Publish diff/audit rows for module changes and runtime Mongo proof remain future slices.

**BE-WCMS-PUBLISH-HISTORY-RESTORE-EXPORT-01 — Implemented/source-local.**

Goal:
- Add backend export audit and restore-from-snapshot mutations so Website CMS publish history actions move beyond local UI handoff once publish history contains snapshots.

Scope:
- Website CMS shared contracts/Application/Infrastructure/API + API Gateway forward route/client + compile-only test doubles.
- Record export audit intent for publish history CSV export.
- Restore current settings/sliders/pages from the selected publish snapshot in tenant scope.
- No runtime Mongo transaction smoke, seed data, background worker, or restore scheduling in this slice.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/IWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/WebsiteCms/IWebsiteCmsServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/WebsiteCms/WebsiteCmsServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- Website CMS/API Gateway tests updated for interface/route/client compile shape.

Acceptance criteria:
- Website CMS route `POST /api/tenants/{tenantId}/website/publish-history/export-requests` requires tenant context and Clinic Admin read permission.
- Website CMS route `POST /api/tenants/{tenantId}/website/publish-history/{version}/restore` requires tenant context and Clinic Admin write permission.
- Handler validates tenant scope, non-empty version when needed, requestedBy, auditReason, and export format.
- Repository records export audit in `website_publish_export_requests` with current tenant publish-history item count.
- Repository restores settings/sliders/pages only from a tenant-owned publish snapshot and records audit/status in `website_publish_rollback_requests`.
- API Gateway forwards export/restore body, escaped `version`, tenant header, and correlation header.

Verify:
```txt
GitNexus impact LOW for rollback-like handler/repository/endpoint/Gateway symbols.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL due full dirty Website CMS + AGENTS/CLAUDE metadata scope.
Tests/build/runtime smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Backend export/restore routes are source-local implemented. Runtime proof still needs a Mongo runtime that supports transactions plus seeded publish snapshot.

**BE-WCMS-PUBLISH-HISTORY-SNAPSHOT-CAPTURE-01 — Implemented/build-verified.**

Goal:
- Make Website CMS publish history contain enough tenant-scoped CMS content snapshot data to support future safe restore work, instead of storing metadata-only history.

Scope:
- Website CMS Mongo repository only.
- Capture current `website_settings`, `website_sliders`, and `website_pages` documents into each new `website_publish_history` document.
- Extend existing diff response rows with safe snapshot summaries for settings/pages/sliders.
- No API contract change, restore mutation, rollback worker, seed data, tests, or runtime smoke.

Files touched:
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`

Acceptance criteria:
- `PublishAsync` stores tenant-scoped settings/sliders/pages snapshots in the same publish history document.
- Existing publish-history documents without snapshots still deserialize and diff clearly reports missing snapshot state.
- `GetPublishDiffAsync` keeps existing metadata rows and adds snapshot summary rows without changing the public response type.

Verify:
```txt
GitNexus impact LOW for MongoWebsiteCmsRepository.PublishAsync and MongoWebsiteCmsRepository.GetPublishDiffAsync.
GitNexus impact HIGH for WebsitePublishHistoryDocument because it participates in publish endpoint flows; expected edit is backward-compatible optional Mongo fields only.
git diff --check PASS with LF/CRLF warnings only.
dotnet build backend\services\website-cms-service\src\WebsiteCmsService.Api\WebsiteCmsService.Api.csproj --no-restore PASS 0 warnings/errors.
Tests/runtime smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- New publish events will include snapshots. Old history rows remain metadata-only.
- Future restore contract still needs a safe atomic mutation/worker design before changing live settings/pages/sliders from a snapshot.

**BE-WCMS-PUBLISH-HISTORY-ROLLBACK-REQUEST-01 — Implemented/no-test per owner override.**

Goal:
- Replace the Clinic Admin Publish History rollback local-only handoff with a provider-free Website CMS rollback request intent API.

Scope:
- Website CMS Service contracts/Application/Infrastructure/API + API Gateway forward route/client.
- Reuse Mongo `website_publish_history` to validate source version; write new flexible Mongo collection `website_publish_rollback_requests`.
- No actual restore, content mutation, worker processing, seed data, runtime smoke, or Mongo migration in this slice.

Acceptance criteria:
- Website CMS route `POST /api/tenants/{tenantId}/website/publish-history/{version}/rollback-requests` requires tenant context and Clinic Admin write permission.
- Handler validates tenant scope, non-empty version, requestedBy, and auditReason.
- Repository confirms source version exists in tenant scope before inserting request intent.
- API Gateway forwards escaped `version`, body, tenant header, and correlation header.
- Response clearly returns request intent status, not restore-complete status.

Verify:
```txt
GitNexus impact LOW for MapWebsiteCmsEndpoints, WebsiteCmsHandler, IWebsiteCmsRepository, WebsiteCmsServiceClient, createWebsiteCmsClient, and selectHistoryAction.
GitNexus impact MEDIUM for MongoWebsiteCmsRepository because the repository class is imported broadly; expected edit is limited to tenant-scoped publish-history lookup + rollback request insert.
git diff --check PASS with LF/CRLF warnings only.
BE tests/build, FE typecheck/build, browser smoke, and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Runtime smoke later should publish/seed a Website CMS version and POST rollback request through Gateway.
- Actual atomic restore remains a future backend contract/worker.

**BE-WCMS-PUBLISH-HISTORY-DIFF-READ-01 — Implemented/no-test per owner override.**

Goal:
- Replace the Clinic Admin Publish History `View diff` local-only handoff with a tenant-scoped read-only Website CMS diff metadata API.

Scope:
- Website CMS Service contracts/Application/Infrastructure/API + API Gateway forward route/client.
- Reuse Mongo `website_publish_history`; no migration, rollback, restore mutation, content snapshot replay, seed data, or runtime smoke.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/IWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/WebsiteCms/IWebsiteCmsServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/WebsiteCms/WebsiteCmsServiceClient.cs`
- Website CMS/API Gateway test doubles updated for interface shape.

Acceptance criteria:
- Website CMS route `GET /api/tenants/{tenantId}/website/publish-history/{version}/diff` requires tenant context and Clinic Admin read permission.
- Handler validates tenant scope and non-empty version.
- Repository returns `404`-compatible null when the version is missing in tenant scope.
- Repository compares the selected publish-history document with the previous tenant snapshot and returns metadata rows only.
- API Gateway forwards escaped `version` and tenant/correlation headers.

Verify:
```txt
GitNexus impact LOW for MapWebsiteCmsEndpoints, WebsiteCmsHandler, IWebsiteCmsRepository, WebsiteCmsServiceClient, and createWebsiteCmsClient.
GitNexus impact MEDIUM for MongoWebsiteCmsRepository because the repository class is imported broadly; expected edit is limited to tenant-scoped read method on existing publish-history collection.
git diff --check PASS with LF/CRLF warnings only.
BE tests/build, FE typecheck/build, browser smoke, and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Later runtime smoke should seed/publish at least two Website CMS snapshots and call Gateway `GET /api/tenants/{tenantId}/website/publish-history/{version}/diff`.
- Rollback/restore remains a separate future contract because it needs safe atomic restore semantics.

**BE-CAD-PATIENTS-DIRECTORY-QUERY-FILTER-01 — Implemented/verified source-local.**

Goal:
- Replace Clinic Admin Patients directory query/status local-only filtering with a tenant-scoped Customer list API filter while keeping schema unchanged.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Reuse `customer.patients`; no migration/index in this slice.
- Query matches name, phone, email, or patient id; status accepts `active`, `inactive`, or no filter.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/customer-service/tests/CustomerService.Tests/CustomerEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Verify:
```txt
GitNexus impact LOW for CustomerHandler/IPatientRepository/DapperPatientRepository/CustomerEndpoints/CustomerGatewayEndpoints/ICustomerServiceClient/CustomerServiceClient.
Focused CustomerService.Tests CustomerEndpointTests + CustomerHandlerTests PASS 37/37.
Focused ApiGateway CustomerServiceClientTests + ClinicOperationsGatewayEndpointTests PASS 28/28.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL due full dirty scope including pre-existing AGENTS.md/CLAUDE.md and expected Customer/Gateway/FE shared client changes.
Runtime API smoke skipped: no seeded runtime patient filter dataset prepared.
```

Current stopping point:
- Source/local verification complete. Runtime smoke can seed active/inactive patients and call Gateway `GET /api/tenants/{tenantId}/patients/?query=...&status=active` later.

**BE-PATIENT-PORTAL-MESSAGES-SEND-01 — Implemented/no-test per owner override.**

Goal:
- Let patient portal compose submit persist a provider-free patient-authored message into the existing Customer message-thread read-model.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Reuse existing `customer.patient_message_threads.messages_json`; no migration needed.
- Provider-free append + portal audit only; no realtime delivery, attachment upload/download provider, notification fan-out, seed data, runtime smoke, test, or build in this slice.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/customer-service/tests/CustomerService.Tests/CustomerEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Acceptance criteria:
- Customer route `POST /api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/messages` requires non-empty body and `auditReason`.
- Handler validates tenant/patient/thread ids, confirms patient belongs to tenant, and builds `send-message/messages` portal audit context.
- Repository appends a `patient` message object to `messages_json`, updates `last_message`, `last_message_at_utc`, `unread_count = 0`, and inserts portal audit in the same transaction only when the thread exists in tenant/patient scope.
- Gateway forwards the route and preserves tenant/correlation headers.

Verify:
```txt
GitNexus impact LOW for CustomerHandler, IPatientRepository, DapperPatientRepository, CustomerEndpoints, CustomerGatewayEndpoints, ICustomerServiceClient, and CustomerServiceClient.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL because full dirty scope includes pre-existing AGENTS.md/CLAUDE.md, previous message mark-read backend/FE slice, docs, and expected Customer/Gateway/FE changes.
BE tests/build and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later backend build/test or runtime smoke with seeded `customer.patient_message_threads` row if owner requests verification sweep.

**BE-PATIENT-PORTAL-MESSAGES-MARK-READ-01 — Implemented/verified source-local.**

Goal:
- Let patient portal message threads be marked as read through Customer Service persistence instead of leaving unread state local-only.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Reuse existing `customer.patient_message_threads.unread_count`; no migration needed.
- Provider-free read-state update + patient portal audit only; no realtime messaging, attachment provider, notification delivery, FE wiring, seed data, or runtime smoke in this slice.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/customer-service/tests/CustomerService.Tests/CustomerEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/CustomerServiceClientTests.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- Customer route `PUT /api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read` requires `auditReason`.
- Handler validates tenant/patient/thread ids, confirms patient belongs to tenant, and builds `mark-read/messages` portal audit context.
- Repository sets `unread_count = 0`, updates `updated_at_utc`, and inserts portal audit in the same transaction only when the thread exists in the tenant/patient scope.
- Gateway forwards the route and preserves tenant/correlation headers.

Verify:
```txt
GitNexus impact LOW for CustomerHandler, IPatientRepository, DapperPatientRepository, CustomerEndpoints, CustomerGatewayEndpoints, ICustomerServiceClient, and CustomerServiceClient.
RED confirmed missing Customer repository/request contract and Gateway client method.
Focused CustomerEndpointTests PASS 16/16.
Focused ApiGateway ClinicOperationsGatewayEndpointTests + CustomerServiceClientTests PASS 28/28.
git diff --check PASS with LF/CRLF warnings only.
docker compose -f infrastructure/docker/docker-compose.dev.yml config PASS.
Backend restore/build/test PASS 496/496, build 0 warnings/errors.
gitnexus detect-changes --scope all HIGH because full dirty scope includes pre-existing AGENTS.md/CLAUDE.md plus expected Customer/Gateway endpoint/test changes.
```

Current stopping point:
- Source/local verification complete. Runtime API smoke with a seeded `customer.patient_message_threads` row remains a later follow-up if owner wants runtime proof.

**BE-BIL-REFUND-OPERATION-REQUEST-01 — Implemented/no-test per owner override.**

Goal:
- Persist Owner Admin refund requests as provider-free Billing operation intents instead of leaving refund actions as local UI drafts only.

Scope:
- Billing Service Application/API/migration + API Gateway forward route/client mapping.
- Provider-free operation intent only; no payment provider reversal, webhook handling, settlement ledger, FE wiring, seed data, or runtime migration apply in this slice.

Files touched:
- `backend/shared/contracts/Billing/TenantBillingOperationContracts.cs`
- `backend/services/billing-service/src/BillingService.Application/Billing/TenantBillingOperationHandler.cs`
- `backend/services/billing-service/src/BillingService.Api/Endpoints/TenantBillingEndpoints.cs`
- `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0002_create_billing_operation_requests.sql`
- `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0003_allow_billing_refund_operation_requests.sql`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/OwnerBillingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Billing/IBillingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Billing/BillingServiceClient.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- Billing route `POST /api/owner/tenants/{tenantId}/billing/refund-requests` creates operation type `refund`.
- Refund request requires invoice id, requestedBy, and reason through the existing Billing operation validation path.
- Gateway forwards the refund route and preserves Owner role/correlation headers through existing Billing client.
- Migration updates operation type constraint for both fresh and already-applied Billing schemas.

Verify:
```txt
GitNexus impact LOW for TenantBillingOperationHandler, TenantBillingEndpoints, OwnerBillingGatewayEndpoints, and BillingServiceClient; shared contract symbol was ambiguous but limited to billing operation record comments.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply/API smoke and Clinic Admin Billing refund UI wiring before closing the visible UI gap end to end.

**BE-NOTIFICATION-TEST-PROBE-INAPP-01 — Implemented/no-test per owner override.**

Goal:
- Make Notification test probes create a real in-app inbox notification when `in-app` is one of the selected channels, without adding Email/SMS/Zalo providers.

Scope:
- Notification Service Infrastructure repository only.
- Provider-free in-app materialization in the same transaction as test-probe persistence/audit.

Files touched:
- `backend/services/notification-service/src/NotificationService.Infrastructure/Persistence/DapperTenantNotificationRepository.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- `RegisterTestProbeAsync` inserts into `notification.tenant_notifications` when selected channels include `in-app`.
- Probe row, in-app inbox row, and probe audit row share the same transaction.
- Email/SMS/Zalo channels do not call any provider in this slice.

Verify:
```txt
GitNexus impact LOW for DapperTenantNotificationRepository.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply/API smoke to prove in-app row appears through the Notification inbox API.

**BE-NOTIFICATION-TEST-PROBE-PERSISTENCE-01 — Implemented/no-test per owner override.**

Goal:
- Persist Clinic Admin "test notification" actions in Notification Service as provider-free probes instead of leaving the test button as a local-only UI draft.

Scope:
- Notification Service Application/Infrastructure/API + API Gateway forward route/client.
- Provider-free probe persistence and audit only; no Email/SMS/Zalo delivery provider, worker dispatch, FE wiring, seed data, or runtime migration apply in this slice.

Files touched:
- `backend/shared/contracts/Notifications/NotificationContracts.cs`
- `backend/services/notification-service/src/NotificationService.Application/Notifications/ITenantNotificationRepository.cs`
- `backend/services/notification-service/src/NotificationService.Application/Notifications/TenantNotificationHandler.cs`
- `backend/services/notification-service/src/NotificationService.Infrastructure/Persistence/DapperTenantNotificationRepository.cs`
- `backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0003_create_tenant_notification_test_probes.sql`
- `backend/services/notification-service/src/NotificationService.Api/Endpoints/TenantNotificationEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/NotificationGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Notifications/INotificationServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Notifications/NotificationServiceClient.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- Notification route `POST /api/tenants/{tenantId}/notifications/test-probes` validates audit reason, event id, channels, and digest mode before persisting.
- Test probe persistence writes a probe row and audit row in the same transaction.
- Gateway forwards the test-probe route and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, event/channel/digest/status constraints, and indexes for tenant/time and tenant/event query paths.

Verify:
```txt
GitNexus impact LOW for TenantNotificationHandler, DapperTenantNotificationRepository, TenantNotificationEndpoints, NotificationGatewayEndpoints, and NotificationServiceClient.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply/API smoke and FE test-button wiring before closing the visible UI gap end to end.

**BE-NOTIFICATION-PREFERENCES-PERSISTENCE-01 — Implemented/no-test per owner override.**

Goal:
- Persist Clinic Admin notification preferences in Notification Service instead of leaving channel/digest/quiet-hours choices as local UI drafts only.

Scope:
- Notification Service Application/Infrastructure/API + API Gateway forward route/client.
- Provider-free preference persistence and audit only; no Email/SMS/Zalo delivery provider, digest scheduler, FE wiring, seed data, or runtime migration apply in this slice.

Files touched:
- `backend/shared/contracts/Notifications/NotificationContracts.cs`
- `backend/services/notification-service/src/NotificationService.Application/Notifications/ITenantNotificationRepository.cs`
- `backend/services/notification-service/src/NotificationService.Application/Notifications/TenantNotificationHandler.cs`
- `backend/services/notification-service/src/NotificationService.Infrastructure/Persistence/DapperTenantNotificationRepository.cs`
- `backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0002_create_tenant_notification_preferences.sql`
- `backend/services/notification-service/src/NotificationService.Api/Endpoints/TenantNotificationEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/NotificationGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Notifications/INotificationServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Notifications/NotificationServiceClient.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- Notification route `GET /api/tenants/{tenantId}/notifications/preferences?limit=...` returns tenant-scoped saved preferences with quiet-hours and digest mode defaults when no rows exist.
- Notification route `PUT /api/tenants/{tenantId}/notifications/preferences` validates event/channel/digest/quiet-hours/audit reason before upserting preferences.
- Preference update writes audit payload in the same transaction.
- Gateway forwards preference read/update routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, event/channel/digest/quiet-hours constraints, tenant/event uniqueness, and audit indexes.

Verify:
```txt
GitNexus index refreshed; impact LOW for TenantNotificationHandler, ITenantNotificationRepository, DapperTenantNotificationRepository, TenantNotificationEndpoints, NotificationGatewayEndpoints, INotificationServiceClient, and NotificationServiceClient.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply/API smoke and FE Notification Preferences wiring before this closes the visible UI gap end to end.

**BE-PATIENT-APPOINTMENT-REBOOK-REQUESTS-01 — Implemented/no-test per owner override.**

Goal:
- Persist patient portal rebook/slot-hold requests in Booking Service instead of leaving rebook workflow as a local action intent only.

Scope:
- Booking Service Application/Infrastructure/API + API Gateway forward route/client.
- Provider-free workflow request persistence only; no appointment mutation, provider availability lock, notification delivery, FE wiring, seed data, or runtime migration apply in this slice.

Files touched:
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0004_create_patient_appointment_rebook_requests.sql`
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Acceptance criteria:
- Booking route `POST /api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}/rebook-requests` validates tenant/patient/appointment scope before persisting request.
- Optional preferred time must include both start/end and a requested date; start must be before end.
- Booking route `GET /api/tenants/{tenantId}/patients/{patientId}/appointments/rebook-requests?limit=...` returns latest requests for matching tenant/patient.
- Gateway forwards list/register routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, source appointment FK, workflow status/time/audit constraints, and indexes for tenant/patient, source appointment, and future worker expiry scan.

Verify:
```txt
GitNexus impact LOW for BookingHandler/DapperAppointmentRepository/BookingEndpoints/BookingGatewayEndpoints/IBookingServiceClient/BookingServiceClient and MEDIUM for IAppointmentRepository due interface implementation/import blast radius.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply and API smoke with real tenant/patient/appointment before marking Done under the default backend gate.

**BE-NOTIFICATION-INBOX-READ-STATE-01 — Implemented/no-test per owner override.**

Goal:
- Replace the Clinic Admin notification inbox local read-state draft with a provider-free backend read-model and auditable mark-read API.

Scope:
- New Notification Service Clean Architecture shell + API Gateway forward routes.
- PostgreSQL migration `notification.tenant_notifications` and `notification.tenant_notification_read_audit_logs`.
- No realtime sync, email/SMS/Zalo provider delivery, seed data, FE wiring, runtime migration apply, or notification worker.

Files touched:
- `backend/shared/contracts/Notifications/NotificationContracts.cs`
- `backend/services/notification-service/src/NotificationService.*`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/NotificationGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Notifications/INotificationServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Notifications/*`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Program.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/appsettings*.json`
- `backend/ClinicSaaS.Backend.sln`

Acceptance criteria:
- Notification Service route `GET /api/tenants/{tenantId}/notifications?type=&unreadOnly=&limit=` returns tenant-scoped inbox rows with counts.
- Notification Service route `PUT /api/tenants/{tenantId}/notifications/read` updates read-state and writes audit reason in one transaction.
- Gateway forwards both routes and preserves tenant guard + correlation id.
- Migration has Vietnamese comments, tenant_id, type/tone constraints, unread/list indexes, and audit JSON array check.

Verify:
```txt
GitNexus impact LOW for AddApiGatewayInfrastructure and RecordingBookingServiceClient; top-level/new Notification symbols source fallback before index refresh.
git diff --check PASS with LF/CRLF warnings only.
Backend build PASS with no warnings/errors.
Tests/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source/build complete. Needs later runtime migration apply and API smoke with real tenant before marking Done under the default backend gate.

**BE-PATIENT-APPOINTMENT-ACTIONS-01 — Implemented/no-test per owner override.**

Goal:
- Persist patient portal appointment rating/rebook intents in Booking Service instead of leaving those actions local-only.

Scope:
- Booking Service Application/Infrastructure/API + API Gateway forward route/client.
- Provider-free action persistence only; no slot hold, actual rebook workflow, rating moderation, notification delivery, FE wiring, seed data, or runtime migration apply in this slice.

Files touched:
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0003_create_patient_appointment_actions.sql`
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance criteria:
- Booking route `POST /api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}/actions` validates tenant/patient/appointment scope before persisting action.
- Rating action requires score 1..5; rebook action must not include score.
- Booking route `GET /api/tenants/{tenantId}/patients/{patientId}/appointments/actions?limit=...` returns latest actions for matching tenant/patient.
- Gateway forwards list/register routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, patient/appointment fields, action/rating/audit constraints, and indexes for tenant/patient and appointment trace.

Verify:
```txt
GitNexus impact LOW for BookingHandler/DapperAppointmentRepository/BookingEndpoints/BookingGatewayEndpoints/BookingServiceClient/IBookingServiceClient and MEDIUM for IAppointmentRepository due interface implementation/import blast radius.
Tests/build/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source implemented only. Needs later build/test and runtime migration smoke before marking Done under the default backend gate.

**BE-PATIENT-PORTAL-ACTION-AUDIT-01 — Done/Verified source/local + runtime-smoke.**

Goal:
- Ghi audit tenant/patient-scoped cho hanh dong patient portal thay vi chi hien local draft tren FE.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Provider-free audit persistence only; no lab/message read-model, PDF, realtime, notification delivery, or FE wiring in this slice.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0006_create_patient_portal_action_audit_logs.sql`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.*`
- Focused Customer/Gateway tests.

Verify:
```txt
RED focused CustomerService compile failed on missing portal action audit contracts/methods.
GREEN CustomerService focused PASS 41/41.
GREEN ApiGateway focused PASS 26/26.
git diff --check PASS with LF/CRLF warnings only.
docker compose dev config PASS.
Backend restore/build/test PASS 492/492, build 0 warnings/errors.
GitNexus detect HIGH expected Customer/Gateway route+repository+tests plus docs dirty.
```

Current stopping point:
- Runtime smoke complete after loading `deploy.local.ps1`: migration 0006 applied idempotently, Customer Service + API Gateway artifacts published/restarted from current source, Gateway health `200`, POST portal action returned `202`, DB audit row matched `1|mark-read|lab-results`, missing auditReason returned `400`, cleanup left `0` rows.
- Owner no-test/comment request handled by adding Vietnamese PII/audit comments above Customer/Gateway sensitive-write and portal-action endpoint blocks, plus XML docs for new public audit contracts/methods; tests/build skipped for that comment-only follow-up.

**BE-NEXT-PROVIDER-PERSISTENCE-01 — Planned / approval gate.**

Goal:
- Chuyen huong tu FE local-draft sang backend/API persistence. Moi slice tiep theo phai dong mot hanh vi san pham that: co contract, tenant guard, persistence/audit neu can, Gateway, test, va FE wiring sau khi backend xanh.

Decision:
- Pause FE-only local-draft slices.
- Recommended first backend slice: **BE-PATIENT-PORTAL-ACTIONS-01** because public-web already has patient dashboard/appointments/lab/messages draft surfaces and no SMTP/ACME/payment provider is required.
- Full token/workflow rationale and candidate backlog live in `temp/codex-token-workflow-audit.md` to keep this active plan short.

Acceptance / verify:
- Backend contract + tenant/patient guard + persistence/audit where needed.
- Focused service/Gateway tests, full backend build/test.
- FE wiring only after backend green; then frontend typecheck/build.

Current stopping point:
- First backend patient portal audit slice is runtime verified. Next backend-owned provider/API persistence slice should be lab/message/read-model or appointment history detail unless owner explicitly asks FE API wiring first.

**BE-PATIENT-PORTAL-ACTION-READ-01 — Implemented/no-test per owner override.**

Goal:
- Cho Patient Portal doc read-model audit action da ghi, thay vi chi ghi du lieu ma khong co API doc lai.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Dung lai bang `customer.patient_portal_action_audit_logs` tu migration 0006; khong them migration, provider, FE wiring, PDF, realtime, notification delivery.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- Compile-safety route metadata/stub updates in existing Gateway/Customer tests.

Acceptance criteria:
- Customer route `GET /api/tenants/{tenantId}/patients/{patientId}/portal-actions?limit=...` reads latest audit rows for matching tenant/patient.
- Missing patient returns `404` through Customer handler null result.
- `limit` is clamped to 1..50 before repository query.
- Gateway forwards the same route and preserves tenant/correlation headers.
- No new DB table/provider side effect.

Verify:
```txt
GitNexus impact LOW for CustomerHandler/IPatientRepository/DapperPatientRepository/CustomerEndpoints/CustomerGatewayEndpoints/CustomerServiceClient; MEDIUM for ICustomerServiceClient because Gateway test stubs implement the interface.
Tests/build skipped by owner instruction "khong can test".
```

Current stopping point:
- Source implemented only. Runtime smoke/build/test intentionally skipped by owner override; do not mark this slice Done under default backend gate until a later verify sweep runs.

**BE-PATIENT-PORTAL-LAB-RESULTS-READ-01 — Implemented/no-test per owner override.**

Goal:
- Cho Patient Portal đọc danh sách/chi tiết kết quả xét nghiệm từ backend read-model thay vì chỉ dùng local fixture trong public-web.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Thêm migration `0007_create_patient_lab_results.sql` cho bảng `customer.patient_lab_results`.
- Provider-free read-model only; không PDF generation, notification delivery, FE wiring, seed data, realtime, hoặc runtime migration apply trong slice này.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0007_create_patient_lab_results.sql`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- Compile-safety stub update in `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`.

Acceptance criteria:
- Customer route `GET /api/tenants/{tenantId}/patients/{patientId}/lab-results?limit=...` reads latest lab results for matching tenant/patient.
- Customer route `GET /api/tenants/{tenantId}/patients/{patientId}/lab-results/{labResultId}` reads one result within matching tenant/patient.
- Missing patient or result returns `404` through handler null result.
- `limit` is clamped to 1..50 before repository query.
- Gateway forwards both routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, patient FK, status/value JSON checks, and indexes for tenant/patient/date plus unread.

Verify:
```txt
GitNexus impact LOW for CustomerHandler/IPatientRepository/DapperPatientRepository/CustomerEndpoints/CustomerGatewayEndpoints/ICustomerServiceClient/CustomerServiceClient.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source implemented only. Do not mark this slice Done under default backend gate until a later verify sweep runs build/test and applies migration/runtime smoke.

**BE-PATIENT-PORTAL-LAB-RESULTS-MARK-READ-01 / BE-PATIENT-PORTAL-MESSAGES-READ-01 — Implemented/no-test per owner override.**

Goal:
- Đóng thêm hai local-only patient portal gaps: đánh dấu lab result đã đọc bằng API thật và đọc thread tin nhắn từ backend read-model.

Scope:
- Customer Service Application/Infrastructure/API + API Gateway forward route/client.
- Lab mark-read dùng bảng `customer.patient_lab_results` và ghi portal audit vào `customer.patient_portal_action_audit_logs` trong cùng transaction.
- Message read-model dùng migration `0008_create_patient_message_threads.sql`.
- Provider-free read-model/action persistence only; không realtime messaging, attachment download provider, notification delivery, FE wiring, seed data, hoặc runtime migration apply trong slice này.

Files touched:
- `backend/services/customer-service/src/CustomerService.Application/CustomerHandler.cs`
- `backend/services/customer-service/src/CustomerService.Application/Patients/IPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0008_create_patient_message_threads.sql`
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/CustomerServiceClient.cs`
- Compile-safety stub update in `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`.

Acceptance criteria:
- Customer route `PUT /api/tenants/{tenantId}/patients/{patientId}/lab-results/{labResultId}/read` clears unread flag and writes portal audit with required `auditReason`.
- Customer route `GET /api/tenants/{tenantId}/patients/{patientId}/messages?limit=...` reads latest message threads for matching tenant/patient.
- Customer route `GET /api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}` reads one thread within matching tenant/patient.
- Missing patient/result/thread returns `404` through handler null result.
- Gateway forwards all routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, patient FK, JSON array check, unread index, and tenant/patient/last-message index.

Verify:
```txt
GitNexus impact LOW for the same Customer/Gateway symbols used by the lab read-model slice.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source implemented only. Commit split should run now per owner cadence after about five backend patient portal functions; do not mark Done under default backend gate until a later verify sweep runs build/test and applies migrations/runtime smoke.

**BE-PATIENT-PORTAL-APPOINTMENTS-READ-01 — Implemented/no-test per owner override.**

Goal:
- Cho Patient Portal đọc danh sách/chi tiết lịch hẹn từ Booking Service read-model thay vì chỉ dùng local snapshot trong public-web.

Scope:
- Booking Service Application/Infrastructure/API + API Gateway forward route/client.
- Thêm migration `0002_create_patient_appointment_history.sql` cho bảng `booking.patient_appointment_history`.
- Provider-free read-model only; không rating persistence, rebook workflow, patient auth provider, notification delivery, FE wiring, seed data, hoặc runtime migration apply trong slice này.

Files touched:
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0002_create_patient_appointment_history.sql`
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- Compile-safety stub update in `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`.

Acceptance criteria:
- Booking route `GET /api/tenants/{tenantId}/patients/{patientId}/appointments?limit=...` reads latest appointment history rows for matching tenant/patient.
- Booking route `GET /api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}` reads one appointment within matching tenant/patient.
- `limit` is clamped to 1..50 before repository query.
- Gateway forwards both routes and preserves tenant/correlation headers.
- SQL migration has Vietnamese comments, `tenant_id`, `patient_id`, JSON action array check, status group check, and indexes for tenant/patient/date plus status group.

Verify:
```txt
GitNexus impact LOW for BookingHandler/IAppointmentRepository/DapperAppointmentRepository/BookingEndpoints/BookingGatewayEndpoints/IBookingServiceClient/BookingServiceClient.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/runtime migration apply skipped by owner instruction "khong can test".
```

Current stopping point:
- Source implemented only. Commit split should run now per owner cadence; do not mark Done under default backend gate until a later verify sweep runs build/test and applies migration/runtime smoke.

**BE/FE-WCMS-FAVICON-OG-SAVE-01 — Done/Verified source/local/typecheck/build.**

Goal:
- Preserve Website CMS `seoMeta.ogImageUrl` end-to-end so Clinic Admin Brand & Logo can save OG image URL through the existing settings update path.

Scope:
- Website CMS shared contract and Mongo settings document mapping only.
- Paired frontend shared type/API adapter and Brand & Logo UI.
- No new backend endpoint, upload provider, migration, publish flow, runtime deploy, or Figma change.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Paired frontend files in `temp/plan.frontend.md`.

Acceptance criteria:
- `WebsiteSeoMeta` includes optional `OgImageUrl`.
- Mongo settings document writes and reads `seo_meta.og_image_url`.
- Existing Website CMS settings update path preserves favicon URL and OG image URL.
- Backend restore/build/test PASS.

Verify:
```txt
GitNexus impact LOW for WebsiteSeoMeta/createWebsiteCmsClient.
RED focused Website CMS test failed on missing WebsiteSeoMeta OgImageUrl.
GREEN focused Website CMS test PASS 1/1.
git diff --check PASS with LF/CRLF warnings only.
docker compose dev config PASS.
Backend restore/build/test PASS 484/484, build 0 warnings/errors.
Frontend typecheck/build PASS.
GitNexus detect HIGH expected shared Website CMS contract/Mongo + frontend settings flow plus pre-existing AGENTS/CLAUDE metadata dirty.
```

Current stopping point:
- Source/local verification complete; runtime smoke skipped because no new provider/runtime side effect was added.

**BE-CAD-APT-RANGE-QUERY-01 — Done/Verified source/local + runtime API smoke.**

Goal:
- Cho phép Clinic Admin Appointment Calendar đọc lịch hẹn theo khoảng ngày `from/to` để day/week/month không còn chỉ gọi một `date` rồi lọc UI-only.

Scope:
- Booking Service read-only appointment list query.
- API Gateway Booking forward-only route/client plus pre-forward invalid range guard.
- Không đổi create/status mutation, không thêm DB migration, không đổi auth model.

Files touched:
- `backend/services/booking-service/src/BookingService.Application/Appointments/IAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Application/BookingHandler.cs`
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/tests/BookingService.Tests/*Appointment*`
- `backend/services/api-gateway/src/ApiGateway.Application/Booking/IBookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Booking/BookingServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/BookingGatewayEndpoints.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`

Implementation rules:
- Giữ `date` query tương thích cho call cũ.
- Nếu có `from/to`, validate cả hai là ISO date và `from <= to`; lỗi input trả `400`.
- Query luôn tenant-scoped; không fallback tenant/date hardcoded.
- Gateway forward nguyên query string hợp lệ tới Booking Service và giữ tenant/correlation headers.

Acceptance criteria:
- Booking `GET /api/tenants/{tenantId}/appointments?from=YYYY-MM-DD&to=YYYY-MM-DD` trả các appointment trong inclusive range.
- `date=YYYY-MM-DD` vẫn hoạt động như trước.
- Invalid range trả `400`.
- Gateway forward `from/to` thay vì drop query string.
- Focused Booking + Gateway tests RED rồi GREEN; full backend build/test PASS trước khi Done.

Verify:
```txt
GitNexus impact LOW for BookingHandler, IAppointmentRepository, DapperAppointmentRepository, MapBookingEndpoints, BookingGatewayEndpoints, createClinicOperationsApiClient, createClinicOperationsClient, and filterAppointmentsForCalendar.
RED Booking focused tests failed on missing ListByDateRangeAsync/handler overload; RED Gateway focused tests failed on old IBookingServiceClient signature; RED Gateway invalid-range follow-up failed 200 vs expected 400; RED clinic-admin typecheck failed because listAppointments only accepted string.
GREEN focused Booking tests PASS 13/13.
GREEN focused ApiGateway ClinicOperations tests PASS 18/18.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Backend restore PASS.
Backend build PASS 0 warnings/errors.
Backend test PASS 484/484.
Frontend full typecheck PASS.
Frontend full build PASS.
GitNexus detect MEDIUM expected because this is cross-lane Booking/Gateway/Clinic Admin appointment range scope plus pre-existing AGENTS/CLAUDE metadata dirty.
```

Runtime smoke:
- Booking Service and API Gateway runtime-smoke artifacts were published from current source, uploaded through gitignored SSH env, and restarted only for those two containers.
- Gateway smoke after `deploy.local.ps1` PASS: health `200`, legacy `date` `200`, week/month `from/to` `200`, reversed/partial/bad-format range `400`.
- Recent container status Up; only known non-fatal `libgssapi_krb5.so.2` log line appeared.

Current stopping point:
- Booking Service and API Gateway support read-only appointment `from/to` range query while `date` remains compatible; Gateway also rejects malformed/partial/reversed `from/to` before downstream forwarding.
- Source/local and runtime API smoke are complete for the appointment range read path.

**BE-TPL-TENANT-REGISTRY-GATEWAY-01 — Done/Verified source/local.**

Goal:
- Let Clinic Admin Template Library read the global Template registry without faking Owner Super Admin access.

Scope:
- API Gateway Template contract only plus focused tests.
- Add tenant-scoped Clinic Admin read routes:
  - `GET /api/tenants/{tenantId}/template/registry`
  - `GET /api/tenants/{tenantId}/template/registry/{templateKey}`
- Reuse existing `ITemplateServiceClient.ListTemplatesAsync/GetTemplateAsync`.
- Keep Owner routes and apply/active/preview-diff behavior compatible.

Files touched:
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/OwnerTemplateGatewayEndpointTests.cs`

Acceptance criteria:
- Matching tenant context + Clinic Admin role can read Template registry through Gateway.
- Wrong Clinic role is rejected before forwarding.
- Existing Owner template list/apply and tenant apply routes remain compatible.
- Full backend build/test PASS.

Verify:
```txt
GitNexus impact LOW for MapTemplateContract, ITemplateServiceClient, and TemplateServiceClient.
RED focused tenant template registry tests failed with route 404.
GREEN focused OwnerTemplateGatewayEndpointTests PASS 7/7.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 477/477, build 0 warnings/errors.
GitNexus detect MEDIUM expected combined Gateway domain/template + FE Website CMS/template dirty scope.
Runtime smoke skipped because this is source/contract Gateway read route with focused guard/forward tests and no provider/runtime side effect.
```

Current stopping point:
- Gateway Template registry read is ready for Clinic Admin Template Library.
- Template apply runtime smoke remains deferred until there is a safe active-template cleanup/revert path.

**BE-DOMAIN-SETTINGS-DNS-SSL-GATEWAY-01 — Done/Verified source/local + runtime smoke.**

Goal:
- Let Clinic Admin Domain Settings read and mutate DNS/SSL state through API Gateway using tenant-scoped Clinic Admin headers, matching Domain Service's Clinic Admin contract.

Scope:
- API Gateway domain contract only plus focused tests.
- Change `/api/tenants/{tenantId}/domains` and `/ssl-status` to use Tenant Service DNS/SSL persistence response shape.
- Keep register/detail/verify/publish through Domain Service.
- Keep DNS retry and SSL request through Tenant Service.

Files touched:
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/DomainManagementGatewayEndpointTests.cs`

Acceptance criteria:
- Clinic Admin with matching `X-Tenant-Id` can read domain DNS/SSL state through Gateway.
- Wrong Clinic role is rejected before forwarding.
- Domain list response shape matches `DomainDnsSslListResponse` for frontend Domain Settings.
- Full backend build/test PASS.
- Runtime API smoke proves current Gateway source forwards to Tenant Service.

Verify:
```txt
GitNexus pre-edit impact LOW for MapDomainContract and DomainServiceClient.
RED focused ApiGateway domain tests failed on list still using DomainService shape and wrong-role not blocked.
GREEN focused ApiGateway domain tests PASS 4/4.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 475/475, build 0 warnings/errors.
Runtime smoke PASS after deploy.local.ps1 + SSH tunnel to Tenant Service: local Gateway current source GET /api/tenants/{tenantId}/domains with X-Clinic-Role clinic.admin returned 200 and items=1.
GitNexus detect MEDIUM expected Gateway domain flow plus FE domain client/page scope; AGENTS/CLAUDE metadata dirty from analyze is unrelated.
```

Current stopping point:
- Backend Gateway domain DNS/SSL state route is ready for Clinic Admin Domain Settings.
- Provider-level custom-domain DNS/ACME remains blocked until operator env exists.

**BE-TPL-GATEWAY-FORWARD-01 — Done/Verified source/local + server runtime smoke.**

Goal:
- Replace the remaining API Gateway-local Template Service contract stubs with forward-only routes to Template Service, now that Template Service owns registry/detail/apply/active/diff contract behavior.

Scope:
- Backend API Gateway only: `ITemplateServiceClient`, `TemplateServiceClient`, `Phase4ContractEndpoints`, and focused ApiGateway tests.
- No Template Service persistence/schema change.
- No provider, DNS, ACME, SMTP, billing, or frontend change.

Acceptance criteria:
- `GET /api/templates/` forwards to Template Service.
- `GET /api/templates/{templateKey}` forwards escaped `templateKey`.
- Clinic Admin `POST /api/tenants/{tenantId}/template/apply`, `GET /active`, and `POST /preview-diff` forward to Template Service with `X-Tenant-Id` and correlation id.
- Existing Owner Super Admin template apply forwarding stays compatible.
- Missing/mismatched tenant header still fails at Gateway guard before forwarding.

Verify:
```txt
GitNexus pre-edit impact LOW for ITemplateServiceClient, TemplateServiceClient, and MapTemplateContract.
TDD RED focused ApiGateway Template tests failed on missing forward methods.
Focused Template tests PASS 12/12.
Full ApiGateway.Tests PASS 111/111.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS after build: build 0 warnings/errors, backend tests 473/473.
Server runtime smoke PASS after API Gateway publish/restart on VPS runtime-smoke: Gateway health 200, Template list 200, Template detail 200, Owner apply 202, active template read 200, preview diff 200, tenant mismatch 403, Template DB cleanup leftovers 0.
```

Current stopping point:
- Source/local verification and Gateway runtime smoke complete.
- Next implementation step is provider config-dependent runtime smoke (SMTP/ACME) or another approved Customer/Clinic Admin API slice.

**DEVOPS-WCMS-ASSET-ROUTE-01 — Done/Verified server runtime smoke.**

Goal:
- Chốt hướng triển khai production/staging cho asset logo Website CMS sau khi `BE-WCMS-LOGO-BINARY-STORAGE-01` và `FE-WCMS-LOGO-UPLOAD-UI-01` đã verified.

Decision:
- Website CMS Service tiếp tục sở hữu upload/storage và public read endpoint `/assets/tenants/{tenantId}/logos/{fileName}`.
- Production/staging dùng filesystem runtime mount trước: operator tạo thư mục/volume ngoài repo, mount vào container Website CMS, và set `WebsiteCms__Assets__AssetRootPath` tới path absolute trong container.
- `WebsiteCms__Assets__PublicBasePath` giữ mặc định `/assets/tenants` để tương thích Tenant onboarding logo metadata worker và FE Brand & Logo UI.
- Edge/reverse proxy không đọc trực tiếp file trong phase này; route `/assets/tenants/...` nên proxy tới Website CMS Service để giữ validation path traversal ở service. Nếu sau này dùng CDN/object storage, tách thành provider slice riêng.

Likely files / areas if owner approves runtime apply:
- Runtime/server only: Website CMS container env + volume mount on VPS/runtime compose or operator deployment script.
- Optional edge config: nginx/edge forwards `/assets/tenants/` to Website CMS internal URL without rewriting tenant/file path.
- Docs: `docs/deployment/server-bootstrap.md`, `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`.

Acceptance criteria:
- No secret, real host, real server path, connection string, uploaded customer logo, token, or SSH key is written to tracked files.
- Website CMS container has `WebsiteCms__Assets__AssetRootPath` set to an absolute mounted path outside repo.
- Public asset URL stays `/assets/tenants/{tenantId}/logos/{fileName}`.
- Runtime smoke uploads a small PNG through Gateway, saves `logoUrl`, reads the public asset URL, checksum matches, and cleanup removes uploaded smoke file/settings.
- Edge/proxy smoke, if configured, proves `/assets/tenants/...` works from the same public origin used by frontend.

Verify plan before runtime apply:
```powershell
git diff --check
docker compose -f infrastructure/docker/docker-compose.prod.yml config
```

Runtime smoke plan after operator/runtime values exist:
```powershell
. .\deploy.local.ps1
# restart only Website CMS and API Gateway/edge if their env/route changes
# upload logo through Gateway, GET returned logoUrl, compare SHA-256, cleanup
```

Verify:
```txt
Focused Website CMS logo tests PASS 45/45.
Focused API Gateway Website CMS tests PASS 52/52.
Published current Website CMS and API Gateway artifacts to VPS runtime-smoke.
Restarted Website CMS under the Gateway-expected internal DNS name with server-local asset root mount and `WebsiteCms__Assets__PublicBasePath=/assets/tenants`.
Restarted API Gateway with `CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL` pointing to the Website CMS internal DNS name.
Edge nginx server-local config added `/assets/tenants/` proxy to Website CMS; `nginx -t` PASS and reload PASS.
Runtime smoke PASS: Gateway health 200, Gateway logo upload 200, returned checksum matched PNG smoke, Website CMS direct asset read 200/68 bytes, edge `/assets/tenants/...` read 200/68 bytes, SHA-256 matched, uploaded smoke files cleaned.
Gateway direct `/assets/...` remains 404 by design; public asset route is owned by edge/nginx, not API Gateway.
Full backend restore/build/test PASS after runtime docs update: build 0 warnings/errors, backend tests 465/465.
`git diff --check` PASS with LF/CRLF warnings only.
GitNexus detect exit 0, risk critical because full dirty worktree includes AGENTS/CLAUDE metadata plus shared Phase4 Website CMS route and existing FE logo upload scope; expected runtime scope remains Website CMS logo storage/endpoint + Gateway forward route/client/tests + DevOps runtime handoff docs.
```

Blockers / caveats:
- Runtime apply used server-local env/config and did not write real host/path/connection string/token/SSH key into tracked files.
- This is filesystem provider-free runtime storage; no S3/CDN/image processing was added.
- Production hardening still needs operator backup/retention policy for the mounted Website CMS asset directory.

Current stopping point:
- Runtime smoke is complete for Website CMS logo upload/read through Gateway + Website CMS + edge asset route.
- Next implementation step is another approved Customer/Clinic Admin API slice, SMTP/provider runtime when config exists, auth/OIDC decision, ACME staging env fill, or billing provider worker slice.

## Last Completed Slice

**BE-WCMS-LOGO-BINARY-STORAGE-01 — Done/Verified source/local + local runtime smoke.**

Status:
- Implemented provider-free Website CMS filesystem logo storage, Gateway multipart forward, and public asset read path.
- GitNexus was re-indexed before implementation; pre-edit impact was MEDIUM for `WebsiteCmsHandler`, LOW for the Website CMS endpoint/DI and Gateway client/route symbols.

Goal:
- Add provider-free logo binary storage for Website CMS so the already verified onboarding `logo-upload` metadata worker can point `LogoUrl` at a real tenant-owned file, not only a future placeholder path.

Decision:
- Website CMS Service owns logo binary intake/storage because it already owns public website settings and Mongo CMS data.
- API Gateway stays forward-only for Clinic Admin website routes.
- Tenant Service onboarding metadata worker remains mostly unchanged: it receives a safe stored file name and writes `/assets/tenants/{tenantId}/logos/{fileName}` into Website CMS settings.
- Use filesystem storage first, behind explicit runtime config, as a provider-free step. Do not add S3/CDN/image transformation yet.

Architecture:
- `POST /api/tenants/{tenantId}/website/assets/logos` accepts `multipart/form-data` field `file` through API Gateway and Website CMS Service.
- Website CMS validates tenant context, Clinic Admin role, file size, extension, and content type; accepts only `png`, `jpg/jpeg`, and `webp` for this slice.
- Website CMS writes bytes under a configured absolute runtime asset root in a tenant-scoped path: `{AssetRootPath}/{tenantId}/logos/{storedFileName}`.
- Response returns `StoredFileName`, `LogoUrl`, `ContentType`, `SizeBytes`, and a non-secret checksum for smoke/read-back.
- `LogoUrl` uses `PublicBasePath` default `/assets/tenants`, matching current `OnboardingLogoMetadataWorkerOptions.LogoUrlPrefix`.
- Add a public read path for dev/server smoke, either explicit minimal endpoint or static-file mapping, with path traversal protection. Prefer an explicit endpoint if static-file middleware cannot validate tenant/file safely.

Likely files / areas:
- Shared contract:
  - Modify: `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- Website CMS Application:
  - Create: `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteLogoAssetHandler.cs`
  - Create: `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/IWebsiteLogoAssetStorage.cs`
  - Optionally modify: `backend/services/website-cms-service/src/WebsiteCmsService.Application/DependencyInjection.cs`
- Website CMS Infrastructure:
  - Create: `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Assets/WebsiteLogoAssetStorageOptions.cs`
  - Create: `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Assets/FileSystemWebsiteLogoAssetStorage.cs`
  - Modify: `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/DependencyInjection.cs`
- Website CMS API:
  - Modify: `backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs`
  - Optionally modify: `backend/services/website-cms-service/src/WebsiteCmsService.Api/Program.cs` if public asset serving needs middleware.
- API Gateway:
  - Modify: `backend/services/api-gateway/src/ApiGateway.Application/WebsiteCms/IWebsiteCmsServiceClient.cs`
  - Modify: `backend/services/api-gateway/src/ApiGateway.Infrastructure/WebsiteCms/WebsiteCmsServiceClient.cs`
  - Modify: `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- Tests:
  - Add/modify focused Website CMS tests under `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/`
  - Add/modify focused Gateway tests under `backend/services/api-gateway/tests/ApiGateway.Tests/`
- Docs after verify:
  - `temp/plan.backend.md`, `docs/current-task.backend.md`, and `docs/current-task.md` if checkpoint/Done state changes.

Out of scope:
- No frontend upload UI in this backend slice.
- No S3/Azure Blob/CDN/provider SDK, image resize, virus scan, EXIF processing, favicon upload, slider media upload, Website CMS publish, DNS/ACME, or email delivery.
- No Mongo schema migration unless the implementation proves asset metadata must be persisted; the first slice can return upload response and let current settings `LogoUrl` store the public path.
- No secret, host path, IP, connection string, token, SSH key, or uploaded real customer logo committed or pasted into docs.

Acceptance criteria:
- Website CMS rejects missing file, zero-byte file, oversized file, unsafe filename, unsupported extension/content type, tenant mismatch, and wrong/missing Clinic Admin role.
- Website CMS accepts a small PNG/JPEG/WebP logo and stores it only below the configured tenant-scoped logo directory.
- Response `LogoUrl` is exactly compatible with current metadata worker path format: `/assets/tenants/{tenantId}/logos/{storedFileName}`.
- Public asset read path returns the uploaded bytes for that tenant/file and rejects path traversal.
- API Gateway forwards multipart upload to Website CMS, preserves tenant/correlation headers, and does not buffer/log file bytes beyond normal request handling.
- Existing Website CMS settings/sliders/pages and Tenant onboarding metadata worker tests continue to pass.

Required GitNexus pre-edit impact targets after re-index:
```powershell
npx gitnexus analyze
gitnexus impact "MapWebsiteCmsEndpoints" --direction upstream
gitnexus impact "WebsiteCmsHandler" --direction upstream
gitnexus impact "AddWebsiteCmsServiceInfrastructure" --direction upstream
gitnexus impact "IWebsiteCmsServiceClient" --direction upstream
gitnexus impact "WebsiteCmsServiceClient" --direction upstream
gitnexus impact "MapWebsiteCmsContract" --direction upstream
```

TDD / verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter "LogoAsset|WebsiteCmsEndpoint" --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter "WebsiteCmsServiceClient|WebsiteCmsGateway" --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
gitnexus detect-changes --scope all
```

Verify:
```txt
Focused Website CMS tests PASS 45/45.
Focused API Gateway Website CMS tests PASS 52/52.
git diff --check PASS with LF/CRLF warnings only.
docker compose config PASS.
backend restore PASS.
backend build PASS 0 warnings/errors.
backend test PASS 445/445.
GitNexus detect exit 0, risk critical due full dirty worktree including AGENTS/CLAUDE metadata plus Phase4ContractEndpoints spanning many flows; expected runtime scope is Website CMS logo asset storage/endpoint + Gateway forward-only route/client/tests.
Local runtime smoke PASS: temporary Website CMS + API Gateway processes with asset root under %TEMP%; CMS/Gateway health 200/200; POST logo through Gateway returned 200 and `/assets/tenants/{tenantId}/logos/{storedFileName}`; GET public asset from Website CMS returned 68 bytes and SHA-256 checksum matched response/file; temp processes/files cleaned.
```

Blockers / caveats:
- Production/staging still need an operator-owned mounted asset root path and edge/static asset routing decision.
- If owner wants cloud object storage/CDN instead of filesystem MVP, stop and split a provider-specific plan before implementation.
- If public asset serving belongs to edge/nginx rather than Website CMS Service, keep upload/storage in Website CMS and make edge routing a separate DevOps slice.

Current stopping point:
- Source/local implementation and local runtime smoke are complete.
- No frontend logo upload UI was added in this backend slice.
- Previous JWT runtime/login route work remains Done/Verified in `docs/current-task.backend.md` and `docs/current-task.md`.

## Completed JWT Session Slice

**BE-ID-CLINIC-ADMIN-JWT-SESSION-01 — Done/Verified source/local + server-test runtime smoke.**

Goal:
- Turn the verified provider-free Clinic Admin login contract into a signed JWT response that downstream services can consume through existing `Authorization: Bearer` tenant/role claim readers.

Rationale:
- The current login path already verifies tenant/email/password, active user, and `clinic.admin` role from Identity PostgreSQL.
- External OAuth/OIDC/provider choice is not specified and would require operator/provider credentials, so this slice should only add a first-party JWT issuer with fail-fast runtime config.
- This moves production auth/JWT readiness forward without pretending to integrate a third-party auth provider.

Scope:
- Backend only: Identity Service + shared Identity contract + focused API Gateway tests if contract shape changes.
- Add an Identity Application port for token issuance and Infrastructure implementation using `System.IdentityModel.Tokens.Jwt`.
- Extend `ClinicAdminLoginResponse` with safe token metadata: `AccessToken`, `TokenType`, `ExpiresAtUtc`, `ClaimsMode`.
- JWT claims must include `sub`, `email`, `tenant_id`, and role `clinic.admin`; do not include password, setup token, connection string, or provider secrets.
- Runtime config must fail fast when JWT issuance is enabled but issuer/audience/signing key/expiry are missing, placeholder, weak, or invalid.
- Keep current `authMode=placeholder-rbac` only if JWT issuance is disabled by config; when enabled, return `authMode=jwt-internal`.

Allowed files:
- Modify: `backend/shared/contracts/Identity/ClinicAdminLoginContracts.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Application/Auth/ClinicAdminLoginHandler.cs`
- Create: `backend/services/identity-service/src/IdentityService.Application/Auth/IClinicAdminTokenIssuer.cs`
- Create: `backend/services/identity-service/src/IdentityService.Infrastructure/Auth/ClinicAdminJwtOptions.cs`
- Create: `backend/services/identity-service/src/IdentityService.Infrastructure/Auth/ClinicAdminJwtTokenIssuer.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Application/DependencyInjection.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Infrastructure/DependencyInjection.cs`
- Modify focused Identity login tests under `backend/services/identity-service/tests/IdentityService.Tests/*ClinicAdminLogin*`
- Add focused JWT options/token issuer tests under `backend/services/identity-service/tests/IdentityService.Tests/`
- Optional docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Out of scope:
- No OAuth/OIDC/Auth0/Keycloak/provider SDK.
- No refresh token, cookie session, logout, token revocation, or browser storage decision.
- No frontend session/auth guard yet; FE follow-up waits until backend contract is verified.
- No change to existing Clinic Admin tenant route guards except tests proving current middleware can read the new JWT claims.
- No production secret committed or printed.

Acceptance criteria:
- With JWT disabled/default, existing login behavior remains compatible and tests still pass.
- With JWT enabled and valid config, login returns `authMode=jwt-internal`, `tokenType=Bearer`, non-empty signed access token, expiry, and claims mode.
- Token validates with configured issuer/audience/signing key and contains `sub`, `email`, `tenant_id`, and role `clinic.admin`.
- Invalid credentials never issue a token.
- Enabled JWT config with missing/placeholder/short signing key fails fast before service starts.
- Existing `TenantContextMiddleware` and `AuthRbacPlaceholderMiddleware` can resolve tenant/user/role from the JWT claims in focused tests.

GitNexus note:
- Current dirty login contract files are untracked, so `gitnexus impact ClinicAdminLoginResponse` and `ClinicAdminLoginHandler` return UNKNOWN until the graph can see those symbols.
- Shared middleware impact checked 2026-05-22: `AuthRbacPlaceholderMiddleware` LOW, `TenantContextMiddleware` LOW.
- Before editing any existing indexed symbol during implementation, rerun `gitnexus impact <symbol> --direction upstream`; if new login symbols are still unindexed, use focused `rg`/source review and report the fallback.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\identity-service\tests\IdentityService.Tests\IdentityService.Tests.csproj --filter "ClinicAdminLogin|ClinicAdminJwt|TenantContextMiddleware|AuthRbacPlaceholder" --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Runtime smoke gate:
- Runtime JWT proof was run with temporary server-side issuer/audience/signing key config in isolated VPS containers.
- Do not print signing keys or full JWTs in docs/logs; report only status, token claim presence, expiry, and cleanup.
- Stable production/staging enablement still needs gitignored operator config and frontend session/storage policy.

Current stopping point:
- Source/local implementation and runtime smoke proof complete.
- Production/staging JWT enablement and frontend session guard remain future decisions.

## Completed Login Contract Slice

**BE-ID-CLINIC-ADMIN-LOGIN-CONTRACT-01 — Done/Verified source/local.**

Goal:
- Add a provider-free Clinic Admin login contract after password setup so an active invited Clinic Admin can prove email/password against Identity read-model data.

Rationale:
- Invite persistence, user provisioning, delivery-time password setup token issuance, password setup redemption, Gateway public password setup, and public web activation are now implemented and verified.
- Real SMTP/provider runtime is blocked by missing gitignored config, and real external auth/JWT provider integration is a larger provider slice.
- This slice moves the auth path forward without secrets by validating the existing `identity.users.password_hash` and `identity.user_roles` data, while explicitly returning `authMode=placeholder-rbac` instead of minting production JWT/session tokens.

Scope:
- Backend only: Identity Service + API Gateway + shared Identity contracts.
- Reuse existing `identity.users.password_hash`, `identity.users.status`, and `identity.user_roles`.
- Verify `tenantId`, normalized email, active user status, `clinic.admin` role, and PBKDF2-SHA256 password hash.
- Add Gateway forward-only public route for the same contract.

Allowed files:
- Create: `backend/shared/contracts/Identity/ClinicAdminLoginContracts.cs`
- Create: `backend/services/identity-service/src/IdentityService.Application/Auth/ClinicAdminLoginHandler.cs`
- Create: `backend/services/identity-service/src/IdentityService.Application/Auth/IClinicAdminLoginRepository.cs`
- Create: `backend/services/identity-service/src/IdentityService.Infrastructure/Auth/PasswordHashing.cs`
- Create: `backend/services/identity-service/src/IdentityService.Infrastructure/Persistence/DapperClinicAdminLoginRepository.cs`
- Create: `backend/services/identity-service/src/IdentityService.Api/Endpoints/ClinicAdminLoginEndpoints.cs`
- Create: `backend/services/identity-service/tests/IdentityService.Tests/ClinicAdminLoginHandlerTests.cs`
- Create: `backend/services/identity-service/tests/IdentityService.Tests/ClinicAdminLoginEndpointTests.cs`
- Create: `backend/services/identity-service/tests/IdentityService.Tests/ClinicAdminLoginSqlShapeTests.cs`
- Create: `backend/services/identity-service/tests/IdentityService.Tests/PasswordHashingTests.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Application/DependencyInjection.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Infrastructure/DependencyInjection.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Infrastructure/Persistence/DapperPasswordSetupRepository.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Api/Program.cs`
- Modify: `backend/services/api-gateway/src/ApiGateway.Application/Identity/IIdentityServiceClient.cs`
- Modify: `backend/services/api-gateway/src/ApiGateway.Infrastructure/Identity/IdentityServiceClient.cs`
- Modify: `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/PublicIdentityGatewayEndpoints.cs`
- Modify: Gateway focused tests under `backend/services/api-gateway/tests/ApiGateway.Tests/*Identity*`
- Docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No JWT issuance, refresh token, cookie/session persistence, OAuth/OIDC provider, or production auth provider SDK.
- No frontend login wiring in this slice.
- No schema migration unless implementation discovers a missing index; if a new index is needed, stop and add database plan first.
- No real SMTP/provider config and no invite-email runtime smoke.
- No secret, token, host, or connection string committed or printed.

Acceptance criteria:
- Identity `POST /api/identity/clinic-admin/login` returns `200` with tenant/user/email/role/status/source/authMode for active `clinic.admin` user with matching password.
- Invalid password, missing user, inactive user, missing password hash, or missing `clinic.admin` role returns a generic invalid credentials error without revealing which condition failed.
- Validation errors cover empty tenant id, blank email, and blank password.
- API Gateway `POST /api/identity/clinic-admin/login` forwards request/body/correlation id and preserves Identity status/body.
- Existing password setup tests continue to pass after sharing password-hash helper.
- Focused Identity/Gateway tests PASS, backend restore/build/test PASS, `git diff --check` PASS, GitNexus detect reviewed.

Required GitNexus pre-edit impact targets:
```powershell
gitnexus impact "CompleteAsync" --direction upstream
gitnexus impact "AddIdentityServiceApplication" --direction upstream
gitnexus impact "AddIdentityServiceInfrastructure" --direction upstream
gitnexus impact "MapPublicIdentityGatewayEndpoints" --direction upstream
```

TDD/verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\identity-service\tests\IdentityService.Tests\IdentityService.Tests.csproj --filter "ClinicAdminLogin|PasswordHashing|PasswordSetup" --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter "IdentityServiceClient|PublicIdentityGateway" --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Current stopping point:
- Done source/local + Gateway runtime API smoke after Identity/Gateway redeploy. This slice does not mint production JWT/session tokens.

## Completed Config Gate Slice

**BE-ID-INVITE-EMAIL-CONFIG-GATE-01 — Done/Verified source/local.**

Goal:
- Harden Identity invite email worker startup/config validation before any real SMTP/provider runtime enablement.

Rationale:
- Current source validates SMTP config when `InviteEmailDeliveryWorker.Enabled=true`, but `PasswordSetupBaseUrl` is only validated when a message is processed by `PasswordSetupLinkBuilder`.
- Server env recheck after VPS migration shows Identity runtime has DB and worker flag only; no `InviteEmailDeliveryWorker__PasswordSetupBaseUrl` or SMTP keys are configured.
- This slice prevents a future operator from enabling the worker with a bad or placeholder setup URL and discovering the issue only after claiming an outbox row.

Scope:
- Backend only, Identity Service Infrastructure/options/tests.
- Add a boolean/options method that treats `PasswordSetupBaseUrl` as required only when worker is enabled.
- Register options validation in `AddIdentityServiceInfrastructure` so enabled worker with missing/placeholder/non-http setup URL fails fast.
- Keep worker disabled-by-default behavior unchanged.

Implementation:
- Added `InviteEmailDeliveryWorkerOptions.HasValidPasswordSetupBaseUrl()`.
- Added DI options validation for `InviteEmailDeliveryWorker PasswordSetupBaseUrl` when worker is enabled.
- Added focused tests for disabled worker behavior, unsafe setup URL rejection, and valid setup URL + SMTP config gate.

Allowed files:
- Modify: `backend/services/identity-service/src/IdentityService.Infrastructure/Invites/InviteEmailDeliveryWorkerOptions.cs`
- Modify: `backend/services/identity-service/src/IdentityService.Infrastructure/DependencyInjection.cs`
- Modify: `backend/services/identity-service/tests/IdentityService.Tests/InviteEmailDeliveryOptionsTests.cs`
- Optional docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No real SMTP credential, password, host, IP, token, or setup URL committed.
- No worker runtime enablement, no email send smoke, no provider SDK, no frontend change.
- No migration or Identity invite flow behavior change.

Acceptance criteria:
- Default disabled worker still accepts default local `PasswordSetupBaseUrl` and does not require SMTP config.
- Enabled worker with empty, placeholder, non-http, or invalid `PasswordSetupBaseUrl` fails validation with explicit `InviteEmailDeliveryWorker PasswordSetupBaseUrl` message.
- Enabled worker with valid setup URL and minimal SMTP host/from/port passes options validation.
- IdentityService.Tests focused tests PASS.
- Backend restore/build/test PASS.

Verify:
```txt
GitNexus impact LOW for InviteEmailDeliveryWorkerOptions and AddIdentityServiceInfrastructure.
TDD RED confirmed missing HasValidPasswordSetupBaseUrl compile failure.
Focused InviteEmailDeliveryOptionsTests PASS 12/12.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 419/419, build 0 warnings/errors.
GitNexus detect LOW.
```

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\identity-service\tests\IdentityService.Tests\IdentityService.Tests.csproj --filter InviteEmailDeliveryOptionsTests --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Runtime gate:
- Skip real server-test until operator supplies gitignored SMTP/provider config and production password setup base URL.
- Before runtime smoke, recheck remote env by key presence only; do not print secret values.

Current stopping point:
- Source/local hardening complete.
- Server env recheck still lacks setup URL/SMTP keys, so invite email worker remains disabled for real delivery.
- Next decision: SMTP/provider runtime smoke when config exists, auth provider/login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next UI/API slice.

**DEVOPS-REDIS-KAFKA-RUNTIME-01 — Done/Verified server runtime.**

Summary:
- Started Redis internally on VPS moi with repo `infrastructure/redis/redis.conf`.
- Started Kafka internally on VPS moi in `clinic-saas-network` without host port exposure.
- Used `apache/kafka:3.7.0` because registry no longer resolved `bitnami/kafka:3.7`.
- No application code changed.

Verify:
```txt
Redis container running; `redis-cli ping` PASS PONG.
Kafka container running; `kafka-topics --bootstrap-server localhost:9092 --list` PASS.
No host ports exposed for Redis/Kafka.
```

Current stopping point:
- VPS moi now has PostgreSQL, MongoDB, Redis, Kafka, API Gateway, Tenant, Identity, Website CMS, Template, Billing, Customer, Catalog, Booking, Domain, and ACME nginx runtime containers.
- Next decision: SMTP/provider runtime smoke, auth provider login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next UI/API slice.

**DEVOPS-ADMIN-INVITE-WORKER-RUNTIME-01 — Done/Verified server runtime.**

Summary:
- Root cause of first runtime smoke fail: VPS Tenant artifact was stale and did not include `OnboardingAdminInviteWorker`, even though source did.
- Published current Tenant Service source and deployed artifact to VPS moi.
- Temporarily enabled `OnboardingAdminInviteWorker` with internal `IDENTITY_SERVICE_URL`.
- Smoked Gateway admin-invite operation through Tenant worker into Identity invite contract.
- Restored worker disabled after smoke and cleaned all smoke rows.

Verify:
```txt
TenantService.Tests PASS 118/118.
Tenant publish/deploy PASS.
Tenant health PASS 200.
Gateway create tenant PASS 201.
Gateway admin-invite operation PASS 202.
Tenant worker processed operation to completed.
Identity rows invite/user/role/outbox PASS 1/1/1/1.
Cleanup PASS; smoke tenant/identity leftovers 0/0.
Worker restored disabled; Tenant/Identity/Gateway health PASS 200/200/200.
```

Current stopping point:
- Admin-invite operation side effect is server-runtime verified against Identity persistence/outbox.
- Email delivery worker still disabled until real SMTP/provider config and password setup frontend/base URL are supplied.
- Next decision: SMTP/provider runtime smoke, auth provider login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next UI/API slice.

**DEVOPS-IDENTITY-RUNTIME-01 — Done/Verified server runtime.**

Summary:
- Published current Identity Service source in Release mode and uploaded runtime artifact to VPS moi.
- Applied `identity` migration idempotently to PostgreSQL runtime database.
- Started `clinic-saas-identity-service-smoke` on `clinic-saas-network` with server-local env file and worker email delivery disabled.
- Updated Tenant Service runtime env with `IDENTITY_SERVICE_URL=http://clinic-saas-identity-service-smoke:8080` and restarted Tenant Service.
- No business code was changed.

Verify:
```txt
IdentityService.Tests PASS 33/33.
dotnet publish Release PASS.
Identity health PASS 200 on VPS moi.
Direct Owner invite smoke PASS: HTTP 202, created identity user/role/invite/outbox rows 1/1/1/1, cleanup PASS.
Invalid password setup smoke PASS: HTTP 400.
Tenant health after IDENTITY_SERVICE_URL update PASS 200.
Known caveat: Identity logs one non-fatal `libgssapi_krb5.so.2` load line from runtime image/Npgsql path; DB operations and health pass.
```

Current stopping point:
- Identity runtime is now available on VPS moi for direct service calls and future Tenant admin-invite worker smoke.
- Invite email delivery worker remains disabled until real SMTP/provider config and password setup frontend/base URL exist.
- Next decision: real SMTP/provider runtime smoke, auth provider login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next UI/API slice.

**DEVOPS-VPS-MIGRATION-01 — Done/Verified server migration.**

Summary:
- VPS moi da cai Docker Engine + compose plugin.
- Clone Clinic SaaS runtime smoke artifacts tu VPS cu sang `/opt/clinic-saas/runtime-smoke` tren VPS moi.
- Copy container env files vao thu muc server-local `.container-env` va chmod 600; khong ghi secret vao repo/docs.
- Restore PostgreSQL bang `pg_dump`/`pg_restore` qua SSH pipe; restore MongoDB app database bang `mongodump`/`mongorestore` qua SSH pipe.
- Copy Customer Service Data Protection key-ring tu container cu va mount vao container moi de giu kha nang doc du lieu encrypted.
- Start lai PostgreSQL, MongoDB, Website CMS, Tenant, Template, Billing, Customer, Catalog, Booking, Domain, API Gateway, ACME nginx containers tren VPS moi.

Verify:
```txt
Docker Engine/compose plugin installed on VPS moi PASS.
Container status PASS: all clinic-saas containers running.
Health PASS: Tenant 200, Website CMS 200, Template 200, Billing 200, Domain 200, Gateway 200.
Customer/Catalog/Booking `/health` return 404 because those runtime services do not expose that endpoint; containers stay running.
PostgreSQL checked counts match VPS cu: tables 25, platform.tenants 27, platform.tenant_onboarding_operation_requests 2, customer.patients 4, billing.tenant_billing_summaries 0, template.active_tenant_templates 0, catalog.staff_members 8, booking.appointments 5.
MongoDB checked counts match VPS cu: codex_smoke_checks 2, website_settings 3, website_publish_history 3, empty placeholder/page/slider collections 0.
Recent new-VPS logs after fix: no fail/fatal/exception/error lines.
```

Current stopping point:
- Runtime smoke stack is cloned and usable on VPS moi.
- Not cloned/started: unrelated `kiro-go` container; Identity Service, Redis, Kafka because they were not running in the old Clinic SaaS runtime stack.
- Next decision: run specific API/UI smoke against VPS moi via `deploy.local.ps1`, or deploy next approved backend/frontend slice.

**BE-ID-INVITE-EMAIL-DELIVERY-WORKER-01 — Done/Verified source/local.**

Summary:
- Added disabled-by-default Identity invite email delivery worker.
- Worker claims `identity.invite_delivery_outbox` rows, issues a fresh setup token only at send time, builds setup links, sends through SMTP provider port when configured, and marks outbox/invite `sent` or outbox `failed` with safe metadata.
- Invite creation no longer creates a setup token before delivery, avoiding unusable raw-token loss.
- Migration now supports `processing`, delivery attempts, sent timestamp, safe last error fields, and stale-processing claim index.

Verify:
```txt
TDD RED confirmed missing delivery contracts/processor/worker/options/repository and invite-create still issuing setup token before delivery.
Focused Identity invite delivery tests PASS 15/15.
IdentityService.Tests PASS 33/33.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 411/411, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect MEDIUM expected Identity invite flow plus pre-existing AGENTS/CLAUDE dirty metadata.
Runtime/server-test smoke skipped; worker disabled by default and needs real SMTP/provider config plus password setup base URL before runtime enablement.
```

Current stopping point:
- Source/local implementation complete.
- Current next decision: SMTP/provider runtime smoke after real gitignored config exists, auth provider login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Password Setup Redemption Slice

**BE-ID-PASSWORD-SETUP-REDEMPTION-01 — Done/Verified source/local.**

Summary:
- Added public Identity password setup redemption contract `POST /api/identity/password-setup/complete`.
- Handler validates `tokenId`, raw token, and minimum password length, then maps invalid/expired/used token to `identity.password_setup.invalid_token`.
- Dapper repository verifies SHA-256 token hash, marks token `used`, stores PBKDF2-SHA256 password hash on `identity.users.password_hash`, and activates the user in one transaction.
- Migration now adds/comment `identity.users.password_hash` and token hash/status index for redemption lookup.
- No real email provider/link generation or auth provider integration was added.

Verify:
```txt
TDD RED confirmed missing PasswordSetup contracts/handler/repository/endpoint.
PasswordSetup focused tests PASS 9/9.
ClinicAdminInvite focused tests PASS 8/8.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 401/401, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect LOW.
Runtime/server-test smoke skipped; Identity runtime still requires IdentityDb config and real email link/provider remains future work.
```

Current stopping point:
- Source/local implementation complete.
- Current next decision: invite email provider/link delivery, auth provider login integration, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Invite Setup Outbox Slice

**BE-ID-CLINIC-ADMIN-INVITE-SETUP-OUTBOX-01 — Done/Verified source/local.**

Summary:
- Historical note: this slice originally added `identity.password_setup_tokens` and `identity.invite_delivery_outbox`; `BE-ID-INVITE-EMAIL-DELIVERY-WORKER-01` later moved setup token issuance from invite-create to delivery time.
- Invite creation queues an `identity.invite_delivery_outbox` email message referencing invite/user ids without storing the raw setup token in outbox payload.
- Migration `0001_create_clinic_admin_invites.sql` includes token/outbox tables, FK/index coverage for later worker claim paths, and Vietnamese DB comments.
- No real email provider delivery, password setup endpoint/token redemption, auth provider integration, frontend change, or FE tests/mocks were added.

Verify:
```txt
TDD RED confirmed missing invite_delivery_outbox FK/index SQL shape after initial implementation.
Identity SQL-shape tests PASS 2/2.
Identity focused ClinicAdminInvite tests PASS 8/8.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 389/389, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect LOW.
Runtime/server-test smoke not run; real email provider and password setup redemption remain future work.
```

Current stopping point:
- Source/local implementation complete.
- Current next decision: Clinic Admin invite email delivery/password setup redemption provider, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed User Provisioning Slice

**BE-ID-CLINIC-ADMIN-USER-PROVISIONING-01 — Done/Verified source/local.**

Summary:
- Identity invite creation provisions a tenant-owned pending user and assigns `clinic.admin` role in the same Dapper transaction.
- `OwnerClinicAdminInviteResponse` includes `ProvisionedUserId`.
- Migration `0001_create_clinic_admin_invites.sql` creates `identity.users`, `identity.user_roles`, and links invites through `provisioned_user_id`.
- No real email delivery, password setup token, auth provider integration, frontend change, or FE tests/mocks were added in that slice.

Verify:
```txt
TDD RED confirmed missing ProvisionedUserId and SQL user/role provisioning shape.
Identity focused ClinicAdminInvite tests PASS 8/8.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 389/389, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect MEDIUM expected CreateClinicAdminInviteAsync -> OwnerClinicAdminInviteResponse flow.
Runtime/server-test smoke not run; email delivery/password setup remained future provider work.
```

## Completed Invite Persistence Slice

**BE-ID-CLINIC-ADMIN-INVITE-PERSISTENCE-01 — Done/Verified source/local.**

Summary:
- Identity Service Owner Clinic Admin invite now persists tenant-owned rows in PostgreSQL schema `identity`.
- Added migration `0001_create_clinic_admin_invites.sql`, `IClinicAdminInviteRepository`, Dapper/Npgsql repository, and handler/endpoint now return persisted `queued` + `read-model`.
- Infrastructure fail-fast requires `ConnectionStrings:IdentityDb` or `CLINICSAAS_IDENTITY_POSTGRESQL`.
- No real email delivery, password setup, Identity user provisioning, frontend change, or FE tests/mocks were added.

Verify:
```txt
TDD RED confirmed missing repository persistence and SQL shape.
Identity focused ClinicAdminInvite tests PASS 8/8.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 389/389, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect LOW.
Runtime/server-test smoke not run; Identity runtime needs IdentityDb connection string/env before start.
```

Current stopping point:
- Source/local implementation complete.
- Current next decision: real invite email/user provisioning provider, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Admin Invite Worker Slice

**BE-ID-CLINIC-ADMIN-INVITE-CONTRACT-01 / BE-OA-ONBOARDING-ADMIN-INVITE-WORKER-01 — Done/Verified source/local.**

Summary:
- Identity Service exposes Owner Super Admin provider-free Clinic Admin invite contract-stub at `POST /api/owner/tenants/{tenantId}/identity/clinic-admin-invites`.
- Tenant Service disabled-by-default worker claims queued/stale `admin-invite` operation-intents, calls the Identity invite contract, and marks rows `completed` or `failed` with safe metadata.
- No real email delivery, Identity user provisioning, password setup, notification provider, frontend change, or FE tests/mocks were added.

Verify:
```txt
TDD RED confirmed missing Identity invite contract/handler/endpoint and Tenant admin-invite processor/worker/claim shape.
IdentityService.Tests PASS 9/9.
TenantService focused admin-invite + SQL-shape tests PASS 10/10.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS 385/385, build 0 warnings/errors.
docker compose config PASS.
GitNexus detect MEDIUM expected Identity/Tenant onboarding DI/repository flow.
Runtime/server-test smoke not run in this slice; worker remains disabled by default.
```

Current stopping point:
- Source/local implementation complete.
- Current next decision: real invite email/user provisioning provider, logo binary storage/provider, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Logo Metadata Worker Slice

**BE-OA-ONBOARDING-LOGO-METADATA-WORKER-01 — Done/Verified source/local + server-test.**

Summary:
- Disabled-by-default Tenant Service worker claims queued/stale `logo-upload` operation-intents, reads current Website CMS settings, updates only logo metadata to `/assets/tenants/{tenantId}/logos/{fileName}`, and marks operations `completed` or `failed` with safe metadata.
- No logo binary upload/blob storage/media provider, Website CMS publish, DNS/ACME, invite email, frontend change, or FE tests/mocks were added.
- Root cause found during first server-test: `TenantOnboardingLogoMetadataProcessor` was missing Application DI registration for hosted worker scope resolution. Fixed and covered by `AddTenantServiceApplication_RegistersLogoMetadataProcessor`.

Verify:
```txt
TenantService.Tests PASS 113/113.
Backend restore/build/test PASS 376/376.
docker compose config PASS.
git diff --check PASS with LF/CRLF warnings only.
Server-test PASS: isolated temp Tenant Service worker health 200, direct Tenant create 201, logo-upload request 202, operation completed, Website CMS settings read-back contained /assets/tenants/{tenantId}/logos/logo-smoke.png, cleanup temp tenant/operation/CMS row and temp container PASS.
GitNexus detect pending after docs update/staging.
```

Current stopping point:
- Source/local and server-test implementation complete.
- Current next decision: choose later logo binary storage/provider, Clinic Admin invite delivery, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Custom Domain Worker Slice

**BE-OA-ONBOARDING-CUSTOM-DOMAIN-WORKER-01 — Done/Verified source/local + server-test.**

Decision:
- Owner Admin onboarding already queues provider-free `custom-domain` operation-intents.
- Tenant Service already owns persisted domain registry/DNS/SSL state.
- The next narrow backend step is a disabled-by-default worker that turns queued `custom-domain` operation rows into persisted Tenant domain registry records. This does not attempt DNS provider automation, ACME issuance, Website CMS publish, or frontend changes.

Goal:
- Claim queued/stale `custom-domain` onboarding operation-intents.
- Register `custom_domain_name` through the existing Tenant domain registry Application flow as `CustomDomain`, primary.
- Mark operation `completed` after successful registry write.
- Mark operation `failed` with safe error code/message for validation/conflict/not-found/provider exceptions.

Allowed files:
- Tenant Application onboarding/domain orchestration.
- Tenant Infrastructure onboarding worker/persistence/DI/config.
- Tenant Service tests.
- Docs after verify.

Out of scope:
- No DNS provider change, ACME call, certificate generation, edge reload, Website CMS publish, logo storage, invite email, frontend change, or FE tests/mocks.

Acceptance criteria:
- Worker is disabled by default and does not run unless enabled.
- Queued `custom-domain` rows can be claimed with `for update skip locked` and stale processing lease support.
- Successful registry write marks operation `completed`.
- Validation/conflict errors mark operation `failed` with safe metadata.
- Existing `template-apply` worker and onboarding create/list APIs remain compatible.

Verify:
```txt
TenantService.Tests PASS 101/101.
Backend restore/build/test PASS.
docker compose config PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect MEDIUM expected Tenant onboarding repository/DI flow.
Server-test PASS: publish Tenant Service current source, enable worker temporarily, Tenant health 200, Gateway create tenant 201, custom-domain request 202, operation completed, domain row count 1, duplicate operation failed with custom_domain.register.domains.conflict, cleanup PASS, worker restored disabled.
```

Current stopping point:
- Source/local and server-test implementation complete.
- Server-test after loading `deploy.local.ps1`: published Tenant Service to runtime-smoke, restarted with `OnboardingCustomDomainWorker__Enabled=true`, verified Gateway create tenant `201`, custom-domain operation `202 -> completed`, persisted domain row `1`, duplicate custom-domain operation `202 -> failed` with `custom_domain.register.domains.conflict`, cleanup left `0` smoke tenants/ops, then restarted worker disabled with Tenant health `200`.
- Current next decision: choose later logo storage, Clinic Admin invite delivery, custom-domain DNS/ACME, billing provider/webhook/PDF/email, or next Customer/Clinic Admin API slice.

## Completed Template Active Persistence Slice

**BE-TPL-ACTIVE-PERSISTENCE-01 — Done/Verified source/local + server-test.**

Decision:
- Tenant onboarding template worker already calls the Owner Template Service apply contract.
- Template Service still returns `accepted-owner-stub` and `GET /api/tenants/{tenantId}/template/active` returns a dummy `dental/style-only` response.
- The next narrow backend step is SQL-backed active template state inside Template Service. This lets onboarding worker side effects become durable without adding Website CMS mutation, media storage, DNS/ACME, or frontend changes.

Goal:
- Add Template Service-owned PostgreSQL table for active tenant template state.
- When Clinic Admin or Owner Super Admin applies a template, persist/upsert the tenant active template row.
- Read active template from repository; return `404` when a tenant has no active template instead of fabricated dummy state.
- Keep template registry and preview diff in-memory/stub for now.

Architecture:
- Template Service owns template registry/apply semantics and active template state.
- Tenant Service remains the orchestrator for onboarding operation status; it calls Template Service through the existing Owner apply contract.
- API Gateway remains forward-only.

Agents:
- Lead + Architect + Backend + Database + QA + Documentation.

Allowed files:
- Template Application:
  - `backend/services/template-service/src/TemplateService.Application/Templates/**`
- Template Infrastructure:
  - `backend/services/template-service/src/TemplateService.Infrastructure/**`
- Template API config only if required:
  - `backend/services/template-service/src/TemplateService.Api/appsettings*.json`
- Template tests:
  - `backend/services/template-service/tests/TemplateService.Tests/**`
- Docs after verify:
  - `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No Website CMS mutation, publish flow, public website content generation, or MongoDB layout persistence.
- No logo/media storage.
- No custom-domain DNS/ACME.
- No frontend changes, no frontend tests/mocks.
- No Tenant Service worker change unless Template contract compatibility breaks.

Implementation rules:
- TDD for handler/repository SQL shape before production code.
- Run GitNexus impact before editing existing symbols.
- Use parameterized SQL only.
- Migration must be idempotent, schema-owned by Template Service, tenant-owned rows must include `tenant_id`, and SQL comments must be Vietnamese.
- Config must fail fast when Template persistence is enabled/required but PostgreSQL connection string is missing or placeholder.
- Do not persist raw request headers, tokens, connection strings, or stack traces.

Acceptance criteria:
- Owner apply valid request persists active template and returns `status=applied`.
- Clinic Admin tenant-scoped apply persists active template and keeps tenant scope enforcement.
- `GET /api/tenants/{tenantId}/template/active` returns persisted active template.
- Missing active template returns `404` instead of dummy data.
- Unknown template still returns `404`; invalid mode/request still returns validation `400`.
- Existing Gateway/Tenant worker contract remains compatible with Template Service Owner apply response shape.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\template-service\tests\TemplateService.Tests\TemplateService.Tests.csproj
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
gitnexus detect-changes --scope all
```

Runtime/server-test smoke after implementation if env is available:
```powershell
. .\deploy.local.ps1
# Apply Template Service migration.
# Publish/restart Template Service and API Gateway if needed.
# POST Gateway Owner template apply valid => 202 status applied.
# GET tenant active template with Clinic Admin tenant context => 200 persisted row.
# Unknown tenant active template => 404.
# Cleanup smoke row by tenant id.
```

Current stopping point:
- Source implementation complete: Template Service Application port `ITenantTemplateStateRepository`, Dapper/Npgsql repository, migration `0001_create_active_tenant_templates.sql`, DI fail-fast for `ConnectionStrings:TemplateDb` / `CLINICSAAS_TEMPLATE_POSTGRESQL`, async handler methods for Owner/Clinic Admin apply, and tenant active-template read from persistence.
- TDD RED confirmed missing `ITenantTemplateStateRepository`; GREEN TemplateService.Tests PASS `9/9`.
- Verify PASS source/local: backend restore PASS; backend build PASS `0` warnings/errors; backend test PASS `360/360`; docker compose config PASS; `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect MEDIUM expected Template endpoint/handler/contract flow.
- Server-test PASS after loading `deploy.local.ps1`: published Template Service and stale API Gateway runtime to `/opt/clinic-saas/runtime-smoke`, applied Template migration `0001`, restarted Template Service with gitignored PostgreSQL env and Gateway with internal `TEMPLATE_SERVICE_URL`, health Template/Gateway `200/200`, Gateway Owner apply `202` with `status=applied`, Template active read `200` with `dental/full`, missing active `404`, unknown template `404`, missing Owner role `403`, DB row count `1`, cleanup `DELETE 1`.
- Current next decision: later provider/worker slices for logo storage, custom-domain DNS/ACME, Clinic Admin invite delivery, billing providers/webhooks/PDF/email, or ACME staging after operator values exist.

## Completed Template Apply Worker Slice

**BE-OA-ONBOARDING-TEMPLATE-WORKER-01 — Done/Verified local/source + server-test.**

Decision:
- `BE-OA-ONBOARDING-CONTRACTS-01` already persists provider-free onboarding operation-intents in Tenant Service.
- `BE-TPL-OWNER-APPLY-CONTRACT-01` now exposes a correct Owner Super Admin Template Service/Gateway contract for `POST /api/owner/tenants/{tenantId}/template/apply`.
- The next useful backend slice is a narrow Tenant Service background worker that processes queued `template-apply` rows through that Owner Template contract, then persists operation status. This should not add logo storage, DNS/ACME, email invite delivery, Website CMS mutation, or real template persistence.

Goal:
- Add a durable, single-operation worker for onboarding `template-apply` operation-intents:
  - claim queued `template-apply` rows as `processing`;
  - call Template Service Owner apply contract with tenant id, template key, `mode=full`, reason, and requestedBy;
  - mark the operation `completed` on 2xx response;
  - mark the operation `failed` with a safe error code/message on validation/not-found/provider failure.
- Keep existing Owner Admin create/list operation APIs unchanged.

Architecture:
- Tenant Service owns onboarding operation request status and worker orchestration.
- Template Service owns template apply semantics; Tenant Service calls it through an application port implemented by Infrastructure typed HTTP client.
- API Gateway remains forward-only and is not used by the internal worker unless runtime config explicitly points to Gateway; default internal client should point to Template Service.
- No fire-and-forget from request handlers. The worker is a hosted background service with explicit polling, retry/lease rules, and safe logging.

Agents:
- Lead + Architect + Backend + Database + QA + Documentation.

Allowed files:
- Tenant Application onboarding:
  - `backend/services/tenant-service/src/TenantService.Application/Onboarding/**`
- Tenant Infrastructure onboarding worker/client/persistence:
  - `backend/services/tenant-service/src/TenantService.Infrastructure/Onboarding/**`
  - `backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantOnboardingOperationRepository.cs`
  - `backend/services/tenant-service/src/TenantService.Infrastructure/DependencyInjection.cs`
- Tenant Service config:
  - `backend/services/tenant-service/src/TenantService.Api/appsettings.json`
  - `backend/services/tenant-service/src/TenantService.Api/appsettings.Development.json`
- Migration only if needed for safe worker status metadata:
  - `backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0007_*`
- Focused tests:
  - `backend/services/tenant-service/tests/TenantService.Tests/**`
- Docs after verify:
  - `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No logo blob upload/storage.
- No custom-domain DNS/ACME side effects.
- No Clinic Admin invite email/Identity user creation.
- No Website CMS mutation, public website publish, or real Template Service persistence beyond the existing Owner apply contract/stub.
- No frontend changes in this slice.
- No payment/billing worker work.

Implementation rules:
- Run GitNexus impact before editing each existing symbol that will be modified.
- Do not change the create/list API contract unless needed for status evidence; if response fields change, update shared contract and FE compatibility deliberately.
- Use parameterized SQL only.
- Claim queued work with `for update skip locked` or equivalent row-claim pattern so multiple workers do not process the same operation.
- Add stale `processing` recovery or avoid leaving a row permanently processing after transient exceptions.
- Store only safe error code/message. Do not persist raw stack traces, URLs containing secrets, tokens, headers, or connection strings.
- Config must fail fast for invalid Template Service base URL if worker is enabled; default can keep worker disabled until runtime config is ready if safer.
- Worker loop must have poll delay/options and cancellation support.
- Tests must cover claim/complete/fail behavior; backend tests are required for this backend slice.

Proposed contracts/internal ports:
```txt
IOnboardingTemplateApplyClient
- ApplyTemplateAsync(Guid tenantId, TenantOnboardingTemplateApplyWorkItem item, CancellationToken ct)

ITenantOnboardingOperationRepository additions:
- ClaimNextTemplateApplyAsync(CancellationToken ct)
- MarkCompletedAsync(Guid operationId, CancellationToken ct)
- MarkFailedAsync(Guid operationId, string errorCode, string errorMessage, CancellationToken ct)
```

Proposed config:
```json
"OnboardingTemplateApplyWorker": {
  "Enabled": false,
  "PollDelay": "00:00:05",
  "ProcessingLease": "00:05:00"
},
"Services": {
  "TemplateService": {
    "BaseUrl": "http://localhost:5011",
    "BaseUrlEnvironmentVariable": "TEMPLATE_SERVICE_URL"
  }
}
```

Acceptance criteria:
- Queued `template-apply` rows can be claimed exactly once and move to `processing`.
- Successful Template Service Owner apply response moves operation to `completed`.
- Template Service validation/not-found/non-success response moves operation to `failed` with safe error metadata.
- Worker does not process `logo-upload`, `custom-domain`, or `admin-invite` rows.
- Existing onboarding operation create/list endpoints keep current behavior.
- Tenant Service builds and tests pass.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\tenant-service\tests\TenantService.Tests\TenantService.Tests.csproj
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
gitnexus detect-changes --scope all
```

Runtime/server-test smoke after implementation:
```powershell
. .\deploy.local.ps1
# Apply migration 0007 if created.
# Publish/restart Tenant Service and Template Service/API Gateway as needed.
# Seed or create one template-apply operation through Gateway.
# Enable worker against Template Service/Gateway URL.
# Verify operation moves queued/processing -> completed.
# Verify unknown template or invalid payload moves operation -> failed.
# Cleanup smoke operation rows by tenant id.
```

Current stopping point:
- Source implementation complete: Application processor/client port/work item, Dapper claim/complete/fail methods over `platform.tenant_onboarding_operation_requests`, disabled-by-default hosted worker/options, Template Service typed client, Tenant Service config, and focused tests.
- Verify PASS local/source: GitNexus query found active flow `MapTenantOnboardingOperationEndpoints -> CreateOpenConnectionAsync`; pre-edit impact MEDIUM for `TenantOnboardingOperationHandler`, LOW for repository/DI/interface; RED compile failed on missing worker/processor/client types; focused GREEN tests PASS 6/6; TenantService.Tests PASS 97/97; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 356/356; docker compose config PASS; `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect MEDIUM expected Tenant Service onboarding repository/DI flow.
- Server-test PASS after loading `deploy.local.ps1`: published Tenant Service + Template Service to runtime-smoke, started Template Service, enabled Tenant worker temporarily, health Tenant/Template/Gateway `200/200/200`, Gateway POST valid template operation `202` then DB status `completed`, Gateway POST unknown template operation `202` then DB status `failed` with `template.apply.http_404`, cleanup `DELETE 2`, Tenant Service restarted with worker disabled and health `200`.

## Completed Template Owner Apply Contract Slice

**BE-TPL-OWNER-APPLY-CONTRACT-01 — Done/Verified local/source.**

Decision:
- Owner Admin onboarding now queues provider-free `template-apply` operation intents in Tenant Service, but no backend side-effect contract can be called by a worker without pretending to be Clinic Admin.
- Template Service currently exposes tenant-scoped `POST /api/tenants/{tenantId}/template/apply` guarded as `ClinicAdmin`; using that route from an Owner-initiated background worker would blur RBAC semantics.
- Next safe backend step is a narrow Owner Super Admin contract in Template Service and API Gateway for applying a template to a tenant. This creates the provider contract that a later Tenant onboarding worker can call without adding media storage, DNS, email, or CMS mutation.
- Active full-team continuation implemented this as the next narrow backend slice. Server-test runtime smoke is still optional/pending because this slice has no DB migration and local source verification passed.

Goal:
- Add an Owner Super Admin template apply contract:
  - `POST /api/owner/tenants/{tenantId}/template/apply`
  - validate `templateKey`, `mode`, `requestedBy`, and `reason`
  - return the existing `TemplateApplyResponse` shape with an explicit accepted status
- Forward the same route through API Gateway.
- Keep Template Service implementation contract/stub for now; persistence of active template/CMS content remains the next slice after this route is verified.

Architecture:
- Template Service owns template apply semantics. Owner Super Admin cross-tenant apply is explicit and separate from Clinic Admin tenant-scoped apply.
- API Gateway remains forward-only and does not call Template Service business logic or database directly.
- Later Tenant onboarding worker can call this Owner route when processing `template-apply` rows, then mark operation status in Tenant Service.

Agents:
- Lead + Architect + Backend + QA + Documentation.
- Database Agent not required in this slice because no schema/persistence change is planned.

Allowed files:
- Modify shared template contracts only if a reason-bearing Owner request DTO is needed: `backend/shared/contracts/Templates/**`
- Modify Template Service application/endpoint files:
  - `backend/services/template-service/src/TemplateService.Application/Templates/TemplateContractStubHandler.cs`
  - `backend/services/template-service/src/TemplateService.Api/Endpoints/TemplateEndpoints.cs`
- Modify API Gateway template client/route files under `backend/services/api-gateway/src/**`
- Add focused tests under:
  - `backend/services/template-service/tests/TemplateService.Tests/**`
  - `backend/services/api-gateway/tests/ApiGateway.Tests/**`
- Docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No file upload/blob storage/S3.
- No real email send.
- No DNS verification or ACME call.
- No Website CMS mutation, Mongo template persistence, public website publish, or active template read-model persistence.
- No Identity user creation/password flow.
- No frontend change in this slice.
- No Tenant Service background worker/status processing in this slice; that follows after the Owner template apply route is verified.

Proposed API contract:
```txt
POST /api/owner/tenants/{tenantId}/template/apply

Role: OwnerSuperAdmin
Request:
{
  templateKey: string,
  mode: "full" | "style-only" | "content-only",
  reason: string,
  requestedBy: string
}
Response:
{
  tenantId,
  templateKey,
  mode,
  appliedAtUtc,
  appliedBy,
  status: "accepted-owner-stub"
}
```

Implementation rules:
- Validate `tenantId` is non-empty GUID.
- Require Owner Super Admin guard equivalent to Owner billing/onboarding routes.
- Validate non-empty `templateKey`, `mode`, `reason`, and `requestedBy`.
- Reuse Template Service supported mode validation: `full`, `style-only`, `content-only`.
- Do not set or require `X-Clinic-Role` for the Owner route.
- If adding `OwnerApplyTemplateRequest`, include Vietnamese XML docs for every public parameter.
- API Gateway route must preserve status/body and forward `X-Owner-Role` plus correlation id.

Acceptance criteria:
- Template Service returns `200` or `202` for valid Owner Super Admin apply request and returns an explicit `accepted-owner-stub` status.
- Missing/wrong Owner role returns `403`.
- Malformed tenant id returns `400`; missing `templateKey`, `mode`, `reason`, or `requestedBy` returns validation `400`.
- Unknown template returns `404`.
- API Gateway forwards the Owner route and preserves Template Service status/body.
- Existing Clinic Admin tenant-scoped template routes keep current behavior.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\template-service\tests\TemplateService.Tests\TemplateService.Tests.csproj
& 'C:\Program Files\dotnet\dotnet.exe' test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Runtime/server-test smoke after approval + implementation:
```powershell
. .\deploy.local.ps1
# Publish/restart Template Service and API Gateway if server-test smoke is in scope.
# POST Gateway /api/owner/tenants/{tenantId}/template/apply as OwnerSuperAdmin => 200/202.
# Missing Owner role => 403.
# Missing reason/templateKey => 400.
# Unknown templateKey => 404.
```

Current stopping point:
- Source implementation complete: shared `OwnerApplyTemplateRequest`, Template Service owner apply handler/endpoint, API Gateway `ITemplateServiceClient` + typed client/options/DI/config, Gateway owner route, and focused tests.
- Verify PASS: `npx gitnexus analyze`; GitNexus impact LOW for `TemplateContractStubHandler`, `TemplateEndpoints`, `Phase4ContractEndpoints`, `AddApiGatewayInfrastructure`, and `ApplyTemplate` direct impact LOW to `MapTemplateEndpoints`; TemplateService.Tests PASS 5/5; ApiGateway.Tests PASS 94/94; `git diff --check` PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 350/350.
- GitNexus detect-changes HIGH because `Phase4ContractEndpoints` has many existing Phase 4 flows plus pre-existing `AGENTS.md`/`CLAUDE.md` metadata dirty; expected changed flow is Owner Template route + Template Service contract path.
- Server-test smoke not run in this slice. If needed: load `deploy.local.ps1`, publish/restart Template Service + API Gateway, then POST `/api/owner/tenants/{tenantId}/template/apply` through Gateway as OwnerSuperAdmin and verify valid `202`, missing Owner `403`, missing reason/templateKey `400`, unknown template `404`.

## Completed Onboarding Operation Contracts Slice

**BE-OA-ONBOARDING-CONTRACTS-01 — Done/Verified local + server-test.**

- Source implementation complete: shared Tenancy contracts, Tenant Application handler/port, Dapper repository, migration `0006`, Tenant Service endpoints, Gateway forward route/client, and focused tests.
- Verify PASS local/source: TDD RED/GREEN TenantService handler + endpoint tests and ApiGateway client + endpoint tests; TenantService.Tests 91/91; ApiGateway.Tests 91/91; `git diff --check` PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 345/345; docker compose config PASS; GitNexus detect-changes MEDIUM expected Tenant/Gateway flow plus pre-existing AGENTS/CLAUDE metadata.
- Runtime/server-test PASS after loading `deploy.local.ps1`: migration `0006` applied, Tenant Service + API Gateway published/restarted from current source, health `200/200`, Gateway POST template/logo/domain/invite all `202`, GET operation-requests count `4`, missing Owner role `403`, missing logoFileName `400`, cleanup `DELETE 4`.

## Completed Billing Operations Slice

**BE-BIL-OPERATIONS-01 — Done/Verified local + server-test.**

Decision:
- Billing persistence/read model is Done/Verified, and Owner Admin UI now labels `source=read-model`.
- The next useful backend step is not a payment-provider integration yet. Start with a narrow, provider-free operation-intent slice so Owner Admin action buttons can call real backend contracts without Stripe/VNPay credentials, PDF generation, email queue, or suspension side effects.
- Active full-team continuation moved this slice through source implementation and server-test verification. The slice is Done for provider-free operation intents; payment providers, email/PDF workers, webhooks, and tenant suspension side effects remain later work.

Goal:
- Add auditable Billing operation-intent contracts for Owner Admin actions: request invoice export, request payment reminder, request plan change, and request non-payment suspension review.
- Persist operation intents in Billing Service so every Owner Admin action has tenant scope, actor, reason, status, and immutable audit trail.

Architecture:
- Billing Service remains the owner of billing operation intent data under schema `billing`.
- API Gateway stays forward-only and does not touch DB.
- This slice does not call payment providers, email/SMS queues, PDF renderers, Tenant Service mutation endpoints, or suspension side-effect handlers.
- Later provider/webhook/export-worker slices can consume `billing.operation_requests` rows.

Agents:
- Lead + Architect + Backend + Database + QA + Documentation.

Allowed files:
- Create migration: `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0002_create_billing_operation_requests.sql`
- Create contracts under `backend/shared/contracts/Billing/**`
- Create/modify Billing Application files under `backend/services/billing-service/src/BillingService.Application/Billing/**`
- Create/modify Billing Infrastructure files under `backend/services/billing-service/src/BillingService.Infrastructure/**`
- Modify Billing API endpoint file: `backend/services/billing-service/src/BillingService.Api/Endpoints/TenantBillingEndpoints.cs`
- Modify API Gateway billing client/route files under `backend/services/api-gateway/src/**/Billing/**` and `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/OwnerBillingGatewayEndpoints.cs`
- Modify/add focused tests only under `backend/services/billing-service/tests/BillingService.Tests/**` and `backend/services/api-gateway/tests/ApiGateway.Tests/**`
- Docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No Stripe/VNPay/webhook/payment capture/refund.
- No card/payment PII storage.
- No PDF file generation or storage.
- No email/SMS/Zalo send.
- No tenant suspension side effect outside Billing Service.
- No frontend change until backend contract is verified.
- No production credentials or real customer billing data seed.

Proposed API contract:
```txt
POST /api/owner/tenants/{tenantId}/billing/export-requests
POST /api/owner/tenants/{tenantId}/billing/reminder-requests
POST /api/owner/tenants/{tenantId}/billing/plan-change-requests
POST /api/owner/tenants/{tenantId}/billing/suspension-requests
GET  /api/owner/tenants/{tenantId}/billing/operation-requests

Role: OwnerSuperAdmin
Request:
{
  invoiceId?: uuid,
  targetPlanCode?: string,
  reason: string,
  requestedBy: string
}
Response:
{
  operationId,
  tenantId,
  operationType,
  status: "queued",
  requestedBy,
  reason,
  createdAtUtc
}
```

Proposed schema:
```txt
billing.operation_requests
- id uuid primary key
- tenant_id uuid not null
- operation_type text not null
- status text not null default 'queued'
- invoice_id uuid null
- target_plan_code text null
- requested_by text not null
- reason text not null
- metadata_json jsonb not null default '{}'::jsonb
- created_at_utc timestamptz not null default now()
- updated_at_utc timestamptz not null default now()
```

Implementation rules:
- Validate `tenantId` is non-empty GUID.
- Require `OwnerSuperAdmin` using the same guard as billing detail.
- Require non-empty `reason` and `requestedBy` for every operation.
- `invoice_id` is required for export/reminder; `target_plan_code` is required for plan-change; suspension requires `reason`.
- Repository uses parameterized SQL only.
- New migration must be idempotent, lowercase `snake_case`, Vietnamese-commented, with `COMMENT ON`, tenant-owned rows have `tenant_id`, and indexes:
  - `(tenant_id, created_at_utc desc)`
  - `(tenant_id, operation_type, status)`

Acceptance criteria:
- Billing Service builds as part of backend solution.
- Each operation endpoint returns `202 Accepted` or `201 Created` with persisted operation response for valid Owner Super Admin request.
- Missing/invalid Owner role returns `403`; malformed tenant id returns `400`; missing required fields return validation `400`.
- Gateway forwards all operation endpoints and preserves status/body.
- Operation list endpoint returns only rows for the requested tenant.
- No external provider/email/PDF/suspension side effect occurs in this slice.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
gitnexus detect-changes --scope all
```

Runtime/server-test smoke after approval + implementation:
```powershell
. .\deploy.local.ps1
# Apply billing migration 0002 to configured PostgreSQL.
# Start Billing Service 5033 and Gateway 5018 with BILLING_SERVICE_URL.
# POST reminder/export/plan-change/suspension operation through Gateway as OwnerSuperAdmin => 201/202.
# GET operation-requests for tenant => rows returned.
# Missing Owner role => 403.
# Missing reason/requestedBy => 400.
# Cleanup smoke operation rows by tenant id.
```

Current stopping point:
- Source implementation complete: shared contracts, Billing Application handler/port, Dapper repository, migration `0002`, Billing Service endpoints, Gateway forward routes/client, and focused tests.
- Verify PASS local/source: RED/GREEN Gateway operation-list test; BillingService focused tests 13/13; ApiGateway focused tests 7/7; `git diff --check` PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 333/333; docker compose config PASS; GitNexus detect-changes MEDIUM expected Billing Gateway/Service flow.
- Runtime/server-test PASS after loading `deploy.local.ps1`: migration `0002` applied, Billing Service + API Gateway published/restarted from current source, health `200/200`, Gateway POST export/reminder/plan-change/suspension all `202`, GET operation-requests count `4`, missing Owner role `403`, missing reason `400`, cleanup `DELETE 4`.
- Next action: later billing payment provider/webhook/PDF/email worker slice when approved, or frontend wire Owner Admin billing action buttons to the verified operation-intent contracts.

## Completed Billing Persistence Slice

**BE-BIL-PERSISTENCE-01 — Done/Verified local + server-test.**

Decision:
- Active full-team continuation prompt was treated as the implementation trigger for the scoped plan.
- Runtime DB migration/seed/Gateway smoke passed on server-test; seed rows were cleaned after smoke.

Goal:
- Replace Billing Service deterministic `contract-stub` with a SQL-backed read model owned by Billing Service.
- Keep scope read-only from the public API: Owner Admin still calls `GET /api/owner/tenants/{tenantId}/billing`, but data comes from `billing.*` tables with dev seed rows instead of handler constants.

Architecture:
- `billing-service` owns PostgreSQL schema `billing`.
- Billing Service does not query Tenant Service private tables; tenant name/profile remains resolved by Owner Admin via Tenant API.
- API Gateway stays forward-only and does not touch DB.
- Persistence uses SQL migrations + Dapper/Npgsql, following Customer/Catalog service patterns.

Allowed files:
- Create migration: `backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0001_create_billing_read_model.sql`
- Modify project: `backend/services/billing-service/src/BillingService.Infrastructure/BillingService.Infrastructure.csproj`
- Create application port: `backend/services/billing-service/src/BillingService.Application/Billing/ITenantBillingReadModelRepository.cs`
- Create repository: `backend/services/billing-service/src/BillingService.Infrastructure/Persistence/DapperTenantBillingReadModelRepository.cs`
- Modify handler: `backend/services/billing-service/src/BillingService.Application/Billing/TenantBillingReadModelHandler.cs`
- Modify DI: `backend/services/billing-service/src/BillingService.Infrastructure/DependencyInjection.cs`
- Modify/add tests only under `backend/services/billing-service/tests/BillingService.Tests/**`
- Docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`

Out of scope:
- No frontend changes in this slice.
- No Stripe/VNPay/webhook/payment capture/refund.
- No card/payment PII storage.
- No PDF export, reminder email, suspension side effect, invoice detail endpoint, or plan-change mutation.
- No cross-service DB read into Tenant Service.
- No production credentials or real tenant data seed.

Proposed schema:
```txt
billing.tenant_billing_summaries
- tenant_id uuid primary key
- plan_code text
- plan_name text
- mrr numeric(12,2)
- outstanding numeric(12,2)
- next_invoice_date date
- source text default 'read-model'
- created_at_utc timestamptz
- updated_at_utc timestamptz

billing.invoices
- id uuid primary key
- tenant_id uuid not null
- invoice_number text not null
- issued_date date not null
- due_date date not null
- amount numeric(12,2) not null
- status text not null
- created_at_utc timestamptz

billing.payments
- id uuid primary key
- tenant_id uuid not null
- paid_at_utc timestamptz not null
- amount numeric(12,2) not null
- method text not null
- status text not null

billing.plan_changes
- id uuid primary key
- tenant_id uuid not null
- changed_at_utc timestamptz not null
- from_plan_code text null
- to_plan_code text not null
- reason text not null

billing.usage_snapshots
- id uuid primary key
- tenant_id uuid not null
- metric text not null
- used_value numeric(14,2) not null
- limit_value numeric(14,2) null
- unit text not null
```

Index/query paths:
- Summary lookup: `tenant_id` primary key.
- Child list queries: `(tenant_id, due_date desc)` invoices, `(tenant_id, paid_at_utc desc)` payments, `(tenant_id, changed_at_utc desc)` plan changes, `(tenant_id, metric)` usage.
- Optional uniqueness: `ux_billing_invoices_tenant_invoice_number` on `(tenant_id, invoice_number)`.

TDD/implementation plan:
1. DONE: Update Billing handler tests to assert repository-backed data by injecting a fake repository returning summary/children for a tenant, and assert `Source == "read-model"`.
2. DONE: Add handler test for repository miss: valid tenant with no read model returns `billing.not_found`.
3. DONE: Add SQL shape, repository alias, and timestamptz mapping regression tests; full repository DB behavior covered by server-test runtime smoke.
4. DONE: Implement `ITenantBillingReadModelRepository.GetTenantBillingAsync(Guid tenantId, CancellationToken ct)`.
5. DONE: Implement Dapper repository with parameterized SQL and no dynamic user input.
6. DONE: Add migration SQL with Vietnamese comments, `COMMENT ON`, lowercase snake_case, idempotent objects, constraints, and indexes.
7. DONE: Register repository in `AddBillingServiceInfrastructure`.
8. DONE: Contract-stub fallback removed from handler; DB miss returns structured `billing.not_found`, endpoint maps it to `404`.

Acceptance criteria:
- Billing Service builds as part of backend solution.
- `GET /api/owner/tenants/{tenantId}/billing` reads from Billing Service repository, not hardcoded constants.
- Missing billing read model returns explicit not-found/empty state; it must not silently claim persisted billing data.
- Missing/invalid owner role remains `403`; malformed tenant id remains `400`; valid owner + seeded billing tenant returns `200`.
- Migration is SQL-first, idempotent, Vietnamese-commented, lower `snake_case`, tenant-owned rows have `tenant_id`, and query indexes match the plan above.
- API Gateway remains forward-only.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
gitnexus detect-changes --scope all
```

Runtime/server-test smoke after implementation:
```powershell
. .\deploy.local.ps1
# Apply billing migration to configured PostgreSQL.
# Seed one fake/dev billing read-model row for a non-secret tenant GUID.
# Start Billing Service 5033 and Gateway 5018 with BILLING_SERVICE_URL.
# GET /health Billing => 200.
# GET /health Gateway => 200.
# GET /api/owner/tenants/{tenantId}/billing with X-Owner-Role OwnerSuperAdmin => 200 source read-model.
# GET same route without/wrong Owner role => 403 and no DB data leaked.
```

Current stopping point:
- Source/local implementation complete and server-test runtime smoke passed.
- Files touched: Billing Service Application handler/port, API endpoint/Program, Infrastructure csproj/DI/Dapper repository/migration, BillingService.Tests.
- Verify PASS: BillingService.Tests 12/12; backend restore/build/test 324/324; docker compose config PASS; git diff --check PASS with LF/CRLF warnings only; GitNexus detect-changes LOW/no changes detected after focused fix.
- Server-test runtime smoke PASS after loading `deploy.local.ps1`: migration apply PASS; seed counts summaries/invoices/payments/plan_changes/usage all 1; Billing health 200; Gateway health 200; Gateway billing seeded tenant 200 with source `read-model`, planCode `enterprise`, invoices 1, payments 1, usage 1; missing read model row 404; missing Owner role 403; wrong Owner role 403; seed cleanup counts all 0.
- Follow-up: payment lifecycle/provider/webhook/export/reminder remains out of scope until a later approved billing slice.

## Completed Runtime Slice - Billing Contract

**BE-BIL-TENANT-DETAIL-CONTRACT-01 — Done/Verified local.**

Decision:
- Implemented from active full-team continuation prompt as the next backend slice.
- ACME staging remains blocked until real gitignored operator values exist: ACME account email, non-placeholder tenant GUID, public HTTP-01 host/header, issuer/store env.

Goal:
- Create the first Billing Service contract/runtime slice so Owner Admin tenant billing detail can stop being UI-only in a later FE wire.
- Keep scope read-only: tenant billing summary, invoices, payments, plan changes, and usage snapshot for one tenant.

Architecture:
- `billing-service` owns billing read-model contracts and future PostgreSQL schema under a `billing` schema.
- API Gateway forwards Owner Admin `/api/owner/tenants/{tenantId}/billing` to Billing Service.
- This slice does **not** query Tenant Service private tables from Billing Service. Any tenant display data needed by FE can stay in Owner Admin from existing Tenant API until a later orchestration/BFF slice.

Agents:
- Lead + Architect + Backend + Database + QA + Documentation.

Allowed file areas:
- Create/modify Billing Service projects only under `backend/services/billing-service/src/**` and `backend/services/billing-service/tests/**`.
- Add shared billing contracts under `backend/shared/contracts/Billing/**`.
- Add API Gateway forward-only route/client files under `backend/services/api-gateway/src/**` and focused tests under `backend/services/api-gateway/tests/**`.
- Update solution/project references if Billing Service projects are missing.
- Docs after verify: `docs/current-task.backend.md`, `docs/current-task.md`, `temp/plan.backend.md`.

Out of scope:
- No frontend changes in this slice.
- No Stripe/VNPay, webhook, payment capture/refund, PDF export, reminder email, suspension side effect, or production payment credentials.
- No cross-service DB read from Billing Service into Tenant Service schema.
- No real payment PII/card storage.

Planned API contract:
```txt
GET /api/owner/tenants/{tenantId}/billing
Role: OwnerSuperAdmin
Permission: billing/read or existing Owner billing read permission if already present.
Response:
{
  tenantId,
  planCode,
  planName,
  mrr,
  outstanding,
  nextInvoiceDate,
  invoices[],
  payments[],
  planChanges[],
  usage[]
}
```

Implementation rules:
- Use Clean Architecture projects like Domain/Template/Website CMS services.
- Shared contract XML docs and code comments must be Vietnamese where added.
- If persistence is included in the approved slice, migration must be SQL-first, idempotent, lowercase `snake_case`, with Vietnamese comments and `tenant_id` on tenant-owned tables.
- If the approved slice stays contract-stub only, response must clearly mark stub/read-model status and must not be documented as full billing persistence.

Acceptance criteria:
- Billing Service builds as part of backend solution.
- Billing endpoint returns deterministic read-only data for a valid tenant GUID without hardcoded real tenant/secret values.
- Missing/invalid owner role returns `403`; malformed tenant id returns `400`; valid owner request returns `200`.
- API Gateway forwards the same endpoint and preserves status/body.
- Docs clearly state contract/stub vs persistence status.

Verify plan:
```powershell
git diff --check
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Server-test smoke after implementation if runtime env is available:
```powershell
. .\deploy.local.ps1
# Start/publish Billing Service and API Gateway with internal Billing Service URL.
# GET /api/owner/tenants/{tenantId}/billing with OwnerSuperAdmin header => 200.
# Wrong owner role => 403.
```

Current stopping point:
- Source implemented and locally verified.
- Added Billing Service Clean Architecture shell, shared billing contracts, deterministic read-only `contract-stub` handler, Billing API endpoint, API Gateway forward-only client/route, and focused service/gateway tests.
- No billing persistence/schema/payment provider integration was added.
- Verify PASS: BillingService.Tests 6/6; ApiGateway billing focused tests 4/4; `git diff --check` PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 318/318; `gitnexus detect-changes --scope all` LOW.
- Runtime smoke PASS local after loading `deploy.local.ps1`: Billing health 200, Gateway health 200, Gateway billing GET 200 with `X-Owner-Role`, source `contract-stub`, invoices/payments/usage present. Billing startup fix registered `ITenantContextAccessor` for RBAC placeholder middleware.

Next decision:
- Backend persistence/payment lifecycle remains a later approved slice.

## Completed Runtime Slice

**BE-CUS-DP-KEYRING-01**: persist Customer Service ASP.NET Data Protection key ring when configured, so patient PII encrypted before service restart remains decryptable after restart.

Status:
- Implemented `CustomerService:DataProtection:KeyRingPath` / `CustomerService__DataProtection__KeyRingPath` opt-in filesystem key-ring persistence.
- Empty/null key-ring path keeps the previous Data Protection registration behavior.
- Invalid whitespace/placeholder/relative paths fail fast with explicit `CustomerService:DataProtection:KeyRingPath` error text.
- Local verify PASS: targeted Customer data-protection tests 10/10; backend restore/build/test PASS 308/308; `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` risk LOW.
- Server-test restart smoke PASS: publish Customer Service, configure runtime key-ring outside repo, restart Customer Service, Gateway list 200, create patient 201, insurance update 200, raw DB encrypted YES, key files 1, restart Customer Service again, get 200, read-back YES, audit rows 1, cleanup PASS.

Scope:
- Backend only, Customer Service infrastructure/security config.
- Add opt-in key-ring persistence through env/config; default local/dev behavior remains current ephemeral/in-memory host defaults.
- Do not store keys, secrets, host paths, or server values in repo.

Agents:
- Lead + Backend + QA + Documentation.
- Database Agent not required: no schema/migration/persistence query change.
- DevOps Agent only needed later for server-test operator path/runtime mount values.

Allowed files:
- Modify: `backend/services/customer-service/src/CustomerService.Api/Program.cs`
- Modify: `backend/services/customer-service/src/CustomerService.Infrastructure/DependencyInjection.cs`
- Create: `backend/services/customer-service/src/CustomerService.Infrastructure/Security/CustomerDataProtectionOptions.cs`
- Create: `backend/services/customer-service/tests/CustomerService.Tests/CustomerDataProtectionOptionsTests.cs`
- Optional docs after verify: `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md`

Out of scope:
- No database migration.
- No real key material, server path, host, connection string, token, or SSH value in repo/docs/log.
- No production ACME/certificate work.
- No frontend change unless a later UI/API contract explicitly requires it.

Implementation contract:
- Change `AddCustomerInfrastructure(this IServiceCollection services)` to `AddCustomerInfrastructure(this IServiceCollection services, IConfiguration configuration)`.
- Update `CustomerService.Api/Program.cs` to call `builder.Services.AddCustomerInfrastructure(builder.Configuration);`.
- Add options section `CustomerService:DataProtection` with env binding through `CustomerService__DataProtection__KeyRingPath`.
- `CustomerDataProtectionOptions.SectionName = "CustomerService:DataProtection"`.
- `KeyRingPath` empty/null keeps current Data Protection registration with `.SetApplicationName("ClinicSaaS.CustomerService")`.
- Non-empty `KeyRingPath` must:
  - reject whitespace-only values;
  - reject unresolved placeholders containing `<`, `>`, `${`, or `}`;
  - resolve via `Path.GetFullPath`;
  - reject relative paths after resolution guard if the configured value is not rooted;
  - create the directory;
  - call `PersistKeysToFileSystem(new DirectoryInfo(resolvedPath))`;
  - keep `.SetApplicationName("ClinicSaaS.CustomerService")`.
- Fail fast with `InvalidOperationException` and an explicit message when configured value is invalid or the directory cannot be created.

TDD plan:

1. Write failing options tests in `CustomerDataProtectionOptionsTests.cs`:
   ```csharp
   using CustomerService.Infrastructure.Security;
   using Xunit;

   namespace CustomerService.Tests;

   /// <summary>
   /// Unit test cho cấu hình Data Protection key ring của Customer Service.
   /// </summary>
   public sealed class CustomerDataProtectionOptionsTests
   {
       [Fact]
       public void Defaults_KeepKeyRingPathDisabled()
       {
           var options = new CustomerDataProtectionOptions();

           Assert.Equal("CustomerService:DataProtection", CustomerDataProtectionOptions.SectionName);
           Assert.Null(options.KeyRingPath);
           Assert.False(options.HasConfiguredKeyRingPath);
       }

       [Fact]
       public void EmptyPath_KeepKeyRingPathDisabled()
       {
           var options = new CustomerDataProtectionOptions { KeyRingPath = string.Empty };

           Assert.False(options.HasConfiguredKeyRingPath);
       }

       [Theory]
       [InlineData("   ")]
       [InlineData("<SET_KEY_RING_PATH>")]
       [InlineData("${CUSTOMER_KEY_RING_PATH}")]
       [InlineData("relative/key-ring")]
       public void Validate_RejectsUnsafeConfiguredPath(string keyRingPath)
       {
           var options = new CustomerDataProtectionOptions { KeyRingPath = keyRingPath };

           InvalidOperationException error = Assert.Throws<InvalidOperationException>(
               (Action)(() => options.ResolveKeyRingDirectory()));
           Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
       }

       [Fact]
       public void ResolveKeyRingDirectory_AcceptsAbsolutePath()
       {
           var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
           var options = new CustomerDataProtectionOptions { KeyRingPath = root };

           var directory = options.ResolveKeyRingDirectory();

           Assert.Equal(Path.GetFullPath(root), directory.FullName);
       }
   }
   ```

2. Run targeted tests and verify RED:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: FAIL because `CustomerDataProtectionOptions` does not exist.

3. Implement `CustomerDataProtectionOptions.cs`:
   ```csharp
   namespace CustomerService.Infrastructure.Security;

   /// <summary>
   /// Cấu hình key ring cho ASP.NET Data Protection của Customer Service.
   /// </summary>
   public sealed class CustomerDataProtectionOptions
   {
       /// <summary>
       /// Tên section cấu hình dùng để bind từ appsettings hoặc biến môi trường.
       /// </summary>
       public const string SectionName = "CustomerService:DataProtection";

       /// <summary>
       /// Đường dẫn absolute tới thư mục key ring được mount ngoài repo khi runtime muốn persist key.
       /// </summary>
       public string? KeyRingPath { get; init; }

       /// <summary>
       /// Cho biết runtime đã cấu hình explicit key ring path hay chưa.
       /// </summary>
       public bool HasConfiguredKeyRingPath => KeyRingPath is not null && KeyRingPath.Length > 0;

       /// <summary>
       /// Resolve và validate thư mục key ring trước khi đăng ký Data Protection.
       /// </summary>
       /// <returns>Thông tin thư mục key ring đã resolve absolute path.</returns>
       public DirectoryInfo ResolveKeyRingDirectory()
       {
           if (KeyRingPath is null)
           {
               throw new InvalidOperationException(
                   "CustomerService:DataProtection:KeyRingPath is not configured.");
           }

           if (string.IsNullOrWhiteSpace(KeyRingPath)
               || KeyRingPath.Contains('<', StringComparison.Ordinal)
               || KeyRingPath.Contains('>', StringComparison.Ordinal)
               || KeyRingPath.Contains("${", StringComparison.Ordinal)
               || KeyRingPath.Contains('}', StringComparison.Ordinal)
               || !Path.IsPathRooted(KeyRingPath))
           {
               throw new InvalidOperationException(
                   "CustomerService:DataProtection:KeyRingPath must be an absolute runtime-mounted directory path.");
           }

           return new DirectoryInfo(Path.GetFullPath(KeyRingPath));
       }
   }
   ```

4. Run targeted tests and verify GREEN:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: PASS.

5. Write failing DI tests in `CustomerDataProtectionOptionsTests.cs`:
   ```csharp
   using CustomerService.Application.Patients;
   using CustomerService.Infrastructure;
   using Microsoft.Extensions.Configuration;
   using Microsoft.Extensions.DependencyInjection;

   [Fact]
   public void AddCustomerInfrastructure_EmptyKeyRingPath_RegistersFieldProtector()
   {
       var configuration = new ConfigurationBuilder().Build();
       var services = new ServiceCollection();

       services.AddCustomerInfrastructure(configuration);
       using var provider = services.BuildServiceProvider();

       Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
   }

   [Fact]
   public void AddCustomerInfrastructure_ConfiguredKeyRingPath_CreatesDirectoryAndRegistersFieldProtector()
   {
       var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
       var configuration = new ConfigurationBuilder()
           .AddInMemoryCollection(new Dictionary<string, string?>
           {
               ["CustomerService:DataProtection:KeyRingPath"] = root
           })
           .Build();
       var services = new ServiceCollection();

       services.AddCustomerInfrastructure(configuration);
       using var provider = services.BuildServiceProvider();

       Assert.True(Directory.Exists(root));
       Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
   }

   [Fact]
   public void AddCustomerInfrastructure_InvalidKeyRingPath_FailsFast()
   {
       var configuration = new ConfigurationBuilder()
           .AddInMemoryCollection(new Dictionary<string, string?>
           {
               ["CustomerService:DataProtection:KeyRingPath"] = "<SET_KEY_RING_PATH>"
           })
           .Build();
       var services = new ServiceCollection();

       InvalidOperationException error = Assert.Throws<InvalidOperationException>(
           (Action)(() => services.AddCustomerInfrastructure(configuration)));
       Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
   }
   ```

6. Run targeted tests and verify RED:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: FAIL because `AddCustomerInfrastructure` still has no `IConfiguration` parameter and does not bind key-ring options.

7. Implement DI:
   - Add `using Microsoft.Extensions.Configuration;`
   - Add `using Microsoft.AspNetCore.DataProtection;`
   - Bind `KeyRingPath` from `configuration[$"{CustomerDataProtectionOptions.SectionName}:KeyRingPath"]` into a new `CustomerDataProtectionOptions` instance.
   - Build `var builder = services.AddDataProtection().SetApplicationName("ClinicSaaS.CustomerService");`
   - If `options.HasConfiguredKeyRingPath`, call `var directory = options.ResolveKeyRingDirectory(); Directory.CreateDirectory(directory.FullName); builder.PersistKeysToFileSystem(directory);`
   - Keep `AddScoped<IPatientFieldProtector, DataProtectionPatientFieldProtector>();`
   - Keep `AddScoped<IPatientRepository, DapperPatientRepository>();`

8. Update API startup:
   ```csharp
   builder.Services.AddCustomerInfrastructure(builder.Configuration);
   ```

9. Run targeted tests and verify GREEN:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: PASS.

10. Run full local backend verify:
    ```powershell
    git diff --check
    & 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
    & 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
    & 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
    gitnexus detect-changes --scope all
    ```
    Expected: PASS; GitNexus may report expected Customer Service infrastructure/security flow changes.

11. Server-test smoke only after operator provides a real gitignored key-ring path:
    ```powershell
    . .\deploy.local.ps1
    # publish/restart Customer Service with CustomerService__DataProtection__KeyRingPath set outside repo
    # create patient -> sensitive update -> restart Customer Service -> get patient -> read-back YES
    ```
    Expected: read-back remains YES after Customer Service restart; key files stay on server/runtime volume and are never committed or pasted into docs.

Acceptance criteria:
- Empty key-ring path keeps current behavior and service registration succeeds.
- Configured valid path registers Data Protection with file-system key persistence and creates the directory.
- Invalid path such as whitespace-only or path containing unresolved placeholder is rejected with explicit error.
- Backend restore/build/test PASS.
- Server-test smoke: create patient, sensitive update, restart Customer Service, get patient, read-back still YES.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Production/staging gate:
- Production/staging still need an operator-owned mounted key-ring path decision before production rollout.

## Completed Runtime Slice - Patient Sensitive Writes

**BE-CUS-PATIENT-SECURITY-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer sensitive write contract now requires `auditReason` on insurance, emergency-contact, and medical-background updates.
- ASP.NET Data Protection field protector encrypts PII fields before repository persistence and unprotects encrypted/legacy plaintext reads.
- Migration `0005_create_patient_sensitive_field_audit_logs.sql` creates tenant-scoped audit log table.
- Repository writes patient update + audit row in one transaction.
- Frontend paired contract sends `auditReason` from Clinic Admin patient edit real API requests.

Verify:
```txt
CustomerService.Tests PASS 35/35.
Backend restore/build/test PASS 298/298.
Frontend typecheck/build PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect-changes HIGH: expected Customer patient endpoint/repository flows plus GitNexus metadata changed.
Server-test PASS: Customer Service publish/restart; migrations 0001..0005 apply; Gateway smoke create 201, insurance update 200, emergency update 200, medical update 200, get 200, read-back YES, missing auditReason 400, missing tenant 400, tenant mismatch 403, wrong role 403, audit rows 3, raw DB encrypted YES, cleanup PASS.
```

**BE-CUS-PATIENT-MEDICAL-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer migration `0004_add_patient_medical_background_fields.sql`.
- Patient fields: medical history chronic/surgeries/family and allergy drug/food/environmental.
- Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/medical-background`.
- API Gateway forward-only route/client.

Verify:
```txt
CustomerService.Tests PASS 33/33.
ApiGateway.Tests PASS 79/79.
Backend restore/build/test PASS 296/296.
Docker compose config PASS.
Server-test PASS after runtime publish/restart: migration apply/schema 6, create 201, medical update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
```

## Commit Plan

1. BE-CUS-PATIENT-MEDICAL-01 backend contract.
2. FE-CAD-PAT-MEDICAL-01 frontend wiring for history/allergy tabs.
3. BE-CUS-PATIENT-SECURITY-01 backend + frontend contract follow-up.
4. ACME staging env fill/readiness if real operator values exist.

No push unless owner asks.

## Blockers / Caveats

- 2026-05-22 provider/runtime preflight after stable JWT runtime smoke: ignored local `deploy.local.ps1` has SSH/API Gateway basics, a real tenant GUID from VPS runtime, internal Docker-network `IDENTITY_SERVICE_URL`, and `IdentityService__ClinicAdminJwt__*` smoke config with a non-printed signing key. Primary Identity/Gateway runtime is now verified with that JWT config. SMTP/setup URL, ACME account email, and public HTTP-01 host are still missing; treat SMTP runtime smoke and ACME staging as blocked until operator fills gitignored values.
- Production/staging Data Protection key-ring persistence decision remains pending before production use.
- ACME staging still blocked by missing real gitignored operator values and must not generate account/cert material until readiness is green.
- GitNexus detect-changes can report HIGH/CRITICAL while full worktree is dirty across multiple slices; verify each commit scope before committing.

Latest ACME gate evidence 2026-05-22:
```txt
prepare-acme-staging-env.ps1 -Strict: FAIL because account email missing, VITE_CLINIC_TENANT_ID placeholder, ACME_HTTP01_PUBLIC_HOST missing.
check-acme-staging-readiness.ps1 -Strict: FAIL; runtime mounts/shared challenge probe PASS; preflight/account-key-path/public-reachability fail on missing env/issuer/store/account-key/public host. ACME call and certificate generation SKIPPED.
```

## Verify Plan Before Final Report

```powershell
git diff --check
gitnexus detect-changes --scope all
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
cd frontend; npm run typecheck; npm run build
```

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
