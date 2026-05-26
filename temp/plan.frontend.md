# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-26

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**FE-PUB-PATIENT-APPOINTMENTS-ACTION-HISTORY-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Show recent Booking appointment action audit rows on Public Patient Appointments after existing Booking/Gateway list/register contracts are available.

Scope:
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- Reuse existing shared FE `listPatientAppointmentActions` and `registerPatientAppointmentAction` methods.
- No shared client/type change, backend change, FE typecheck/build, browser smoke, runtime migration apply, or seeded Booking runtime smoke in this slice.

Acceptance criteria:
- Patient Appointments loads recent appointment action audits on mount when API base URL, tenant id, and patient id exist.
- UI renders up to 4 recent rating/rebook action rows.
- Rating submit prepends the returned API action row.
- Rebook click now records appointment-action audit in addition to existing rebook-request API path.
- Missing env/API failure keeps existing local intent behavior.

Verify:
```txt
GitNexus impact LOW for PatientAppointmentsPage showPendingStatus and syncPatientAppointmentAction.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all LOW with expected page-only FE scope plus unstaged GitNexus metadata.
FE/BE tests, typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI proof later needs Booking migration/seeded patient appointment action data.

**FE-PUB-PATIENT-DASHBOARD-ACTION-HISTORY-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Show recent patient portal action audit rows on Public Patient Dashboard after the existing Customer/Gateway read contract is available.

Scope:
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- Reuse existing shared FE `listPatientPortalActions(patientId, limit)` client method.
- No shared client/type change, backend change, FE typecheck/build, browser smoke, runtime migration apply, or seeded Patient Portal runtime smoke in this slice.

Acceptance criteria:
- Dashboard loads recent portal action audits on mount when API base URL, tenant id, and patient id exist.
- Dashboard renders up to 4 recent API audit rows.
- Newly recorded API action audit is prepended to the visible history.
- Missing env/API failure keeps existing local intent behavior.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient reviewed but not touched.
GitNexus impact LOW for PatientDashboardPage showPendingStatus.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all MEDIUM with expected page-only FE scope plus unstaged GitNexus metadata.
FE/BE tests, typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI proof later needs Customer migration 0006 and seeded portal action audit rows.

**FE-CAD-NOTIFICATION-TEST-PROBE-HISTORY-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Show recent provider-free notification test probe history in Clinic Admin Notification Preferences after backend/Gateway exposes the list route.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- No backend change, new type-test, FE typecheck/build, browser smoke, runtime migration apply, or seeded Notification runtime smoke in this slice.

Acceptance criteria:
- Shared FE operations client exposes `listTenantNotificationTestProbes(limit?)`.
- App-level Clinic Admin operations client forwards test-probe list in API mode and returns empty mock fallback when API is unavailable.
- Notification Preferences loads latest probe rows on mount and renders source-aware recent probe history.
- Recording an API-backed test probe prepends the returned row without changing provider delivery behavior.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because public patient portal flows also import the client; change only adds a new notification method and does not alter existing methods.
NotificationPreferencesPage component symbol not indexed, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all MEDIUM with expected FE notification scope plus unstaged GitNexus metadata.
FE/BE tests, typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI proof later needs Notification migration/test-probe seed through Gateway.

**FE-TPL-TEMPLATE-APPLY-API-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Turn Clinic Admin Template Library apply selection from local-only draft into API-backed template detail, active-template read, preview-diff, and apply calls to the existing Template Service/Gateway contracts.

Scope:
- `frontend/packages/shared-types/src/templates.ts`
- `frontend/packages/api-client/src/templateRegistryClient.ts`
- `frontend/apps/clinic-admin/src/services/templateLibraryClient.ts`
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue`
- No backend change, new test/type-test, FE typecheck/build, browser smoke, runtime migration apply, or runtime cleanup/revert smoke in this slice.

Acceptance criteria:
- Shared FE template types expose apply request/response and API apply mode union.
- Shared FE template types expose template detail response.
- Shared FE template types expose active-template response.
- Shared FE template types expose preview-diff response.
- Shared template registry client reads `GET /api/tenants/{tenantId}/template/registry/{templateKey}`.
- Shared template registry client reads `GET /api/tenants/{tenantId}/template/active`.
- Shared template registry client posts `POST /api/tenants/{tenantId}/template/preview-diff`.
- Shared template registry client posts `POST /api/tenants/{tenantId}/template/apply`.
- Clinic Admin template client marks API registry rows with the active template when the active route returns data, maps apply result to API/mock source, and keeps fallback when API env is unavailable.
- Template Library dialog confirm maps UI `style/content` modes to API `style-only/content-only`, loads template detail and preview changed areas for the selected mode, marks the applied template in-page, and shows API-backed vs mock fallback status.

Verify:
```txt
GitNexus impact LOW for createClinicTemplateRegistryClient, createTemplateLibraryClient, loadTemplateRegistry, confirmApplyMode, previewApply, and TemplateApplyModesDialog selectMode; TemplateSummary/TemplateApplyModesDialog component type impact source fallback because GitNexus did not index those type/component targets.
git diff --check scoped PASS with LF/CRLF warnings only.
FE/BE tests, typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime proof later needs Template Service/Gateway runtime with safe active-template cleanup/revert path before marking UI flow fully API-backed.

**FE-OA-BILLING-REFUND-LEDGER-API-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Show provider-free Billing refund ledger rows on Owner Admin tenant billing detail after backend exposes the ledger API.

Scope:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- No payment provider reversal, webhook/settlement UI, browser smoke, Figma change, FE typecheck/build, BE tests, runtime migration apply, or seeded API smoke.

Acceptance criteria:
- Shared owner billing types expose refund ledger row/list contracts.
- Owner billing API client calls `GET /api/owner/tenants/{tenantId}/billing/refund-ledger?limit=...` and adapts nullable amount/provider reference safely.
- Owner Admin billing detail loads refund ledger with operation intents and refreshes it after a refund request.
- UI renders latest refund ledger rows with status, invoice, amount snapshot or pending amount, actor/reason, and provider reference when present.

Verify:
```txt
GitNexus impact LOW for createOwnerBillingClient, createAppOwnerBillingClient, and requestBillingOperation; TenantBillingDetailPage component symbol not indexed so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE tests/build/browser/runtime smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime proof later needs Billing migration 0004 applied and seeded refund ledger data through Gateway.

**FE-CAD-PATIENT-DETAIL-ACCESS-AUDIT-READ-01 — Implemented/source-local/no-test.**

Goal:
- Show recent patient profile-access audit rows in the Clinic Admin Patients detail pane.

Scope:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- No FE/BE tests, typecheck/build, browser smoke, Figma change, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE types/client expose profile-access audit list response.
- App-level Clinic Admin client forwards `listPatientProfileAccesses` in API mode with empty mock fallback.
- Patients detail pane loads latest audit rows after profile-access audit registration and renders source state.
- Existing detail/list fallback behavior remains unchanged.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because public patient portal flows also import the client; change only adds a new method and does not change existing methods.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/browser/runtime smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI smoke later needs Customer migration 0009 and seeded profile-access audit rows.

**FE-CAD-PATIENT-DETAIL-ACCESS-AUDIT-01 — Implemented/source-local/no-test.**

Goal:
- Replace the Clinic Admin Patients detail “PII audit later” gap with a best-effort API-backed profile-access audit call after detail refresh.

Scope:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- No FE/BE tests, typecheck/build, browser smoke, Figma change, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE types/client expose profile-access audit request/response.
- App-level Clinic Admin client forwards `registerPatientProfileAccess` in API mode and returns mock fallback when API is unavailable.
- Patients page calls the audit method after selected patient detail refresh and keeps detail/list fallback behavior unchanged.
- UI status distinguishes runtime audit persisted versus fallback.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because public patient portal flows also import the client; app-level/page changes are source-local.
git diff --check PASS with LF/CRLF warnings only.
Tests/build/browser/runtime smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI smoke later needs Customer migration 0009 and seeded patient data.

**FE-CAD-PATIENTS-DETAIL-API-WIRE-01 — Implemented/source-local.**

Goal:
- Refresh Clinic Admin patient detail pane through the existing Customer patient detail API instead of relying only on the directory list snapshot.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`
- No backend change, Figma change, browser smoke, FE typecheck/build, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE operations client exposes `getPatient(patientId)`.
- Clinic Admin operations client forwards the method in API mode and falls back to mock patient data when API is unavailable.
- Patients directory refreshes selected detail from Customer API on row selection while preserving list/filter/create/update behavior.
- Detail pane labels API-backed versus mock fallback source.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because public patient portal flows also use the client; change only adds a new patient detail method and does not change existing methods.
GitNexus impact LOW for app-level createClinicOperationsClient and selectPatient.
git diff --check scoped PASS with LF/CRLF warnings only.
FE typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI smoke later should use seeded patient data through Gateway/Customer.

**FE-CAD-APPOINTMENTS-DETAIL-API-WIRE-01 — Implemented/source-local.**

Goal:
- Refresh Clinic Admin appointment drawer details through the existing Booking detail API instead of relying only on the calendar list snapshot.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`
- No backend change, Figma change, browser smoke, FE typecheck/build, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE operations client exposes `getAppointment(appointmentId)`.
- Clinic Admin operations client forwards the method in API mode and falls back to mock appointment data when API is unavailable.
- Appointments drawer refreshes selected detail from the detail API while preserving list snapshot fallback.
- Status audit timeline loading remains unchanged and can run alongside detail refresh.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because patient portal flows also use the client; change only adds a new appointment detail method and does not change existing method behavior.
GitNexus impact LOW for openDetail and app client updateAppointmentStatus symbols.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime/UI smoke later should use seeded appointment data through Gateway/Booking.

