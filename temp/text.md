## Prompt gon sat trang thai repo hien tai

Chay Full Team Mode cho `hospital-management`.

Muc tieu:
- Hoan thien Clinic SaaS theo `AGENTS.md`, `docs/current-task*` va `temp/plan.*`.
- Lam theo slice nho. Xong chuc nang nao thi verify va commit rieng chuc nang do. Khong push.
- Uu tien API/backend that + database that. Mock chi la fallback/dev/offline, khong dung de danh dau E2E Done neu API that co the smoke.
- Neu backend API da PASS runtime thi frontend wire API that ngay. Neu backend chua san sang thi BE/FE lam song song chi khi contract ro.

Doc toi thieu luc bat dau:
- `AGENTS.md`
- `docs/current-task.md`
- `docs/current-task.backend.md`
- `docs/current-task.frontend.md`
- `temp/plan.backend.md`
- `temp/plan.frontend.md`
- `temp/plan.md` chi de xem index lane
- `rules/coding-rules.md`
- Neu sua backend: `rules/backend-coding-rules.md`
- Neu sua DB/schema/migration/persistence/index: `rules/database-rules.md`
- Chi doc `clinic_saas_report.md`, `architech.txt`, `docs/agent-playbook.md`, `docs/codex-setup.md` khi thieu source-of-truth/workflow/tooling.

Intake bat buoc:
```txt
git status --branch --short
git diff --stat
```

Trang thai hien tai can nho:
- Worktree hien tai dang sach neu `git status --branch --short` chi hien branch.
- Domain DNS/SSL API toi thieu da DB/runtime smoke PASS qua server test. Khong coi Domain la blocker chinh nua.
- Backend Website CMS da implementation + local verify PASS, nhung runtime smoke con pending env: `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- Frontend FE-WA-13 `/website` da handoff API client va real route smoke PASS qua tunnel, nhung E2E Website CMS chi Done that khi backend runtime smoke Website CMS PASS.
- Frontend khong co implementation dang do; slice UI moi phai lap acceptance rieng truoc khi code.

Thu tu uu tien:
1. Neu env runtime Website CMS du: Backend/DevOps chay runtime smoke qua gateway/server test cho Website CMS. Neu PASS, Frontend smoke lai `/website` voi API that va fallback off.
2. Neu env runtime chua du: khong suy luan secret/URL. Ghi blocker ro, roi chi lam slice hardening hep co gia tri that:
   - BE: HTTP-layer coverage con thieu cho slider/page/publish routes, hoac Mongo repository integration khi Docker/test env kha dung.
   - FE: chi chon slice UI/API moi tu roadmap/current-task khi co acceptance ro; khong invent contract backend.
3. Neu can feature backend moi: lam den API/service ghi-doc database that, migration/index/idempotent ro, khong tao stub/ham de do.
4. Sau moi backend API PASS runtime, FE kiem contract va wire API that neu scope cho phep.

Superpowers/GitNexus:
- Dung `using-superpowers` luc bat dau.
- Dung `writing-plans` khi mo slice moi.
- Dung `systematic-debugging` khi build/test/smoke fail; tim root cause truoc khi fix.
- Dung `verification-before-completion` truoc khi bao Done.
- Dung GitNexus impact truoc khi sua function/class/method/API route/shared backend co blast radius.
- Dung `gitnexus detect_changes --scope all` truoc commit neu co code runtime.
- Neu GitNexus loi/stale/unavailable thi fallback `rg` + source lien quan va report ngan.

Plan slice truoc khi code:
- Cap nhat dung lane plan:
  - Backend/DevOps: `temp/plan.backend.md`
  - Frontend: `temp/plan.frontend.md`
  - Cross-lane: `docs/current-task.md` chi ghi dashboard ngan, chi tiet van o lane plan
- Moi slice phai co: goal, scope, out-of-scope, allowed files, acceptance, verify commands, blockers/caveats, next.

Parallel agents:
- Duoc dung subagents khi viec tach doc lap that:
  - Backend Agent: API/service/DB/runtime
  - Frontend Agent: UI/routes/API client/state
  - QA Agent: verify/smoke
  - Docs Agent: checkpoint/current-task/plan
  - Architect Agent: contract/tenant boundary/cross-lane
- Moi agent chi sua lane/file duoc giao. Khong revert/xoa thay doi ngoai scope.

Backend rules:
- Clean Architecture; API Gateway/BFF forward-only neu route/service da quy dinh vay.
- Tenant-owned data phai co tenant context; `X-Tenant-Id` phai khop route khi ap dung.
- Clinic Admin chi tenant cua ho; Owner Super Admin moi cross-tenant.
- DB change phai co migration/index/idempotent/transaction boundary ro.
- Khong hardcode tenant/user/security context. Khong ghi secret/IP/key/connection string vao repo/docs/log.

Frontend rules:
- Vue 3 + Vite + TypeScript, dung shared UI/design tokens khi phu hop.
- Tenant context nam o API client/request layer.
- Khi real API available: real API + fallback mock neu can.
- Real mode/fallback disabled khong duoc swallow 403 tenant mismatch.
- Figma chi inspect/capture khi task UI/visual/handoff can; khong tao/sua Figma file.

Verify tiet kiem token:
- Chay dung test theo slice truoc, full verify truoc Done/commit.
- PASS chi ghi PASS. FAIL chi ghi loi lien quan + root cause ngan.
- FE toi thieu:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
route smoke route anh huong neu co dev server/env
```
- BE toi thieu:
```txt
git diff --check
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build
API smoke qua gateway/server test neu env du
gitnexus detect_changes --scope all neu co code runtime
```

