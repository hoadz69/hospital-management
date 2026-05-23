# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-24

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**FE-CAD-BILLING-INVOICE-PDF-DRAFT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Billing `Export PDF` thao tac duoc bang local invoice PDF draft thay vi chi ghi status copy.

Scope:
- Frontend clinic-admin only: Billing model/page/type-test.
- Khong them billing PDF export API, persistence, download provider, backend call, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPaymentInvoicePdfDraft` tao snapshot rieng tu invoice row, giu invoice id/patient/amount/status label.
- PDF draft co stable filename `invoice-{invoiceId}.pdf`.
- Billing `Export PDF` render local draft panel va status noi ro billing PDF export API/download provider van la future scope.
- Existing invoice View, Payments reconciliation local, refund request local, va revenue range local khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildPaymentInvoiceRows/findPaymentInvoiceById; affected processes 0.
RED focused clinic-admin typecheck failed on missing createPaymentInvoicePdfDraft/PaymentInvoicePdfDraft.
GREEN runtime assertion PASS: npx tsx apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Invoice PDF export is local UI state only; runtime/API smoke skipped because no billing PDF export API, persistence, download provider, or backend call is introduced.

**FE-CAD-SYSTEM-DOMAIN-DNS-ROUTE-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Domain & DNS` route trực tiếp sang Domain Settings production surface thay vì giữ handoff panel cục bộ trùng chức năng.

Scope:
- Frontend clinic-admin only: system settings model/type-test.
- Khong them domain API, persistence, DNS/SSL side effect, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `buildSystemSettingsSections()` gan `routePath: "/website/domains"` cho `domain-dns`.
- System Settings sidebar render `Domain & DNS` qua existing `RouterLink`, khong render local handoff panel cho click tu sidebar.
- Domain Settings page/API client hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus refreshed index; impact LOW for buildSystemSettingsSections/getSystemSettingsSectionContent; affected processes 0.
RED runtime assertion failed because Domain & DNS did not route to /website/domains.
GREEN runtime assertion PASS: npx tsx apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Domain & DNS is route metadata wiring only; runtime/API smoke skipped because it reuses the already verified Domain Settings DNS/SSL surface and adds no backend call.

**FE-CAD-SYSTEM-PAYMENT-PROVIDER-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Payment provider` thao tac duoc bang local provider draft thay vi chi render handoff panel.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them payment provider API, credential/webhook secret persistence, refund/reconciliation side effect, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `paymentProviderRows` co local VNPay/MoMo/bank-transfer provider rows.
- `createPaymentProviderDraft` clone array/row.
- `togglePaymentProvider` tra draft moi, toggle dung row id, khong mutate draft cu, va giu nguyen value khi row id khong ton tai.
- System Settings `Payment provider` render local provider rows/toggle va copy noi ro Billing provider API, webhook secret, refund, reconciliation, persistence van la future scope.
- Clinic info, working-hours, holiday-calendar, analytics tracker, integrations, security policy, route/handoff sections hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getSystemSettingsSectionContent/buildSystemSettingsSections; affected processes 0.
RED focused clinic-admin typecheck failed on missing createPaymentProviderDraft/paymentProviderRows/togglePaymentProvider/PaymentProviderRow and payment-provider content kind.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Payment provider is local UI state only; runtime/API smoke skipped because no Billing provider API, credential/webhook secret persistence, refund/reconciliation side effect, or backend call is introduced.

**FE-CAD-SYSTEM-INTEGRATIONS-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Integrations (Zalo / SMS)` thao tac duoc bang local provider draft thay vi chi render handoff panel.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them notification provider API, credential vault persistence, test delivery, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `integrationProviderRows` co local Zalo OA/SMS/email provider rows.
- `createIntegrationProviderDraft` clone array/row.
- `toggleIntegrationProvider` tra draft moi, toggle dung row id, khong mutate draft cu, va giu nguyen value khi row id khong ton tai.
- System Settings `Integrations (Zalo / SMS)` render local provider rows/toggle va copy noi ro notification provider API, credential vault, test delivery, persistence van la future scope.
- Clinic info, working-hours, holiday-calendar, analytics tracker, security policy, route/handoff sections hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getSystemSettingsSectionContent/buildSystemSettingsSections; affected processes 0.
RED focused clinic-admin typecheck failed on missing createIntegrationProviderDraft/integrationProviderRows/toggleIntegrationProvider/IntegrationProviderRow and integrations content kind.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Integrations is local UI state only; runtime/API smoke skipped because no notification provider API, credential vault persistence, test delivery, or backend call is introduced.

**FE-CAD-SYSTEM-SECURITY-2FA-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Security & 2FA` thao tac duoc bang local policy draft thay vi chi render handoff panel.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them Identity/OIDC security API, enrollment, backend token revoke, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `securityPolicyRows` co local 2FA/trusted-device/recovery-code policy rows.
- `createSecurityPolicyDraft` clone array/row.
- `toggleSecurityPolicyItem` tra draft moi, toggle dung row id, khong mutate draft cu, va giu nguyen value khi row id khong ton tai.
- System Settings `Security & 2FA` render local policy rows/toggle va copy noi ro Identity/OIDC security API, enrollment, token revoke, persistence van la future scope.
- Clinic info, working-hours, holiday-calendar, analytics tracker, route/handoff sections hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getSystemSettingsSectionContent/buildSystemSettingsSections; affected processes 0.
RED focused clinic-admin typecheck failed on missing createSecurityPolicyDraft/securityPolicyRows/toggleSecurityPolicyItem/SecurityPolicyRow and security-2fa content kind.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Security & 2FA is local UI state only; runtime/API smoke skipped because no Identity/OIDC security API, enrollment, backend token revoke, persistence, or backend call is introduced.

**FE-CAD-SYSTEM-ANALYTICS-TRACKER-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Analytics tracker` thao tac duoc bang local draft thay vi chi render handoff panel.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them Website CMS analytics API, persistence, backend call, script injection, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `analyticsTrackerFields` co measurement id, consent mode va publish-validation flag.
- `createAnalyticsTrackerDraft` clone array/field.
- `updateAnalyticsTrackerField` update dung field id va khong mutate draft cu.
- `toggleAnalyticsTrackerFlag` toggle boolean flag local va giu nguyen value khi field id khong ton tai.
- System Settings `Analytics tracker` render local inputs/toggle va copy noi ro analytics API/script injection/persistence van la future scope.
- Clinic info, working-hours, holiday-calendar, route/handoff sections hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getSystemSettingsSectionContent/buildSystemSettingsSections; affected processes 0.
RED focused clinic-admin typecheck failed on missing analyticsTrackerFields/createAnalyticsTrackerDraft/updateAnalyticsTrackerField/toggleAnalyticsTrackerFlag/AnalyticsTrackerField and analytics-tracker content kind.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Analytics tracker is local UI state only; runtime/API smoke skipped because no Website CMS analytics API, script injection, persistence, or backend call is introduced.

**FE-CAD-SYSTEM-HOLIDAY-CALENDAR-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Holiday calendar` thao tac duoc bang local draft thay vi chi render handoff panel.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them tenant holiday-calendar API, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `holidayCalendarRows` co fixture date/staffing context va enabled state.
- `createHolidayCalendarDraft` clone array/row.
- `toggleHolidayCalendarRow` tra draft moi, toggle dung row id, khong mutate draft cu, va giu nguyen value khi row id khong ton tai.
- System Settings `Holiday calendar` render local rows, date/staffing context, toggle button, va status noi ro tenant holiday-calendar API van la future scope.
- Clinic info, working-hours, route/handoff sections hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getSystemSettingsSectionContent/buildSystemSettingsSections; affected processes 0.
RED focused clinic-admin typecheck failed on missing holidayCalendarRows/createHolidayCalendarDraft/toggleHolidayCalendarRow/HolidayCalendarRow and holiday-calendar content kind.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Holiday calendar is local UI state only; runtime/API smoke skipped because no tenant settings API, persistence, or backend call is introduced.

**FE-CAD-SYSTEM-CLINIC-INFO-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings `Clinic info` thao tac duoc bang local draft thay vi render readonly fixture.

Scope:
- Frontend clinic-admin only: system settings model/page/type-test.
- Khong them tenant settings API, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createClinicInfoDraft` clone array/field rows tu `clinicInfoFields`.
- `updateClinicInfoField` tra draft moi, update dung field id, khong mutate draft cu, va giu nguyen value khi field id khong ton tai.
- System Settings `Clinic info` render editable local inputs va status noi ro tenant-info persistence van la future API scope.
- Working-hours local draft/toggle va section handoff hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for clinicInfoFields/createWorkingHoursDraft/toggleWorkingHoursRow; SystemSettingsPage source review.
RED focused clinic-admin typecheck failed on missing createClinicInfoDraft/updateClinicInfoField.
GREEN runtime assertion PASS: npx tsx src/type-tests/systemSettingsModel.type-test.ts.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Clinic info is local UI state only; runtime/API smoke skipped because no tenant settings API, persistence, or backend call is introduced.

**FE-PUB-PATIENT-MOBILE-REFRESH-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web patient mobile `Lam moi` thao tac duoc bang local refresh draft/status thay vi chi emit copy pending tinh.

Scope:
- Frontend public-web only: patient mobile nav model, mobile shell, mobile type-test.
- Khong them patient portal API, service worker, cache offline, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientMobileNavModel.ts`
- `frontend/apps/public-web/src/components/PatientMobileShell.vue`
- `frontend/apps/public-web/src/type-tests/patientMobileShell.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientMobileRefreshDraft` tao local draft co `checkedAtUtc` va message hien thi thoi diem check.
- Message refresh van noi ro khong goi API, service worker, cache offline hay ghi du lieu.
- Patient mobile shell `Lam moi` emit message tu draft moi thay vi copy tinh.
- Existing patient mobile tab routes, booking FAB, active tab, va guarded patient routes khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientMobileRefreshStatus/patientMobileTabs; PatientMobileShell unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientMobileRefreshDraft.
GREEN focused public-web typecheck PASS.
Runtime assertion PASS: npx tsx apps/public-web/src/type-tests/patientMobileShell.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Patient mobile refresh is local UI status only; runtime/browser/API smoke skipped because no backend call, service worker, offline cache, or persistent mutation is introduced.

**FE-PUB-BOOKING-MANAGEMENT-DRAFT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public Booking post-submit `Xác nhận chuyển`/`Xác nhận hủy` thao tac duoc bang local management request draft thay vi chi bao hotline handoff.

Scope:
- Frontend public-web only: booking model/page/type-test.
- Khong them booking reschedule/cancel API, persistence, notification delivery, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/publicBookingV3Model.ts`
- `frontend/apps/public-web/src/pages/BookingPage.vue`
- `frontend/apps/public-web/src/type-tests/publicBookingV3Model.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createBookingManagementRequestDraft` tao local draft cho appointment id hien co, action `reschedule`/`cancel`, masked phone, requested slot hoac cancel reason.
- Missing appointment id tra `null` va khong invent management state.
- Booking success screen cho chon local reschedule slot/cancel reason va render management draft panel/status.
- Existing booking create flow, summary, service/doctor selection, va API-backed/mock source behavior khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildBookingSummaryRows/toBookingDoctorCards/toBookingSpecialtyCards; BookingPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createBookingManagementRequestDraft/BookingManagementRequestDraft.
GREEN focused public-web typecheck PASS.
Runtime assertion PASS: npx tsx apps/public-web/src/type-tests/publicBookingV3Model.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Public Booking page/model/type-test scope only.
```

Current stopping point:
- Booking management request draft is local UI state only; runtime/API smoke skipped because no backend call, reschedule/cancel provider, or persistent mutation is introduced.

**FE-PUB-PATIENT-MOBILE-ACCOUNT-ANCHOR-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web patient mobile tabbar `Tai khoan` route toi profile panel da co tren dashboard thay vi con pending.

Scope:
- Frontend public-web only: dashboard profile target export, mobile nav model, mobile shell template, mobile type-test.
- Khong them account API, profile persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/components/patientMobileNavModel.ts`
- `frontend/apps/public-web/src/components/PatientMobileShell.vue`
- `frontend/apps/public-web/src/type-tests/patientMobileShell.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `patientDashboardProfileTarget` export `/patient/dashboard#profile-title` va dashboard profile/nav dung chung target do.
- Mobile tab `Tai khoan` route toi dashboard profile anchor.
- Patient mobile tabbar khong con tab pending; refresh van giu PWA/offline sync pending status.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientMobileTabs/patientDashboardProfile/patientDashboardNavItems.
RED focused public-web typecheck failed on missing patientDashboardProfileTarget and account tab target.
GREEN focused public-web typecheck PASS.
Runtime assertion PASS: npx tsx apps/public-web/src/type-tests/patientMobileShell.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected PatientMobileShell/dashboard/mobile nav/type-test scope only.
```

Current stopping point:
- Patient mobile account anchor is route wiring only; runtime/browser smoke skipped because this is guarded route/anchor wiring and adds no backend call.

**FE-PUB-PATIENT-MESSAGES-COMPOSE-ATTACHMENT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Messages `Dinh kem` thao tac duoc bang local compose-attachment draft cho selected doctor thread thay vi chi bao pending unavailable copy.

Scope:
- Frontend public-web only: patient messages model/page/type-test.
- Khong them upload/download provider, attachment persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientMessagesModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientMessagesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientMessageComposeAttachmentDraft` tao local compose-attachment draft cho thread hien co, giu thread id, doctor name, specialty, accepted types `PDF/JPG/PNG`, max size `10 MB`, va safety note.
- Missing thread tra `null` va khong invent attachment/upload state.
- Patient Messages `Dinh kem` render local compose draft panel va status thay vi pending unavailable copy.
- Existing send local, mark-read local, attachment preview local, notification options local, prescription nav route, va mobile shell active behavior khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createPatientMessageConversationDraft/appendPatientMessageToThread/patientMessageUnavailableStatus; PatientMessagesPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientMessageComposeAttachmentDraft/PatientMessageComposeAttachmentDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientMessagesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Patient Messages model/page/type-test scope only.
```

Current stopping point:
- Patient Messages compose attachment is local UI state only; runtime/API smoke skipped because no backend call, upload/download provider, or persistent mutation is introduced.

**FE-PUB-PATIENT-MESSAGES-NOTIFY-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Messages `Tuy chon thong bao` thao tac duoc bang local notification-options draft cho selected doctor thread thay vi chi bao pending unavailable copy.

Scope:
- Frontend public-web only: patient messages model/page/type-test.
- Khong them notification-service delivery API/provider, realtime, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientMessagesModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientMessagesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientMessageNotificationOptionsDraft` tao local notification-options draft cho thread hien co, giu thread id, doctor name, specialty, safety note, channels `App/Email`, va digest mode `per-message`.
- Missing thread tra `null` va khong invent notification state.
- Patient Messages `Tuy chon thong bao` render local options panel va status thay vi pending unavailable copy.
- Existing send local, mark-read local, attachment preview local, prescription nav route, va mobile shell active behavior khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientMessageSafetyNote/patientMessageUnavailableStatus/createPatientMessageConversationDraft; PatientMessagesPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientMessageNotificationOptionsDraft/PatientMessageNotificationOptionsDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientMessagesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Patient Messages model/page/type-test scope only.
```

Current stopping point:
- Patient Messages notification options are local UI state only; runtime/API smoke skipped because no backend call, notification provider, or persistent mutation is introduced.

**FE-PUB-PATIENT-MESSAGES-ATTACHMENT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Messages attachment link thao tac duoc bang local attachment preview draft thay vi chi bao pending unavailable copy.

Scope:
- Frontend public-web only: patient messages model/page/type-test.
- Khong them attachment download/upload API, audit persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientMessagesModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientMessagesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientMessageAttachmentDraft` tao local attachment draft cho message co attachment, giu thread id, message id, doctor name, file name, va local opened time.
- Message khong co attachment hoac missing thread/message tra `null`.
- Patient Messages attachment link render local preview panel va status thay vi pending unavailable copy.
- Existing send local, mark-read local, prescription nav route, va mobile shell active behavior khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createPatientMessageConversationDraft/appendPatientMessageToThread/markPatientMessageThreadRead; PatientMessagesPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientMessageAttachmentDraft/PatientMessageAttachmentDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientMessagesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Patient Messages model/page/type-test scope only.
```

Current stopping point:
- Patient Messages attachment preview is local UI state only; runtime/API smoke skipped because no backend call, download/upload provider, or persistent audit mutation is introduced.

**FE-PUB-PATIENT-LABS-NOTIFY-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Lab Results thao tac duoc `Bat thong bao` bang local notification draft cho selected result thay vi chi bao pending unavailable copy.

Scope:
- Frontend public-web only: lab results model/page/type-test.
- Khong them notification delivery API/provider, persistence, backend call, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientLabResultsModel.ts`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientLabNotificationDraft` tao local notification draft cho lab result hien co, giu selected result id/name/date, note hien thi, va channels `SMS/App`.
- Missing result tra `null` va khong invent subscription state.
- Patient Lab Results `Bat thong bao` dung local draft cho selected lab va render notification/status summary thay vi pending unavailable copy.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientLabResultsNotificationNote/createPatientLabResultDraft; PatientLabResultsPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientLabNotificationDraft/PatientLabNotificationDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Patient Lab Results model/page/type-test scope only.
```

