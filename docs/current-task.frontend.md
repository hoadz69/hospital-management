# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-05-21

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`.

## Active State

- **FE-CAD-PAT-EMERGENCY-01**: Done/Verified source/typecheck/build + backend server-test. Shared types/API client/Clinic Admin operations client expose `PatientEmergencyContact`, `UpdatePatientEmergencyContactRequest`, and `updatePatientEmergencyContact`. `/patients/:patientId/edit` emergency tab is editable and saves through the operations client.
- **FE-CAD-PAT-MEDICAL-01**: Done/Verified source/typecheck/build. Shared types/API client/Clinic Admin operations client expose `PatientMedicalBackground`, `UpdatePatientMedicalBackgroundRequest`, and `updatePatientMedicalBackground`. `/patients/:patientId/edit` history/allergy tabs are editable and save through the operations client.
- **FE-CAD-PAT-INSURANCE-01**: Done/Verified source/typecheck/build + backend server-test. Shared types/API client/Clinic Admin operations client expose `PatientInsurance`, `UpdatePatientInsuranceRequest`, and `updatePatientInsurance`. Insurance tab is editable and saves through the operations client.
- **FE-CAD-PAT-UPDATE-01**: Done/Verified source/typecheck/build + backend server-test. Core fields save through `updatePatient`.
- **FE-OA-ONBOARDING-WIZARD-01 / FE-OA-BILLING-DETAIL-01 / FE-OA-FINAL-A11Y-SWEEP-01**: Done/Verified. Onboarding and billing remain explicit UI draft/read-only where backend contracts are absent.
- Current tracked UI/Figma scope reached 42/42 in `docs/project-progress.md`.
- Backend medical-background contract exists for patient history/allergy fields; FE wiring is complete locally.

## Verify Snapshot

```txt
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired verify PASS: restore/build/test 296/296.
Server-test patient emergency smoke PASS through Gateway.
```

## Blockers / Caveats

- Field-level encryption write and audit log still need backend/product contracts.
- Medical-background real server smoke still pending until backend migration `0004` is applied in runtime env.
- Owner onboarding template/logo/custom-domain/email invite remains draft until template/media/domain/invite contracts exist.
- Owner billing remains read-only until billing-service contracts exist.
- No push unless owner asks.

## Next

1. Commit FE-CAD-PAT-MEDICAL-01 frontend wiring slice as requested by owner.
2. Frontend follow-up: medical-background real smoke after runtime migration, or new V3 frame.
3. Keep active frontend docs concise; archive cold history only.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
