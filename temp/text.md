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