Current stopping point:
- Patient Lab Results notification subscription is local UI state only; runtime/API smoke skipped because no backend call, delivery provider, or persistent mutation is introduced.

**FE-PUB-PATIENT-LABS-PDF-DRAFT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Lab Results thao tac duoc `Tai PDF` bang local PDF draft summary thay vi chi bao pending unavailable copy.

Scope:
- Frontend public-web only: lab results model/page/type-test.
- Khong them lab PDF API, persistence, backend call, download provider, route guard/auth change, Figma change, hoac browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientLabResultsModel.ts`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientLabResultPdfDraft` tao local PDF draft cho lab result hien co, stable file name, clone visible values, va tra `null` khi khong co result.
- Patient Lab Results `Tai PDF` dung local draft cho selected lab va render file/status summary thay vi pending unavailable copy.
- Mark-read, lab selection, top-nav prescription route, va mobile shell behavior hien co khong doi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createPatientLabResultDraft/markPatientLabResultRead; PatientLabResultsPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientLabResultPdfDraft/PatientLabResultPdfDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected Patient Lab Results model/page/type-test scope only.
```

Current stopping point:
- Patient Lab Results PDF draft is local UI state only; runtime/API smoke skipped because no backend call, download provider, or persistent mutation is introduced.

**FE-PUB-PATIENT-APPOINTMENTS-RATING-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Appointments thao tác được action `Danh gia` bằng local rating draft thay vì chỉ báo pending.

Scope:
- Frontend public-web only: appointments model/page/type-test.
- Không thêm appointment rating API, persistence, backend call, route guard/auth change, Figma change, hoặc browser/API smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientAppointmentsModel.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientAppointmentsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createPatientAppointmentRatingDraft` tạo local draft cho appointment hiện có, default 5 sao, không tạo cho id lạ.
- `recordPatientAppointmentRating` ghi score 1-5, clamp input ngoài range và đánh dấu submitted.
- Action `Danh gia` trong appointment list mở rating panel local; `Dat lai` vẫn route tới `/booking`, `Xem chi tiet` vẫn mở local detail.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for findPatientAppointmentById; PatientAppointmentRow/PatientAppointmentsPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing createPatientAppointmentRatingDraft/recordPatientAppointmentRating/PatientAppointmentRatingDraft.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientAppointmentsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected appointment action/model flow only.
```

Current stopping point:
- Patient Appointments rating is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-PUB-PATIENT-APPOINTMENTS-REBOOK-ROUTE-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Appointments dùng booking flow đã có cho action `Dat lai` thay vì báo pending.

Scope:
- Frontend public-web only: appointments model/page/type-test.
- Không thêm appointment rebook API, persistence, backend call, route guard/auth change, Figma change, hoặc browser smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientAppointmentsModel.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientAppointmentsRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `patientAppointmentRebookTarget` trỏ tới `/booking`.
- Action `Dat lai` trong appointment list dùng `RouterLink` tới target này.
- `Xem chi tiet` vẫn mở local detail; `Danh gia` vẫn báo pending booking-service patient-history contract.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientAppointmentRows/patientAppointmentActionLabels/bookingRoutePath; PatientAppointmentsPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing patientAppointmentRebookTarget.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty worktree; expected appointment action flow only.
```

Current stopping point:
- Patient Appointments rebook route wiring is source/typecheck/build verified; runtime/browser smoke skipped because this is guarded route wiring and adds no backend call.

**FE-PUB-PATIENT-PRESCRIPTION-NAV-ANCHOR-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Appointments, Lab Results, and Messages dùng panel `Don thuoc` đã có trên dashboard thay vì báo pending khi người dùng bấm top-nav `Don thuoc`.

Scope:
- Frontend public-web only: dashboard model/type-test plus three patient portal pages.
- Không thêm prescription API, persistence, backend call, route guard/auth change, Figma change, hoặc browser smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientDashboardRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `patientDashboardPrescriptionTarget` trỏ tới `/patient/dashboard#prescription-title`.
- Top-nav `Don thuoc` trên Patient Appointments, Lab Results, và Messages dùng `RouterLink` tới target này.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientDashboardRoutePath; PatientAppointmentsPage/PatientLabResultsPage/PatientMessagesPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing patientDashboardPrescriptionTarget.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Patient prescription nav anchor wiring is source/typecheck/build verified; runtime/browser smoke skipped because this is guarded route/anchor wiring and adds no backend call.

**FE-PUB-PATIENT-DASHBOARD-HISTORY-ANCHOR-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Dashboard dùng panel `Lich su kham` đã có cho action `Xem tat ca` thay vì báo pending.

Scope:
- Frontend public-web only: dashboard model/page/type-test.
- Không thêm patient history API, pagination, persistence, backend call, route guard/auth change, Figma change, hoặc browser smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `frontend/apps/public-web/src/type-tests/patientDashboardRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `patientDashboardHistoryTarget` trỏ tới `/patient/dashboard#history-title`.
- Dashboard `Xem tat ca` trong panel `Lich su kham` dùng `RouterLink` tới target này.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientDashboardHistoryRows/patientDashboardRoutePath; PatientDashboardPage unindexed so source review fallback used.
RED focused public-web typecheck failed on missing patientDashboardHistoryTarget.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
```

Current stopping point:
- Dashboard history anchor is source/typecheck/build verified; runtime/browser smoke skipped because this is guarded in-page route wiring and adds no backend call.

**FE-PUB-PATIENT-DASHBOARD-ANCHORS-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Dashboard dùng các section đã có cho `Don thuoc` và `Ho so ca nhan` thay vì báo pending khi người dùng bấm nav/quick action/avatar.

Scope:
- Frontend public-web only: dashboard model/page/type-test.
- Không thêm prescription/profile API, persistence, backend call, route guard/auth change, Figma change, hoặc browser smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `frontend/apps/public-web/src/type-tests/patientDashboardRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `Don thuoc` top nav và quick action trỏ tới `/patient/dashboard#prescription-title`.
- `Ho so` top nav và avatar trỏ tới `/patient/dashboard#profile-title`.
- Dashboard nav/quick actions dùng `RouterLink` cho route/anchor targets thay vì status-only buttons.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientDashboardNavItems/patientDashboardQuickActions/patientDashboardProfile; PatientDashboardPage unindexed so source review fallback used.
RED focused public-web typecheck failed on undefined prescription/profile targets and missing profile target.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
```

Current stopping point:
- Dashboard in-page prescription/profile anchors are source/typecheck/build verified; runtime/browser smoke skipped because this is guarded route wiring and adds no backend call.

**FE-PUB-PATIENT-MOBILE-MESSAGES-TAB-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web patient mobile tabbar mở được route Patient Messages thay vì giữ một tab pending không có route.

Scope:
- Frontend public-web only: mobile tab model, Patient Messages shell active state, router path constant split for model runtime tests.
- Không thêm messaging delivery/realtime/read-receipt API, backend call, route guard/auth change, Figma change, hoặc browser smoke.

Files touched:
- `frontend/apps/public-web/src/components/patientMobileNavModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/router/index.ts`
- `frontend/apps/public-web/src/router/paths.ts`
- `frontend/apps/public-web/src/type-tests/patientMobileShell.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Mobile tabbar có tab `Tin nhan` trỏ tới `/patient/messages`.
- Patient Messages page truyền `active-tab="messages"` cho mobile shell.
- Chỉ `Tai khoan` còn pending trong mobile tabbar.
- Model runtime assertion không import Vue page modules qua router index.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientMobileTabs/patient route path constants; PatientMobileShell unindexed so source review fallback used.
RED runtime assertion failed because patientMobileNavModel imported router index, which pulled .vue page modules into tsx.
GREEN runtime assertion PASS: npx tsx apps/public-web/src/type-tests/patientMobileShell.type-test.ts.
Focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
```

Current stopping point:
- Mobile Messages route tab is source/typecheck/build verified; runtime/browser smoke skipped because this is guarded route wiring and adds no backend call.

**FE-CAD-WEBSITE-BUILDER-PREVIEW-VISIBILITY-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Website Builder preview canvas tôn trọng local section visibility draft cho các preview section đang render, thay vì rail ẩn section nhưng preview vẫn hiện nội dung.

Scope:
- Frontend Clinic Admin only: Website Builder shell model/page/type-test.
- Không thêm builder draft API, persistence, backend call, Figma change, hoặc runtime publish/apply smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `getVisibleBuilderSectionIds` trả danh sách section id đang visible, giữ source order.
- Hidden section không nằm trong visible ids và không mutate draft/source.
- Website Builder preview không render Hero/Services khi section tương ứng bị ẩn trong local draft.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for builderSections/toggleBuilderSectionVisibility/getBuilderPreviewServices; WebsiteBuilderShellPage unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing getVisibleBuilderSectionIds.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Website Builder preview visibility is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-SYSTEM-SECTION-CONTEXT-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings sidebar chọn section nào thì render đúng local content/handoff cho section đó, thay vì luôn hiện Clinic info + Working hours.

Scope:
- Frontend Clinic Admin only: System Settings model/page/type-test.
- Không thêm tenant settings API, provider credential, persistence, backend call, Figma change, hoặc runtime smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `getSystemSettingsSectionContent` trả content typed cho `clinic-info`, `working-hours`, và handoff sections.
- `clinic-info` render clinic info form snapshot; `working-hours` render working-hours draft/toggle rows.
- Các section chưa có route/API render handoff panel riêng với `nextScope`, không giữ base panels sai ngữ cảnh.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildSystemSettingsSections/toggleWorkingHoursRow; SystemSettingsPage unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing getSystemSettingsSectionContent/SystemSettingsSectionContent.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- System Settings section context is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-BILLING-PAYMENTS-RECON-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Billing `Payments` tab thao tác được trên local payment reconciliation draft thay vì chỉ là handoff panel tĩnh.

Scope:
- Frontend Clinic Admin only: Billing payments model/page/type-test.
- Không thêm billing payment/refund API, provider, persistence, backend call, Figma change, hoặc runtime smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `buildPaymentReconciliationDraft` clone payment reconciliation fixture rows, không mutate source draft.
- `selectPaymentReconciliationRow` chọn đúng payment row và unknown id không đổi selection.
- `recordPaymentRefundRequest` cập nhật refund-request state chỉ cho selected payment row trong draft local.
- Billing page `Payments` tab render local payment rows, detail note, refund request button, và copy/status nói rõ billing payment/refund API vẫn là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildPaymentInvoiceRows/findPaymentInvoiceById; BillingPage unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing buildPaymentReconciliationDraft/selectPaymentReconciliationRow/recordPaymentRefundRequest/PaymentReconciliationRow.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Billing Payments reconciliation/refund-request state is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-NOTIFICATION-TEST-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Notification Preferences `Test notification` tạo được local probe từ preference draft hiện tại thay vì chỉ báo status-only.

Scope:
- Frontend Clinic Admin only: Notification Preferences model/page/type-test.
- Không thêm notification-service delivery API, provider, realtime, backend call, Figma change, hoặc runtime smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/notificationPreferencesModel.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/notificationPreferencesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createNotificationTestProbe` trả event label, channels, digest mode, quiet-hours state từ draft hiện tại.
- Missing event không invent channel và dùng fallback label ổn định.
- Notification Preferences page render local test probe sau khi bấm `Test notification`.
- Matrix/quiet-hours/digest changes clear probe cũ để tránh stale preview.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createNotificationPreferenceDraft/toggleNotificationChannel; direct callers are NotificationPreferencesPage and notificationPreferencesModel type-test, affected processes 0.
RED focused clinic-admin typecheck failed on missing createNotificationTestProbe.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/notificationPreferencesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Notification Test probe is local UI state only; runtime/API smoke skipped because no backend call or persistent delivery is introduced.

**FE-CAD-STAFF-ONE-OFF-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Staff `One-off` tab thao tác được trên local availability-exception draft thay vì chỉ báo status-only và giữ weekly grid.

