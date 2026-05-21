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
| Backend/DevOps | Billing SQL-backed read model for Owner Admin is Done/Verified local + server-test. New proposed `BE-BIL-OPERATIONS-PLAN-01` lead-plan is written for provider-free billing operation intents: export request, reminder request, plan-change request, suspension review request, and list operation requests. Previous Billing contract-stub + Gateway forward route remains committed/verified. Customer Service Data Protection key-ring persistence Done/Verified local + server-test restart smoke. Patient sensitive-write encryption/audit contract Done/Verified local + server-test. ACME HTTP-01 readiness tooling through BE-DOM-SSL-38 Done/Verified; latest readiness gate FAIL only because operator values are missing. Catalog staff update/schedule Done/Verified server-test. | `BE-BIL-OPERATIONS-PLAN-01` needs owner approval before implementation because it adds command APIs and migration `0002`. ACME staging needs real gitignored operator values. Production/staging Data Protection key-ring path still needs operator-owned mounted path decision before production rollout. | Approve/implement `BE-BIL-OPERATIONS-PLAN-01`, ACME staging after values exist, or next approved Customer/Clinic Admin API slice. |
| Frontend | Owner Admin tenant billing detail is wired to real Gateway Billing and now labels Billing Service `source=read-model` as `SQL read-model` instead of contract-stub. Clinic Admin staff schedule Save, appointment create, and patient create are wired to real APIs and real UI/API smoke is Done/Verified. Patient edit sends `auditReason` for insurance/emergency/medical sensitive writes and real UI/API smoke is Done/Verified. Core, insurance, emergency, and medical tabs wired. Owner Admin onboarding and final a11y sweep Done/Verified. Current tracked UI/Figma scope complete. | Owner onboarding template/logo/custom-domain/email invite remains draft until backend contracts exist. Billing payment lifecycle/export/reminder/change-plan/suspend remains backend future work. | Next approved V3/API/UI slice, or billing payment lifecycle/export/reminder slice when approved. |
| Docs/Workflow | Active docs re-compressed per `temp/codex-token-workflow-audit.md`. | None. | Keep active files concise; archive only distilled history. |

## Verify Gan Nhat

- BE-CUS-PATIENT-EMERGENCY-01 / FE-CAD-PAT-EMERGENCY-01: migration `0003`, Customer route, API Gateway forward, FE shared/API/client wiring. Verify PASS: backend restore/build/test `290/290`, frontend typecheck/build, server-test smoke create `201`, emergency update `200`, get `200`, read-back YES, missing tenant `400`, tenant mismatch `403`, wrong role `403`, cleanup PASS.
- BE-CUS-PATIENT-MEDICAL-01 / FE-CAD-PAT-MEDICAL-01: migration `0004`, Customer medical-background route, API Gateway forward, FE shared/API/client/mock/page wiring. Verify PASS: CustomerService.Tests `33/33`, ApiGateway.Tests `79/79`, backend restore/build/test `296/296`, frontend typecheck/build, docker compose config PASS, server-test migration apply/schema `6`, smoke create `201`, medical update `200`, get `200`, read-back YES, missing tenant `400`, tenant mismatch `403`, wrong role `403`, cleanup PASS.
- BE-CUS-PATIENT-SECURITY-01 / FE-CAD-PAT-AUDIT-01: Customer sensitive writes require `auditReason`, encrypt PII fields with Data Protection before persistence, write `customer.patient_sensitive_field_audit_logs`, and FE sends `auditReason` from `/patients/:patientId/edit`. Verify PASS local: CustomerService.Tests `35/35`, backend restore/build/test `298/298`, frontend typecheck/build, git diff --check PASS. Server-test PASS: publish Customer Service, apply migrations `0001..0005`, Gateway smoke create `201`, insurance/emergency/medical updates `200`, get `200`, read-back YES, missing audit reason `400`, missing tenant `400`, tenant mismatch `403`, wrong role `403`, audit rows `3`, raw DB encrypted YES, cleanup PASS.
- BE-CUS-DP-KEYRING-01: Customer Service Data Protection key-ring persistence verify PASS: targeted tests `10/10`, backend restore/build/test `308/308`, git diff --check PASS with LF/CRLF warnings only, GitNexus detect LOW. Server-test restart smoke PASS: publish Customer Service, configure runtime key-ring outside repo, restart Customer Service, Gateway list `200`, create patient `201`, insurance update `200`, raw DB encrypted YES, key files `1`, restart Customer Service again, get `200`, read-back YES, audit rows `1`, cleanup PASS.
- BE-BIL-TENANT-DETAIL-CONTRACT-01: Billing Service read-only Owner Admin contract-stub + Gateway forward route/client. Verify PASS: BillingService.Tests `6/6`, ApiGateway billing focused tests `4/4`, backend restore PASS, backend build PASS `0` warnings/errors, backend test PASS `318/318`, `git diff --check` PASS with LF/CRLF warnings only, GitNexus detect LOW. Runtime smoke PASS local: Billing health `200`, Gateway health `200`, Gateway billing GET `200`, source `contract-stub`, invoices `1`, payments `1`, usage `2`.
- BE-BIL-PERSISTENCE-01 verify PASS: migration `0001_create_billing_read_model.sql`, Dapper repository, handler repository-backed read model, missing read model `404`, config fail-fast, Dapper timestamptz mapping regression. Verify PASS: BillingService.Tests `12/12`, backend restore/build/test `324/324`, docker compose config PASS, `git diff --check` PASS with LF/CRLF warnings only, GitNexus detect LOW/no changes detected after focused fix. Server-test smoke PASS: migration apply, seed counts `1/1/1/1/1`, Billing health `200`, Gateway health `200`, Gateway seeded tenant `200` source `read-model`, planCode `enterprise`, invoices `1`, payments `1`, usage `1`, missing row `404`, missing role `403`, wrong role `403`, seed cleanup counts `0/0/0/0/0`.
- BE-BIL-OPERATIONS-PLAN-01 lead-plan written: provider-free Billing operation intents for Owner Admin actions; implementation blocked on owner approval.
- FE-OA-BILLING-READMODEL-SOURCE-01 verify PASS: Owner Billing page now has source-aware copy/pill for `read-model` vs `contract-stub`; no new frontend type-test/contract-test/mock-test files; frontend typecheck/build PASS; `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect LOW.
- FE-OA-BILLING-API-01: Owner Admin `/clinics/:tenantId/billing` calls Gateway `GET /api/owner/tenants/{tenantId}/billing` via new Owner Billing API client, renders API-backed `contract-stub` data, and keeps action buttons UI-only. Verify PASS: frontend typecheck/build, `git diff --check` PASS with LF/CRLF warnings only, GitNexus detect LOW. Local UI/API smoke PASS via Vite proxy: billing request `200`, UI shows `API-backed` contract-stub; tenant detail side request `500` because Tenant Service was not started in this narrow smoke, page degraded to tenant GUID.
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
