# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-05-21

File nay chi giu trang thai Backend/DevOps hien tai de resume nhanh. Chi tiet plan active nam trong `temp/plan.backend.md`. History cu nam trong `docs/archive/backend-history-2026-05.md` va `temp/archive/plan.backend.history.md`.

## Active State

- **BE-OA-ONBOARDING-CONTRACTS-01**: Done/Verified local + server-test. Adds provider-free onboarding operation-intent APIs for Owner Admin follow-up actions: template apply request, logo upload metadata request, custom-domain request, Clinic Admin invite request, and list operation requests. Tenant Service persists auditable tenant-scoped operation rows without file upload, email send, DNS/ACME, Website CMS/template mutation, or Identity side effects. API Gateway is forward-only.
- **BE-BIL-OPERATIONS-01**: Done/Verified local + server-test. Adds provider-free operation-intent APIs for Owner Admin billing actions: export request, reminder request, plan-change request, suspension review request, and list operation requests. Billing Service persists auditable tenant-scoped operation rows without Stripe/VNPay, PDF generation, email send, webhook, or tenant suspension side effects. Server-test applied migration `0002`, published/restarted Billing Service + API Gateway, verified all operation routes through Gateway, guard negatives, and cleanup.
- **BE-BIL-PERSISTENCE-01**: Done/Verified local + server-test. Billing Service now has SQL-backed read-model source: migration `0001_create_billing_read_model.sql`, application port `ITenantBillingReadModelRepository`, Dapper/Npgsql repository for `billing.*`, handler no longer fabricates contract-stub data, endpoint maps missing read model to `404`, and infrastructure fail-fast validates `ConnectionStrings:BillingDb` or `CLINICSAAS_BILLING_POSTGRESQL`. Server-test applied migration, seeded a dev read-model row, restarted Billing Service and API Gateway with internal `BILLING_SERVICE_URL`, verified Gateway `200 source=read-model`, missing row `404`, missing/wrong Owner role `403`, then cleaned seed rows.
- **BE-BIL-TENANT-DETAIL-CONTRACT-01**: Done/Verified local + runtime smoke. Added first Billing Service Clean Architecture shell and read-only Owner Admin contract-stub `GET /api/owner/tenants/{tenantId}/billing`, shared `ClinicSaaS.Contracts.Billing` response DTOs, API Gateway forward-only route/client, and focused service/gateway tests. Billing Service startup now registers tenant context accessor required by RBAC placeholder middleware. Scope is explicitly contract-stub/no persistence: no Stripe/VNPay, payment capture, card/PII storage, cross-service DB read, or billing migrations.
- **BE-CUS-DP-KEYRING-01**: Done/Verified local + server-test. Customer Service now supports opt-in ASP.NET Data Protection key-ring persistence via `CustomerService:DataProtection:KeyRingPath` / `CustomerService__DataProtection__KeyRingPath`, keeps previous behavior when unset, creates configured key-ring directory, and fails fast for unsafe placeholder/relative/whitespace paths. Server-test runtime was published/restarted with a non-repo key-ring path; sensitive patient field read-back remains valid after restart.
- **BE-CUS-PATIENT-SECURITY-01**: Done/Verified local + server-test. Customer patient sensitive writes now require `auditReason`, protect insurance/emergency/medical-background fields with ASP.NET Data Protection before persistence, read legacy plaintext/encrypted values through repository unprotect, and write `customer.patient_sensitive_field_audit_logs` in the same repository transaction via migration `0005`.
- **BE-CUS-PATIENT-MEDICAL-01**: Done/Verified local + server-test. Added migration `0004_add_patient_medical_background_fields.sql`, Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/medical-background`, repository/handler fields for medical history + allergies, and API Gateway forward route/client. Server-test smoke PASS create `201`, update `200`, get `200`, read-back YES, guard negatives `400/403/403`, cleanup PASS.
- **BE-CUS-PATIENT-EMERGENCY-01**: Done/Verified local + server-test. Added migration `0003_add_patient_emergency_contact_fields.sql`, Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/emergency-contact`, API Gateway forward route/client, and FE client/types. Server-test smoke PASS create `201`, update `200`, get `200`, read-back YES, guard negatives `400/403/403`, cleanup PASS.
- **BE-CUS-PATIENT-INSURANCE-01**: Done/Verified local + server-test. Added migration `0002_add_patient_insurance_fields.sql`, Customer insurance route, API Gateway forward route/client, and FE client/types. Server-test smoke PASS create `201`, update `200`, get `200`, read-back YES, guard negatives PASS, cleanup PASS.
- **BE-CUS-PATIENT-UPDATE-01**: Done/Verified local + server-test. Core patient fields update route/client works through Gateway with tenant/role guards.
- **BE-DOM-SSL-21..38**: Done/Verified ACME HTTP-01 scaffold/readiness tooling. Runtime mounts, shared challenge probe, account-key path check, nginx reload dry-run, env helper, and Unix traversal hardening are ready. Latest ACME staging readiness recheck still FAILS only because real gitignored operator values are missing.
- **BE-CAT-STAFF-UPDATE-01 / BE-CAT-STAFF-SCHEDULE-01**: Done/Verified server-test. Staff update plus schedule/assigned-services contracts available through Gateway.

## Verify Snapshot