Scope:
- Frontend Clinic Admin only: doctor directory model/page/type-test.
- Không thêm staff availability exception API, persistence, backend call, Figma change, hoặc runtime smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/doctorDirectoryModel.ts`
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/doctorDirectoryModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createOneOffScheduleDraft` clone one-off fixture rows, không mutate source fixture.
- `selectOneOffScheduleRow` chọn đúng một row và unknown id không đổi selection.
- Staff page chuyển được sang `One-off`, render local one-off rows, dùng `aria-pressed` cho selected row, và disable weekly `Save` trong one-off mode.
- Copy/status nói rõ availability exception persistence vẫn là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildDoctorScheduleGrid/selectInitialDoctorId; StaffPage source review scoped blast radius to Staff page/model/type-test.
RED focused clinic-admin typecheck failed on missing createOneOffScheduleDraft/oneOffScheduleRows/selectOneOffScheduleRow/OneOffScheduleRow.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/doctorDirectoryModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Staff one-off schedule mode is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-RECORDS-EXPAND-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Records APSO `Expand` thao tác được trên local section draft thay vì chỉ báo status-only.

Scope:
- Frontend Clinic Admin only: Records APSO model/page/type-test.
- Không thêm EMR section detail API, e-prescribe persistence, audit trail backend call, Figma change, hoặc runtime smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/recordsApsoModel.ts`
- `frontend/apps/clinic-admin/src/pages/RecordsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/recordsApsoModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createRecordsApsoDraft` clone APSO section fixtures, không mutate source fixture.
- `expandRecordsApsoSection` trả draft mới, mở đúng section được chọn và thêm local body copy cho collapsed S/O sections.
- Records page dùng local draft cho primary/collapsed APSO grids; `Expand` chuyển section từ collapsed grid lên primary grid.
- e-Prescribe vẫn explicit pending EMR/e-prescribe contract.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildRecordsApsoSections/recordRecordsAction; RecordsPage UNKNOWN/unindexed so source review fallback scoped blast radius to Records page/model/type-test.
RED focused clinic-admin typecheck failed on missing createRecordsApsoDraft/expandRecordsApsoSection.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/recordsApsoModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Records APSO expand is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-WEBSITE-BUILDER-VISIBILITY-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Website Builder section rail visibility icon thao tác được trên local draft state thay vì chỉ đọc fixture tĩnh.

Scope:
- Frontend Clinic Admin only: Website Builder shell model/page/type-test.
- Không thêm builder draft API, workspace preference persistence, backend call, Figma change, hoặc runtime publish/apply smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createBuilderSectionVisibilityDraft` clone section fixture thành local draft, không mutate source fixture.
- `toggleBuilderSectionVisibility` trả draft mới, chỉ đổi `isVisible` của section được chọn và giữ nguyên section khác.
- Website Builder page dùng local draft cho ordered section rail; eye icon trở thành toggle button có `aria-pressed`.
- Status copy nói rõ visibility chỉ là draft local, chưa lưu vào builder API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for builderSections/getMovedBuilderSectionIds/createBuilderShellLayoutState; WebsiteBuilderShellPage UNKNOWN/unindexed so source review fallback scoped blast radius to Website Builder shell page.
RED focused clinic-admin typecheck failed on missing createBuilderSectionVisibilityDraft/toggleBuilderSectionVisibility.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Website Builder section visibility is local rail state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-WEBSITE-BUILDER-COLLAPSE-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Website Builder shell collapse controls dùng layout-state model testable thay vì page-local boolean flips rải trong handler.

Scope:
- Frontend Clinic Admin only: Website Builder shell model/page/type-test.
- Không thêm builder draft API, workspace preference persistence, backend call, Figma change, hoặc runtime publish/apply smoke.

Files touched:
- `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `createBuilderShellLayoutState` tạo state mở mặc định cho section rail và property panel.
- `toggleBuilderShellPanel` trả state mới, chỉ toggle đúng panel được chọn.
- Website Builder page dùng helper model cho `toggleSectionRail` và `togglePropertyPanel`, UI/copy hiện có được giữ.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for WebsiteBuilderShellPage.vue, toggleSectionRail, and builderSections.
RED focused clinic-admin typecheck failed on missing createBuilderShellLayoutState/toggleBuilderShellPanel/BuilderShellLayoutState.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/websiteBuilderShellModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Website Builder collapse state is local shell layout state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-PUB-PATIENT-LABS-MARK-READ-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Lab Results `Danh dau da doc` thao tác được trên lab result draft local thay vì chỉ giữ badge unread tĩnh.

Scope:
- Frontend public-web only: Patient Lab Results model/page/type-test.
- Không thêm patient-service lab result API, PDF persistence, backend call, route guard/auth change, hoặc Figma change.

Files touched:
- `frontend/apps/public-web/src/components/patientLabResultsModel.ts`
- `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Lab result fixture được clone thành local draft, không mutate source fixture.
- `markPatientLabResultRead` clear unread cho selected row và unknown id không đổi unread flags.
- Patient Lab Results page dùng local draft và nút `Danh dau da doc` disable khi selected result đã đọc.
- Copy vẫn nói rõ patient-service lab result persistence/PDF là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientLabResultRows; PatientLabResultsPage UNKNOWN/unindexed so source review fallback scoped blast radius to public-web Patient Lab Results model/page/type-test.
RED focused public-web typecheck failed on missing createPatientLabResultDraft/markPatientLabResultRead/PatientLabResultRow.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientLabResultsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Patient Lab Results mark-read is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-PUB-PATIENT-DASHBOARD-LABS-ROUTE-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Dashboard lab result chips điều hướng tới Patient Lab Results route đã có thay vì chỉ báo pending.

Scope:
- Frontend public-web only: Patient Dashboard model/page/type-test.
- Không thêm lab-result API, detail persistence, backend call, hoặc thay đổi route guard/auth.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `frontend/apps/public-web/src/type-tests/patientDashboardRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Mỗi `patientDashboardLabResults` row có `target` trỏ tới `/patient/lab-results`.
- Dashboard lab result chip render `RouterLink` tới target thay vì gọi pending status.
- Existing pending copy cho prescription/profile không đổi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientDashboardLabResults; PatientDashboardPage UNKNOWN/unindexed so source review fallback scoped blast radius to dashboard model/page/type-test.
RED focused public-web typecheck failed on missing lab target.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Dashboard lab route is source/typecheck/build verified; browser smoke skipped because this is guarded route wiring and adds no backend call.

**FE-PUB-PATIENT-DASHBOARD-MESSAGE-ROUTE-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Dashboard message card `Mo` điều hướng tới Patient Messages route đã có thay vì chỉ báo pending.

Scope:
- Frontend public-web only: Patient Dashboard model/page/type-test.
- Không thêm messaging API, backend call, hoặc thay đổi route guard/auth.

Files touched:
- `frontend/apps/public-web/src/components/patientDashboardModel.ts`
- `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- `frontend/apps/public-web/src/type-tests/patientDashboardRoute.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `patientDashboardSections.message.target` trỏ tới `/patient/messages`.
- Dashboard message card `Mo` render `RouterLink` tới target thay vì gọi pending status.
- Existing pending copy cho prescription/profile/lab detail không đổi.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientDashboardSections/patientDashboardQuickActions; PatientDashboardPage UNKNOWN/unindexed so source review fallback scoped blast radius to dashboard model/page/type-test.
RED focused public-web typecheck failed on missing patientDashboardSections.message.target.
GREEN focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Dashboard message route is source/typecheck/build verified; browser smoke skipped because this is guarded route wiring and adds no backend call.

**FE-PUB-PATIENT-APPOINTMENTS-DETAIL-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Appointments `Xem chi tiet` thao tác được trên appointment snapshot local thay vì chỉ báo pending.

Scope:
- Frontend public-web only: Patient Appointments model/page/type-test.
- Không thêm booking-service patient-history API, rebook/rate persistence, detail pagination, hoặc backend call.

Files touched:
- `frontend/apps/public-web/src/components/patientAppointmentsModel.ts`
- `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- `frontend/apps/public-web/src/type-tests/patientAppointmentsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Helper tìm appointment theo id trả clone của row local hoặc `null` khi không có.
- Click `Xem chi tiet` chọn appointment và render detail panel local trên Patient Appointments page.
- `Dat lai`/`Danh gia` vẫn explicit pending booking-service patient-history contract.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientAppointmentRows; findPatientAppointmentById/PatientAppointmentsPage UNKNOWN/unindexed so source review fallback scoped blast radius to public-web Patient Appointments model/page/type-test.
RED focused public-web typecheck/runtime assertion failed on missing findPatientAppointmentById/PatientAppointmentRow.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientAppointmentsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Patient Appointments detail is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-PUB-PATIENT-MESSAGES-MARK-READ-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Messages `Danh dau da doc` thao tác được trong local conversation state thay vì chỉ báo pending read-receipt backend.

Scope:
- Frontend public-web only: Patient Messages model/page/type-test.
- Không thêm notification-service API, realtime delivery, read receipt persistence, hoặc backend call.

Files touched:
- `frontend/apps/public-web/src/components/patientMessagesModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientMessagesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Helper mark-read clear unread count cho selected thread và không mutate draft gốc.
- Unknown thread id không đổi giá trị các row hiện tại.
- Patient Messages page dùng helper cho `Danh dau da doc`.
- Nút mark-read disabled khi selected thread đã có unread count `0`.
- Copy vẫn nói rõ read-receipt persistence là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for patientMessageConversations; markPatientMessageThreadRead/PatientMessagesPage UNKNOWN/unindexed so source review fallback scoped blast radius to public-web Patient Messages model/page/type-test.
RED focused public-web typecheck/runtime assertion failed on missing markPatientMessageThreadRead.
GREEN focused public-web typecheck PASS.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientMessagesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Patient Messages mark-read is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-PUB-PATIENT-MESSAGES-LOCAL-SEND-01 — Done/Verified source/typecheck/build.**

Goal:
- Public-web Patient Messages `Gui` thao tác được trong local conversation state thay vì chỉ báo pending notification-service.

Scope:
- Frontend public-web only: Patient Messages model/page/type-tests.
- Không thêm notification-service API, realtime delivery, file attachment persistence, read receipt persistence, hoặc backend call.

Files touched:
- `frontend/apps/public-web/src/components/patientMessagesModel.ts`
- `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- `frontend/apps/public-web/src/type-tests/patientMessagesRoute.type-test.ts`
- `frontend/apps/public-web/src/type-tests/patientMessagesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Conversation fixture được clone thành local draft, không mutate source fixture.
- Submit message trim body, append message `sender=patient` vào selected thread, update preview/timestamp/unread count local.
- Blank message giữ current draft và báo nhập nội dung.
- Copy vẫn nói rõ notification-service/realtime delivery là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact UNKNOWN for createPatientMessageConversationDraft/appendPatientMessageToThread; source review fallback scoped blast radius to public-web Patient Messages model/page/type-tests.
RED focused public-web typecheck failed on route type-test runtime assertions comparing non-overlapping array types.
RED runtime `npx tsx apps/public-web/src/type-tests/patientMessagesRoute.type-test.ts` failed because router imports `.vue`.
GREEN moved runtime assertions to model-only type-test.
Runtime model assertion PASS: npx tsx apps/public-web/src/type-tests/patientMessagesModel.type-test.ts.
Focused public-web typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due broad dirty frontend/docs worktree.
```

Current stopping point:
- Patient Messages send is local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-BILLING-INVOICE-VIEW-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Billing `View` thao tác được trên snapshot invoice local thay vì chỉ ghi status-only.

Scope:
- Frontend Clinic Admin only: payment invoice model, Billing page, type-test.
- Không thêm Billing detail API, PDF export API, payment provider, hay persistence.

Files touched:
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Helper tìm invoice theo id trả clone của row local hoặc `null` khi không có.
- Click `View` chọn invoice và render detail panel local trên Billing page.
- `Export PDF` vẫn explicit UI-only pending billing PDF export API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildPaymentInvoiceRows; PaymentInvoiceRow/BillingPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing findPaymentInvoiceById.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Invoice View is local snapshot detail only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-BILLING-RANGE-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Billing revenue range tabs đổi dữ liệu chart local thật thay vì chỉ đổi status copy.

Scope:
- Frontend Clinic Admin only: payment invoice/revenue model, Billing page, type-test.
- Không thêm Billing analytics API, không gọi backend, không đổi invoice/payment provider behavior.

Files touched:
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `7d/30d/90d/12m` trả bộ chart bars local khác nhau và clone fixture rows.
- Billing page chart dùng bars computed từ selected range.
- Status copy nói rõ chart local đã đổi, real billing analytics API filter còn là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for revenueChartBars and paymentChartRanges; BillingPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing buildRevenueChartBarsForRange.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/paymentInvoicesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Billing revenue range changes are local chart state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-TPL-APPLY-SUPPORTED-MODES-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Template Library apply dialog chỉ cho chọn mode mà template registry khai báo hỗ trợ.

Scope:
- Frontend Clinic Admin only: template apply dialog model/dialog/page/type-test.
- Không gọi template apply mutation, không đổi backend, không runtime apply smoke vì chưa có cleanup/revert path an toàn.

Files touched:
- `frontend/apps/clinic-admin/src/components/templateApplyModesDialogModel.ts`
- `frontend/apps/clinic-admin/src/components/TemplateApplyModesDialog.vue`
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/templateApplyModesDialogModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Registry `style-only` map sang dialog mode `style`; `content-only` map sang `content`.
- Dialog chỉ render các apply mode nằm trong `supportedModes` của template đang apply.
- Default selected mode dùng mode được hỗ trợ đầu tiên; unknown/empty `supportedModes` fallback về safe `style`.
- Status/apply vẫn chỉ là handoff local, không gọi template apply API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for templateApplyModes and createTemplateLibraryClient; TemplateApplyModesDialog/TemplateLibraryPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing getSupportedTemplateApplyModes/getDefaultSupportedTemplateApplyMode.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/templateApplyModesDialogModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Apply mode dialog respects template supported modes in local UI only; template apply mutation/runtime smoke remains deferred until safe active-template cleanup/revert path exists.

**FE-CAD-SYSTEM-WORKING-HOURS-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin System Settings working-hours thao tác được trên UI state hiện tại thay vì chỉ báo UI-only.

Scope:
- Frontend Clinic Admin only: system settings model/page/type-test.
- Không thêm tenant working-hours API, không persist backend, không đổi route/layout lớn.

Files touched:
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Working-hours fixture được clone thành local draft, không mutate source fixture.
- Toggle từng row bật/tắt enabled state trong draft hiện tại.
- Unknown row id không làm đổi draft.
- Status copy nói rõ UI state đã đổi, persistence còn chờ tenant working-hours API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for workingHoursRows and buildSystemSettingsSections; SystemSettingsPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing createWorkingHoursDraft/toggleWorkingHoursRow.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/systemSettingsModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Working-hours changes are local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-NOTIFICATION-PREFERENCES-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Notification Preferences thao tác được trên UI state hiện tại thay vì chỉ báo UI-only.

Scope:
- Frontend Clinic Admin only: notification preferences model/page/type-tests.
- Không thêm notification-service API, không persist backend, không đổi route/layout lớn.

Files touched:
- `frontend/apps/clinic-admin/src/components/notificationPreferencesModel.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/notificationPreferencesRoute.type-test.ts`
- `frontend/apps/clinic-admin/src/type-tests/notificationPreferencesModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Channel matrix toggle bật/tắt channel trong local draft và không mutate fixture.
- Quiet hours toggle flip enabled state hiện tại.
- Digest mode chọn active option mới.
- Status copy nói rõ UI state đã đổi, persistence còn chờ notification-service preference API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for isChannelEnabled and notificationPreferenceRows; NotificationPreferencesPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing createNotificationPreferenceDraft/toggle/select helpers.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/notificationPreferencesModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Notification preference changes are local UI state only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-CAD-NOTIFICATIONS-MARK-READ-LOCAL-01 — Done/Verified source/typecheck/build.**

