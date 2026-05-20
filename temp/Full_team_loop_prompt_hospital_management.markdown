# Full Team Loop Prompt - Hospital Management

Muc tieu: tiep tuc Full Team Loop cho repo `hospital-management`, chon slice tiep theo tu current-task/plan, lam trong scope hep, verify dung muc, cap nhat handoff ngan, khong stage/commit/push neu owner chua yeu cau. Neu owner/active goal da yeu cau commit cadence hoac "chia ra ma commit", thi phai commit cac slice da verify theo nhom tri thuc, khong ngam diff code qua nhieu slice.

## Bootstrap

- Doc nhanh: `AGENTS.md`, `docs/current-task.md`, lane current-task, lane plan.
- Khong doc archive mac dinh.
- Chay:
  ```powershell
  git status --branch --short
  git diff --stat
  git log -3 --oneline
  ```
- Bo qua dirty/untracked owner khong lien quan nhu `.kiro/`, `tools/`, prompt file tru khi owner yeu cau sua prompt.

## Loop

1. Doc current-task lane va active plan.
2. Chon slice tiep theo theo uu tien: BE DB/migration, BE API/runtime, FE wire API that, FE UI, Figma neu co fileKey/scope.
3. Neu slice chua ro, cap nhat plan ngan voi scope/files/acceptance/verify roi dung o gate neu can.
4. Neu owner da noi `lam tiep`, `thuc hien`, `/goal`, `approved`, hoac active goal yeu cau tiep tuc, thuc hien slice trong scope da ghi.
5. Sau slice: verify, update lane handoff ngan, quay lai doc Next neu con actionable.

## Commit Cadence

- Default guardrail van la khong stage/commit/push khi owner chua yeu cau ro.
- Khi owner/active goal da yeu cau commit cadence, `chia commit`, hoac "lam den dau commit den do", Lead phai stage/commit sau moi slice verified hoac khi diff code cham khoang 5+ file runtime/test/docs lien quan.
- Moi commit phai theo tri thuc/scope: backend/runtime, frontend UI/API, DB/migration, DevOps, docs/workflow, QA/test. Khong gom frontend + backend + docs neu co the tach hop ly.
- Truoc commit code runtime phai chay verify dung lane va `gitnexus detect-changes --scope all` neu san sang. Neu detect risk HIGH/CRITICAL do tong dirty/range rong, van duoc commit split sau khi da report va verify lane pass.
- Khong push neu owner chua yeu cau ro. Khong stage screenshot/log/generated artifacts hoac dirty owner/unrelated.

## Runtime / Smoke

- Truoc moi backend/DB/API/FE real smoke tren PowerShell phai nap `deploy.local.ps1` trong cung shell/session:
  ```powershell
  . .\deploy.local.ps1
  ```
- Truoc moi client smoke phai bat du BE ports: Gateway 5018, Tenant 5006, Website CMS 5010, Catalog 5030, Booking 5031, Customer 5032.
- Khong skip smoke vi "thieu env" neu chua nap `deploy.local.ps1`.
- `VITE_CLINIC_TENANT_ID` / public tenant id real smoke phai la GUID that, khong dung `tenant-demo`.
- Mock fallback chi dung dev/offline; khong dung mock de danh dau E2E real Done.

## FE Test Policy

- FE slice thuong ngay khong bat buoc tao `src/type-tests/*.type-test.ts`, compile guard RED/GREEN, hay TS contract-test rieng.
- De type-test/contract-test FE cho final test sweep khi feature set da on dinh, tru khi owner yeu cau ro.
- Van phai giu verify toi thieu khi cham frontend:
  ```powershell
  git diff --check
  cd frontend
  npm run typecheck
  npm run build
  ```
- Neu wire API/UI co runtime kha dung, them route/API smoke that va xac nhan UI `API-backed`, khong phai `Mock fallback`.

## BE Test Policy

- Khong bo BE tests khi cham backend/security/tenant/route/DB.
- Khi cham backend:
  ```powershell
  git diff --check
  D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
  D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
  D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
  ```
- Tenant/security route phai verify happy path va negative path: missing tenant/header, tenant mismatch, wrong role.

## GitNexus

- Dung GitNexus khi cham API/route/store/shared/backend shared/tenant-security/DB/refactor/bug chua ro nguon.
- Truoc khi sua symbol co blast radius: chay impact va report risk ngan.
- Truoc commit code runtime: `gitnexus detect-changes --scope all` neu san sang.
- Neu GitNexus stale/unavailable: `npx gitnexus analyze`; neu van loi thi fallback `rg` hep va report.

## Guardrails

- Khong hardcode tenant/user/security context, secret, IP, token, connection string.
- Khong revert/xoa thay doi owner.
- Khong stage/commit/push neu owner chua yeu cau ro; neu owner/active goal da yeu cau commit cadence thi commit slice da verify theo rule Commit Cadence.
- Khong stage screenshot/log/generated artifacts.
- Handoff ngan: lane, action, files changed/reviewed, verify, skipped/blocker, dirty, next.
