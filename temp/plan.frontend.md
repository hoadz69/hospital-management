# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**FE-CAD-PAT-MEDICAL-01**: wire patient history/allergy tabs to backend medical-background API.

## Completed Runtime Slice

**FE-CAD-PAT-EMERGENCY-01**: Done/Verified source/typecheck/build + backend server-test 2026-05-21.

Implemented:
- Shared `PatientEmergencyContact` and `UpdatePatientEmergencyContactRequest`.
- Package API client `updatePatientEmergencyContact`.
- Clinic Admin operations wrapper/mock fallback.
- `/patients/:patientId/edit` emergency tab editable and saved through operations client.

Verify:
```txt
Full frontend typecheck PASS.
Full frontend build PASS.
Backend paired restore/build/test PASS 290/290.
Server-test Gateway smoke PASS for emergency contact update/read-back and guard negatives.
```

## Other Completed Frontend Slices In Dirty Worktree

- Patient core update and insurance wiring are Done/Verified.
- Owner Admin onboarding wizard and tenant billing detail are Done/Verified mock visual/source.
- Owner Admin final a11y sweep is Done/Verified source/typecheck/build.

## Commit Plan

1. Patient profile persistence contracts and Clinic Admin wiring.
2. Owner Admin onboarding/billing UI slice.
3. Docs/workflow token cleanup and active handoff files.

No push unless owner asks.

## Blockers / Caveats

- Backend medical-background contract exists; FE history/allergy wiring pending.
- Field-level encryption write and audit contracts remain pending.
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