Goal:
- Clinic Admin Notifications `Mark all read` cập nhật inbox state hiện tại thay vì chỉ báo UI-only.

Scope:
- Frontend Clinic Admin only: notifications inbox model/type-test and Notifications page.
- Không thêm notification-service API, không đổi routing/layout lớn, không persist backend.

Files touched:
- `frontend/apps/clinic-admin/src/components/notificationsInboxModel.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/notificationsInboxModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Unread count/filter labels được tính từ current inbox items, không còn hardcoded `12`.
- `Mark all read` clear unread state cho current inbox rows mà không mutate source fixture.
- Khi unread count về 0, button disabled và unread filter hiển thị empty state rõ.
- Status copy nói rõ local inbox state đã cập nhật, persistence còn chờ notification-service mark-read API.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for filterNotificationItems and buildNotificationFilterCounts; NotificationsPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing markNotificationItemsRead.
GREEN focused clinic-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/clinic-admin/src/type-tests/notificationsInboxModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Mark-all-read is local inbox behavior only; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-OA-TENANT-LIST-CSV-EXPORT-01 — Done/Verified source/typecheck/build.**

Goal:
- Owner Admin tenant list `Xuất file` tải CSV client-side từ các tenant đang hiển thị sau filter, thay vì disabled placeholder.

Scope:
- Frontend Owner Admin only: tenant export model/type-test, tenant filter bar action, clinics page download/status.
- Không thêm backend export API, không đổi tenant API client, không gọi provider, không đổi layout lớn.

Files touched:
- `frontend/apps/owner-admin/src/components/tenantListExportModel.ts`
- `frontend/apps/owner-admin/src/components/TenantFilterBar.vue`
- `frontend/apps/owner-admin/src/pages/ClinicsPage.vue`
- `frontend/apps/owner-admin/src/type-tests/tenantListExportModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `Xuất file` enabled khi tenant list filtered có row và không loading.
- CSV dùng rows đang hiển thị, có header ổn định và escape đúng comma/quote/newline.
- Filename ổn định dạng `owner-tenants-YYYY-MM-DD.csv`.
- UI báo số tenant đã export; empty filtered state không tạo file.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact UNKNOWN for TenantFilterBar/ClinicsPage/TenantSummary because FE Vue/type symbols are unindexed; source review fallback found blast radius limited to Owner Admin tenant list/filter.
RED focused owner-admin typecheck failed on missing tenantListExportModel.
GREEN focused owner-admin typecheck PASS.
Runtime model assertion PASS: npx tsx apps/owner-admin/src/type-tests/tenantListExportModel.type-test.ts.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Export is local CSV from already loaded tenant state; runtime/API smoke skipped because no backend call or persistent mutation is introduced.

**FE-OA-PLAN-BULK-TARGET-GUARD-01 — Done/Verified source/typecheck/build.**

Goal:
- Ngăn Owner Admin Plan & Module Catalog gửi bulk-change sai khi nhiều tenant được chọn nhưng mỗi dòng đang có `targetPlan` khác nhau.
- Sau accepted bulk-change, reload plan/assignment data để bảng phản ánh Tenant Service persistence/read-model mới nhất.
- Tránh gửi no-op tenant rows đã ở đúng target plan để không tạo audit/version update thừa, và không để no-op rows làm mixed-target guard fail.

Root cause:
- UI cho phép chỉnh `targetPlan` theo từng dòng assignment, nhưng backend contract `POST /api/owner/tenant-plan-assignments/bulk-change` chỉ nhận một `targetPlan` cho toàn bộ request. Code cũ lấy `targetPlan` của dòng được chọn đầu tiên và áp cho mọi tenant đã tick.
- Sau response accepted, UI chỉ hiện message mà chưa reload assignment từ API, nên bảng có thể giữ snapshot cũ sau khi persistence đã đổi.
- Request cũ gửi toàn bộ selected tenant ids, kể cả tenant có `currentPlan === targetPlan`, trong khi backend persistence vẫn có thể ghi audit/version update cho no-op row. Sau khi thêm no-op filtering, target-plan guard vẫn xét cả no-op row nên có thể block sai trường hợp một changed row hợp lệ đi kèm một no-op row khác plan.

Scope:
- Frontend Owner Admin only: Plan Module Catalog page/model/type-test.
- Không đổi backend contract, không thêm persistence/API mới, không chạy runtime mutation smoke.

Files touched:
- `frontend/apps/owner-admin/src/components/planModuleCatalogModel.ts`
- `frontend/apps/owner-admin/src/pages/PlanModuleCatalogPage.vue`
- `frontend/apps/owner-admin/src/type-tests/planModuleCatalogModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Khi chưa chọn tenant, Apply disabled và status báo chưa chọn tenant.
- Khi các tenant được chọn có nhiều target plan khác nhau, Apply disabled và status báo cần chọn cùng một gói đích.
- Khi các tenant được chọn có cùng target plan, request bulk-change chỉ được build với đúng `selectedTenantIds`, một `targetPlan`, `effectiveAt=next_renewal`, và audit reason.
- Request chỉ gồm selected tenant ids có `currentPlan !== targetPlan`; nếu không có changed row thì Apply disabled.
- Mixed target-plan guard chỉ xét changed rows; selected no-op rows không block một changed target plan hợp lệ.
- Nút Apply hiển thị số changed rows thay vì số selected rows.
- Sau response `changedCount > 0` và status khác `noop`, page reload lại plan/assignment data.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus index refreshed; impact LOW for bulkChangePlan, loadPlanCatalog, and createPlanCatalogClient.
RED focused owner-admin typecheck failed on missing planModuleCatalogModel.
Follow-up RED focused owner-admin typecheck failed on missing shouldReloadPlanAssignmentsAfterBulkChange.
Follow-up RED focused owner-admin typecheck failed on missing getChangedSelectedTenantIds.
Runtime RED `npx tsx apps/owner-admin/src/type-tests/planModuleCatalogModel.type-test.ts` failed on no-op selected row blocking a valid changed target plan.
GREEN focused owner-admin typecheck PASS.
Runtime model assertion PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Source/typecheck/build complete. Runtime smoke skipped because this is a client-side guard/reload over an already verified Owner Plan API contract and avoids a persistent bulk-change mutation.

**FE-WCMS-BRAND-CONFLICT-REFRESH-01 — Done/Verified source/typecheck/build.**

Goal:
- Brand & Logo conflict banner `Refresh` tải lại Website CMS settings thật thay vì chỉ ghi audit local.

Scope:
- Frontend Clinic Admin only: Brand Logo settings model, Brand & Logo page, type-test.
- Dùng `websiteSettingsClient.loadWebsiteSettings()`/`loadSettings()` hiện có.
- Không đổi `Override`, không thêm backend/API mới, không đổi publish/logo upload/colors/media URL.

Files touched:
- `frontend/apps/clinic-admin/src/components/brandLogoSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/brandLogoSettingsModel.type-test.ts`
- `docs/current-task.frontend.md`
- `docs/current-task.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- Model expose helper tạo status message khi refresh conflict thành công từ Website CMS settings.
- Click `Refresh` gọi reload settings thật, cập nhật các draft hiện có qua `loadSettings`, và báo status rõ.
- Click `Override` vẫn audit local vì chưa có override/version API an toàn.
- Full frontend typecheck/build PASS.

Verify:
```txt
RED focused clinic-admin typecheck failed on missing createBrandRefreshStatusMessage.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW.
```

Current stopping point:
- Conflict Refresh reloads Website CMS settings through the existing settings client.
- Override remains local audit until safe override/version API exists.

**FE-WCMS-FAVICON-OG-SAVE-01 — Done/Verified source/local/typecheck/build.**

Goal:
- Brand & Logo luu `faviconUrl` va `ogImageUrl` vao Website CMS settings thay vi chi ghi UI-only action.

Scope:
- Clinic Admin Brand & Logo page/model/type-test.
- Website CMS shared contract + Mongo settings document mapping for `seoMeta.ogImageUrl`, because source review proved frontend-only OG image save would be dropped by backend.
- Dung `websiteSettingsClient.saveWebsiteSettings()` hien co; khong upload binary moi, khong doi publish/logo upload/brand colors.

Files touched:
- `backend/shared/contracts/WebsiteCms/WebsiteCmsContracts.cs`
- `backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/components/brandLogoSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/brandLogoSettingsModel.type-test.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteSettingsPage.vue`
- `frontend/apps/public-web/src/services/publicWebsiteMock.ts`

Acceptance criteria:
- Model expose helper build payload giu nguyen `themeKey/logoUrl/brandColors/contact/social/seo/domain` va chi cap nhat `faviconUrl` + `seoMeta.ogImageUrl`.
- UI hien input cho favicon URL va OG image URL tren Brand & Logo, prefill tu Website CMS settings.
- Save disabled khi chua co thay doi; khi save thanh cong cap nhat local snapshot/saved values va bao status ro.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for WebsiteSeoMeta/createWebsiteCmsClient, UNKNOWN for Brand Logo Vue/model symbols so source review fallback used.
RED focused Website CMS test failed on missing WebsiteSeoMeta OgImageUrl.
RED focused clinic-admin typecheck failed on missing createBrandMediaSettingsPayload and ogImageUrl shared type.
GREEN focused Website CMS test PASS 1/1.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
docker compose dev config PASS.
Backend restore/build/test PASS 484/484, build 0 warnings/errors.
Frontend typecheck PASS.
Frontend build PASS.
GitNexus detect HIGH expected shared Website CMS contract/Mongo + frontend settings flow plus pre-existing AGENTS/CLAUDE metadata dirty.
```

Out of scope:
- Khong them favicon upload multipart, dark logo upload, image validation provider, publish/rollback/diff, preview refresh, typography, Figma, backend endpoint moi, runtime smoke.

Current stopping point:
- Brand & Logo now persists favicon URL and OG image URL through the existing Website CMS settings path.
- Runtime/API smoke skipped because this reuses existing Website CMS settings update and adds no provider/runtime side effect.

**FE-WCMS-BRAND-COLORS-SAVE-01 — Done/Verified source/typecheck/build.**

Goal:
- Brand & Logo `Brand colors` lưu màu đã chọn vào Website CMS settings thay vì chỉ báo UI-only.

Scope:
- Frontend Clinic Admin only: Brand Logo settings model, Brand & Logo page, type-test.
- Dùng `websiteSettingsClient.saveWebsiteSettings()` hiện có; không thêm backend/API mới, không đổi logo upload/publish, không đổi layout lớn.

Files touched:
- `frontend/apps/clinic-admin/src/components/brandLogoSettingsModel.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/brandLogoSettingsModel.type-test.ts`

Acceptance criteria:
- Model expose helper build payload giữ nguyên `themeKey/logo/favicon/contact/social/seo/domain` và chỉ cập nhật `brandColors`.
- UI có color inputs cho Primary/Secondary/Accent và `Save colors` disabled khi chưa đổi.
- Save gọi Website CMS settings client, cập nhật local snapshot/saved colors, và báo success/error rõ.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact UNKNOWN for BrandLogoSettingsPage (unindexed, source review fallback) and LOW for createClinicWebsiteSettingsClient.
RED focused clinic-admin typecheck failed on missing brandLogoSettingsModel.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW expected Brand & Logo/settings scope plus existing dirty docs/reports/dashboard/router scope.
Runtime/API smoke skipped because this reuses the existing Website CMS settings update path already verified by prior Brand & Logo settings/logo slices.
```

Current stopping point:
- Brand colors are now persisted through the Website CMS settings client.
- Dark logo/favicon/OG image, typography, preview refresh, and conflict refresh/override remain future UI/API slices.

**FE-WCMS-PUBLISH-HISTORY-CSV-EXPORT-01 — Done/Verified source/typecheck/build.**

Goal:
- Publish History `Export log` tạo file CSV client-side từ publish history rows hiện đang load.

Scope:
- Frontend Clinic Admin only: Website builder content model, Publish History page, type-test.
- Không thêm export API client, không gọi backend mới, không đổi diff/rollback, không đổi layout.

Files touched:
- `frontend/apps/clinic-admin/src/components/websiteBuilderContentModel.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteBuilderContentModel.type-test.ts`

Acceptance criteria:
- Model expose helper tạo CSV content và filename ổn định theo `api/mock` source.
- `Export log` tạo download từ `historyRows` hiện tại, gồm API-backed hoặc mock fallback rows đang hiển thị.
- UI status nói rõ export là CSV local từ history đã load; diff/rollback API vẫn là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for getBuilderPublishHistoryActionMessage/builderPublishHistoryRows/selectHistoryAction.
RED focused clinic-admin typecheck failed on missing buildBuilderPublishHistoryCsv and buildBuilderPublishHistoryExportFileName.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW expected publish history export scope plus existing dirty docs/reports/dashboard/router scope.
Runtime/API smoke skipped because this is client-side CSV generation from already loaded Website CMS history rows and does not call backend.
```

Current stopping point:
- Publish History export no longer leaves the user at a handoff-only status for the currently loaded history rows.
- Diff/rollback and audit/export API remain future backend/API slices.

**FE-CAD-REPORTS-CSV-EXPORT-01 — Done/Verified source/typecheck/build.**

Goal:
- Reports `Export CSV` tạo file CSV client-side từ KPI snapshot hiện tại thay vì chỉ báo UI-only.

Scope:
- Frontend Clinic Admin only: Reports analytics model, Reports page, type-test.
- Không thêm reporting API client, không gọi backend, không đổi chart/data source, không đổi layout.

Files touched:
- `frontend/apps/clinic-admin/src/components/reportsAnalyticsModel.ts`
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/reportsAnalyticsModel.type-test.ts`