**FE-CAD-APPOINTMENTS-STATUS-AUDIT-TIMELINE-WIRE-01 — Implemented/source-local.**

Goal:
- Surface the new Booking appointment status audit timeline in the Clinic Admin Appointments drawer without changing the approved calendar layout.

Scope:
- `frontend/packages/shared-types/src/booking.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- No Figma change, browser smoke, FE typecheck/build, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE types expose `AppointmentStatusAuditEntry` and list response.
- Shared API client calls `GET /api/tenants/{tenantId}/appointments/{appointmentId}/status-audit?limit=...`.
- Clinic Admin app client forwards the method in API mode and returns empty mock fallback when API is unavailable.
- Appointments detail drawer loads audit rows on detail open and refreshes after status update.
- Existing local status timeline, status update, list filters, and mock fallback behavior remain intact.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because patient portal flows also use the client; change only adds new appointment status-audit method/types and does not change existing method behavior.
GitNexus impact LOW for updateAppointmentStatus/openDetail/loadAppointments touched page/client symbols.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build, browser smoke, and runtime API smoke skipped by owner no-test instruction; runtime proof needs seeded appointment audit data.
```

Current stopping point:
- Source-local implemented. Runtime/UI smoke later should use a migrated Booking runtime with at least one status audit row for the selected appointment.

**FE-CAD-APPOINTMENTS-STATUS-AUDIT-WIRE-01 — Implemented/source-local.**

Goal:
- Keep Clinic Admin appointment status update compatible with the new Booking audit requirement.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- No visual redesign, Figma change, browser smoke, FE typecheck/build, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE API client posts `status`, `auditReason`, and `requestedBy` to Booking status endpoint.
- App-level Clinic Admin client forwards the optional audit reason in API mode and keeps mock fallback unchanged.
- Appointments page sends a deterministic status-change audit reason when Clinic Admin changes status.

Verify:
```txt
Backend focused verify PASS: BookingService.Tests 28/28.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and browser/runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime smoke later needs migrated Booking DB plus seeded appointment.

**FE-CAD-APPOINTMENTS-SERVER-FILTER-API-WIRE-01 — Implemented/source-local.**

Goal:
- Wire Clinic Admin appointment calendar staff/service/status filters to the Booking list API now that backend/Gateway support exists.

Scope:
- `frontend/packages/shared-types/src/booking.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- No Figma change, browser smoke, FE typecheck/build, cursor pagination UI, conflict-window UI, or runtime seeded API smoke.

Acceptance criteria:
- Shared FE appointment query accepts optional `staffId`, `serviceId`, and `status`.
- FE API client encodes only non-`all` filter values into the appointment list query.
- Clinic Admin Appointments reloads appointments after filter action and sends current filters in API mode.
- Existing mock/local fallback and appointment create/status-update paths remain unchanged.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because patient portal flows also use the client; touched behavior is limited to appointment query construction.
Backend/Gateway focused verify PASS: BookingService.Tests 25/25, ApiGateway.Tests 21/21.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and browser/runtime API smoke skipped by owner no-test instruction.
```

Current stopping point:
- Source-local implemented. Runtime smoke later needs seeded appointments with staff/service/status variants.

**FE-WCMS-NAVIGATION-SETTINGS-01 — Implemented/no-test per owner override.**

Goal:
- Wire Clinic Admin Website Builder Menu Content navigation visibility/order into the existing Website CMS settings save path.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderMenuContentPage.vue`
- `frontend/apps/clinic-admin/src/components/brandLogoSettingsModel.ts`
- Website settings/public mock/type-test fixtures.
- No standalone navigation endpoint, browser smoke, Figma change, FE build/typecheck, or runtime seed/smoke.

Acceptance criteria:
- Shared FE settings type exposes `navigationItems`.
- Builder Menu Content hydrates navigation rows from API/mock settings.
- Visibility changes are saved as item key/label/order/level/nav/footer/hidden flags through settings save.
- Brand/logo and Website Settings payloads preserve existing navigation settings.

Verify:
```txt
GitNexus impact LOW for updateNavigationVisibility and settings contract symbols.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and browser/API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Runtime proof and publish diff/audit for navigation changes remain future slices.

**FE-WCMS-HOMEPAGE-MODULE-SETTINGS-01 — Implemented/no-test per owner override.**

Goal:
- Wire Clinic Admin Website Settings homepage module visibility/order into the existing Website CMS settings save path.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteSettingsPage.vue`
- `frontend/apps/clinic-admin/src/components/brandLogoSettingsModel.ts`
- Website settings/public mock/type-test fixtures.
- No standalone module-order endpoint, browser smoke, Figma change, FE build/typecheck, or runtime seed/smoke.

Acceptance criteria:
- Shared FE settings type exposes `homepageModules`.
- Website Settings page hydrates module rows from API/mock settings.
- Toggle changes are sent as module key/label/order/isEnabled when saving draft.
- Brand/logo settings payloads preserve existing module settings.

Verify:
```txt
GitNexus impact LOW for toggleModule and buildSettingsPayload.
git diff --check scoped PASS with LF/CRLF warnings only.
FE typecheck/build and browser/API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Runtime proof and publish diff/audit for module changes remain future slices.

**FE-WCMS-SLIDER-ORDER-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Persist Slider Editor order up/down actions through the existing Website CMS slider update API instead of leaving preview navigation as the only order-related action.

Scope:
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue`
- No backend route, autoplay settings persistence, browser smoke, Figma change, FE build/typecheck, or runtime seed/smoke.

Acceptance criteria:
- Selected slide can be moved one position up/down by swapping `order` with the adjacent persisted slide.
- Fallback sample slides are not sent to Website CMS and show a clear local guard.
- Existing preview previous/next navigation, create/update/delete slider paths, and mock/API fallback behavior remain unchanged.

Verify:
```txt
GitNexus impact LOW for selectPreviewSlide and saveSelectedSlide.
git diff --check -- SliderEditorPage.vue PASS with LF/CRLF warning only.
FE typecheck/build and browser/API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Autoplay duration/settings persistence remains a future backend/API contract.

**FE-WCMS-PUBLISH-HISTORY-RESTORE-EXPORT-API-WIRE-01 — Implemented/source-local.**

Goal:
- Wire Clinic Admin Publish History `Export log` to Website CMS export audit and `Rollback` to the Website CMS restore-from-snapshot API now that backend support exists.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- No browser smoke, Figma change, runtime seed/smoke, or restore UX redesign.

Acceptance criteria:
- Shared FE types/client expose export audit request/response and `recordPublishHistoryExport(payload)`.
- Shared FE types/client expose restore request/response and `restorePublishSnapshot(version, payload)`.
- Clinic Admin Website settings client returns `{ source: "api" | "mock" }` for export audit.
- Clinic Admin Website settings client returns `{ source: "api" | "mock" }` for restore.
- Publish History `Export log` records export audit before generating the local CSV.
- Publish History `Rollback` calls restore API in API mode and reports restored page/slider counts.
- Missing API env/API failure keeps mock fallback.

Verify:
```txt
GitNexus impact LOW for createWebsiteCmsClient and selectHistoryAction.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL due full dirty Website CMS + AGENTS/CLAUDE metadata scope.
FE typecheck/build and browser/runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source-local implemented. Runtime proof still needs seeded publish snapshot on Website CMS runtime.

**FE-WCMS-PUBLISH-HISTORY-ROLLBACK-REQUEST-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Clinic Admin Publish History `Rollback` to the provider-free Website CMS rollback request intent API while preserving mock/local fallback.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- No actual restore mutation, browser smoke, Figma change, FE typecheck/build, or runtime API smoke.

Acceptance criteria:
- Shared FE types/client expose rollback request/response and `requestPublishRollback(version, payload)`.
- Clinic Admin Website settings client returns `{ source: "api" | "mock" }` for rollback request.
- Publish History `Rollback` posts requestedBy/auditReason in API mode and reports request-intent status.
- API failure or missing runtime env keeps local/mock fallback.
- UI copy does not claim actual restore is complete.

Verify:
```txt
GitNexus impact LOW for createWebsiteCmsClient and selectHistoryAction.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build, browser smoke, and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later typecheck/build or runtime/browser smoke if owner requests verification sweep.

**FE-WCMS-PUBLISH-HISTORY-DIFF-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Clinic Admin Publish History `View diff` to the Website CMS publish diff metadata API while preserving static/mock fallback.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- No rollback mutation, browser smoke, Figma change, FE typecheck/build, or runtime API smoke.

Acceptance criteria:
- Shared FE types/client expose `WebsitePublishDiff` and `getPublishDiff(version)`.
- Clinic Admin Website settings client returns `{ source: "api" | "mock" }` for diff.
- Publish History `View diff` loads API diff rows per selected version in API mode.
- API failure or missing runtime env keeps static/mock diff fallback.
- Rollback remains local handoff until a safe backend restore contract exists.

Verify:
```txt
GitNexus impact LOW for createWebsiteCmsClient.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build, browser smoke, and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later typecheck/build or runtime/browser smoke if owner requests verification sweep.

**FE-CAD-PATIENTS-DIRECTORY-QUERY-FILTER-01 — Implemented/verified source-local.**

Goal:
- Make Clinic Admin Patients directory send current search/status filters to the Customer list API while preserving local fallback and local last-visit/tag filters.

