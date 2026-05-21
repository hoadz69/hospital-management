# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**BE-CUS-PATIENT-MEDICAL-01**: Done/Verified local + server-test; patient medical history/allergy persistence contract.

## Completed Runtime Slice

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
3. Field-level encryption/audit contract when approved.
4. ACME staging env fill/readiness if real operator values exist.

No push unless owner asks.

## Blockers / Caveats

- Field-level encryption write and audit contracts remain pending.
- ACME staging still blocked by missing real gitignored operator values and must not generate account/cert material until readiness is green.
- GitNexus detect-changes can report HIGH/CRITICAL while full worktree is dirty across multiple slices; verify each commit scope before committing.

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
