# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-05-21

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`.

## Active State

- **FE-OA-ONBOARDING-OPERATIONS-01**: Done/Verified source/typecheck/build + real UI/API smoke. Owner Admin onboarding wizard now creates the tenant through the existing real Tenant API, then queues verified Gateway onboarding operation-intent APIs for selected template, logo metadata, custom domain, and Clinic Admin invite. No new frontend test/type-test/mock-test files and no new mock fallback were added.
- **FE-OA-BILLING-OPERATIONS-01**: Done/Verified source/typecheck/build + real UI/API smoke. Owner Admin tenant billing detail now wires Export, Send reminder, Change plan, and Suspend for non-payment buttons to the verified Billing operation-intent Gateway APIs, shows queued operation status, and refreshes/list-counts operation intents for the tenant. No new frontend type-test/contract-test/mock-test files and no new mock fallback were added.
- **FE-OA-BILLING-READMODEL-SOURCE-01**: Done/Verified source/typecheck/build. Owner Admin tenant billing detail now distinguishes Billing Service `source=read-model` from legacy `contract-stub`: `read-model` shows a success `SQL read-model` pill and copy says persisted SQL read model is backing the page while payment provider/webhook/PDF/email side effects remain future work. No new frontend type-test/contract-test/mock-test files and no new mock fallback were added.
- **FE-OA-BILLING-API-01**: Done/Verified source/typecheck/build + local real UI/API smoke. Owner Admin tenant billing detail calls the real Gateway Billing contract `GET /api/owner/tenants/{tenantId}/billing` through a new Owner Billing API client and renders API-backed MRR, outstanding, invoice/payment/plan-change/usage data. UI keeps the tenant display name from existing tenant detail when available and still handles legacy `API contract-stub`/read-only responses. Owner Billing and Tenant clients allow empty `VITE_API_BASE_URL` for same-origin Vite proxy smoke.
- **FE-CAD-PAT-AUDIT-01**: Done/Verified local + real UI smoke. Shared patient update request types now include `auditReason`; Clinic Admin patient edit supplies a stable audit reason for insurance, emergency-contact, and medical-background writes; package API client sends `auditReason` to backend sensitive-write endpoints. UI layout unchanged.
- **FE-CAD-PAT-CREATE-01**: Done/Verified source + real UI/API smoke. Clinic Admin patient list opens an inline create form from the existing CTA, calls `clinicOperationsClient.createPatient`, and package API client posts to Customer `POST /patients` in real mode. No new frontend type-test/contract-test/mock-test files and no new mock fallback implementation remain in the diff. Real smoke through Vite proxy + server-test Gateway returned GET `200`, POST create `201`, UI selected the created patient, Gateway read-back matched, and DB cleanup removed the smoke row.
- **FE-CAD-APT-CREATE-01**: Done/Verified source + real UI/API smoke. Clinic Admin appointment calendar now opens an inline create form from the existing toolbar, calls `clinicOperationsClient.createAppointment`, and posts to Booking `POST /appointments` in real mode. No new frontend type-test/contract-test/mock-test files and no new mock fallback implementation were added. Real smoke through Vite proxy + server-test Gateway returned GET `200`, POST create `201`, UI selected the created appointment, Gateway read-back matched, and DB cleanup removed the smoke row.
- **FE-CAD-STAFF-SCHEDULE-UI-01**: Done/Verified source + real UI/API smoke. Clinic Admin staff schedule Save now calls `clinicOperationsClient.updateStaffSchedule`, updates the selected staff row, and shows success/error state. No new frontend type-test/contract-test/mock-test files were added. Real smoke through Vite proxy + server-test Gateway returned GET staff `200`, PUT schedule `200`, UI success, Gateway read-back matched, and DB cleanup removed the smoke staff row.
- **FE-CAD-PAT-EMERGENCY-01**: Done/Verified source/typecheck/build + backend server-test. Shared types/API client/Clinic Admin operations client expose `PatientEmergencyContact`, `UpdatePatientEmergencyContactRequest`, and `updatePatientEmergencyContact`. `/patients/:patientId/edit` emergency tab is editable and saves through the operations client.
- **FE-CAD-PAT-MEDICAL-01**: Done/Verified source/typecheck/build. Shared types/API client/Clinic Admin operations client expose `PatientMedicalBackground`, `UpdatePatientMedicalBackgroundRequest`, and `updatePatientMedicalBackground`. `/patients/:patientId/edit` history/allergy tabs are editable and save through the operations client.
- **FE-CAD-PAT-INSURANCE-01**: Done/Verified source/typecheck/build + backend server-test. Shared types/API client/Clinic Admin operations client expose `PatientInsurance`, `UpdatePatientInsuranceRequest`, and `updatePatientInsurance`. Insurance tab is editable and saves through the operations client.
- **FE-CAD-PAT-UPDATE-01**: Done/Verified source/typecheck/build + backend server-test. Core fields save through `updatePatient`.
- **FE-OA-ONBOARDING-WIZARD-01 / FE-OA-BILLING-DETAIL-01 / FE-OA-FINAL-A11Y-SWEEP-01**: Done/Verified. Onboarding and billing remain explicit UI draft/read-only where backend contracts are absent.
- Current tracked UI/Figma scope reached 42/42 in `docs/project-progress.md`.
- Backend sensitive-write encryption/audit contract is verified local + server-test; FE `auditReason` wiring is verified by real UI smoke.

## Verify Snapshot

```txt
FE-OA-ONBOARDING-OPERATIONS-01 verify PASS: no new frontend test/type-test/mock-test files; git diff --check PASS with LF/CRLF warnings only; frontend typecheck PASS; frontend build PASS. Real UI/API smoke PASS via Vite proxy + SSH tunnel to server-test Gateway after BE-OA-ONBOARDING-CONTRACTS-01 deploy: `/owner/tenants/onboard` created tenant 201, queued admin-invite/template/logo/custom-domain operation intents 202/202/202/202, listed operation requests 200, DB operation count 4, cleanup deleted operation/tenant rows 4/1. Console only favicon 404 and pre-existing Vue compiler warning noise.
FE-OA-BILLING-OPERATIONS-01 verify PASS: no new frontend test/type-test/mock-test files; git diff --check PASS with LF/CRLF warnings only; frontend typecheck PASS; frontend build PASS. Real UI/API smoke PASS via Vite proxy + SSH tunnel to server-test Gateway after BE-BIL-OPERATIONS-01 deploy: seeded one temporary Billing read-model tenant/invoice, `/clinics/:tenantId/billing` showed `SQL read-model`, Export queued, Send reminder queued, Change plan queued, Suspend review queued, UI operation count reached 4, DB operation row count 4, cleanup deleted operation/invoice/summary rows `4/1/1`. Tenant detail side request returned 404 because the smoke tenant existed only in Billing read-model; page degraded to tenant GUID and Billing operation flow remained API-backed.
FE-OA-BILLING-READMODEL-SOURCE-01 verify PASS: git diff --check PASS with LF/CRLF warnings only; frontend typecheck PASS; frontend build PASS; GitNexus detect LOW.
FE-OA-BILLING-API-01 verify PASS: git diff --check PASS with LF/CRLF warnings only; frontend typecheck PASS; frontend build PASS; GitNexus detect-changes LOW. Local real UI/API smoke PASS with deploy.local.ps1 loaded, Billing 5033 + Gateway 5018 + Owner Admin Vite 5185 via Vite proxy: Gateway billing API 200 source contract-stub, Playwright saw `/api/owner/tenants/{tenantId}/billing` 200 and UI text `API-backed: Billing Service đang trả read-only contract-stub`. Tenant detail side request returned 500 because Tenant Service was not started in this narrow smoke; page degraded to tenant GUID and Billing data remained API-backed. Temporary processes were stopped after smoke.
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired verify PASS: restore/build/test 298/298.
Backend sensitive-write local tests PASS: CustomerService.Tests 35/35.
FE-CAD-PAT-AUDIT-01 real UI smoke PASS: /patients/:patientId/edit API-backed, insurance/emergency/history/allergy saves through Gateway, API read-back YES, audit rows 4, raw DB encrypted YES, cleanup PASS.
FE-CAD-PAT-CREATE-01 verify PASS: no new FE tests/type-tests/mock tests; git diff --check PASS with LF/CRLF warnings only; frontend typecheck/build PASS; GitNexus detect MEDIUM expected frontend client/page flow; real UI/API smoke PASS through Vite proxy + server-test Gateway GET 200, POST 201, UI selected created patient, Gateway read-back 1, DB cleanup deleted 1 and remaining 0.
FE-CAD-APT-CREATE-01 verify PASS: no new FE tests/type-tests/mock tests; git diff --check PASS with LF/CRLF warnings only; frontend typecheck/build PASS; real UI/API smoke PASS through Vite proxy + server-test Gateway GET appointments 200, POST create 201, UI inserted/selected appointment, Gateway read-back 1, DB cleanup deleted 1 and remaining 0.
FE-CAD-STAFF-SCHEDULE-UI-01 verify PASS: no new FE tests/type-tests/mock tests; git diff --check PASS with LF/CRLF warnings only; frontend typecheck/build PASS; real UI/API smoke PASS through Vite proxy + server-test Gateway GET staff 200, PUT schedule 200, UI success, Gateway read-back 1 schedule, DB cleanup deleted 1 and remaining 0.
Server-test patient medical-background smoke PASS through Gateway.
Server-test patient emergency smoke PASS through Gateway.
```

## Blockers / Caveats

- Owner onboarding template/logo/custom-domain/email invite now queues provider-free backend operation-intents; real template/media/domain/invite side effects remain future backend worker/provider work.
- Owner billing now supports Billing Service `read-model` responses and provider-free operation intents, but payment provider/webhook/PDF/email workers and real tenant suspension side effects remain backend future work.
- No push unless owner asks.

## Next

1. Later backend worker/provider slices for onboarding template mutation, logo storage, custom-domain DNS/ACME, and Clinic Admin invite delivery.
2. Later backend billing provider/webhook/PDF/email worker slice when approved.
3. New V3 frame or next approved Clinic Admin API/UI slice.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