Scope:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- No browser smoke, Figma change, cursor pagination, patient detail read-model, or audit query history.

Acceptance criteria:
- Shared FE client exposes optional `PatientListQuery` for `listPatients`.
- API client encodes `query/status` into `/api/tenants/{tenantId}/patients/`.
- Clinic Admin Patients passes current `filters.query` and `filters.status` when loading.
- Missing API env/API failure keeps existing mock fallback; last-visit/tag filtering remains local.

Verify:
```txt
GitNexus impact HIGH for shared createClinicOperationsApiClient because multiple patient portal flows use the client; touched behavior is limited to optional listPatients query.
frontend npm run typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL due full dirty scope including pre-existing AGENTS.md/CLAUDE.md and expected Customer/Gateway/FE shared client changes.
Runtime/browser smoke skipped because seeded runtime patient filter data was not prepared.
```

Current stopping point:
- Source/typecheck complete. Later runtime smoke should use real tenant and seeded active/inactive patients.

**FE-PUB-PATIENT-MESSAGES-SEND-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Messages compose submit to the Customer send-message API while preserving local fallback.

Scope:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- No realtime delivery, attachment upload provider, notification fan-out, browser smoke, FE typecheck/build, or runtime API smoke.

Acceptance criteria:
- Shared FE API client/types expose `SendPatientMessageRequest` and `sendPatientMessage`.
- Patient Messages compose submit calls Customer `POST /api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/messages` in API mode.
- Missing API env or request failure keeps existing local send fallback.
- Empty message validation, attachment draft, notification-options draft, list/detail API loading, and mark-read API wiring remain unchanged.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient and markSelectedThreadRead in this page stack.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all CRITICAL due full dirty scope including pre-existing AGENTS.md/CLAUDE.md, previous backend Customer/Gateway slice, docs, and expected FE patient messages/client changes.
FE typecheck/build and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later FE typecheck/build or real API smoke with seeded patient message thread if owner requests verification sweep.

**FE-PUB-PATIENT-MESSAGES-MARK-READ-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Messages read-state action to the Customer messages mark-read API while preserving local fallback.

Scope:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- No send message API, realtime sync, attachment provider, notification fan-out, browser smoke, FE typecheck/build, or runtime API smoke.

Acceptance criteria:
- Shared FE API client/types expose `MarkPatientMessageThreadReadRequest` and `markPatientMessageThreadRead`.
- Patient Messages `Danh dau da doc` calls Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read` in API mode.
- Missing API env or request failure keeps existing local read-state fallback.
- Existing list/detail API loading, send local draft, attachment draft, and notification-options local behavior remain unchanged.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient and markSelectedThreadRead.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all HIGH due full dirty scope including pre-existing AGENTS.md/CLAUDE.md, previous backend Customer/Gateway slice, and expected FE patient messages/client changes.
FE typecheck/build and runtime API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later FE typecheck/build or real API smoke with seeded patient message thread if owner requests verification sweep.

**FE-OA-BILLING-OPERATIONS-AUDIT-CONTEXT-01 — Implemented/no-test per owner override.**

Goal:
- Expose audit context for Owner Billing operation intents in the UI using fields already returned by the API.

Scope:
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- No backend change, provider side effect, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- Operation intent rows render `requestedBy` and `reason`.
- Long reason text wraps inside the operation row without breaking mobile layout.

Verify:
```txt
GitNexus impact LOW for latestOperations/operationLabel.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and real API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later typecheck/build or browser/API smoke if owner asks for a verification sweep.

**FE-OA-BILLING-OPERATIONS-REFRESH-01 — Implemented/no-test per owner override.**

Goal:
- Make the Owner Admin Billing operation-intent panel resilient and refreshable without adding backend/provider behavior.

Scope:
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- No backend change, provider side effect, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- Operation-intent fetch has its own loading/error state and does not fail the main billing detail view.
- Summary card exposes a manual `Refresh operations` action.
- Rendered latest operations are sorted by `createdAtUtc` descending and remain mobile-safe.

Verify:
```txt
GitNexus impact LOW for refreshOperationCount/loadTenantBilling.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and real API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later typecheck/build or browser/API smoke if owner asks for a verification sweep.

**FE-OA-BILLING-OPERATIONS-LIST-UI-01 — Implemented/no-test per owner override.**

Goal:
- Show existing Owner Billing operation-intent API results in the tenant billing detail UI instead of only showing a count.

Scope:
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- No backend change, new provider side effect, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- `refreshOperationCount` keeps the operation count and stores the latest operation items from `listBillingOperations`.
- Tenant billing summary renders up to four latest operation intents with operation label, target invoice/plan/id, status, and created time.
- Mobile layout stacks operation rows without horizontal text overlap.

Verify:
```txt
GitNexus impact LOW for refreshOperationCount.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and real API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later typecheck/build or browser/API smoke if owner asks for a verification sweep.

**FE-OA-BILLING-REFUND-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Owner Admin tenant billing invoice refund actions to the provider-free Billing refund operation API while preserving the Owner-only security boundary.

Scope:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- No Clinic Admin Owner-role bypass, payment provider reversal, webhook handling, refund settlement ledger, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- Shared owner billing operation type includes `refund`.
- Owner billing API client exposes `requestRefund` and posts to `/api/owner/tenants/{tenantId}/billing/refund-requests`.
- Tenant billing detail shows invoice-level `Refund` actions only for UUID-backed invoices and sends invoiceId, reason, and requestedBy.
- Clinic Admin Billing refund remains local because the available backend route is Owner Super Admin only.

Verify:
```txt
GitNexus impact LOW for createOwnerBillingClient/createAppOwnerBillingClient/requestBillingOperation/operationLabel; owner billing type aliases source-reviewed because GitNexus does not index them as targets.
git diff --check PASS with LF/CRLF warnings only.
FE typecheck/build and real API smoke skipped by owner instruction "khong can test".
```

Current stopping point:
- Source wired. Needs later real API smoke after Billing migration/runtime is applied and Owner Admin API env is available.

**FE-CAD-NOTIFICATION-TEST-PROBE-API-WIRE-01 — Implemented with typecheck/build.**

Goal:
- Wire Clinic Admin Notification Preferences `Test notification` to the new provider-free Notification Service test-probe API while preserving local fallback when runtime env/API is unavailable.

Scope:
- `frontend/packages/shared-types/src/notification.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- No Email/SMS/Zalo delivery provider, worker dispatch, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- Shared FE types/client expose notification test-probe request/response contracts.
- Notification Preferences `Test notification` keeps the existing local card/status fallback.
- In API mode, the button calls `registerTenantNotificationTestProbe` with event, channels, digest mode, quiet-hours state, and audit reason.
- Missing API env or request failure keeps local test-probe status/card behavior.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient, recordProbeAction, and createNotificationTestProbe; NotificationPreferencesPage component symbol source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
frontend npm run typecheck PASS.
frontend npm run build PASS.
Real API smoke skipped because Notification test-probe migration/runtime seed is not applied.
```

Current stopping point:
- Source/typecheck/build complete. Runtime API smoke should run after Notification migration `0003` is applied and a tenant context is available.

**FE-CAD-NOTIFICATION-PREFERENCES-API-WIRE-01 — Implemented with typecheck/build.**

Goal:
- Wire Clinic Admin Notification Preferences to the new Notification Service preference API while preserving local fallback when runtime env/API is unavailable.

Scope:
- `frontend/packages/shared-types/src/notification.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/components/notificationPreferencesModel.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/notificationPreferencesRoute.type-test.ts`
- No Email/SMS/Zalo delivery provider, digest scheduler, runtime migration/seed, browser smoke, or Figma change.

Acceptance criteria:
- Shared FE types/client expose notification preference list/update contracts.
- Notification Preferences page loads API rows in API mode and maps event channels, quiet hours, and digest mode into the existing UI.
- Matrix, quiet-hours, and digest actions save the current preference snapshot through the API in API mode.
- Missing API env/load/save failure keeps existing local draft/status behavior.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient and NotificationPreferencesPage handlers.
git diff --check PASS with LF/CRLF warnings only.
frontend npm run typecheck PASS.
frontend npm run build PASS.
Real API smoke skipped because Notification preference migration/runtime seed is not applied.
```

Current stopping point:
- Source/typecheck/build complete. Runtime API smoke should run after Notification migration `0002` is applied and sample tenant preferences exist.

**FE-PUB-PATIENT-APPOINTMENT-REBOOK-API-WIRE-01 — Implemented with typecheck/build.**

Goal:
- Wire Public Patient Appointments rebook CTA to the new Booking rebook-request API while preserving local fallback when runtime env/API is unavailable.

Scope:
- `frontend/packages/shared-types/src/booking.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- No actual appointment mutation, provider slot lock, notification delivery, patient auth provider, server-side pagination UI, browser smoke, or backend runtime migration apply.