Acceptance criteria:
- Model expose helper tạo CSV content và filename ổn định theo tab/range.
- `Export CSV` tạo download từ metrics hiện tại.
- UI status nói rõ đây là snapshot local; reporting export API vẫn là backend slice sau.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for buildReportsAnalyticsMetrics/reportsAnalyticsTabs; ReportsPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing buildReportsAnalyticsCsv and buildReportsAnalyticsExportFileName.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW expected reports/dashboard/router/docs scope.
Runtime/API smoke skipped because this is client-side CSV generation from current KPI snapshot and does not call backend.
```

Current stopping point:
- Reports export no longer leaves the user at a UI-only status for the current snapshot.
- Real reporting API/export remains a future backend/API slice.

**FE-CAD-DASHBOARD-QUICK-ACTIONS-01 — Done/Verified source/typecheck/build + browser route smoke.**

Goal:
- Dashboard quick actions điều hướng tới các route production đã tồn tại thay vì chỉ ghi status `UI-only`.

Scope:
- Frontend Clinic Admin only: Dashboard model, Dashboard page, type-test.
- Không đổi KPI/timeline/mock data, không gọi API mới, không đổi layout, không đổi backend.

Files touched:
- `frontend/apps/clinic-admin/src/components/dashboardOverviewModel.ts`
- `frontend/apps/clinic-admin/src/pages/DashboardPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/dashboardOverviewModel.type-test.ts`

Acceptance criteria:
- Dashboard quick actions có route target rõ ràng.
- Click `+ Lich hen moi` mở `/appointments`.
- Click `Templates` mở `/website/templates`.
- Không còn status nói Dashboard chưa điều hướng.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for dashboardQuickActions; DashboardPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing getDashboardQuickActionRoute and DashboardQuickAction.to.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect LOW expected dashboard model/router/docs scope.
Browser route smoke PASS on temporary Clinic Admin Vite 5191: + Lich hen moi -> /appointments, Templates -> /website/templates; console only favicon 404; Vite stopped.
```

Current stopping point:
- Dashboard quick actions now use existing SPA routes. No API/backend side effect was introduced.
- Next actionable work remains a later provider/worker slice, auth/OIDC decision, billing provider slice, or another narrow Clinic Admin/public-web API/UI slice with a clear plan.

**FE-CAD-DOC-ROUTE-METADATA-01 — Done/Verified source/typecheck/build.**

Goal:
- Đồng bộ route metadata của Doctor create/edit với implementation hiện tại: form đã gọi Catalog staff create/update và staff schedule/service assignment APIs.

Scope:
- Frontend Clinic Admin route metadata only.
- Không đổi API client, model, form submit logic, backend, mock data hoặc UI layout.

Files touched:
- `frontend/apps/clinic-admin/src/router/index.ts`

Acceptance criteria:
- `/staff/new` subtitle không còn báo UI-local/đợi staff create API.
- `/staff/:staffId/edit` subtitle không còn báo chưa gọi mutation.
- Full frontend typecheck/build PASS.

Verify:
```txt
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
```

Current stopping point:
- Doctor create/edit route copy now matches the already verified Catalog staff create/update + schedule/service-save behavior.
- Next actionable work remains a later provider/worker slice, auth/OIDC decision, billing provider slice, or another narrow Clinic Admin/public-web API/UI slice with a clear plan.

**FE-CAD-DOC-SERVICE-SELECT-01 — Done/Verified source/typecheck/build + browser mock UI smoke.**

Goal:
- Doctor create/edit form dùng danh sách services từ Catalog để chọn dịch vụ cho bác sĩ, thay cho nhập thủ công `Assigned service ids`.

Scope:
- Frontend Clinic Admin only: `doctorFormModel`, `DoctorFormPage`, existing doctor form type-test.
- Dùng `clinicOperationsClient.listServices()` cùng `listStaff()` trong load context.
- Không đổi backend, không đổi create/update staff contract, không thêm mock fallback mới.

Likely files:
- `frontend/apps/clinic-admin/src/components/doctorFormModel.ts`
- `frontend/apps/clinic-admin/src/pages/DoctorFormPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/doctorFormRoute.type-test.ts`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- Doctor form có checkbox/list services từ Catalog cho create/edit.
- Existing assigned services của doctor được preselect khi edit.
- Save vẫn gửi `UpdateStaffScheduleRequest.assignedServices` đúng service ids đã chọn.
- Nếu service list rỗng thì UI báo rõ và vẫn không hardcode service id.
- Focused clinic-admin typecheck, full frontend typecheck/build PASS.

Verify:
```txt
GitNexus index refreshed. Impact LOW for createDoctorFormDraft, createDoctorStaffScheduleRequest, and createClinicOperationsClient; DoctorFormPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing buildDoctorServiceOptions and assignedServiceIds.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
Browser mock UI smoke PASS on temporary Clinic Admin Vite http://127.0.0.1:5189/staff/staff-001/edit: service checkbox list rendered 2 options, 1 assigned service preselected, old Assigned service ids input absent, toggled second service and Save showed assigned-services schedule success; console only favicon 404; Vite stopped.
```

Current stopping point:
- Doctor create/edit service assignment is source/build/browser-smoke verified.
- Real runtime API smoke skipped because this reuses the same Catalog staff schedule mutation path already verified by `FE-CAD-STAFF-SCHEDULE-UI-01`; runtime tenant currently had `staffCount=0` on probe, so a new real UI smoke would require seed+DB cleanup.

**FE-CAD-SVC-DOCTOR-ASSIGN-01 — Done/Verified source/typecheck/build + browser mock UI smoke.**

Goal:
- Services page cho phép gán/bỏ gán bác sĩ active cho dịch vụ đang chọn bằng contract staff schedule đã có, thay cho chip `+ Them` UI-only.

Scope:
- Frontend Clinic Admin only: Services pricing model, `/services` page, type-test.
- Dùng `clinicOperationsClient.updateStaffSchedule(staffId, { schedule, assignedServices })`.
- Không đổi backend, không đổi service create/update contract, không redesign layout, không thêm mock fallback mới.

Files touched:
- `frontend/apps/clinic-admin/src/components/servicesPricingEditorModel.ts`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/servicesPricingEditorModel.type-test.ts`

Implementation rules:
- Chỉ hiển thị bác sĩ `role=doctor` và `status=active`.
- Khi gán/bỏ gán, giữ nguyên `member.schedule`, chỉ thêm/xóa selected `serviceId` trong `assignedServices`.
- Chỉ gọi mutation cho bác sĩ có thay đổi; cập nhật local `staff` từ response trả về.
- Dịch vụ mới chưa có id phải được lưu trước khi gán bác sĩ.

Acceptance criteria:
- `/services` hiển thị checkbox assignment theo dịch vụ đang chọn.
- `Luu phan cong` disabled khi chưa có thay đổi, gọi `updateStaffSchedule` khi có thay đổi.
- UI báo success/error và cập nhật số/tên bác sĩ đã gán sau khi lưu.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus index refreshed. Impact LOW for getAssignedDoctorNames and createClinicOperationsClient; ServicesPage UNKNOWN/unindexed so source review fallback used.
RED focused clinic-admin typecheck failed on missing services pricing assignment helpers.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM expected Services page/model/type-test scope plus pre-existing AGENTS/CLAUDE metadata dirty.
Browser mock UI smoke PASS on temporary Clinic Admin Vite http://127.0.0.1:5184/services: toggled one doctor assignment, saved, success `Da cap nhat 1 bac si cho dich vu.` appeared; console only favicon 404; Vite stopped.
```

Current stopping point:
- Source/build/browser-smoke complete.
- Real runtime API smoke skipped because mutation reuses the already verified Catalog staff schedule endpoint from `FE-CAD-STAFF-SCHEDULE-UI-01`; this slice changed only Services UI orchestration over that contract.

**FE-CAD-APT-RANGE-QUERY-01 — Done/Verified source/build.**

Goal:
- Appointment Calendar dùng API range `from/to` theo chế độ day/week/month thay vì chỉ gọi một ngày rồi để week/month/status là UI-only filter.

Scope:
- Frontend shared Clinic Operations client + Clinic Admin appointment page/model.
- Paired backend route: `BE-CAD-APT-RANGE-QUERY-01`.
- Không redesign layout, không thêm Figma, không đổi create/status mutation, không thêm mock-only feature.

Files touched:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/components/appointmentCalendarModel.ts`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/*appointment*`

Implementation rules:
- Day mode gọi `from=selectedDate&to=selectedDate`.
- Week mode gọi inclusive Monday-Sunday quanh selected date.
- Month mode gọi từ ngày đầu tới ngày cuối tháng.
- Status filter giữ là UI filter trên kết quả range hiện có.
- Missing real API vẫn dùng wrapper/fallback hiện hữu, không thêm mock fallback mới ngoài pattern đang có.

Acceptance criteria:
- API client expose list appointments by `{ from, to }` và giữ tương thích call theo `date`.
- `/appointments` đổi mode hoặc ngày sẽ reload range đúng.
- Calendar rows dùng dữ liệu API-backed range; status filter không quyết định server query.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createClinicOperationsApiClient, createClinicOperationsClient, and filterAppointmentsForCalendar.
RED clinic-admin typecheck failed because listAppointments only accepted string, not { from, to }.
GREEN focused clinic-admin typecheck PASS.
Full frontend typecheck PASS.
Full frontend build PASS.
Paired backend focused Booking tests PASS 13/13 and ApiGateway BookingRoute tests PASS 3/3.
Backend restore/build/test PASS 483/483.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect HIGH expected because this is cross-lane Booking/Gateway/Clinic Admin appointment range scope plus pre-existing AGENTS/CLAUDE metadata dirty.
```

Runtime smoke:
- Read-only UI/API smoke optional after backend source passes; use Vite same-origin proxy + Gateway/Booking if services are available.

Current stopping point:
- Appointment Calendar now loads API range by day/week/month and keeps status/staff/service as UI filters over the loaded range.
- Runtime UI smoke skipped because source/typecheck/build and paired backend contract tests passed; no provider/runtime side effect.

**FE-TPL-LIBRARY-API-01 — Done/Verified source/typecheck/build.**

Goal:
- Replace direct hardcoded Template Library data in Clinic Admin with tenant-scoped Template registry reads through Gateway.

Scope:
- Frontend shared types/API client + Clinic Admin app only, paired with `BE-TPL-TENANT-REGISTRY-GATEWAY-01`.
- Add `TemplateSummary`/`TemplateList` shared types.
- Add `createClinicTemplateRegistryClient()` using tenant context and `X-Clinic-Role`.
- Add Clinic Admin `templateLibraryClient` with existing mock data as fallback.
- Update `TemplateLibraryPage.vue` to load registry via service and display `API-backed` vs `Mock fallback`.
- Keep Apply dialog handoff-only; no apply mutation, active-template update, runtime smoke, or visual redesign.

Files touched:
- `frontend/packages/shared-types/src/templates.ts`
- `frontend/packages/shared-types/src/index.ts`
- `frontend/packages/api-client/src/templateRegistryClient.ts`
- `frontend/packages/api-client/src/index.ts`
- `frontend/apps/clinic-admin/src/services/templateLibraryClient.ts`
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/templateLibraryClient.type-test.ts`

Acceptance criteria:
- Template Library calls `GET /api/tenants/{tenantId}/template/registry` through tenant-scoped client in real mode.
- UI no longer owns the registry seed directly; mock data is isolated in service fallback.
- Source badge distinguishes `API-backed` and `Mock fallback`.
- Apply remains non-mutating until safe cleanup/revert exists.
- Full frontend typecheck/build PASS.

Verify:
```txt
RED clinic-admin typecheck failed on missing Template registry shared/API/app client.
GREEN focused clinic-admin typecheck PASS.
Focused ApiGateway template tests PASS 7/7.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
Backend restore/build/test PASS 477/477.
GitNexus detect MEDIUM expected combined Gateway domain/template + FE Website CMS/template dirty scope.
Runtime UI/API smoke skipped because registry route is source/contract tested and apply mutation remains handoff-only pending safe cleanup/revert.
```

Current stopping point:
- Template Library registry read is wired source-side.
- Template apply mutation can be a later slice after cleanup/revert path is planned.

**FE-WCMS-PUBLISH-ACTION-UI-01 — Done/Verified source/typecheck/build.**

Goal:
- Wire the Clinic Admin Brand & Logo publish dialog confirm button to the existing tenant-scoped Website CMS publish client instead of leaving it as a UI-only confirmation.

Scope:
- Frontend Clinic Admin only.
- Add a small typed Brand Logo publish helper that calls `ClinicWebsiteSettingsClient.publishWebsite()`.
- Update `BrandLogoSettingsPage.vue` confirm flow to close the dialog, show a publishing status, and surface API success/error text.
- No backend, publish-history cleanup, rollback, diff, export, deployment, or visual redesign change.

Files touched:
- `frontend/apps/clinic-admin/src/components/brandLogoPublishModel.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts`

Acceptance criteria:
- Brand & Logo publish confirm calls `websiteSettingsClient.publishWebsite()`.
- UI no longer says the confirm action is UI-only.
- API success includes returned publish version/status; error is visible in the toolbar status.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for Clinic Website Settings client publish path; BrandLogoSettingsPage unindexed so source review used.
RED focused clinic-admin typecheck failed on missing `brandLogoPublishModel`.
GREEN focused clinic-admin typecheck PASS.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
Runtime publish smoke skipped because publish mutates Website CMS publish state/history and no safe cleanup/rollback route exists in this UI slice.
```

Current stopping point:
- Brand & Logo publish action is source/build verified against the existing Website CMS client.
- Publish diff/rollback/export and safe publish-history cleanup remain future backend/API slices.

**FE-WCMS-PUBLISH-HISTORY-API-01 — Done/Verified source/typecheck/build + runtime API smoke.**

Goal:
- Replace the static Clinic Admin Publish History page with tenant-scoped Website CMS publish-history reads.

Scope:
- Frontend Clinic Admin + shared Website CMS API client only.
- Export `WebsitePublishHistory` from `@clinic-saas/api-client`.
- Add `ClinicWebsiteSettingsClient.getPublishHistory()` with explicit `source: api|mock` so UI does not mislabel fallback.
- Update `PublishHistoryPage.vue` to load Website CMS publish history, show source/loading/empty/error states, and keep diff/rollback/export as handoff-only.
- No backend, publish mutation, rollback, diff API, export file, or runtime deployment change.

Files touched:
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts`