```txt
BE-OA-ONBOARDING-CONTRACTS-01 verify PASS: TDD RED/GREEN TenantService handler + endpoint tests and ApiGateway client + endpoint tests; TenantService.Tests PASS 91/91; ApiGateway.Tests PASS 91/91; git diff --check PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 345/345; docker compose config PASS; GitNexus detect-changes MEDIUM expected Tenant/Gateway flow plus pre-existing AGENTS/CLAUDE metadata. Server-test PASS after loading deploy.local.ps1 in-session: migration 0006 applied, publish/restart Tenant Service + Gateway, health 200/200, Gateway POST template/logo/domain/invite all 202, GET operation-requests count 4, missing Owner role 403, missing logoFileName 400, cleanup DELETE 4.
BE-BIL-OPERATIONS-01 verify PASS: RED/GREEN added Gateway operation-list route test; BillingService focused tests PASS 13/13; ApiGateway focused tests PASS 7/7; git diff --check PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 333/333; docker compose config PASS; GitNexus detect-changes MEDIUM expected Billing Gateway/Service flow. Server-test PASS after loading deploy.local.ps1 in-session: migration 0002 applied, publish/restart Billing Service + Gateway, health 200/200, Gateway POST export/reminder/plan-change/suspension all 202, GET operation-requests count 4, missing Owner role 403, missing reason 400, cleanup DELETE 4.
BE-BIL-PERSISTENCE-01 verify PASS: TDD RED/GREEN for handler repository-backed data + missing read model, endpoint missing read model 404, DI fail-fast/registration, SQL shape, and Dapper timestamptz mapping regression. BillingService.Tests PASS 12/12; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 324/324; docker compose config PASS; git diff --check PASS with LF/CRLF warnings only; GitNexus detect-changes LOW/no changes detected after focused fix. Server-test runtime smoke PASS after loading deploy.local.ps1 in-session: Billing migration apply PASS, seed counts summaries/invoices/payments/plan_changes/usage all 1, Billing health 200, Gateway health 200, Gateway billing seeded tenant 200 source read-model planCode enterprise invoices 1 payments 1 usage 1, missing row 404, missing Owner role 403, wrong Owner role 403, seed cleanup counts all 0.
BE-BIL-TENANT-DETAIL-CONTRACT-01 verify PASS: BillingService.Tests 6/6; ApiGateway billing focused tests 4/4; git diff --check PASS with LF/CRLF warnings only; backend restore PASS; backend build PASS 0 warnings/errors; backend test PASS 318/318; GitNexus detect-changes LOW. Runtime smoke PASS local after loading deploy.local.ps1 in-session: Billing health 200 on 5033, Gateway health 200 on 5018, Gateway GET /api/owner/tenants/{tenantId}/billing with X-Owner-Role OwnerSuperAdmin returned 200, planCode growth, source contract-stub, invoices 1, payments 1, usage 2. Temporary local processes were stopped after smoke.
BE-CUS-DP-KEYRING-01 local verify PASS: targeted CustomerDataProtectionOptionsTests 10/10; backend restore/build/test PASS 308/308; git diff --check PASS with LF/CRLF warnings only; GitNexus detect-changes LOW. Server-test restart smoke PASS: publish Customer Service, configure runtime key-ring outside repo, restart Customer Service, Gateway list 200, create patient 201, insurance update 200, raw DB encrypted YES, key files 1, restart Customer Service again, get 200, read-back YES, audit rows 1, cleanup PASS.
BE-CUS-PATIENT-SECURITY-01 local verify PASS: CustomerService.Tests 35/35; backend restore/build/test PASS 298/298; frontend paired typecheck/build PASS; git diff --check PASS with LF/CRLF warnings only; GitNexus detect-changes HIGH because Customer patient endpoint/repository flows plus GitNexus metadata changed.
BE-CUS-PATIENT-SECURITY-01 server-test PASS: Customer Service published/restarted; customer migrations 0001..0005 applied; Gateway smoke create 201, insurance update 200, emergency update 200, medical update 200, get 200, read-back YES, missing auditReason 400, missing tenant 400, tenant mismatch 403, wrong role 403, audit rows 3, raw DB encrypted YES, cleanup PASS.
git diff --check PASS with LF/CRLF warnings only.
Backend restore/build/test PASS: 298/298, build 0 warnings/errors.
Frontend typecheck/build PASS for paired client wiring.
Server-test patient medical-background smoke PASS: migration apply/schema 6, create 201, update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
Server-test patient emergency smoke PASS: create 201, update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
Targeted medical-background tests PASS: CustomerService.Tests 33/33, ApiGateway.Tests 79/79.
Docker compose config PASS.
GitNexus detect-changes risk HIGH because full dirty worktree includes AGENTS/CLAUDE GitNexus metadata plus customer/gateway endpoint/test symbols; focused slice verified independently.
ACME staging gate recheck 2026-05-21: prepare env dry-run FAIL because account email missing, tenant id placeholder, public HTTP-01 host missing. Full readiness FAIL: preflight/account-key-path/public-reachability fail on missing env; runtime mounts and shared challenge probe PASS; ACME call/certificate generation SKIPPED.
```

## Blockers / Caveats

- Owner onboarding backend contracts are provider-free only; real template mutation, logo media storage, custom-domain DNS/ACME, and Clinic Admin invite delivery remain future worker/provider slices.
- Payment lifecycle, payment provider integration, webhook handling, PDF export, reminders, and production billing credentials remain out of scope.
- Data Protection key-ring persistence is verified on server-test. Production/staging still need an operator-owned mounted key-ring path decision before production rollout.
- ACME staging still needs real local gitignored env: ACME account email, non-placeholder tenant GUID, public HTTP-01 host/header, issuer/store paths.
- No real ACME account key/certificate material, ACME CA call, or edge reload has been applied.
- No push unless owner asks.

## Next

1. Frontend wire Owner Admin onboarding actions to verified Gateway onboarding operation-intent APIs.
2. Later worker/provider slices for template mutation, logo storage, custom-domain DNS/ACME, Clinic Admin invite delivery, or billing payment provider/webhook/PDF/email worker.
3. ACME staging env fill/readiness after real operator values exist.

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