Acceptance criteria:
- Shared FE types/client expose patient appointment rebook request list/register contracts.
- Rebook CTA keeps existing `/booking` navigation and local draft behavior.
- In API mode, rebook CTA calls `registerPatientAppointmentRebookRequest` with date/time/doctor/service context and audit reason.
- Missing API env or request failure keeps existing local rebook intent status/card behavior.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/recordAppointmentRebookIntent/syncPatientAppointmentAction; PatientAppointmentsPage component symbol source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
frontend npm run typecheck PASS.
frontend npm run build PASS.
Real API smoke skipped because Booking migration/runtime seed is not applied.
```

Current stopping point:
- Source/typecheck/build complete. Runtime API smoke should run after Booking migration `0004` is applied and patient appointment history seed exists.

**FE-CAD-NOTIFICATIONS-API-WIRE-01 — Implemented with typecheck/build.**

Goal:
- Wire Clinic Admin Notifications inbox/read-state to the new Notification Service API while preserving local fallback when runtime env/API is unavailable.

Scope:
- `frontend/apps/clinic-admin/src/pages/NotificationsPage.vue`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/packages/shared-types/src/notification.ts`
- No realtime sync, delivery provider, runtime migration/seed, browser smoke, row-level multi-select, or Figma change.

Acceptance criteria:
- Notifications page loads API rows in API mode and maps them into the existing inbox UI.
- Mark all read calls Notification API in API mode and keeps local read-state fallback on missing runtime/API failure.
- Shared FE API client exposes `listTenantNotifications` and `markTenantNotificationsRead`.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/recordNotificationAction/recordMarkAllRead/adaptPatientAppointmentHistory.
git diff --check PASS with LF/CRLF warnings only.
frontend npm run typecheck PASS.
frontend npm run build PASS.
Real API smoke skipped because Notification migration/runtime seed is not applied.
```

Current stopping point:
- Source/typecheck/build complete. Runtime API smoke should run after Notification Service migration is applied and sample tenant notifications exist.

**FE-PUB-PATIENT-APPOINTMENT-ACTIONS-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Appointments rating/rebook actions to the new Booking appointment action API when runtime has a real patient id, while preserving local fallback UI and existing booking navigation.

Scope:
- Frontend public-web + shared FE API client/types only.
- No slot hold, actual rebook workflow, rating moderation, notification delivery, patient auth provider, server-side pagination UI, browser smoke, FE build, or BE test.

Files touched:
- `frontend/packages/shared-types/src/booking.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `clinicOperationsClient` exposes `listPatientAppointmentActions(patientId, limit)` and `registerPatientAppointmentAction(patientId, appointmentId, request)` against `/api/tenants/{tenantId}/patients/{patientId}/appointments`.
- Rating submit calls API in API mode and keeps local rating draft otherwise.
- Rebook click keeps `/booking` navigation and records API action intent in API mode.
- Missing API env or request failure keeps existing local draft/status behavior.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/selectAppointmentRating/submitAppointmentRating/handleAppointmentAction.
FE/BE test/build skipped by owner instruction.
```

Current stopping point:
- Source implemented. Needs later runtime smoke with real tenant + patient GUID and Booking migration applied before marking API wiring Done under the default full gate.

**FE-PUB-PATIENT-DASHBOARD-ACTION-AUDIT-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Dashboard local actions to the Customer portal-actions audit API when runtime has a real patient id, while preserving local fallback UI.

Scope:
- Frontend public-web + shared FE API client/types only.
- No personalized dashboard read-model, patient auth provider, PWA/offline sync, analytics aggregation, browser smoke, FE build, or BE test.

Files touched:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `clinicOperationsClient` exposes `listPatientPortalActions(patientId, limit)` and `registerPatientPortalAction(patientId, request)` against `/api/tenants/{tenantId}/patients/{patientId}/portal-actions`.
- Dashboard navigation, booking intent, mobile refresh, and pending actions call `registerPatientPortalAction` when `VITE_API_BASE_URL`, tenant context, and `VITE_PATIENT_PORTAL_PATIENT_ID` exist.
- Missing API env or request failure keeps existing local draft/status behavior.
- Existing RouterLink navigation and logout behavior remain unchanged.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/showPendingStatus/recordDashboardNavigation/recordDashboardBookingIntent.
FE/BE test/build skipped by owner instruction.
```

Current stopping point:
- Source implemented. Needs later runtime smoke with real tenant + patient GUID and Customer migration applied before marking API wiring Done under the default full gate.

**FE-PUB-PATIENT-MESSAGES-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Messages to the Customer message-thread API when runtime has a real patient id, while preserving local snapshot fallback.

Scope:
- Frontend public-web + shared FE API client/types only.
- No send message API, read receipt persistence, attachment provider, realtime sync, notification subscription, patient auth provider, server-side pagination UI, browser smoke, FE build, or BE test.

Files touched:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `clinicOperationsClient` exposes `listPatientMessageThreads(patientId, limit)` and `getPatientMessageThread(patientId, threadId)` against `/api/tenants/{tenantId}/patients/{patientId}/messages`.
- Patient Messages page loads API rows when `VITE_API_BASE_URL`, tenant context, and `VITE_PATIENT_PORTAL_PATIENT_ID` exist.
- Selecting a thread refreshes detail from the API in API mode.
- Missing API env or request failure keeps existing local snapshot behavior.
- Send/attachment/notification/read-receipt actions keep current local draft behavior; provider persistence remains future backend scope.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/selectThread/markSelectedThreadRead/createPatientMessageConversationDraft/patientMessageConversations.
FE/BE test/build skipped by owner instruction.
```

Current stopping point:
- Source implemented. Needs later runtime smoke with real tenant + patient GUID and Customer migration applied before marking API wiring Done under the default full gate.

**FE-PUB-PATIENT-LAB-RESULTS-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Lab Results to the Customer lab-results API when runtime has a real patient id, while preserving local snapshot fallback.

Scope:
- Frontend public-web + shared FE API client/types only.
- No PDF/download provider, notification subscription persistence, patient auth provider, server-side pagination UI, browser smoke, FE build, or BE test.

Files touched:
- `frontend/packages/shared-types/src/patient.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `clinicOperationsClient` exposes `listPatientLabResults(patientId, limit)`, `getPatientLabResult(patientId, labResultId)`, and `markPatientLabResultRead(patientId, labResultId, auditReason)` against `/api/tenants/{tenantId}/patients/{patientId}/lab-results`.
- Patient Lab Results page loads API rows when `VITE_API_BASE_URL`, tenant context, and `VITE_PATIENT_PORTAL_PATIENT_ID` exist.
- Missing API env or request failure keeps existing local snapshot behavior.
- Mark-read calls the API in API mode and falls back to local state on request failure.
- PDF/notification actions keep current local draft behavior; provider persistence remains future backend scope.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/selectLab/markSelectedLabRead/createPatientLabResultDraft/patientLabResultRows.
FE/BE test/build skipped by owner instruction.
```

Current stopping point:
- Source implemented. Needs later runtime smoke with real tenant + patient GUID and Customer migration applied before marking API wiring Done under the default full gate.

**FE-PUB-PATIENT-APPOINTMENTS-API-WIRE-01 — Implemented/no-test per owner override.**

Goal:
- Wire Public Patient Appointments to the new Booking patient-history API when runtime has a real patient id, while preserving local snapshot fallback.

Scope:
- Frontend public-web + shared FE API client/types only.
- No rating persistence, rebook workflow, patient auth provider, server-side pagination UI, browser smoke, FE build, or BE test.

Files touched:
- `frontend/packages/shared-types/src/booking.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `clinicOperationsClient` exposes `listPatientAppointments(patientId, limit)` and `getPatientAppointment(patientId, appointmentId)` against `/api/tenants/{tenantId}/patients/{patientId}/appointments`.
- Patient Appointments page loads API rows when `VITE_API_BASE_URL`, tenant context, and `VITE_PATIENT_PORTAL_PATIENT_ID` exist.
- Missing API env or request failure keeps existing local snapshot behavior.
- Detail/filter/rating actions keep current route/UI behavior; rating/rebook persistence remains future backend scope.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient/selectAppointmentDetail/findPatientAppointmentById/patientAppointmentRows.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction.
```

Current stopping point:
- Source implemented. Needs later runtime smoke with real tenant + patient GUID and Booking migration applied before marking API wiring Done under the default full gate.

**FE-CAD-SERVICES-DOCTOR-ASSIGNMENT-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Services doctor assignment checkbox changes expose a local assignment draft while keeping existing assignment local state and save API behavior unchanged.

Scope:
- Frontend clinic-admin only: `ServicesPage.vue`.
- No assigned-service conflict audit API, booking eligibility recalculation, public cache invalidation, assignment audit persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Doctor assignment checkbox still toggles `assignmentDraft` local state.
- Checkbox change records selected doctor/service/assigned state in the existing local service draft card.
- `Luu phan cong bac si` still uses existing `clinicOperationsClient.updateStaffSchedule` path.
- Existing service create/update and online-booking local draft behavior remain unchanged.
- No backend/provider side effect before save.

Verify:
```txt
GitNexus impact LOW for ServicesPage saveDoctorAssignments and selectService.
recordDoctorAssignmentDraft source review fallback used because new handler is not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Assigned-service conflict audit, booking eligibility recalculation, public cache invalidation, and assignment audit persistence remain backend/provider scopes.

**FE-PUB-SERVICES-PRICING-NAV-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Services nav `Bang gia` link records a local services booking intent draft while keeping `/booking` navigation and existing services list/filter behavior unchanged.

Scope:
- Frontend public-web only: `ServicesPage.vue`.
- No Booking intent API, eligibility provider, pricing snapshot persistence, conversion audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Nav `Bang gia` keeps `/booking` route navigation.
- Click creates a local services booking intent draft with current result/filter/insurance context.
- Existing service list load, local category filters, insurance chips, clear-filter behavior, topbar booking CTA, and service-detail link draft remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for ServicesPage toggleCategory proxy.
pricing-nav branch on recordBookingIntent source review fallback used because handler/component symbols are not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Booking attribution, eligibility, pricing snapshot, and conversion audit remain backend/provider scopes.