Commit rule:
- Sau moi slice/chuc nang Done va verify PASS: `git add` dung file trong scope va `git commit` rieng.
- Khong commit screenshot/log/generated artifacts.
- Khong push.
- Neu worktree co thay doi ngoai scope/user dirty: khong revert, khong stage; split commit bang pathspec ro.

Checkpoint sau moi slice:
- Cap nhat lane plan + lane current-task.
- Neu cross-lane status doi that, cap nhat `docs/current-task.md` ngan.
- Ghi: Last Stopping Point, files touched, verify snapshot, blockers, next exact step.

Dung khi:
- Project Done theo roadmap/current-task.
- Het token/budget va da checkpoint.
- Blocker cu the: thieu env/contract, HIGH/CRITICAL risk can owner, secret/destructive risk, verify fail da co root cause.

Final report:
- Lane
- Agents/skills dung
- Action
- Files changed/reviewed
- Verify
- Skipped/blocker
- Dirty
- Commits created
- Next

---

brainstorming
writing-plans
executing-plans
systematic-debugging
verification-before-completion

Keyword	Khi nào dùng
Dùng Superpowers	Muốn nhắc Codex bật workflow skill
Dùng brainstorming	Khi mới nghĩ feature/UX/behavior, chưa muốn code
Dùng writing-plans	Khi muốn viết/cập nhật plan
Dùng executing-plans	Khi muốn làm theo plan đã duyệt
Dùng systematic-debugging	Khi debug lỗi/test fail/build fail
Dùng verification-before-completion	Khi muốn verify trước khi báo xong
Dùng requesting-code-review	Khi muốn review diff/code trước khi kết thúc
Dùng test-driven-development	Khi làm logic quan trọng cần test trước

Keyword Riêng Của Repo

Keyword	Ý nghĩa
Frontend lane	Task thuộc frontend
Backend lane	Task thuộc backend
Cross-lane	Task chạm cả frontend/backend/docs/workflow
Current Active Slice	Chỉ làm phần slice hiện tại trong plan
Cập nhật temp/plan.frontend.md	Plan frontend
Cập nhật temp/plan.backend.md	Plan backend
Cập nhật docs/current-task.frontend.md	Handoff frontend ngắn
Cập nhật docs/current-task.backend.md	Handoff backend ngắn
Không implement	Chỉ phân tích/plan
Chưa code	Không sửa source
Plan đã duyệt	Cho phép bắt đầu làm
Làm luôn	Cho phép code trong scope
Không stage/commit	Không git add/commit
Chỉ review	Không sửa file
Chỉ phân tích	Không sửa file


Chạy Full Team Mode để hoàn thiện Clinic SaaS end-to-end đến khi project đạt trạng thái Done theo roadmap/current-task/plan, hoặc đến khi hết token/budget thì checkpoint rõ ràng để resume. 

Dùng Superpowers + AGENTS.md + GitNexus + Figma MCP nếu có. Được phép dùng subagents/parallel agents khi task có thể tách độc lập. Không stage/commit/push nếu tôi chưa yêu cầu rõ.

Mục tiêu tổng:
- Hoàn thiện backend + frontend + integration theo source-of-truth trong repo.
- Backend và frontend có thể chạy song song nếu contract đã rõ.
- Frontend phải ghép với backend thật khi backend/runtime/API đã sẵn sàng.
- Mock chỉ được dùng làm fallback/offline/dev mode, không dùng để đánh dấu E2E Done nếu có thể chạy API thật.
- Dựa vào các file active:
  - AGENTS.md
  - docs/current-task.md
  - docs/current-task.frontend.md
  - docs/current-task.backend.md
  - temp/plan.frontend.md
  - temp/plan.backend.md
  - temp/plan.md
  - docs/agent-playbook.md
  - docs/codex-setup.md
  - rules/coding-rules.md
  - rules/backend-coding-rules.md nếu sửa backend
  - rules/database-rules.md nếu sửa DB/schema/migration
  - clinic_saas_report.md và architech.txt nếu cần source-of-truth product/architecture
- Dựa vào Figma nếu task UI/visual/handoff cần đối chiếu. Chỉ đọc/capture/inspect Figma, không tạo/sửa Figma file nếu tôi chưa yêu cầu rõ.

Pipeline bắt buộc:
1. Dùng using-superpowers để chọn skill phù hợp.
2. Intake:
   - Chạy git status --branch --short.
   - Chạy git diff --stat.
   - Đọc dashboard/current-task/plan lane liên quan.
   - Xác định task đang dở, blocker, next slice.
