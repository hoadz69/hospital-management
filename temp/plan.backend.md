# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**Commit split + docs token cleanup**: owner requested finishing the in-flight patient emergency task, committing code by function, and re-optimizing active current/plan files per `temp/codex-token-workflow-audit.md`.

## Completed Runtime Slice

**BE-CUS-PATIENT-EMERGENCY-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer migration `0003_add_patient_emergency_contact_fields.sql`.
- Customer entity/repository/handler/endpoint for emergency contact fields.
- API Gateway forward-only route/client.
- FE shared/API/client wiring is paired with frontend lane.

Verify:
```txt
CustomerService targeted tests PASS.
ApiGateway targeted tests PASS.
Backend restore/build/test PASS 290/290.
Frontend typecheck/build PASS.
Server-test migration/redeploy PASS.
Gateway smoke PASS: create 201, update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
```

## Commit Plan

1. Patient profile persistence contracts: Customer/API Gateway/Clinic Admin patient core+insurance+emergency files and migrations.
2. Owner Admin onboarding/billing UI slice.
3. ACME HTTP-01 readiness tooling and runtime scaffold.
4. Docs/workflow token cleanup and active handoff files.

No push unless owner asks.

## Blockers / Caveats

- Patient history/allergy/encryption/audit contracts remain pending.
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