Acceptance criteria:
- Publish History page no longer iterates static `builderPublishHistoryRows` as the primary data source.
- Page calls Website CMS `GET /api/tenants/{tenantId}/website/publish-history` through the Clinic Admin wrapper.
- UI displays `API-backed` only for real API response and `Mock fallback` for mock/fallback.
- Empty publish history is handled without crashing.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact LOW for createWebsiteCmsClient/createClinicWebsiteSettingsClient; PublishHistoryPage UNKNOWN/unindexed, fallback source review used.
RED frontend typecheck failed on missing WebsitePublishHistory export and Clinic Admin wrapper getPublishHistory.
GREEN full frontend typecheck PASS.
Full frontend build PASS.
git diff --check PASS with LF/CRLF warnings only.
Runtime read-only smoke after deploy.local.ps1: Gateway publish-history GET returned 200 with items=0.
GitNexus detect MEDIUM expected due existing dirty Gateway domain + FE Website CMS/domain scope.
```

Current stopping point:
- Publish History read path is API-backed; diff/rollback/export remain explicit handoff-only until backend contracts exist.

**FE-DOMAIN-REGISTER-UI-01 — Done/Verified source/typecheck/build.**

Goal:
- Replace the `+ Thêm domain` placeholder on Clinic Admin Domain Settings with a tenant-scoped Gateway register call.

Scope:
- Frontend shared types/API client + Clinic Admin app only.
- Add `RegisterDomainRequest` and `DomainResponse` frontend types matching backend Domain contract shape.
- Add `ClinicDomainClient.registerDomain()` and `DomainSettingsClient.registerDomain()`.
- Update `DomainSettingsPage.vue` to show a compact add-domain form, submit `domainType=CustomDomain`, map the response into a pending DNS/SSL row, then reload list state.
- No backend route, DNS provider, ACME, delete/cleanup, or runtime deployment change.

Files touched:
- `frontend/packages/shared-types/src/tenant.ts`
- `frontend/packages/api-client/src/clinicDomainClient.ts`
- `frontend/apps/clinic-admin/src/services/domainSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/domainSettingsClient.type-test.ts`

Acceptance criteria:
- `+ Thêm domain` opens a real form instead of a placeholder status.
- Submit calls `POST /api/tenants/{tenantId}/domains` with Clinic Admin tenant headers in real mode.
- The returned domain appears as pending DNS/SSL locally and the list reloads afterward.
- Missing env keeps existing mock fallback.
- Full frontend typecheck/build PASS.

Verify:
```txt
GitNexus impact UNKNOWN for FE symbols; fallback source review used.
RED frontend typecheck failed on missing RegisterDomainRequest/DomainResponse/registerDomain.
GREEN full frontend typecheck PASS.
Full frontend build PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect MEDIUM expected due existing Gateway domain dirty + new FE domain register scope.
Runtime register smoke skipped because Gateway register writes persistent domain data through Domain Service and no safe delete cleanup route exists yet.
```

Current stopping point:
- Domain Settings read/action/register frontend wiring is source verified.
- Runtime create smoke and cleanup should wait for a safe delete cleanup route or a disposable domain cleanup path.
- Provider-level DNS/ACME issuance remains blocked until operator env exists.

**FE-DOMAIN-SETTINGS-DNS-SSL-01 — Done/Verified source/typecheck/build + runtime API smoke.**

Goal:
- Replace the Clinic Admin Domain Settings table actions that were UI-only with tenant-scoped DNS/SSL state reads and actions through Gateway.

Scope:
- Frontend shared API client + Clinic Admin app only.
- Add `createClinicDomainClient()` using `X-Tenant-Id` and `X-Clinic-Role`.
- Add Clinic Admin `domainSettingsClient` with existing real/mock fallback behavior.
- Update `DomainSettingsPage.vue` to load backend DNS/SSL states, render API-backed/mock source, map DNS records, and call retry DNS / refresh SSL / request SSL.
- Add a small type-test for the new wrapper.

Files touched:
- `frontend/packages/api-client/src/clinicDomainClient.ts`
- `frontend/packages/api-client/src/index.ts`
- `frontend/apps/clinic-admin/src/services/domainSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/domainSettingsClient.type-test.ts`

Acceptance criteria:
- Domain Settings no longer uses static custom-domain rows for the main table.
- `GET /api/tenants/{tenantId}/domains` is called with Clinic Admin tenant headers in real mode.
- Retry/Recheck/SSL buttons call verified Gateway routes.
- Missing env keeps mock fallback for local visual dev.
- Full frontend typecheck/build PASS.
- Runtime API smoke proves the paired Gateway route returns domain DNS/SSL state.

Verify:
```txt
DomainSettingsPage GitNexus target UNKNOWN, fallback source review used.
Frontend typecheck PASS.
Frontend build PASS.
git diff --check PASS with LF/CRLF warnings only.
Paired backend focused ApiGateway domain tests PASS 4/4.
Backend restore/build/test PASS 475/475, build 0 warnings/errors.
Runtime API smoke PASS after deploy.local.ps1 + SSH tunnel: local Gateway current source returned domain DNS/SSL list 200 with items=1 using X-Tenant-Id and X-Clinic-Role clinic.admin.
```

Current stopping point:
- Clinic Admin Domain Settings has API-backed DNS/SSL state wiring.
- Add-domain UX/persistence beyond existing backend register route and real DNS/ACME provider issuance remain future/provider slices.

**FE-WCMS-PUBLIC-DYNAMIC-READ-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Let the public website homepage consume persisted Website CMS page content in addition to existing settings/sliders/services/staff reads.

Scope:
- Frontend public-web only plus already-added shared Website CMS page types.
- Extend `PublicWebsiteSnapshot` to include `pages`.
- Load `WebsiteCmsClient.listPages()` with settings/sliders.
- Add a small helper that selects the persisted published `home` page primary section.
- Update `HomePage.vue` so hero title/subtitle use the published `home` page section before falling back to slider/settings/static copy.
- Allow empty `VITE_API_BASE_URL` in public-web real mode for same-origin Vite proxy smoke, matching Clinic Admin Website CMS behavior.

Files touched:
- `frontend/apps/public-web/src/services/publicWebsiteClient.ts`
- `frontend/apps/public-web/src/services/publicWebsiteMock.ts`
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `frontend/apps/public-web/src/type-tests/publicWebsiteTenantResolver.type-test.ts`

Acceptance criteria:
- Public Website snapshot includes Website CMS pages.
- Public Home uses persisted published `home` page hero title/subtitle when available.
- Missing/non-published home page content keeps the existing slider/settings fallback.
- Same-origin proxy real mode works with `VITE_API_BASE_URL=""`.
- Full frontend typecheck/build PASS.
- Real UI/API smoke proves homepage calls settings/sliders/pages through Gateway and renders API-backed CMS page content.

Verify:
```txt
GitNexus pre-edit impact LOW for createPublicWebsiteClient/loadWebsiteSnapshot; HomePage UNKNOWN/unindexed, fallback source review used.
TDD RED public-web typecheck failed on missing selectPublicHomePageSection and PublicWebsiteSnapshot.pages.
Focused public-web typecheck PASS after GREEN.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM expected frontend Website CMS/public-web scope.
Real UI/API smoke PASS after loading deploy.local.ps1: seeded published home page through Gateway/Website CMS; public-web Vite same-origin proxy loaded `/`, called settings/sliders/pages GET 200, rendered API-backed, displayed CMS page hero title/subtitle; cleanup deleted 1 and leftovers 0.
```

Current stopping point:
- Source/build and real UI/API smoke are complete.
- Frontend Website CMS read/mutation loop is covered for Clinic Admin settings/logo/sliders/pages and public homepage read path.

**FE-WCMS-PAGE-CONTENT-MUTATION-UI-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Wire Clinic Admin Menu/Content Builder to existing Website CMS/Gateway page read/upsert endpoints so the page title/subtitle/publish status editor is no longer UI-only.

Scope:
- Frontend Clinic Admin + shared Website CMS API/types only.
- Add typed `WebsitePage`, `WebsitePageSection`, `WebsitePageMutationRequest`, and `WebsiteCmsClient.listPages/getPage/upsertPage`.
- Add Clinic Admin wrapper methods with existing real/mock fallback behavior.
- Update `WebsiteBuilderMenuContentPage.vue` to load supported Website CMS page keys, edit the primary section title/subtitle and publish status, and save through Website CMS.
- Navigation tree visibility remains local; navigation persistence is a later API slice.
- Custom arbitrary page creation remains out of scope because backend currently allows only `home/about/services/doctors/pricing/contact/faq/blog`.

Files touched:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderMenuContentPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts`

Acceptance criteria:
- Shared/api-client contract exposes page list/get/upsert methods with tenant-scoped Website CMS routes.
- Menu/Content Builder loads page content through the Clinic Admin Website CMS client.
- `Lưu page` calls Website CMS/Gateway `PUT /website/pages/{pageKey}`.
- UI does not generate unsupported `custom-*` or `privacy` page keys.
- Full frontend typecheck/build PASS.
- Real UI/API smoke through Gateway saves a supported page, verifies read-back/list, and cleans smoke data.

Verify:
```txt
GitNexus status up-to-date; pre-edit impact LOW for createWebsiteCmsClient/createClinicWebsiteSettingsClient; WebsiteBuilderMenuContentPage and WebsiteCmsClient UNKNOWN/unindexed, fallback source review used.
RED runtime API repro confirmed unsupported custom page upsert returns 404.
GREEN git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM expected frontend Website CMS client/Menu Content scope.
Real API smoke PASS after loading deploy.local.ps1: valid page upsert/get/list through Gateway/Website CMS; cleanup deleted 1 and leftovers 0.
Real UI smoke PASS via Clinic Admin Vite same-origin proxy: `/website/menu-content` loaded pages and `home`, selected/saved `pricing` through GET/PUT 200, cleanup deleted 1 and leftovers 0.
```

Current stopping point:
- Source/build and real UI/API smoke are complete.
- Next frontend Website CMS candidate is public website dynamic read path for settings/sliders/pages.

**FE-WCMS-SLIDER-MUTATION-UI-01 — Done/Verified source/typecheck/build + real API smoke.**

Goal:
- Wire Clinic Admin Slider Editor to existing Website CMS/Gateway slider mutation endpoints so add/save/disable is no longer UI-only.

Scope:
- Frontend Clinic Admin + shared Website CMS API/types only.
- Add typed `WebsiteSliderMutationRequest` and `WebsiteCmsClient.createSlider/updateSlider/deleteSlider`.
- Add Clinic Admin wrapper methods with existing real/mock fallback behavior.
- Update `SliderEditorPage.vue` to edit title, subtitle, image URL, CTA, display order, and enabled status, then persist through Website CMS.
- Media upload for slider images remains out of scope; this slice stores image URL only.

Files touched:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts`

Acceptance criteria:
- Shared/api-client contract exposes slider create/update/delete methods with tenant-scoped Website CMS routes.
- Slider Editor `Thêm slide`, `Lưu slide`, and `Tắt slide` call the Clinic Admin Website CMS client instead of setting UI-only status.
- Existing list/read slider behavior still works.
- Full frontend typecheck/build PASS.
- Real API smoke through Gateway creates, updates, disables, lists, and cleans smoke slider rows.

Verify:
```txt
GitNexus pre-edit impact LOW for createWebsiteCmsClient; WebsiteCmsClient and SliderEditorPage UNKNOWN/unindexed, fallback source review used.
TDD RED full frontend typecheck failed on missing WebsiteSliderMutationRequest/createSlider/updateSlider/deleteSlider contracts.
GREEN git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM expected frontend Website CMS client/SliderEditor scope.
Real API smoke PASS after loading deploy.local.ps1: Gateway health 200, create slider 201, update 200, disable 200, list 200; Mongo smoke cleanup deleted 1 and leftovers 0.
```

Current stopping point:
- Source/build and real API smoke are complete.
- Next frontend Website CMS candidate is page/menu content mutation UI or public website dynamic read path.

**FE-WCMS-LOGO-UPLOAD-UI-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Wire the Clinic Admin Brand & Logo screen to the backend Website CMS logo binary storage endpoint from `BE-WCMS-LOGO-BINARY-STORAGE-01`.

Scope:
- Frontend Clinic Admin + shared Website CMS API/types only.
- Add typed `WebsiteLogoAssetResponse` and `WebsiteCmsClient.uploadLogo(file)`.
- Upload uses `multipart/form-data` to `/api/tenants/{tenantId}/website/assets/logos` with tenant context and existing Clinic Admin role header.
- Brand & Logo light-logo card opens file picker, uploads PNG/JPG/WebP, then saves returned `logoUrl` back into Website CMS settings.
- Website CMS real mode accepts empty `VITE_API_BASE_URL` so Vite proxy smoke can call same-origin `/api/...` without CORS or `/api/api` double-prefix.
- Do not call Clinic Admin website routes from Owner onboarding; Owner onboarding remains provider-free operation-intent metadata flow.

Files touched:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/type-tests/websiteSettingsClient.type-test.ts`

Acceptance criteria:
- Type contract exposes `WebsiteLogoAssetResponse` with `tenantId`, `storedFileName`, `logoUrl`, `contentType`, `sizeBytes`, `sha256`.
- Website CMS client sends multipart upload without JSON `Content-Type`.
- Clinic Admin wrapper exposes `uploadLogo(file)` and real mode does not mock a failed upload.
- Brand & Logo UI updates current `logoUrl` by saving settings after upload.
- Full frontend typecheck/build PASS.

Verify:
```txt
TDD RED frontend typecheck failed on missing WebsiteLogoAssetResponse/uploadLogo contracts.
GREEN full frontend typecheck PASS.
Full frontend build PASS.
git diff --check PASS with LF/CRLF warnings only.
Real UI/API smoke PASS after loading deploy.local.ps1: temporary Website CMS/Gateway/Vite local ports plus SSH Mongo tunnel; Brand & Logo loaded API-backed; upload POST 200; settings PUT 200; settings logoUrl matched /assets/tenants/{tenantId}/logos/*.png; public asset GET 200; checksum matched PNG smoke; settings cleanup restored default logoUrl; temp ports/tunnel stopped.
GitNexus detect critical due full dirty backend Website CMS logo storage/Phase4 route + AGENTS/CLAUDE metadata; expected new frontend scope is Website CMS shared type/client, Clinic Admin wrapper/page/type-test.
2026-05-22 fresh FE gate after server runtime asset route: git diff --check PASS with LF/CRLF warnings only; full frontend typecheck PASS; full frontend build PASS.
```

Current stopping point:
- Source/typecheck/build and real UI/API smoke complete; fresh full FE gate also passes after Website CMS server runtime asset route.
- Provider/runtime blockers remain SMTP/setup URL, production auth/OIDC, custom-domain DNS/ACME, and billing provider/PDF/email workers.

