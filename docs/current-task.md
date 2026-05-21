# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-05-21

Dashboard tong ngan de resume. Chi tiet active:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Progress: `docs/project-progress.md`
- Cold archive: `docs/archive/**`, `temp/archive/**`

Khong doc archive trong task thuong ngay, tru khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Snapshot

| Lane | Trang thai ngan | Blocker chinh | Next |
|---|---|---|---|
| Backend/DevOps | Customer Service Data Protection key-ring persistence Done/Verified local + server-test restart smoke. Patient sensitive-write encryption/audit contract Done/Verified local + server-test; patient core/insurance/emergency/medical contracts Done/Verified local + prior server-test. ACME HTTP-01 readiness tooling through BE-DOM-SSL-38 Done/Verified; latest readiness gate FAIL only because operator values are missing. Catalog staff update/schedule Done/Verified server-test. Proposed Billing Service read-only contract slice is drafted in `temp/plan.backend.md`. | ACME staging needs real gitignored operator values: ACME account email, real tenant GUID, public HTTP-01 host, account-key/store env. Production/staging Data Protection key-ring path still needs operator-owned mounted path decision before production rollout. Billing slice needs owner/Lead approval before code. | Approve/reject `BE-BIL-TENANT-DETAIL-CONTRACT-01`, ACME staging after values exist, or next approved Customer/Clinic Admin API slice. |
| Frontend | Clinic Admin staff schedule Save, appointment create, and patient create are wired to real APIs and real UI/API smoke is Done/Verified. Patient edit sends `auditReason` for insurance/emergency/medical sensitive writes and real UI/API smoke is Done/Verified. Core, insurance, emergency, and medical tabs wired. Owner Admin onboarding/billing and final a11y sweep Done/Verified. Current tracked UI/Figma scope complete. | Owner onboarding/billing remain UI draft until backend services exist. | No active implementation slice approved. Next frontend candidate: newly approved V3 frame or next approved Clinic Admin API/UI slice. |
| Docs/Workflow | Active docs re-compressed per `temp/codex-token-workflow-audit.md`. | None. | Keep active files concise; archive only distilled history. |

## Verify Gan Nhat

