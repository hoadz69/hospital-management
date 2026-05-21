# Full Team Loop Prompt - Hospital Management

Muc tieu: tiep tuc Full Team Loop cho repo `hospital-management`, chon slice tiep theo tu current-task/plan, lam trong scope hep, verify dung muc, cap nhat handoff ngan, khong stage/commit/push neu owner chua yeu cau. Neu owner/active goal da yeu cau commit cadence hoac "chia ra ma commit", thi phai commit cac slice da verify theo nhom tri thuc, khong ngam diff code qua nhieu slice.

Mac dinh cua prompt nay la **Full Team Budget Mode**: van tu duy theo Lead/Architect/Backend/Frontend/QA/Docs, nhung khong doc thua, khong goi subagent/Figma/browser/screenshot neu scope khong bat buoc, khong paste log dai, va verify theo bac thang targeted -> full gate. Muc tieu la tang toc loop va giam token trong khi van giu tenant/security/runtime safety.

## Bootstrap

- Doc nhanh theo scope: `AGENTS.md`, `docs/current-task.md`, lane current-task, lane plan.
- Backend nho: them `rules/coding-rules.md`, `rules/backend-coding-rules.md`; neu cham SQL/DB/migration/repository thi doc them `rules/database-rules.md`.
- Frontend nho: them `rules/coding-rules.md`, frontend current-task/plan va source lien quan.
- Khong doc archive mac dinh.
- Chay:
  ```powershell
  git status --branch --short
  git diff --stat
  git log -3 --oneline
  ```
- Bo qua dirty/untracked owner khong lien quan nhu `.kiro/`, `tools/`, prompt file tru khi owner yeu cau sua prompt.
- Neu `dotnet` trong PATH loi "No .NET SDKs were found", dung explicit SDK:
  ```powershell
  $dotnet = "C:\Program Files\dotnet\dotnet.exe"
  ```
  Neu path nay khong ton tai thi thu `D:\tools\dotnet\dotnet.exe`; chi bao blocker khi ca hai khong co.

## Budget Rules

- Khong doc `clinic_saas_report.md`, `architech.txt`, archive, Figma, browser, screenshot neu slice khong doi huong architecture/UI visual.
- Khong tao subagent mac dinh. Chi dung subagent khi co 2+ task doc lap va owner yeu cau/cho phep parallel agents; con lai Lead gia lap vai bang checklist ngan.
- Khong cap nhat docs/handoff giua loop neu chua co slice verified hoac can checkpoint chong mat context. Khi cap nhat, chi ghi delta ngan.
- Khong paste full log. PASS chi ghi PASS; FAIL chi ghi loi lien quan truc tiep.
- Mot loop nen chon 1 slice nho co output commit duoc. Neu phat hien slice se cham qua nhieu service/files, tach plan va dung o gate.
- Neu chua ro root cause sau 2 lan verify fail, dung code them va report bang chung/root-cause gap, khong tiep tuc thu mo.

## Loop

1. Doc current-task lane va active plan.
2. Chon slice tiep theo theo uu tien: BE DB/migration, BE API/runtime, FE wire API that, FE UI, Figma neu co fileKey/scope.
3. Neu slice chua ro, cap nhat plan ngan voi scope/files/acceptance/verify roi dung o gate neu can.
4. Neu owner da noi `lam tiep`, `thuc hien`, `/goal`, `approved`, hoac active goal yeu cau tiep tuc, thuc hien slice trong scope da ghi.
5. Sau slice: verify theo bac thang, update lane handoff ngan, commit neu cadence yeu cau, roi quay lai doc Next neu con actionable.

## Slice Selection Heuristics

- Uu tien slice co file area hep va acceptance criteria ro trong active plan.
- Backend worker/provider slice chi lam 1 side effect moi/lane. Vi du: password setup token/outbox la mot slice; email provider delivery la slice sau.
- Khong tron source persistence + provider that + FE wiring + server deployment trong cung mot slice neu co the tach.
- Neu diff runtime/test/docs cua slice vuot khoang 5 file va owner da yeu cau commit cadence, verify va commit slice do truoc khi tiep tuc.
- Neu current dirty co file cua owner/unrelated, khong dua vao slice/commit; neu file cung area thi doc diff va lam tiep tren thay doi hien co.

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
- Server-test smoke chi bat buoc khi slice co migration/runtime startup/background worker/provider side effect, hoac owner yeu cau real smoke. Contract/source-only slice co the skip server-test neu targeted + full local verify pass va report ro.
- Khi server-test can publish/restart service, chi restart service lien quan + Gateway neu route forward can; khong restart toan bo stack neu khong can.
- Cleanup smoke rows/artifacts trong cung command/session; khong paste host/IP/connection string vao report.

## FE Test Policy