**FE-ID-CLINIC-ADMIN-LOGIN-BACKED-ROUTE-LOGOUT-01 — Done/Verified real browser smoke.**

Goal:
- Them entry point dang xuat toi thieu tren cac route public-web `/patient/*` da duoc guard, xoa `jwt-internal` session trong `sessionStorage`, roi dua nguoi dung ve `/auth/login` va giu `tenantId` neu session hop le con doc duoc.

Scope:
- Frontend public web only.
- Add a typed logout redirect builder near the existing public-web router helpers.
- Add logout control to patient dashboard, appointments, lab results, and messages topbar using the existing `logoutClinicAdminSession()` helper.
- Do not add refresh token, backend revoke, cookie auth, OIDC, or cross-app redirect.

Allowed files:
- Modify: `frontend/apps/public-web/src/router/index.ts`
- Modify: `frontend/apps/public-web/src/pages/PatientDashboardPage.vue`
- Modify: `frontend/apps/public-web/src/pages/PatientAppointmentsPage.vue`
- Modify: `frontend/apps/public-web/src/pages/PatientLabResultsPage.vue`
- Modify: `frontend/apps/public-web/src/pages/PatientMessagesPage.vue`
- Modify: `frontend/apps/public-web/src/type-tests/publicAuthGuardRoute.type-test.ts`
- Optional docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- Each guarded patient route has a visible logout control in the topbar.
- Logout clears the stored Clinic Admin session and routes to `/auth/login`.
- When a readable session exists before clearing, logout redirect includes that session `tenantId`.
- No token is rendered in UI or docs.
- Full frontend `typecheck` and `build` PASS.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

GitNexus note:
- `Patient*.vue` page symbols and `logoutClinicAdminSession` are not indexed by GitNexus, so pre-edit impact returned UNKNOWN; fallback is source review of public-web patient pages plus focused frontend verify.

Current stopping point:
- Added typed logout redirect builder, visible logout controls on all guarded public-web patient topbars, and route push back to `/auth/login` after clearing the stored session.
- Verify PASS: TDD RED public-web typecheck failed on missing `buildClinicAdminLogoutRedirect`; GREEN focused public-web typecheck PASS; full frontend typecheck/build PASS; `git diff --check` PASS with LF/CRLF warnings only.
- Local ignored `deploy.local.ps1` now has a real tenant GUID from VPS runtime.
- Local browser smoke PASS: unauthenticated `/patient/dashboard` redirected to login with `redirect`; seeded non-expired `jwt-internal` session rendered `/patient/dashboard`; logout cleared sessionStorage and routed to `/auth/login`.
- Login-backed JWT browser smoke PASS after stable primary Identity/Gateway JWT runtime was refreshed: real `/auth/login` stored a complete non-expired `jwt-internal` session, `/patient/dashboard` rendered through the guard, logout cleared sessionStorage and routed to `/auth/login?tenantId=...`, and direct guarded access after logout redirected to `/auth/login?redirect=/patient/dashboard`. DB smoke user cleanup leftovers `0`; token was not printed.

**FE-ID-CLINIC-ADMIN-ROUTE-GUARD-01 — Done/Verified source/typecheck/build.**

Goal:
- Dung `ClinicAdminSession` da duoc luu sau `/auth/login` de chan cac route `/patient/*` khi khong co phien JWT noi bo hop le, va them logout/clear-session toi thieu cho public web.

Scope:
- Frontend public web only.
- Add route metadata for patient routes and a `router.beforeEach` guard that calls `readClinicAdminSession()`.
- Missing/expired/malformed session redirects to `/auth/login` with `redirect` and existing `tenantId` query when present.
- Logged-in user visiting `/auth/login` with valid session may continue to see login page; no auto-redirect until product decides Clinic Admin landing route.
- Add a small logout/clear helper export or route-safe method; do not add refresh token, OIDC, cookie auth, cross-app redirect, or backend token validation.

Allowed files:
- Modify: `frontend/apps/public-web/src/router/index.ts`
- Modify: `frontend/apps/public-web/src/services/clinicAdminSession.ts`
- Modify: `frontend/apps/public-web/src/type-tests/publicAuthLoginRoute.type-test.ts`
- Optional create: `frontend/apps/public-web/src/type-tests/publicAuthGuardRoute.type-test.ts`
- Optional docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- `/patient/dashboard`, `/patient/appointments`, `/patient/lab-results`, and `/patient/messages` require a valid non-expired `jwt-internal` session.
- Public routes `/`, `/services`, `/booking`, `/auth/login`, and `/password-setup` remain accessible without session.
- Invalid/expired/malformed session is cleared and redirected to `/auth/login?redirect=<encoded target>`.
- No token is rendered in UI or docs; session stays in `sessionStorage` only.
- Full frontend `typecheck` and `build` PASS.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

Runtime smoke gate:
- Browser route smoke can be source-only unless a real non-placeholder `VITE_CLINIC_TENANT_ID` and stable JWT runtime config exist.
- If real runtime config exists later, smoke: unauthenticated `/patient/dashboard` redirects to login; valid login stores session; then direct `/patient/dashboard` remains on patient route.

Current stopping point:
- Implemented public-web route guard metadata for `/patient/*`, login redirect helper, and minimal `logoutClinicAdminSession()` clear-session API.
- Verify PASS: TDD RED public-web typecheck failed on missing guard exports/logout helper; GREEN focused public-web typecheck PASS; full frontend typecheck/build PASS; `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect LOW.
- Local browser smoke PASS with seeded session as part of `FE-ID-CLINIC-ADMIN-LOGOUT-UI-01`; login-backed JWT browser smoke is now verified by `FE-ID-CLINIC-ADMIN-LOGIN-BACKED-ROUTE-LOGOUT-01` on the primary runtime-smoke path.

## Completed JWT Session UI Slice

**FE-ID-CLINIC-ADMIN-JWT-SESSION-UI-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Store a minimal Clinic Admin browser session after `/auth/login` receives complete backend `jwt-internal` metadata.

Scope:
- Public web only.
- Add a `clinicAdminSession` helper around `sessionStorage`.
- Store only complete, non-expired `jwt-internal` responses with `Bearer` token and `jwt-claims`; clear stale/placeholder sessions otherwise.
- Update `/auth/login` success state to distinguish temporary JWT session from placeholder-RBAC.
- Do not implement refresh token, logout, route guard, external OIDC, cross-app redirect, or token rendering.

Acceptance criteria:
- Missing/incomplete JWT metadata does not create a stored session.
- Complete JWT metadata creates a typed `ClinicAdminSession` with tenant/user/email/role/expiry and token in `sessionStorage`.
- Expired/malformed stored session reads as null and is cleared.
- Full frontend typecheck/build PASS.

Verify:
```txt
TDD RED: public-web typecheck failed because ../services/clinicAdminSession did not exist.
GREEN: public-web typecheck PASS after adding helper and login-page wiring.
git diff --check PASS with LF/CRLF warnings only.
Full frontend typecheck PASS.
Full frontend build PASS.
GitNexus detect MEDIUM due full dirty Identity/Gateway/public-web scope.
Real UI/API smoke PASS through Vite same-origin proxy + SSH tunnel to temporary VPS JWT Gateway/Identity: login status showed JWT session saved; sessionStorage metadata authMode/tokenType/claimsMode/tenant/email/role/future expiry matched; token value was not printed; smoke DB row cleanup leftovers 0; temp containers/tunnels/processes cleaned.
```

Current stopping point:
- Source/typecheck/build and real UI/API JWT session smoke complete.
- Stable production route guard/logout/refresh and operator JWT config remain future decisions.
- Next decision: production route guard/logout/refresh policy, SMTP/provider runtime smoke when config exists, or continue provider slices.

## Completed Login API Slice

**FE-ID-CLINIC-ADMIN-LOGIN-API-01 — Done/Verified source/local.**

Goal:
- Wire public `/auth/login` to the provider-free Identity/Gateway Clinic Admin login contract.

Scope:
- Frontend public web + shared API/types only.
- Add shared `ClinicAdminLoginRequest`/`ClinicAdminLoginResponse` types.
- Extend `createPublicIdentityClient` with `clinicAdminLogin`.
- Update `/auth/login` to read `tenantId` from query string or `VITE_CLINIC_TENANT_ID`, call `POST /api/identity/clinic-admin/login`, and show placeholder-RBAC success/error state without creating a production session.
- Update password setup success link to preserve returned `tenantId` when navigating back to login.

Acceptance criteria:
- Public Identity client exposes `clinicAdminLogin`.
- `/auth/login?tenantId=...` submits email/password to Gateway login contract.
- Missing tenant context disables submit and shows an error state.
- Password setup can link back to `/auth/login?tenantId=<activated tenant>`.
- Full frontend typecheck/build PASS.

Verify:
```txt
TDD RED confirmed missing ClinicAdminLogin types/client method.
Full frontend typecheck PASS.
Full frontend build PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect MEDIUM due full dirty Identity/Gateway + FE scope; expected FE symbols are public Identity client/login page/type-test.
Runtime Gateway API smoke for the same login contract PASS after Identity/Gateway redeploy: valid login 200, wrong password 400, authMode placeholder-rbac, cleanup 0.
Browser UI smoke PASS through Vite same-origin proxy + SSH tunnel: `/auth/login?tenantId=...` rendered login form, submitted seeded Clinic Admin email/password, network POST `/api/identity/clinic-admin/login` returned 200, UI showed placeholder-rbac success, cleanup leftovers 0.
```

Current stopping point:
- Source/local implementation complete.
- Source/local and browser UI/API smoke complete.
- `FE-ID-CLINIC-ADMIN-JWT-CONTRACT-01` follow-up is source/typecheck/build verified: shared response type accepts optional JWT metadata from backend `BE-ID-CLINIC-ADMIN-JWT-SESSION-01`; backend JWT runtime smoke also passed with temporary VPS config.
- Next decision: production auth/JWT route guard/logout/refresh after storage/security policy decision, SMTP/provider runtime smoke when config exists, or continue provider slices.

## Completed Password Setup Public Slice

**BE/FE-ID-PASSWORD-SETUP-PUBLIC-01 — Done/Verified source/local + real UI/API smoke.**

Goal:
- Let Clinic Admin invite links land on a real public web password setup route and call the verified Gateway/Identity password setup endpoint.

Scope:
- Frontend public web + shared API/types only.
- Add shared Identity request/response types.
- Add `createPublicIdentityClient` and app-level `publicIdentityClient`.
- Add `/password-setup` route and form that reads `tokenId`/`token` query params, validates password confirmation, and posts to Gateway.
- Backend paired Gateway forward route is documented in `temp/plan.backend.md`.

Acceptance criteria:
- `/password-setup?tokenId=...&token=...` renders an activation form.
- Missing token disables submit and shows a clear error.
- Submit calls `POST /api/identity/password-setup/complete` through `VITE_API_BASE_URL`/same-origin Gateway.
- Full frontend typecheck/build PASS.

Verify:
```txt
TDD RED confirmed missing public web route/client exports.
public-web typecheck PASS after GREEN.
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired Gateway tests/build/test PASS.
2026-05-22 fresh reverify dirty worktree PASS: full frontend typecheck/build PASS and paired backend restore/build/test PASS 419/419.
Vite public route smoke `/password-setup?tokenId=...&token=sample` HTTP 200.
Real UI/API smoke PASS through Vite proxy + SSH tunnel to Gateway runtime: seeded Identity token/user, submitted form, POST /api/identity/password-setup/complete returned 200, UI showed activation success, DB user active/password_hash present/token used, cleanup leftovers 0/0. First attempt hit stale local Vite on port 5173; rerun used port 5183.
```

Current stopping point:
- Source/local implementation and runtime UI/API smoke complete.
- Real invite-email click-through still needs SMTP/provider config and production password setup base URL; local `deploy.local.ps1` recheck 2026-05-22 shows SMTP/setup URL and local `IDENTITY_SERVICE_URL` missing/placeholder.

**FE-OA-ONBOARDING-OPERATIONS-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Wire Owner Admin onboarding wizard follow-up actions to verified provider-free Gateway onboarding operation-intent APIs.
- Keep real template mutation, logo media upload, DNS/ACME, and email delivery out of scope; this slice only queues auditable operation intents after tenant creation.

Scope:
- Frontend only.
- Add shared onboarding operation types and Owner onboarding API client methods.
- Update `/owner/tenants/onboard` so tenant creation queues template/logo/custom-domain/admin-invite operation intents when corresponding fields are present.
- Do not add frontend test/type-test/mock-test files and do not add mock fallback.

Allowed files:
- `frontend/packages/shared-types/src/ownerOnboarding.ts`
- `frontend/packages/shared-types/src/index.ts`
- `frontend/packages/api-client/src/ownerOnboardingClient.ts`
- `frontend/packages/api-client/src/index.ts`
- `frontend/apps/owner-admin/src/services/ownerOnboardingClient.ts`
- `frontend/apps/owner-admin/src/pages/OwnerOnboardingWizardPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- After Tenant API create succeeds, onboarding wizard calls real Gateway onboarding operation-intent endpoints for selected template, logo file name, custom domain, and invite email.
- UI status clearly reports queued operation count and keeps tenant create conflict handling.
- If operation queueing fails after tenant create, UI surfaces the error without adding mock-only behavior.
- No new frontend type-test/contract-test/mock-test files.

Verify plan:
```powershell
git diff --check PASS with LF/CRLF warnings only.
frontend typecheck PASS.
frontend build PASS.
```

Runtime smoke:
- Real UI/API smoke PASS through Vite proxy + SSH tunnel to server-test Gateway: `/owner/tenants/onboard` created tenant `201`, queued admin-invite/template/logo/custom-domain operation intents `202/202/202/202`, listed operation requests `200`, DB operation count `4`, cleanup deleted operation/tenant rows `4/1`. Console only existing favicon 404 and pre-existing Vue compiler warning noise.

Next decision:
- Later provider/worker slices for template mutation, logo storage, custom-domain DNS/ACME, and Clinic Admin invite delivery, or next approved V3/API/UI slice.

## Completed Billing Operations Slice

**FE-OA-BILLING-OPERATIONS-01 — Done/Verified source/typecheck/build + real UI/API smoke.**

Goal:
- Wire Owner Admin tenant billing action buttons to the verified provider-free Billing operation-intent APIs.
- Keep payment provider/webhook/PDF/email/suspension side effects out of scope; this slice only creates auditable queued operation intents.

Scope:
- Frontend only.
- Extend shared billing types and Owner Billing API client methods.
- Update `/clinics/:tenantId/billing` so Export, Send reminder, Change plan, and Suspend for non-payment call real Gateway operation endpoints and refresh operation count.
- Do not add frontend test/type-test/mock-test files.
- Do not add mock fallback.