**FE-PUB-SERVICE-DETAIL-PRICING-NAV-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Service Detail nav `Bang gia` link records a local booking intent draft while keeping existing `/booking` navigation, public service/staff load, and current action draft surface unchanged.

Scope:
- Frontend public-web only: `ServiceDetailPage.vue`.
- No Booking intent API, pricing snapshot persistence, attribution analytics, eligibility provider, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/ServiceDetailPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Nav `Bang gia` keeps `/booking` route navigation.
- Click creates a local service booking intent draft using the existing action draft surface.
- Existing topbar CTA, hero CTA, phone intent, related-service intent, and public Website service/staff load remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for ServiceDetailPage bookingUrl proxy.
pricing-nav branch on recordBookingIntent source review fallback used because new handler/component symbols are not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Pricing click attribution, booking conversion audit, eligibility, and pricing snapshot persistence remain backend/provider scopes.

**FE-PUB-DOCTORS-NAV-SORT-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Doctors topbar booking and sort actions expose local handoff drafts while keeping existing public staff load, local filters/pager, `/booking` navigation, profile draft, and doctor booking CTA draft behavior unchanged.

Scope:
- Frontend public-web only: `DoctorsPage.vue`.
- No directory ranking API, conversion attribution persistence, availability precheck, search analytics, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Topbar `Dat lich` keeps `/booking` route navigation and records current result/filter/sort context in a local booking draft.
- Sort dropdown keeps local sort behavior and records selected sort mode in a local directory draft.
- Existing `publicWebsiteClient.listStaff`, filters/pager, profile draft, and doctor booking CTA draft behavior remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorsPage selectFilter proxy.
selectSortMode/recordDoctorTopbarBookingIntent source review fallback used because new handlers are not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Directory ranking/search persistence, conversion attribution, availability precheck, and analytics remain backend/provider scopes.

**FE-PUB-DOCTORS-PROFILE-INTENT-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Doctors profile links expose a local profile intent draft while keeping existing public staff load, local filters/pager, `/doctors/{id}` navigation, and booking CTA draft behavior unchanged.

Scope:
- Frontend public-web only: `DoctorsPage.vue`.
- No profile click analytics API, profile read-model attribution persistence, profile audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `Xem ho so` keeps `/doctors/{id}` route navigation.
- Profile link click records selected doctor, specialty, route, and active filter summary in a local profile draft.
- Existing `publicWebsiteClient.listStaff`, local filters/pager, and `Dat voi bac si nay` booking draft behavior remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorsPage selectFilter proxy.
recordDoctorProfileIntent source review fallback used because new handler is not indexed.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all MEDIUM due full dirty frontend stack; no HIGH/CRITICAL.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Doctor profile click analytics, public profile read-model attribution, and profile audit remain backend/API scopes.

**FE-PUB-DOCTOR-PROFILE-BOOKING-DRAFT-LOCAL-02 — Implemented/no-test per owner override.**

Goal:
- Public Doctor Profile booking CTA, schedule slots, and profile tabs expose local handoff drafts while keeping existing public doctor profile load and booking route navigation unchanged.

Scope:
- Frontend public-web only: `DoctorProfilePage.vue`.
- No Booking/Catalog availability precheck, slot hold, profile analytics API, conflict audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorProfilePage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Topbar booking link keeps `/booking` navigation and records local doctor booking context.
- Profile booking CTA keeps `profile.bookingHref` and records selected doctor context.
- Schedule slot links keep `bookingHref&time={slot}` route and record selected slot context.
- Profile tabs keep local active state and now share the local draft card surface.
- Existing `publicWebsiteClient.listStaff`, doctor profile lookup, and not-found route behavior remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorProfilePage profile.
selectProfileTab/new booking handlers source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Doctor availability precheck, slot hold, booking attribution, conflict audit, and profile analytics/audit remain Booking/Catalog/backend scopes.

**FE-PUB-PATIENT-DASHBOARD-NAV-DRAFT-LOCAL-02 — Implemented/no-test per owner override.**

Goal:
- Patient Dashboard navigation, profile, booking, quick-action, history, lab, and message links expose local handoff drafts while keeping existing patient portal route navigation unchanged.

Scope:
- Frontend public-web only: `PatientDashboardPage.vue`.
- No patient portal API, PII audit, personalized read-model preload, booking recommendation API, analytics persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Patient portal nav and profile avatar keep existing routes and record local navigation context.
- Hero/quick booking links keep `/booking` navigation and record local patient booking-intent context.
- Quick-action, history, lab, and message links keep existing targets and record local handoff context.
- Mobile pending event now uses the same local draft card surface.
- Logout route behavior remains unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for PatientDashboardPage showPendingStatus.
New navigation/booking handlers source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Patient portal navigation audit, personalized read-model preload, PII-safe analytics, booking follow-up recommendation, insurance eligibility, and attribution audit remain backend/provider scopes.

**FE-PUB-SEARCH-INTENT-DRAFT-LOCAL-02 — Implemented/no-test per owner override.**

Goal:
- Public Search booking CTA and result-card clicks expose local intent drafts while keeping existing `/booking`, result navigation, and search URL update behavior unchanged.

Scope:
- Frontend public-web only: `SearchPage.vue`.
- No public search analytics API, ranking feedback persistence, conversion audit, Booking intent API, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/SearchPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Topbar `Dat lich ngay` keeps `/booking` navigation and records current result/tab context in a local booking intent draft.
- Result-card links keep existing doctor/service result routes and record selected result context in a local click intent draft.
- Existing search submit URL update, tab/facet filters, and public Website service/staff load remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for submitSearch as indexed SearchPage proxy.
New intent handlers source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Search click analytics, ranking feedback, result attribution, campaign source, and conversion audit persistence remain backend/CMS/provider scopes.

**FE-PUB-PASSWORD-SETUP-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Password Setup success/error/validation states expose local handoff drafts while keeping the existing Identity password setup API path and login route unchanged.

Scope:
- Frontend public-web only: `PasswordSetupPage.vue`.
- No Identity API contract change, resend invite, expired-token recovery, OIDC/refresh-token handoff, provider notification, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/PasswordSetupPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Missing-token, password validation, API success, and API error paths show a local password setup draft with backend/provider scope.
- Existing `publicIdentityClient.completePasswordSetup` submit path remains unchanged.
- Login route still uses activated tenant id after a successful response.
- Raw invite token is not rendered in UI or docs.
- No backend/provider side effect beyond the existing API submit.

Verify:
```txt
GitNexus impact LOW for submitPasswordSetup.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. OIDC provider handoff, refresh-token issuance, invite completion audit, expired-token recovery, resend invite, and post-activation notification remain backend/provider scopes.

**FE-PUB-SERVICE-DETAIL-ACTION-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Service Detail booking CTA, phone CTA, and related-service clicks expose local handoff drafts while keeping existing public Website service/staff load and Booking route navigation unchanged.

Scope:
- Frontend public-web only: `ServiceDetailPage.vue`.
- No booking intent analytics, service eligibility, pricing snapshot, call tracking, CRM lead capture, related-service attribution persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/ServiceDetailPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Booking CTA clicks keep existing RouterLink navigation and create local booking-intent draft context.
- Phone CTA keeps existing `tel:` behavior and creates local phone-intent draft context.
- Related-service card clicks keep existing route navigation and create local related-service draft context.
- Existing `publicWebsiteClient.listServices`, `listStaff`, and Booking route query behavior remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for ServiceDetailPage bookingUrl.
Component symbol ServiceDetailPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Booking intent analytics, service eligibility/pricing snapshot, call tracking/CRM, and related-service attribution remain backend/provider scopes.

**FE-PUB-SERVICES-LIST-ACTION-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Services topbar booking CTA and service-detail card links expose local action drafts while keeping existing public Website service load, local filters, insurance chips, and route navigation unchanged.

Scope:
- Frontend public-web only: `ServicesPage.vue`.
- No booking intent attribution API, service detail analytics, pricing audit persistence, ranking feedback, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Topbar booking CTA keeps existing `/booking` navigation and records visible result/filter context in a local booking-intent draft.
- Service detail card links keep existing `/services/{slug}` navigation and record selected service context in a local detail-intent draft.
- Existing `publicWebsiteClient.listServices`, category filters, insurance chips, clear-filter behavior, and service detail route remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for ServicesPage toggleCategory as indexed handler proxy.
Component/new handler symbols source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Booking intent attribution, service detail analytics, pricing audit, and ranking feedback remain backend/provider scopes.

**FE-PUB-DOCTORS-BOOKING-INTENT-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Doctors `Dat voi bac si nay` CTA records local doctor booking-intent context while keeping existing public staff load, local directory filters/pager, and `/booking?doctor=` navigation unchanged.

Scope:
- Frontend public-web only: `DoctorsPage.vue`.
- No Booking/Catalog API call, availability precheck, provider ranking attribution, conflict audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Doctor booking CTA keeps existing `/booking?doctor={id}` route.
- CTA click records selected doctor, specialty, next slot, and active filter summary in a local booking draft.
- Existing `publicWebsiteClient.listStaff`, specialty/deep filters, local pager, profile links, and sort behavior remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorsPage selectFilter.
selectDoctorPage/new booking handler source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Booking intent analytics, availability precheck, provider ranking attribution, and conflict audit remain Booking/Catalog backend scopes.

**FE-PUB-HOME-BOOKING-INTENT-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Home booking CTAs and featured-doctor booking links record local booking-intent context while keeping existing Website CMS snapshot, service/staff loads, FAQ draft, and route navigation unchanged.

Scope:
- Frontend public-web only: `HomePage.vue`.
- No Booking/Catalog API call, landing-page attribution API, availability precheck, public-profile ranking feedback, conversion audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Topbar, hero, footer, and floating booking CTAs keep existing `/booking` route and record local home booking-intent context.
- Featured-doctor booking links keep existing doctor booking href and record selected doctor/specialty/availability context.
- Existing Website CMS snapshot, public services/staff loading, FAQ draft behavior, source labels, and hero content remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for HomePage toggleFaq as indexed handler proxy.
New booking handlers source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Landing-page attribution, availability precheck, ranking feedback, and conversion audit remain Booking/Website CMS/Catalog backend scopes.

**FE-PUB-BOOKING-FLOW-ACTION-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Booking start/quick service/quick doctor/service/date/time/insurance interactions expose local handoff drafts while keeping existing public Website data load and Booking createAppointment API unchanged.

Scope:
- Frontend public-web only: `BookingPage.vue`.
- No booking intent analytics, eligibility provider, slot hold, real availability search, conflict audit, insurance verification, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/BookingPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Entry start and quick service/doctor actions use explicit handlers and show local booking intent draft context.
- Service, doctor, date, time, and insurance actions keep existing UI state and show backend/provider handoff context.
- Existing `publicWebsiteClient.listServices`, `listStaff`, and `createAppointment` paths remain unchanged.
- No backend/provider side effect beyond existing final submit.

Verify:
```txt
GitNexus impact LOW for chooseService, chooseDoctor, submitBooking, and resetBooking.
Component symbol BookingPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Booking intent analytics, eligibility, slot hold, real availability search, conflict audit, and insurance verification remain backend/provider scopes.

