# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**No active implementation slice approved.**

Next frontend decision:
- New V3 frame only when owner/Lead approves a concrete frame/slice.
- Next Clinic Admin API/UI slice must define scope/files/acceptance/verify here before coding.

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