Allowed files:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- Billing action buttons call the real Gateway Billing operation-intent endpoints.
- Export/reminder require a UUID invoice id from the read-model and fail clearly instead of fabricating one.
- UI shows queued operation status and refreshed operation count.
- No new frontend type-test/contract-test/mock-test files.

Verify:
```txt
git diff --check PASS with LF/CRLF warnings only.
frontend typecheck PASS.
frontend build PASS.
Real UI/API smoke PASS via Vite proxy + SSH tunnel to server-test Gateway after BE-BIL-OPERATIONS-01 deploy: seeded one temporary Billing read-model tenant/invoice, page showed SQL read-model, Export/Reminder/Change plan/Suspend all queued, UI count reached 4, DB operation rows 4, cleanup deleted operation/invoice/summary rows 4/1/1. Tenant detail side request returned 404 because the smoke tenant existed only in Billing read-model; page degraded to tenant GUID and operation flow remained API-backed.
```

Next decision:
- Wire Owner Admin onboarding actions to verified Gateway onboarding operation-intent APIs, or later backend billing provider/webhook/PDF/email worker slice when approved.

## Completed Read Model Source Slice

**FE-OA-BILLING-READMODEL-SOURCE-01 — Done/Verified source/typecheck/build.**

Goal:
- Align Owner Admin tenant billing detail with backend Billing persistence now that `GET /api/owner/tenants/{tenantId}/billing` can return `source=read-model`.
- Keep action buttons UI-only until payment lifecycle/export/reminder/change-plan/suspend contracts exist.

Scope:
- Frontend only.
- Update status copy and pill logic in `/clinics/:tenantId/billing`.
- Do not add frontend test/type-test/mock-test files.
- Do not add mock fallback.

Allowed files:
- Modify: `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- `source=read-model` renders a clear `SQL read-model` status with success tone.
- `source=contract-stub` still renders explicit `API contract-stub` warning copy.
- Export/reminder/change-plan/suspend actions remain UI-only and mention future payment lifecycle/export/reminder contracts.
- No new frontend type-test/contract-test/mock-test files.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
gitnexus detect-changes --scope all
```

Current stopping point:
- Source updated and verified.
- Verify PASS: `git diff --check` with LF/CRLF warnings only, `npm run typecheck`, `npm run build`, GitNexus detect LOW.

## Completed Billing API Slice

**FE-OA-BILLING-API-01 — Done/Verified source/typecheck/build.**

Goal:
- Wire Owner Admin tenant billing detail page to the new backend/API Gateway read-only Billing contract.
- Keep the UI explicit that the response is `contract-stub`/read-only until billing persistence/payment lifecycle exists.

Scope:
- Frontend only.
- Add shared billing types/client under `frontend/packages/**`.
- Add Owner Admin app service wrapper and update `/clinics/:tenantId/billing`.
- Do not add frontend test/type-test/mock-test files.
- Do not add a new mock fallback for billing; real API errors must surface clearly.

Allowed files:
- `frontend/packages/shared-types/src/**`
- `frontend/packages/api-client/src/**`
- `frontend/apps/owner-admin/src/services/**`
- `frontend/apps/owner-admin/src/components/tenantBillingDetailModel.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- Owner Admin billing page calls Gateway `GET /api/owner/tenants/{tenantId}/billing`.
- Page renders API-backed invoices, payments, plan changes, usage, MRR/outstanding/next invoice from backend contract.
- Page keeps tenant display name from existing tenant detail when available.
- Status copy clearly says Billing Service returns read-only `contract-stub`; action buttons remain UI-only for export/reminder/change-plan/suspend.
- No new frontend type-test/contract-test/mock-test files.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

Runtime smoke:
- Real UI/API smoke may be skipped until Billing Service is published/running behind Gateway. Do not mark real UI smoke Done without confirming the page is `API-backed`.

Current stopping point:
- Implemented shared `OwnerTenantBillingDetail` types and `createOwnerBillingClient`.
- Added Owner Admin `ownerBillingClient` service with no mock fallback.
- Updated `/clinics/:tenantId/billing` to load Gateway Billing contract and render API-backed read-only `contract-stub` data.
- Verify PASS: `git diff --check` with LF/CRLF warnings only, `npm run typecheck`, `npm run build`, GitNexus detect LOW.
- Local real UI/API smoke PASS via Vite proxy after loading `deploy.local.ps1`: Billing 5033 + Gateway 5018 + Owner Admin Vite 5185; Gateway billing API returned 200 source `contract-stub`; Playwright saw `/api/owner/tenants/{tenantId}/billing` 200 and UI text `API-backed: Billing Service đang trả read-only contract-stub`.
- Tenant detail side request returned 500 because Tenant Service was not started in this narrow smoke; page degraded to tenant GUID and Billing data remained API-backed.

Next decision:
- Move to next approved backend/frontend slice, or billing payment lifecycle/export/reminder slice when approved.

## Latest Completed Runtime Slice

**FE-CAD-STAFF-SCHEDULE-UI-01**: Done/Verified source + real UI/API smoke 2026-05-21.

Implemented:
- Clinic Admin `/staff` Save button now calls `clinicOperationsClient.updateStaffSchedule` for the selected doctor.
- UI updates the selected staff row from API response and shows success/error status.
- No new frontend test/type-test/mock-test files were added.

Verify:
```txt
git diff --check PASS with LF/CRLF warnings only.
frontend typecheck PASS.
frontend build PASS.
Real UI/API smoke PASS through Vite proxy + SSH tunnel to server-test Gateway: prepared one smoke doctor through Gateway; `/staff` showed `API-backed`; GET `/api/tenants/{tenantId}/catalog/staff` returned 200; Save called PUT `/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule` and returned 200; UI showed success; Gateway read-back matched 1 schedule; DB cleanup deleted 1 smoke staff and remaining count 0. Console only favicon 404 noise.
```

Runtime note:
- Real smoke used gitignored SSH/runtime env from `deploy.local.ps1`; no host, tenant GUID, key path, or connection string was written to docs.
- Local `5018` SSH tunnel and Vite dev server were stopped after smoke.

## Previous Slice Plan - FE-CAD-STAFF-SCHEDULE-UI-01

Scope:
- Frontend only.
- Replace the UI-only schedule Save placeholder on `/staff` with `clinicOperationsClient.updateStaffSchedule`.
- Keep the existing weekly schedule UI and submit the selected doctor's current schedule/assignedServices.
- No new mock fallback implementation; use the existing wrapper behavior.

Allowed files:
- Modify: `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Acceptance criteria:
- `/staff` Save calls the existing schedule mutation for the selected doctor.
- UI shows success/error status and updates the selected staff row from API response.
- Real UI/API smoke through server-test Gateway shows `API-backed`, PUT returns 200, read-back keeps the selected schedule.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

## Completed Runtime Slice

**FE-CAD-APT-CREATE-01**: Done/Verified source + real UI/API smoke 2026-05-21.

Implemented:
- `createAppointment` added to the Clinic Admin operations wrapper using the existing package API client contract.
- `/appointments` now has a compact inline appointment create form on the existing calendar surface.
- Create action posts to `POST /api/tenants/{tenantId}/appointments/` in real mode.
- No new frontend type-test/contract-test/mock-test files and no new mock fallback implementation were added.

Verify:
```txt
git diff --check PASS with LF/CRLF warnings only.
frontend typecheck PASS.
frontend build PASS.
Real UI/API smoke PASS through Vite proxy + SSH tunnel to server-test Gateway: `/appointments` showed `API-backed`; GET `/api/tenants/{tenantId}/appointments/?date=2026-05-18` returned 200; POST create returned 201; UI inserted and selected the created appointment; Gateway read-back matched 1; DB cleanup deleted 1 and remaining count 0. Console only favicon 404 noise.
```

Runtime note:
- Real smoke used gitignored SSH/runtime env from `deploy.local.ps1`; no host, tenant GUID, key path, or connection string was written to docs.
- Local `5018` SSH tunnel and Vite dev server were stopped after smoke.

## Previous Slice Plan - FE-CAD-APT-CREATE-01

Scope:
- Frontend only.
- Add `createAppointment` to the Clinic Admin operations wrapper using existing package API client contract.
- Add a compact inline appointment create form on `/appointments`, keeping the current calendar layout.
- Real mode posts to `POST /api/tenants/{tenantId}/appointments/`.
- No new mock fallback implementation; if no real API client is configured, create action fails clearly instead of adding mock-only behavior.

Allowed files:
- Modify: `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- Modify: `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Out of scope:
- No backend change.
- No Figma change.
- No new frontend tests/type-tests/mock tests.
- No appointment reschedule/cancel/slot-lock work.

Acceptance criteria:
- `/appointments` exposes an inline create form with required patient/service/staff/date/time fields.
- Save calls `clinicOperationsClient.createAppointment`.
- Created appointment is inserted/selected in the current calendar state and success/error state is visible.
- Real UI/API smoke through server-test Gateway shows `API-backed`, POST returns `201`, read-back matches, and DB cleanup removes the smoke row.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

## Completed Runtime Slice

**FE-CAD-PAT-CREATE-01**: Done/Verified source + real UI/API smoke 2026-05-21.

Implemented:
- `ClinicOperationsClient` now exposes `createPatient(request: CreatePatientRequest): Promise<Patient>` in package and app wrapper.
- Package API client posts create patient payload to `POST /api/tenants/{tenantId}/patients/`.
- No new frontend type-test/contract-test/mock-test files and no new mock fallback implementation remain in the diff.
- `/patients` CTA now opens an inline create form, saves through `clinicOperationsClient.createPatient`, inserts/selects the returned patient, and reports success/error state.

Verify:
```txt
git diff --check PASS with LF/CRLF warnings only.
frontend typecheck PASS.
frontend build PASS.
GitNexus detect-changes MEDIUM: expected frontend API/client/page symbols plus GitNexus metadata.
Real UI/API smoke PASS through Vite proxy + SSH tunnel to server-test Gateway: `/patients` showed `API-backed`; network GET `/api/tenants/{tenantId}/patients/` returned 200; POST create returned 201; UI row count 0 -> 1; new patient selected; Gateway read-back matched 1; DB cleanup deleted 1 and remaining count 0.
```

Scope:
- Frontend only.
- No backend changes; backend/Gateway create patient route already exists.
- No new Figma file or visual redesign.
- No patient PII/sensitive fields on create; insurance/emergency/medical background stay in the existing edit page with audit reason.

Runtime note:
- Real smoke used gitignored SSH/runtime env from `deploy.local.ps1`; no host, tenant GUID, key path, or connection string was written to docs.
- Local `5018` SSH tunnel and Vite dev server were stopped after smoke.

## Previous Slice Plan - FE-CAD-PAT-CREATE-01

Scope:
- Frontend only.
- Add `createPatient` to shared/clinic operations clients.
- Replace the `/patients` CTA placeholder with a compact production create form on the existing page; keep current layout and Figma-derived surface.
- No new mock fallback implementation; if no real API client is configured, create action fails clearly instead of adding mock-only behavior.

Agents:
- Lead + Frontend + QA + Documentation.

Allowed files:
- Modify: `frontend/packages/api-client/src/clinicOperationsClient.ts`
- Modify: `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- Modify: `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- Docs after verify: `docs/current-task.frontend.md`, `docs/current-task.md`, `temp/plan.frontend.md`

Out of scope:
- No backend changes; backend/Gateway create patient route already exists.
- No new Figma file or visual redesign.
- No patient PII/sensitive fields on create; insurance/emergency/medical background stay in the existing edit page with audit reason.
- No real UI smoke marked Done unless backend services and real tenant env are available.

Acceptance criteria:
- `ClinicOperationsClient` exposes `createPatient(request: CreatePatientRequest): Promise<Patient>` in package and app wrapper.
- API client posts the `CreatePatientRequest` body to `/api/tenants/{tenantId}/patients/` and adapts the created patient response.
- `/patients` CTA opens an inline create form, validates required name/phone/gender/date fields through HTML controls, saves through `clinicOperationsClient.createPatient`, inserts/selects the returned patient, and reports success/error state.
- `npm run typecheck` and `npm run build` under `frontend` PASS.

Verify plan:
```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```


## Completed Runtime Slice

**FE-CAD-PAT-AUDIT-01**: Done/Verified local + real UI smoke 2026-05-21.

Implemented:
- `UpdatePatientInsuranceRequest`, `UpdatePatientEmergencyContactRequest`, and `UpdatePatientMedicalBackgroundRequest` now carry `auditReason`.
- Package API client forwards `auditReason` to Customer patient sensitive-write endpoints.
- Clinic Admin `/patients/:patientId/edit` uses a stable audit reason for insurance, emergency contact, and medical-background save actions.
- Type-test updated for the new request contract.

Verify:
```txt
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired restore/build/test PASS 298/298.
Backend server-test Gateway smoke PASS for sensitive writes with auditReason, guard negatives, audit rows, and raw DB encryption.
Real UI smoke PASS: /patients/:patientId/edit via Vite proxy + Gateway server-test shows API-backed, saves insurance/emergency/history/allergy with audit reason, API read-back YES, audit rows 4, raw DB encrypted YES, cleanup PASS.
```

**FE-CAD-PAT-MEDICAL-01**: Done/Verified source/typecheck/build + server-test 2026-05-21.

Implemented:
- Shared `PatientMedicalBackground` and `UpdatePatientMedicalBackgroundRequest`.
- Package API client `updatePatientMedicalBackground` maps nested FE form to backend flat medical-background payload.
- Clinic Admin operations wrapper/mock fallback.
- `/patients/:patientId/edit` history/allergy tabs editable and saved through operations client.

Verify:
```txt
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired restore/build/test PASS 296/296.
Server-test medical-background smoke PASS through Gateway: create 201, update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
```

## Other Completed Frontend Slices

- Patient core update, insurance, and emergency wiring are Done/Verified.
- Owner Admin onboarding wizard and tenant billing detail are Done/Verified mock visual/source.
- Owner Admin final a11y sweep is Done/Verified source/typecheck/build.

## Commit Plan

1. FE-CAD-PAT-MEDICAL-01 frontend wiring.
2. FE-CAD-PAT-AUDIT-01 frontend auditReason wiring.
3. Owner Admin backend services or new V3 frame when approved.

No push unless owner asks.

## Blockers / Caveats

- Owner onboarding/billing stay UI draft/read-only until backend services exist.
- Keep active docs concise; do not paste full smoke transcripts or old wave logs here.

## Verify Plan Before Final Report

```powershell
git diff --check
cd frontend
npm run typecheck
npm run build
```

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