**FE-CAD-DOCTOR-FORM-SERVICE-SCHEDULE-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Doctor Form service assignment and weekly schedule edits expose local handoff drafts while keeping existing staff create/update and schedule save APIs unchanged.

Scope:
- Frontend clinic-admin only: `DoctorFormPage.vue`.
- No assigned-service conflict audit, booking eligibility recalculation, public cache invalidation, availability exception API, notification fan-out, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/DoctorFormPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Service assignment checkbox keeps existing local form draft and shows a local assignment handoff draft.
- Weekly schedule enable/start/end changes keep existing local form draft and show a local schedule handoff draft.
- Existing `createStaff`, `updateStaff`, and `updateStaffSchedule` save paths remain unchanged.
- No backend/provider side effect beyond the existing save submit.

Verify:
```txt
GitNexus impact LOW for saveDoctorForm, updateDoctorProfile, and goBackToStaff.
Component symbol DoctorFormPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Assigned-service conflict audit, booking eligibility recalculation, public cache invalidation, availability exception API, and notification fan-out remain backend/provider scopes.

**FE-WCMS-WEBSITE-SETTINGS-MODULE-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Website Settings homepage module toggles expose local handoff drafts while keeping existing Website CMS settings load/save and publish APIs unchanged.

Scope:
- Frontend clinic-admin only: `WebsiteSettingsPage.vue`.
- No module order/visibility API, preview diff, publish audit persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/WebsiteSettingsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Module toggle keeps existing local enabled state.
- Module toggle shows a local homepage module draft with Website CMS backend handoff context.
- Existing `loadWebsiteSettings`, `saveWebsiteSettings`, and `publishWebsite` client paths remain unchanged.
- No new backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for WebsiteSettingsPage toggleModule.
Component symbol WebsiteSettingsPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Homepage module order/visibility persistence, preview diff, and publish audit remain Website CMS backend/provider scopes.

**FE-WCMS-MENU-VISIBILITY-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Website Builder Menu Content navigation visibility actions expose local handoff drafts while keeping existing Website CMS page list/load/save APIs unchanged.

Scope:
- Frontend clinic-admin only: `WebsiteBuilderMenuContentPage.vue`.
- No navigation order/visibility API, nested menu persistence, publish diff/audit, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderMenuContentPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Navigation visibility buttons keep existing local visibility state and status message.
- Visibility action also shows a local navigation draft with selected row/target context.
- Existing Website CMS page list/load/save paths remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for updateNavigationVisibility and selectPage.
Component symbol WebsiteBuilderMenuContentPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Navigation order/visibility API, nested menu persistence, publish diff, and audit remain Website CMS backend/provider scopes.

**FE-CAD-APPOINTMENTS-CALENDAR-FILTER-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Appointments calendar mode/date/filter/detail actions expose local handoff drafts while keeping existing appointment list/create/status-update APIs unchanged.

Scope:
- Frontend clinic-admin only: `AppointmentsPage.vue`.
- No server-side calendar filter API, conflict window, detail read-model, audit timeline, workflow tracking, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Day/week/month and date changes keep existing reload behavior and show local calendar draft context.
- Staff/service/status filters keep local filtering and show local appointment filter draft.
- Appointment event click still opens the detail drawer and also shows local detail handoff context.
- Existing `listAppointments`, `createAppointment`, and `updateAppointmentStatus` API paths remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for selectCalendarMode and openDetail.
Component symbol AppointmentsPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Appointment calendar server-side filters, conflict window, detail read-model, audit timeline, and workflow tracking remain backend/API scopes.

**FE-CAD-PATIENTS-DIRECTORY-FILTER-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Patients directory filters/row selection/detail tabs expose local handoff drafts while keeping existing Customer patient list/create APIs unchanged.

Scope:
- Frontend clinic-admin only: `PatientsPage.vue`.
- No server-side search/filter cursor API, patient detail read-model, PII audit persistence, permission-gated section APIs, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Search/status/last-visit/tag filters keep local filter state and show a local patient filter draft.
- Patient row selection keeps detail selection, resets detail tab to History, and shows local handoff context.
- Detail tab click uses an explicit handler and shows backend/API handoff context.
- Existing `listPatients` and `createPatient` API paths remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for selectPatient.
Component symbol PatientsPage UNKNOWN in GitNexus, so source review fallback used.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Patient directory server-side search/filter cursor, detail read-model, PII audit, and permission-gated section APIs remain backend/API scopes.

**FE-PUB-HOME-FAQ-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Home FAQ accordion exposes a local FAQ handoff draft while keeping existing Website CMS/public data loading unchanged.

Scope:
- Frontend public-web only: `HomePage.vue`.
- No Website CMS FAQ block persistence, public FAQ analytics, search-index feedback, backend call, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- FAQ click still expands/collapses the selected question.
- FAQ click also shows a local FAQ draft card with CMS/analytics/search handoff context.
- Existing public homepage Website CMS snapshot/service/staff loading remains unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for toggleFaq.
Component symbol HomePage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Website CMS FAQ block persistence, public FAQ analytics, and search-index feedback remain backend/CMS scopes.

**FE-CAD-SERVICES-EDITOR-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Services editor tab/new-service/online-booking interactions expose local service handoff drafts while keeping existing service and staff assignment APIs unchanged.

Scope:
- Frontend clinic-admin only: `ServicesPage.vue`.
- No pricing audit, category management API, rich-text/media provider, public cache invalidation, booking eligibility recalculation, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Services/Categories tabs use an explicit handler and show local service draft context.
- `+ Them` still opens the existing create-service form and shows local draft context.
- Online booking toggle still changes `formDraft.status` and shows local handoff context.
- Existing service create/update and doctor assignment save APIs remain unchanged.
- No backend/provider side effect beyond existing submit handlers.

Verify:
```txt
GitNexus impact LOW for selectService, openCreate, saveService, and onlineBookingEnabled.
Component symbol ServicesPage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Pricing audit, category management, rich-text/media provider, public cache invalidation, and booking eligibility recalculation remain backend/provider scopes.

**FE-CAD-DASHBOARD-QUICK-ACTION-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Dashboard quick actions expose a local handoff draft while preserving existing route navigation.

Scope:
- Frontend clinic-admin only: `DashboardPage.vue`.
- No dashboard KPI/timeline API, workflow tracking API, quick-action audit persistence, backend call, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/DashboardPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Quick action click still navigates through `getDashboardQuickActionRoute`.
- Quick action click also shows local quick-action draft card with route/action/backend handoff context.
- Existing KPI/timeline/recent-patient static dashboard surfaces remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for openQuickAction and getDashboardQuickActionRoute.
Component symbol DashboardPage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Dashboard KPI/timeline read-model, quick-action audit, and cross-module workflow tracking remain backend/API scopes.

**FE-PUB-AUTH-LOGIN-OAUTH-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Auth Login Google OAuth action exposes a local provider handoff draft while keeping existing email/password Clinic Admin login behavior unchanged.

Scope:
- Frontend public-web only: `AuthLoginPage.vue`.
- No OIDC redirect/callback exchange, refresh-token handling, production auth provider config, tenant audit persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/AuthLoginPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Google OAuth button shows a local OAuth draft card with provider/backend handoff context.
- Existing email/password login still calls `publicIdentityClient.clinicAdminLogin` and stores session via `storeClinicAdminSession`.
- OAuth action does not create a token, redirect, or backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for submitGoogleLogin and submitLogin.
Component symbol AuthLoginPage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Production OIDC provider selection, callback exchange, refresh token, and tenant-scoped audit remain backend/auth scopes.

**FE-CAD-PATIENT-PROFILE-TAB-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Patient Profile Edit tab switching exposes a local handoff draft while keeping existing Customer patient save APIs unchanged.

