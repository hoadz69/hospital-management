# Prompt ngan - Full Team Clinic SaaS

Chay Full Team Mode cho repo `hospital-management`. Day la lenh hanh dong that: review commit/worktree truoc, sua neu dang sai, roi tiep tuc lam full FE + BE + DB/integration theo active plans. Xong chuc nang nao thi verify va commit rieng chuc nang do. Khong push.

## Bat dau

- Dung Superpowers neu co: `using-superpowers`, `requesting-code-review`, `writing-plans`/`executing-plans`, `systematic-debugging`, `verification-before-completion`.
- Chay:
  ```powershell
  git status --branch --short
  git diff --stat
  git log -1 --oneline
  git show --stat --oneline --decorate --no-renames HEAD
  ```
- Review commit gan nhat + dirty diff. Neu co loi, artifact/secret, stage nham, regression, verify thieu, hoac sai rule project thi sua va commit fix rieng truoc khi lam tiep.
- Doc context tu project, khong paste/lap lai: `AGENTS.md`, `docs/current-task*.md`, `temp/plan.*.md`, `rules/*.md` theo lane. Product/architecture/Figma/tooling chi doc khi can.
- Truoc moi backend/DB/API/FE real smoke tren PowerShell: nap `deploy.local.ps1` trong cung shell command/session neu file ton tai: `. .\deploy.local.ps1`. Khong bao thieu `DEPLOY_*`, URL, Mongo hay FE env khi chua nap file nay.

## Cach lam

- Lay slice tiep theo tu current-task/plan/roadmap. Neu slice chua ro thi update plan ngan roi lam neu rui ro khong lon.
- Continuation rule: Sau moi slice, neu active plan/current-task/roadmap con next actionable item, khong co blocker an toan/secret/destructive/approval va con budget, tu chon slice ke tiep va lam tiep. Khong final chi vi vua verify/commit xong mot slice. Chi final khi het actionable item, gap blocker cu the, owner gioi han mot slice, can approval moi, hoac sap het token/context.
- Uu tien API/backend/database that; mock chi la fallback/dev/offline, khong dung de danh dau E2E Done neu co the smoke API that.
- Backend/API PASS runtime/contract thi FE phai wire API that neu scope lien quan.
- FE slice thuong ngay khong bat buoc tao `src/type-tests/*.type-test.ts`, compile guard RED/GREEN, hay TS contract-test rieng. De nhom type-test/contract-test FE cho final test sweep khi feature set da on dinh. Van phai giu `npm run typecheck`, `npm run build` va smoke/API-backed neu scope can.
- Neu smoke local qua Gateway thi phai run du backend services truoc: API Gateway 5018, Tenant 5006, Website CMS 5010, Catalog 5030, Booking 5031, Customer 5032. Neu DB/Mongo/service runtime chua co local, dung `deploy.local.ps1` de SSH vao server da cau hinh, tao/check Docker container trong network noi bo, cap nhat local env file, roi smoke that.
- Dung automation thay vi viet tay: `scripts/runtime/preflight.ps1` de check env/ports/SSH; `scripts/runtime/bootstrap-databases.ps1 -Target All` de tao/check MongoDB + PostgreSQL tren server test qua Docker va cap nhat `deploy.local.ps1`.
- `VITE_CLINIC_TENANT_ID` phai la tenant GUID that; placeholder hoac `tenant-demo` khong du cho real smoke.
- BE giu Clean Architecture, tenant isolation, transaction boundary, migration/index/idempotent ro.
- FE dung Vue 3 + Vite + TypeScript + Pinia/Vue Router/shared UI, tenant context o API client/request layer.
- Khong hardcode tenant/user/security context, secret, IP, token, connection string.
- Khong revert/xoa thay doi cua owner; chi stage file dung scope.

## GitNexus

- Dung GitNexus khi cham API/route/store/shared/backend shared/tenant-security/DB/refactor/bug chua ro nguon.
- Truoc khi sua symbol co blast radius: chay impact analysis va report ngan risk.
- Truoc commit code runtime: `gitnexus detect-changes --scope all` neu san sang.
- Neu GitNexus loi/stale/unavailable: fallback `rg` + source lien quan va report ngan.

## Figma/UI

- Dung Figma MCP/browser/screenshot khi task UI/visual/handoff/restyle hoac can doi chieu thiet ke.
- Neu backend/runtime/API bi chan nhung UI/Figma con actionable, chuyen sang ve/hoan thien het giao dien trong Figma/source UI theo active plan thay vi dung. Chi tao Figma file moi khi owner yeu cau ro hoac active plan co fileKey/target hop le.
- Chi inspect/read/capture Figma mac dinh neu task khong can ve/sua UI; khong tao/sua Figma ngoai scope.
- UI phai bam shared UI/design tokens/source-of-truth, co loading/empty/error/permission state.

## Verify va commit

- FE khi cham frontend:
  ```powershell
  git diff --check
  cd frontend
  npm run typecheck
  npm run build
  ```
- Khong them FE `type-test.ts` trong tung slice tru khi owner yeu cau ro; contract/type-test FE gom chay sau khi hoan thanh feature batch.
- BE khi cham backend:
  ```powershell
  git diff --check
  D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
  D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
  D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
  ```
- Them route/API/runtime smoke khi env du. PASS chi ghi PASS; FAIL chi ghi loi lien quan + root cause ngan.
- Truoc commit: review diff, check secret/artifact/generated/log, stage bang pathspec ro, commit rieng theo lane/chuc nang. Khong push.

## Checkpoint/final

- Sau moi slice cap nhat lane plan/current-task: files touched, verify snapshot, blocker, next exact step, commits created.
- Truoc khi final phai doc lai `Next` trong lane plan/current-task. Neu `Next` van lam duoc trong scope va con budget thi quay lai `Cach lam`, khong final.
- Final report ngan:
  ```txt
  Lane:
  Agents/skills:
  Action:
  Files changed/reviewed:
  Verify:
  Skipped/blocker:
  Dirty:
  Commits created:
  Next:
  ```