- BE-CUS-PATIENT-EMERGENCY-01 / FE-CAD-PAT-EMERGENCY-01: migration `0003`, Customer route, API Gateway forward, FE shared/API/client wiring. Verify PASS: backend restore/build/test `290/290`, frontend typecheck/build, server-test smoke create `201`, emergency update `200`, get `200`, read-back YES, missing tenant `400`, tenant mismatch `403`, wrong role `403`, cleanup PASS.
- BE-CUS-PATIENT-MEDICAL-01 / FE-CAD-PAT-MEDICAL-01: migration `0004`, Customer medical-background route, API Gateway forward, FE shared/API/client/mock/page wiring. Verify PASS: CustomerService.Tests `33/33`, ApiGateway.Tests `79/79`, backend restore/build/test `296/296`, frontend typecheck/build, docker compose config PASS, server-test migration apply/schema `6`, smoke create `201`, medical update `200`, get `200`, read-back YES, missing tenant `400`, tenant mismatch `403`, wrong role `403`, cleanup PASS.
- BE-CUS-PATIENT-SECURITY-01 / FE-CAD-PAT-AUDIT-01: Customer sensitive writes require `auditReason`, encrypt PII fields with Data Protection before persistence, write `customer.patient_sensitive_field_audit_logs`, and FE sends `auditReason` from `/patients/:patientId/edit`. Verify PASS local: CustomerService.Tests `35/35`, backend restore/build/test `298/298`, frontend typecheck/build, git diff --check PASS. Server-test PASS: publish Customer Service, apply migrations `0001..0005`, Gateway smoke create `201`, insurance/emergency/medical updates `200`, get `200`, read-back YES, missing audit reason `400`, missing tenant `400`, tenant mismatch `403`, wrong role `403`, audit rows `3`, raw DB encrypted YES, cleanup PASS.
- BE-CUS-DP-KEYRING-01: Customer Service Data Protection key-ring persistence verify PASS: targeted tests `10/10`, backend restore/build/test `308/308`, git diff --check PASS with LF/CRLF warnings only, GitNexus detect LOW. Server-test restart smoke PASS: publish Customer Service, configure runtime key-ring outside repo, restart Customer Service, Gateway list `200`, create patient `201`, insurance update `200`, raw DB encrypted YES, key files `1`, restart Customer Service again, get `200`, read-back YES, audit rows `1`, cleanup PASS.
- FE-CAD-PAT-AUDIT-01 real UI smoke PASS: `/patients/:patientId/edit` via Vite proxy + Gateway server-test shows `API-backed`, UI saves insurance/emergency/history/allergy with audit reason, status messages appear, API read-back YES, audit rows `4`, raw DB encrypted YES, cleanup PASS. Only favicon 404 console noise.
- FE-CAD-PAT-CREATE-01 source + real UI/API smoke PASS: no new FE tests/type-tests/mock tests; frontend typecheck/build PASS; GitNexus detect MEDIUM expected frontend client/page flow; `/patients` create form posts through Customer Gateway in real mode; real UI/API smoke through Vite proxy + server-test Gateway returned GET `200`, POST `201`, UI selected created patient, Gateway read-back matched `1`, DB cleanup deleted `1` and remaining `0`.
- FE-CAD-APT-CREATE-01 source + real UI/API smoke PASS: no new FE tests/type-tests/mock tests; frontend typecheck/build PASS; `/appointments` create form posts through Booking Gateway; real UI/API smoke returned GET `200`, POST `201`, UI inserted/selected appointment, Gateway read-back matched `1`, DB cleanup deleted `1` and remaining `0`.
- FE-CAD-STAFF-SCHEDULE-UI-01 source + real UI/API smoke PASS: no new FE tests/type-tests/mock tests; frontend typecheck/build PASS; `/staff` Save posts through Catalog Gateway; real UI/API smoke returned GET staff `200`, PUT schedule `200`, UI success, Gateway read-back matched `1` schedule, DB cleanup deleted `1` staff and remaining `0`.
- BE-CUS-PATIENT-INSURANCE-01 / FE-CAD-PAT-INSURANCE-01: migration `0002`, Customer route, API Gateway forward, FE shared/API/client wiring. Verify PASS: backend restore/build/test `284/284`, frontend typecheck/build, server-test smoke create `201`, insurance update `200`, get `200`, read-back YES, guard negatives PASS, cleanup PASS.
- BE-CUS-PATIENT-UPDATE-01 / FE-CAD-PAT-UPDATE-01: core patient fields update route/client. Verify PASS: backend restore/build/test `278/278`, frontend typecheck/build, server-test smoke create/update/get/read-back + guard negatives PASS.
- Owner Admin onboarding/billing/a11y: source/typecheck/build PASS; UI remains explicit draft/read-only where backend contracts are absent.
- ACME HTTP-01 readiness BE-DOM-SSL-21..38: scripts/config/runtime probes Done/Verified. No real ACME account/cert material, CA call, or edge reload applied.
- ACME staging gate rechecked 2026-05-21: env dry-run FAIL (`SslCertificateIssuer__AcmeAccountEmail` missing, `VITE_CLINIC_TENANT_ID` placeholder, `ACME_HTTP01_PUBLIC_HOST` missing); readiness FAIL. Runtime mounts and shared challenge probe PASS; account key path/public reachability FAIL due missing env. ACME call and certificate material generation SKIPPED.

## Guardrail

- Khong push. Stage/commit only when owner asks; current owner did ask commit cadence for this cleanup.
- Khong ghi secret, IP server that, connection string, token, SSH key vao repo/docs/log.
- Runtime smoke phai load `deploy.local.ps1` trong cung PowerShell session.
- Tenant-owned data require tenant context; Clinic Admin only within tenant.

## Archive Index

- Backend history: `docs/archive/backend-history-2026-05.md`
- Frontend history: `docs/archive/frontend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