Scope:
- Frontend clinic-admin only: `PatientProfileEditPage.vue`.
- No new backend API, no change to core/insurance/emergency/medical-background save request shapes, no PII audit viewer, insurer verification, attachment evidence, permission policy, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/PatientProfileEditPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Patient profile edit tabs use an explicit handler instead of inline state mutation.
- Tab selection keeps existing active tab UI and shows a local profile draft card.
- Existing save APIs for core profile, insurance, emergency contact, and medical background remain unchanged.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for saveActiveSection and recordCancelAction.
Component symbol PatientProfileEditPage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Patient profile versioning, PII audit viewer, insurer verification, evidence attachments, and granular permission policy remain backend/provider scopes.

**FE-CAD-STAFF-ONE-OFF-SCHEDULE-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Staff one-off schedule interactions expose a local handoff draft instead of only a transient status line, while keeping existing weekly schedule API save behavior.

Scope:
- Frontend clinic-admin only: `StaffPage.vue`.
- No new Catalog availability exception API, conflict audit persistence, notification fan-out, backend call for one-off rows, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Switching `Weekly recurring` / `One-off` keeps existing mode state and shows a local schedule draft card.
- One-off row selection keeps selected state and shows selected row/date/time/status in a local draft card.
- Weekly schedule `Save` remains wired to the existing `updateStaffSchedule` path and one-off mode remains disabled for save.
- No backend/provider side effect for one-off availability exceptions.

Verify:
```txt
GitNexus impact LOW for selectScheduleMode, selectOneOffSchedule, and saveSchedule.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Availability exception API, conflict audit, and notification fan-out remain backend/provider scope.

**FE-CAD-TEMPLATE-LIBRARY-FILTER-APPLY-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Template Library filter/tab/apply-mode actions expose local handoff drafts instead of silently changing UI-only state or implying template apply persistence is complete.

Scope:
- Frontend clinic-admin only: `TemplateLibraryPage.vue`.
- Keep existing Template registry load path through `templateLibraryClient`.
- No new Template Service mutation, Website CMS saved-template read-model, apply runtime smoke, rollback/audit, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Specialty, layout style, and color theme filters keep local state and create a local template draft card with backend/API handoff context.
- Template Library tabs use an explicit handler and create a local draft for `Templates`, `Custom`, and `My templates`.
- Apply preview and apply-mode confirmation create local draft context without calling mutation/provider APIs.
- Existing registry loading, empty/error/source messages, and `TemplateApplyModesDialog` behavior remain intact.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for setSpecialty, toggleLayoutStyle, toggleColorTheme, previewApply, and confirmApplyMode.
Component symbol TemplateLibraryPage UNKNOWN in GitNexus, so source review fallback used.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Remaining Template custom/my-template read-model, apply mutation, atomic restore/rollback, audit persistence, and runtime smoke need backend/provider scope plus safe cleanup/revert path.

**FE-CAD-REPORTS-NOTIFICATIONS-FILTER-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Reports tab/range/export and Notifications filter/mark-read actions show local draft cards instead of only status text or silent local state changes.

Scope:
- Frontend clinic-admin only:
  - `ReportsPage.vue` tab/range selection.
  - `NotificationsPage.vue` filter tabs.
- No reporting query/aggregation API, notification read-state persistence API, backend call, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue`
- `frontend/apps/clinic-admin/src/pages/NotificationsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Reports tab/range selection keeps existing local state and shows backend handoff status plus draft context.
- Reports CSV export keeps existing local download behavior and shows export draft context.
- Notifications filter selection keeps existing local state and shows backend handoff status plus draft context.
- Notifications mark-all-read keeps existing local read-state behavior and shows mark-read draft context.
- Existing Reports CSV local export and Notifications mark-all-read local behavior remain intact.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for recordExportAction and recordMarkAllRead; Reports tab/range and Notification filter handlers source review fallback because symbols are not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Reporting query/aggregation/export persistence and notification read-state persistence remain backend/API scopes.

**FE-PUB-SEARCH-FILTER-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Search submit/tab/specialty/clear-filter actions expose a local search draft card instead of only changing client state/status.

Scope:
- Frontend public-web only: `SearchPage.vue`.
- No public search index/ranking/facet API, article search API, backend call, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/SearchPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Search submit updates URL and shows local search handoff status plus draft context.
- Search tab change shows local tab handoff status plus draft context.
- Specialty filter toggle and clear-filter show local facet handoff status plus draft context.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for SearchPage submitSearch, setTab, and toggleSpecialty; clearSearchFilters source review fallback because symbol is not indexed.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Remaining public search index/ranking/facets/article search are backend/CMS API scopes.

**FE-PUB-DOCTOR-PROFILE-TABS-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Doctor Profile tabs become stateful instead of always showing the first tab active.

Scope:
- Frontend public-web only: `DoctorProfilePage.vue` tab active state/status.
- No doctor profile detail-section API, analytics/audit persistence, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorProfilePage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Doctor profile tab buttons update selected/aria-selected state when clicked.
- Tab choice shows local status with backend/API handoff context.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorProfilePage profile and publicDoctorProfileTabs.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Remaining doctor detail analytics/audit/deep section data is backend/API scope.

**FE-PUB-BOOKING-DOCTOR-FILTER-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Booking doctor-step filter pills become stateful and produce local sort behavior/status instead of static buttons.

Scope:
- Frontend public-web only: `BookingPage.vue` doctor-step filter pills.
- No Booking provider ranking API, availability search API, backend call, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/BookingPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `Tat ca`, `Som nhat`, and `Rating cao` buttons expose selected/aria-pressed state.
- `Som nhat` and `Rating cao` sort visible doctor cards locally.
- Filter choice shows a status handoff explaining provider ranking/search remains future backend/API scope.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for BookingPage chooseDoctor and doctorCards.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Remaining Booking provider ranking/search/availability logic is backend/API scope.

**FE-PUB-DIRECTORY-FILTER-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Public Doctors/Services directory filters that were visual-only now record local draft state and show provider/backend handoff context.

Scope:
- Frontend public-web only:
  - `DoctorsPage.vue` non-specialty filters and pager buttons.
  - `ServicesPage.vue` insurance filter chips.
- No doctor directory API filtering, server-side pagination, insurance acceptance matrix API, backend call, Figma change, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/public-web/src/pages/DoctorsPage.vue`
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Doctors non-specialty filter chips have selected state and create a local directory draft card.
- Doctors pagination buttons have local page state and create a local pagination draft card.
- Services insurance chips have selected state and create a local insurance-filter draft card.
- Clear filters resets both specialty and insurance local filters on Services.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for DoctorsPage selectFilter and ServicesPage toggleCategory.
git diff --check PASS with LF/CRLF warnings only.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. Remaining directory deep filter/pagination and insurance acceptance matrix are backend/provider/API scopes.

**FE-PUB-PATIENT-PORTAL-ACTION-DRAFTS-01 — Implemented/no-test per owner override.**

Goal:
- Public patient portal Dashboard/Appointments/Lab Results/Messages status/mobile actions tao local action draft cards thay vi chi ghi status handoff.

Scope:
- Frontend public-web only: patient portal pages.
- Khong them patient portal APIs, PII audit, realtime sync, PDF/download providers, offline cache, backend call, Figma change, hoac browser/API smoke.

Files touched in latest frontend stack:
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/pages/AuthForgotPasswordPage.vue`
- `frontend/apps/public-web/src/pages/AuthVerifyOtpPage.vue`
- `frontend/apps/public-web/src/pages/AuthRegisterPage.vue`
- `frontend/apps/public-web/src/pages/ContactPage.vue`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/RecordsPage.vue`
- `frontend/apps/clinic-admin/src/components/recordsApsoModel.ts`
- `frontend/apps/clinic-admin/src/type-tests/recordsApsoModel.type-test.ts`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Dashboard/mobile refresh tao local patient portal action draft co backend/offline handoff.
- Appointments filter/detail/rating/mobile/pending actions tao local action draft co booking patient-history handoff.
- Lab Results selection/read/PDF/notification/mobile actions tao local action draft co patient-service/provider handoff.
- Messages thread/send/read/attachment/notification/mobile actions tao local action draft co notification-service/realtime/provider handoff.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for patient dashboard/appointment/lab/message handlers; affected processes 0 except Appointment showPendingStatus has direct LOW dependency through handleAppointmentAction.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. FE/BE test/build intentionally skipped per owner no-test override.
- Handoff docs updated in compact form. Runtime notification provider/persistence remains future scope.

**FE-DOMAIN-DNS-COPY-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Domain Settings DNS record copy exposes a local action draft and API-backed domain actions do not leave stale local draft cards behind.

Scope:
- Frontend clinic-admin only: `DomainSettingsPage.vue`.
- No DNS provider mutation, ACME call, edge reload, audit persistence, browser smoke, FE build, or BE test.

Files touched:
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- DNS record `Copy` still writes to Clipboard API when available and now shows a local action draft for success/fallback.
- Add-domain, Verify, Recheck, and SSL actions keep the existing Domain Settings API paths and clear any stale local draft before calling them.
- Existing `registerDomain`, `retryDns`, `refreshSslStatus`, and `requestSsl` client paths remain unchanged.
- No backend/provider side effect beyond existing API-backed domain actions.

