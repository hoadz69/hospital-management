# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-05-21

File nay chi giu trang thai Backend/DevOps hien tai de resume nhanh. Chi tiet plan active nam trong `temp/plan.backend.md`. History cu nam trong `docs/archive/backend-history-2026-05.md` va `temp/archive/plan.backend.history.md`.

## Active State

- **BE-CUS-PATIENT-EMERGENCY-01**: Done/Verified local + server-test. Added migration `0003_add_patient_emergency_contact_fields.sql`, Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/emergency-contact`, API Gateway forward route/client, and FE client/types. Server-test smoke PASS create `201`, update `200`, get `200`, read-back YES, guard negatives `400/403/403`, cleanup PASS.
- **BE-CUS-PATIENT-INSURANCE-01**: Done/Verified local + server-test. Added migration `0002_add_patient_insurance_fields.sql`, Customer insurance route, API Gateway forward route/client, and FE client/types. Server-test smoke PASS create `201`, update `200`, get `200`, read-back YES, guard negatives PASS, cleanup PASS.
- **BE-CUS-PATIENT-UPDATE-01**: Done/Verified local + server-test. Core patient fields update route/client works through Gateway with tenant/role guards.
- **BE-DOM-SSL-21..38**: Done/Verified ACME HTTP-01 scaffold/readiness tooling. Runtime mounts, public reachability probe, account-key path check, nginx reload dry-run, env helper, and Unix traversal hardening are ready. Real ACME staging remains blocked by missing real gitignored operator values.
- **BE-CAT-STAFF-UPDATE-01 / BE-CAT-STAFF-SCHEDULE-01**: Done/Verified server-test. Staff update plus schedule/assigned-services contracts available through Gateway.

## Verify Snapshot

```txt
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS: 290/290, build 0 warnings/errors.
Frontend typecheck/build PASS for paired client wiring.
Server-test patient emergency smoke PASS: create 201, update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
GitNexus detect-changes risk critical because full dirty worktree spans multiple backend/frontend/docs slices; latest focused patient slice verified independently.
```

## Blockers / Caveats

- Patient history, allergies, field-level encryption write, and audit log contracts are still pending.
- ACME staging still needs real local gitignored env: ACME account email, non-placeholder tenant GUID, public HTTP-01 host/header, issuer/store paths.
- No real ACME account key/certificate material, ACME CA call, or edge reload has been applied.
- No push unless owner asks.

## Next

1. Commit current work by function as requested by owner.
2. Backend follow-up: patient history/allergy contract, or ACME staging env fill/readiness if real operator values exist.
3. Keep docs/current/plan short; move only cold history to archive.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