3. Planning trước khi code:
   - Dùng writing-plans cho mỗi wave/slice mới.
   - Cập nhật đúng lane plan:
     - Frontend: temp/plan.frontend.md
     - Backend/DevOps: temp/plan.backend.md
     - Cross-lane: chỉ ghi dashboard ngắn vào docs/current-task.md, chi tiết vẫn nằm trong lane plan.
   - Mỗi slice phải có: goal, scope, out-of-scope, allowed files, acceptance criteria, verify commands, blockers/caveats, next step.
4. Parallel execution:
   - Nếu có thể tách việc, dùng subagents/parallel agents:
     - Backend Agent: API/service/DB/runtime.
     - Frontend Agent: UI/routes/API client/state.
     - QA Agent: verify/smoke/regression.
     - Documentation Agent: checkpoint/current-task/plan.
     - Architect Agent: boundary/API contract/tenant isolation khi scope cross-lane.
   - Mỗi agent chỉ sửa file trong lane được giao.
   - Không agent nào revert/xóa thay đổi ngoài scope.
5. Backend rules:
   - Dùng GitNexus impact trước khi sửa function/class/method/API route/shared backend.
   - Giữ Clean Architecture.
   - Tenant-owned data phải có tenant context.
   - Không fallback hardcoded tenant/user/security context.
   - DB change phải có migration/idempotent/transaction boundary rõ.
   - Nếu Docker local offline thì dùng server test qua deploy.local.ps1/env nếu có; không ghi secret/IP/key thật vào repo/docs/log.
6. Frontend rules:
   - Vue 3 + Vite + TypeScript.
   - Dùng shared UI/design tokens.
   - UI bám Figma/source-of-truth khi có.
   - Không tự invent API contract nếu backend/source đã có.
   - Khi backend API sẵn: nối API thật + fallback mock nếu cần.
   - Khi backend chưa sẵn: mock-first nhưng ghi rõ caveat, không đánh dấu E2E Done.
7. Integration:
   - Sau mỗi backend API slice, frontend phải kiểm contract và wire nếu scope cho phép.
   - API Gateway/BFF không truy DB nếu rule hiện tại yêu cầu forward-only.
   - FE request tenant-owned data phải gửi tenant context đúng.
   - Contract mismatch thì dừng, ghi blocker cụ thể, không vá đoán.
8. Debug:
   - Nếu test/build/smoke fail, dùng systematic-debugging.
   - Tìm root cause trước khi fix.
   - Không thử nhiều fix ngẫu nhiên.
9. Verification-before-completion:
   - Trước khi báo slice Done, bắt buộc chạy verify fresh.
   - Frontend tối thiểu:
     - git diff --check
     - cd frontend && npm run typecheck
     - cd frontend && npm run build
     - route smoke các route bị ảnh hưởng
   - Backend tối thiểu:
     - git diff --check
     - dotnet restore/build/test solution phù hợp nếu local có .NET
     - API smoke qua gateway nếu runtime/env có
     - gitnexus detect_changes --scope all nếu có code runtime
   - Cross-lane:
     - FE route/API smoke với backend thật nếu backend đã sẵn.
10. Checkpoint:
   - Sau mỗi slice hoặc khi gần hết token:
     - Cập nhật temp/plan.frontend.md hoặc temp/plan.backend.md.
     - Cập nhật docs/current-task.frontend.md hoặc docs/current-task.backend.md.
     - Nếu cross-lane status đổi thật, cập nhật docs/current-task.md ngắn gọn.
     - Ghi rõ Last Stopping Point, files touched, verify snapshot, blockers, next exact step.
11. Continue loop:
   - Nếu verify PASS và còn token/budget, tự chọn slice hợp lệ tiếp theo từ active plan/current-task/roadmap.
   - Không dừng sau một slice nếu còn việc rõ và không có blocker.
   - Chỉ dừng khi:
     - Project đạt Done theo acceptance/roadmap/current-task.
     - Hết token/budget cần checkpoint.
     - Gặp blocker cụ thể: thiếu env, thiếu contract, HIGH/CRITICAL risk, secret/destructive risk, verify fail chưa root cause.
12. Final report theo AGENTS.md:
   - Lane
   - Agents/skill đã dùng
   - Action
   - Files changed/reviewed
   - Verify
   - Skipped/blocker
   - Dirty
   - Next

Luồng ưu tiên hiện tại:
1. Đọc active plans để xác nhận task đang dở thật.
2. Nếu backend Domain DNS/SSL runtime smoke còn pending, Backend/DevOps xử lý runtime smoke/apply migration nếu env có.
3. Frontend tiếp tục UI queue còn lại:
   - FE-B5 nếu có duplication shared đáng refactor.
   - FE-B6 responsive + route smoke polish.
   - Sau đó chọn slice UI tiếp theo từ plan/current-task/roadmap.
4. Khi backend API nào PASS runtime, frontend ghép API thật tương ứng.
5. Tiếp tục backend/frontend/integration cho đến khi current-task/roadmap không còn active slice hoặc cần tôi quyết định scope mới.

Bắt đầu ngay. Lập/update plan slice trước, rồi implement, verify, checkpoint, và tiếp tục slice kế tiếp. Không stage/commit/push.