Verify:
```txt
GitNexus impact LOW for copyDnsRecord, registerDomain, retryDomain, refreshSsl, requestSsl, openAddDomainForm, and cancelAddDomain.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all MEDIUM due full dirty frontend stack; no HIGH/CRITICAL.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. DNS provider mutation, ACME, edge reload, and audit persistence remain backend/provider scopes.

## Recent No-Test Stack

| Slice | State | Files |
|---|---|---|
| `FE-CAD-SERVICES-DOCTOR-ASSIGNMENT-DRAFT-LOCAL-01` | Implemented/no-test | `ServicesPage.vue` |
| `FE-PUB-SERVICES-PRICING-NAV-DRAFT-LOCAL-01` | Implemented/no-test | `ServicesPage.vue` |
| `FE-PUB-SERVICE-DETAIL-PRICING-NAV-DRAFT-LOCAL-01` | Implemented/no-test | `ServiceDetailPage.vue` |
| `FE-PUB-DOCTORS-NAV-SORT-DRAFT-LOCAL-01` | Implemented/no-test | `DoctorsPage.vue` |
| `FE-PUB-DOCTORS-PROFILE-INTENT-DRAFT-LOCAL-01` | Implemented/no-test | `DoctorsPage.vue` |
| `FE-PUB-SERVICE-DETAIL-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `ServiceDetailPage.vue` |
| `FE-PUB-SERVICES-LIST-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `ServicesPage.vue` |
| `FE-PUB-DOCTORS-BOOKING-INTENT-DRAFT-LOCAL-01` | Implemented/no-test | `DoctorsPage.vue` |
| `FE-PUB-HOME-BOOKING-INTENT-DRAFT-LOCAL-01` | Implemented/no-test | `HomePage.vue` |
| `FE-PUB-BOOKING-FLOW-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `BookingPage.vue` |
| `FE-CAD-DOCTOR-FORM-SERVICE-SCHEDULE-DRAFT-LOCAL-01` | Implemented/no-test | `DoctorFormPage.vue` |
| `FE-WCMS-WEBSITE-SETTINGS-MODULE-DRAFT-LOCAL-01` | Implemented/no-test | `WebsiteSettingsPage.vue` |
| `FE-WCMS-MENU-VISIBILITY-DRAFT-LOCAL-01` | Implemented/no-test | `WebsiteBuilderMenuContentPage.vue` |
| `FE-CAD-APPOINTMENTS-CALENDAR-FILTER-DRAFT-LOCAL-01` | Implemented/no-test | `AppointmentsPage.vue` |
| `FE-CAD-PATIENTS-DIRECTORY-FILTER-DRAFT-LOCAL-01` | Implemented/no-test | `PatientsPage.vue` |
| `FE-PUB-HOME-FAQ-DRAFT-LOCAL-01` | Implemented/no-test | `HomePage.vue` |
| `FE-CAD-SERVICES-EDITOR-DRAFT-LOCAL-01` | Implemented/no-test | `ServicesPage.vue` |
| `FE-CAD-DASHBOARD-QUICK-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `DashboardPage.vue` |
| `FE-PUB-AUTH-LOGIN-OAUTH-DRAFT-LOCAL-01` | Implemented/no-test | `AuthLoginPage.vue` |
| `FE-CAD-PATIENT-PROFILE-TAB-DRAFT-LOCAL-01` | Implemented/no-test | `PatientProfileEditPage.vue` |
| `FE-CAD-STAFF-ONE-OFF-SCHEDULE-DRAFT-LOCAL-01` | Implemented/no-test | `StaffPage.vue` |
| `FE-CAD-TEMPLATE-LIBRARY-FILTER-APPLY-DRAFT-LOCAL-01` | Implemented/no-test | `TemplateLibraryPage.vue` |
| `FE-CAD-REPORTS-NOTIFICATIONS-FILTER-DRAFT-LOCAL-01` | Implemented/no-test | Reports/Notifications pages |
| `FE-PUB-SEARCH-FILTER-DRAFT-LOCAL-01` | Implemented/no-test | Public Search page |
| `FE-PUB-DOCTOR-PROFILE-TABS-LOCAL-01` | Implemented/no-test | Public Doctor Profile page |
| `FE-PUB-BOOKING-DOCTOR-FILTER-LOCAL-01` | Implemented/no-test | Public Booking page |
| `FE-PUB-DIRECTORY-FILTER-DRAFT-LOCAL-01` | Implemented/no-test | Public Doctors/Services pages |
| `FE-PUB-PATIENT-PORTAL-ACTION-DRAFTS-01` | Implemented/no-test | Patient portal pages |
| `FE-PUB-AUTH-LOCAL-DRAFTS-01` | Implemented/no-test | Auth forgot/OTP/register pages |
| `FE-PUB-CONTACT-INQUIRY-DRAFT-LOCAL-01` | Implemented/no-test | `ContactPage.vue` |
| `FE-CAD-BILLING-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `BillingPage.vue` |
| `FE-CAD-SYSTEM-SETTINGS-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `SystemSettingsPage.vue` |
| `FE-CAD-NOTIFICATION-PREFERENCE-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `NotificationPreferencesPage.vue` |
| `FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01` | Implemented/no-test | `PublishHistoryPage.vue` |
| `FE-WCMS-SLIDER-PREVIEW-DRAFT-LOCAL-01` | Implemented/no-test | `SliderEditorPage.vue` |
| `FE-WCMS-BRAND-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `BrandLogoSettingsPage.vue` |
| `FE-BUILDER-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `WebsiteBuilderShellPage.vue` |
| `FE-DOMAIN-STATE-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `DomainSettingsPage.vue` |
| `FE-DOMAIN-SLUG-DRAFT-LOCAL-01` | Implemented/no-test | `DomainSettingsPage.vue` |
| `FE-DOMAIN-DNS-COPY-DRAFT-LOCAL-01` | Implemented/no-test | `DomainSettingsPage.vue` |
| `FE-CAD-RECORDS-ATTACHMENT-PREVIEW-LOCAL-01` | Done/verified before override | Records APSO model/page/type-test |
| `FE-CAD-RECORDS-EPRESCRIBE-LOCAL-01` | Done/verified | Records APSO model/page/type-test |

## Implementation Rules

- Owner override: continue coding without FE/BE test/build unless owner explicitly asks again.
- Still run lightweight guards when useful: GitNexus impact before symbol edits; `git diff --check` before report/cleanup.
- Do not add backend calls/provider side effects for local-draft slices.
- Do not stage/commit/push unless owner asks.
- Do not stage logs, screenshots, generated artifacts, or `temp/runtime-logs/**`.

## Full Team Active Backlog

Lead direction:
- Full Team Budget Mode theo `temp/Full_team_loop_prompt_hospital_management.markdown`: Lead tu dong dong vai Frontend + Backend/Architect + QA + Documentation, khong goi Figma/browser/subagent neu slice khong bat buoc.
- Muc tieu hien tai la lam tiep cac slice hep co the hoan tat ngay, uu tien source/frontend cleanup khong tao side effect backend khi provider/env chua san sang.
- Owner override ngay 2026-05-25: khong chay FE/BE test/build trong cac frontend local-draft cleanup; van chay GitNexus impact/source review va `git diff --check`.

Current execution queue:

| Priority | Candidate | Lane | Scope | Acceptance | Verify gate |
|---|---|---|---|---|---|
| 1 | Public Doctors nav/sort profile-intent cleanup | FE public-web | `DoctorsPage.vue` only | topbar booking/sort/profile clicks create local drafts while routes/data load stay unchanged | GitNexus LOW/source review + `git diff --check`; skip FE/BE build |
| 2 | Public Service/Doctor detail residual link scan | FE public-web | `ServiceDetailPage.vue`, `DoctorProfilePage.vue` if source shows route-only actions | remaining link-only actions record local intent without backend call | GitNexus/source review + `git diff --check`; skip FE/BE build |
| 3 | Clinic Admin residual status-only scan | FE clinic-admin | one page per slice only | remaining transient status actions show local draft cards | GitNexus/source review + `git diff --check`; skip FE/BE build |
| 4 | Backend/provider readiness recheck | BE/DevOps | read-only env/preflight only | identify if SMTP/OIDC/ACME/billing provider env became available; no secret logged | `deploy.local.ps1` load before runtime checks; no source edit unless env ready |
| 5 | API-backed persistence slice | BE/FE | only after env/contracts ready | replace one local draft with real provider/API persistence | full lane verify required unless owner separately overrides backend gate |

Shared acceptance for local-draft cleanup:
- Preserve existing `RouterLink`/route, API client load, and current mock/API fallback behavior.
- Add only local state/UI draft context; no new backend call, provider call, storage write, or tenant/security shortcut.
- Keep one-file runtime source scope where possible; docs update only after verified guard.
- Mark backend/provider analytics, attribution, audit, availability, ranking, and persistence as out of scope.

## Next Decision

Frontend local-draft cleanup is paused:
- Do not create additional FE-only local draft cards by default.
- Owner Admin Billing refund API wiring is source-complete/no-test; next work should apply/seed/runtime-smoke Billing/Notification migration or continue another backend/API persistence slice before more FE wiring.
- FE-only work is allowed only for visual/Figma correction, real UI bug, or owner-explicit UI cleanup.
- If owner asks commit split, keep cleanup/docs separate from any later API-wiring code.

## Blockers / Caveats

- Runtime publish/register/template-apply smoke should wait for safe cleanup/rollback/delete routes.
- Provider/backend future scopes remain: SMTP invite delivery, production auth/OIDC, ACME/DNS, billing provider/webhook/PDF/email, Website CMS diff/rollback/order/autoplay/media/typography, builder draft/version/publish worker/audit.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