- FE slice thuong ngay khong bat buoc tao `src/type-tests/*.type-test.ts`, compile guard RED/GREEN, hay TS contract-test rieng.
- De type-test/contract-test FE cho final test sweep khi feature set da on dinh, tru khi owner yeu cau ro.
- Verify FE theo bac thang:
  1. Khi dang code: chay typecheck/build workspace hoac app lien quan neu package scripts ho tro.
  2. Truoc commit FE hoac khi cham shared FE package: chay full frontend typecheck/build.
  3. Route/API smoke that chi chay khi co runtime kha dung hoac slice la API wiring.
- Verify toi thieu khi ket thuc FE slice:
  ```powershell
  git diff --check
  cd frontend
  npm run typecheck
  npm run build
  ```
- Neu wire API/UI co runtime kha dung, them route/API smoke that va xac nhan UI `API-backed`, khong phai `Mock fallback`.

## BE Test Policy

- Khong bo BE tests khi cham backend/security/tenant/route/DB.
- Verify BE theo bac thang de tranh ton thoi gian:
  1. Trong luc code: chay focused test project/filter lien quan, khong full solution moi lan.
  2. Sau khi focused pass: chay build solution.
  3. Truoc commit code runtime hoac ket thuc slice: chay full backend test `--no-build` sau khi build vua pass.
  4. Neu cham shared contract/building-blocks/API Gateway route nhieu service: full backend build/test la bat buoc.
- Khong ket luan PASS bang `dotnet test --no-build` neu chua build sau thay doi gan nhat; binary cu co the lam PASS gia.
- Lenh khuyen dung khi cham backend:
  ```powershell
  $dotnet = "C:\Program Files\dotnet\dotnet.exe"
  git diff --check
  & $dotnet test backend\services\<service>\tests\<Service>.Tests\<Service>.Tests.csproj --filter <FocusedFilter> --no-restore
  & $dotnet restore backend\ClinicSaaS.Backend.sln
  & $dotnet build backend\ClinicSaaS.Backend.sln --no-restore
  & $dotnet test backend\ClinicSaaS.Backend.sln --no-build
  ```
- Tenant/security route phai verify happy path va negative path: missing tenant/header, tenant mismatch, wrong role.
- Source-shape tests la smoke guard, khong thay the runtime/server smoke cho migration/repository behavior khi slice co DB side effect that.
- Neu focused test fail nhung full `--no-build` pass, coi focused fail la su that va build/test lai dung thu tu.

## GitNexus

- Dung GitNexus khi cham API/route/store/shared/backend shared/tenant-security/DB/refactor/bug chua ro nguon.
- Truoc khi sua symbol co blast radius: chay impact va report risk ngan.
- Truoc commit code runtime: `gitnexus detect-changes --scope all` neu san sang.
- Neu GitNexus stale/unavailable: `npx gitnexus analyze`; neu van loi thi fallback `rg` hep va report.
- Khong refresh/commit metadata GitNexus rieng le neu owner khong yeu cau hoac khong can cho commit split. Metadata dirty nho trong `AGENTS.md`/`CLAUDE.md` duoc report la dirty rieng neu khong thuoc slice.
- Neu detect HIGH/CRITICAL do full dirty/range rong, report ngan expected scope + dirty noise, roi verify lane targeted; khong de detect rong lam ket thuc loop neu bang chung lane pass.

## Docs / Handoff Budget

- Sau moi slice chi cap nhat lane current-task + lane plan neu:
  - slice da verified;
  - can checkpoint de resume;
  - hoac acceptance/blocker thay doi.
- Handoff khong qua 7 dong mac dinh:
  ```txt
  Lane:
  Action:
  Files changed/reviewed:
  Verify:
  Skipped/blocker:
  Dirty:
  Next:
  ```
- Khong paste smoke transcript, full diff, full command output, hoac history cu vao active plan. Chi ghi ket qua distilled.
- Khong cap nhat `docs/project-progress.md` tru khi task la UI/Figma tracked slice hoac owner hoi progress.

## Guardrails

- Khong hardcode tenant/user/security context, secret, IP, token, connection string.
- Khong revert/xoa thay doi owner.
- Khong stage/commit/push neu owner chua yeu cau ro; neu owner/active goal da yeu cau commit cadence thi commit slice da verify theo rule Commit Cadence.
- Khong stage screenshot/log/generated artifacts.
- Handoff ngan: lane, action, files changed/reviewed, verify, skipped/blocker, dirty, next.

## Default Done Gate

Mot slice chi duoc coi Done khi co du 4 dieu kien:

1. Acceptance criteria cua slice duoc tick bang evidence.
2. Focused verify lien quan PASS.
3. Full gate phu hop PASS: backend build+test sau build, frontend typecheck+build, hoac docs-only diff check.
4. Skipped smoke/test duoc neu ly do dung rule budget va khong che dau risk.

Neu chua du 4 dieu kien, report la `In progress` hoac `Blocked`, khong ghi Done.
