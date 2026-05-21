# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**No active implementation slice approved.**

Next backend decision:
- ACME staging can resume only after real gitignored operator values exist: ACME account email, non-placeholder tenant GUID, public HTTP-01 host/header, issuer/store env.
- Otherwise choose the next approved Customer/Clinic Admin API slice and write scope/files/acceptance/verify here before coding.

## Completed Runtime Slice

**BE-CUS-PATIENT-SECURITY-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer sensitive write contract now requires `auditReason` on insurance, emergency-contact, and medical-background updates.
- ASP.NET Data Protection field protector encrypts PII fields before repository persistence and unprotects encrypted/legacy plaintext reads.
- Migration `0005_create_patient_sensitive_field_audit_logs.sql` creates tenant-scoped audit log table.
- Repository writes patient update + audit row in one transaction.
- Frontend paired contract sends `auditReason` from Clinic Admin patient edit real API requests.

Verify:
```txt
CustomerService.Tests PASS 35/35.
Backend restore/build/test PASS 298/298.
Frontend typecheck/build PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect-changes HIGH: expected Customer patient endpoint/repository flows plus GitNexus metadata changed.
Server-test PASS: Customer Service publish/restart; migrations 0001..0005 apply; Gateway smoke create 201, insurance update 200, emergency update 200, medical update 200, get 200, read-back YES, missing auditReason 400, missing tenant 400, tenant mismatch 403, wrong role 403, audit rows 3, raw DB encrypted YES, cleanup PASS.
```

**BE-CUS-PATIENT-MEDICAL-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer migration `0004_add_patient_medical_background_fields.sql`.
- Patient fields: medical history chronic/surgeries/family and allergy drug/food/environmental.
- Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/medical-background`.
- API Gateway forward-only route/client.

Verify:
```txt
CustomerService.Tests PASS 33/33.
ApiGateway.Tests PASS 79/79.
Backend restore/build/test PASS 296/296.
Docker compose config PASS.
Server-test PASS after runtime publish/restart: migration apply/schema 6, create 201, medical update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
```

## Commit Plan

1. BE-CUS-PATIENT-MEDICAL-01 backend contract.
2. FE-CAD-PAT-MEDICAL-01 frontend wiring for history/allergy tabs.
3. BE-CUS-PATIENT-SECURITY-01 backend + frontend contract follow-up.
4. ACME staging env fill/readiness if real operator values exist.

No push unless owner asks.

## Blockers / Caveats

- Production/staging Data Protection key-ring persistence decision remains pending before production use.
- ACME staging still blocked by missing real gitignored operator values and must not generate account/cert material until readiness is green.
- GitNexus detect-changes can report HIGH/CRITICAL while full worktree is dirty across multiple slices; verify each commit scope before committing.

Latest ACME gate evidence 2026-05-21:
```txt
prepare-acme-staging-env.ps1 -Strict: FAIL because account email missing, VITE_CLINIC_TENANT_ID placeholder, ACME_HTTP01_PUBLIC_HOST missing.
check-acme-staging-readiness.ps1 -Strict: FAIL; runtime mounts/shared challenge probe PASS; preflight/account-key-path/public-reachability fail on missing env. ACME call and certificate generation SKIPPED.
```

## Verify Plan Before Final Report

```powershell
git diff --check
gitnexus detect-changes --scope all
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
cd frontend; npm run typecheck; npm run build
```

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
