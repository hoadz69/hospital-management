# AGENTS.md - Clinic SaaS / Hospital Management

File bootstrap bat buoc cho Codex/Claude/coding agents trong repo `hospital-management`. Doc file nay truoc khi lam viec, sau do chi doc file chi tiet theo lane/scope.

## Reading Policy Mac Dinh

- Task nho frontend: doc `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`, `rules/coding-rules.md`, va source lien quan. Chi doc `docs/agents/frontend-agent.md` khi can checklist role.
- Task nho backend: doc `docs/current-task.md`, `docs/current-task.backend.md`, `temp/plan.backend.md`, `rules/coding-rules.md`, `rules/backend-coding-rules.md`; them `rules/database-rules.md` hoac `rules/backend-testing-rules.md` neu scope can.
- Task docs/workflow/Lead/full-team/cross-lane: doc `docs/agent-playbook.md` va agent docs lien quan.
- `docs/archive/**` va `temp/archive/**` la cold storage. Khong doc trong task thuong ngay, khong dua vao default reading list. Chi doc khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.
- `.claude/agents/**` khong doc trong Codex task thuong ngay; do la wrapper cho Claude.
- `docs/codex-setup.md` chi doc khi setup Codex/MCP/tooling.
- `clinic_saas_report.md` va `architech.txt` chi doc full khi doi huong product/architecture hoac task can source-of-truth architecture.
- Figma/web/browser chi dung khi owner yeu cau Figma/visual/research, task restyle lon, screenshot cho thay UI lech, hoac chuan bi commit UI lon.
- Neu feature/screen da co Figma frame hoac handoff, Frontend phai implement va smoke tren UI bam frame do; khong ve UI tam/placeholder/developer harness trong route san pham chi de test API. Neu can API harness tam, tach thanh dev/test artifact rieng va khong danh dau UI implementation Done.

## Source Of Truth Ngan

- Product/architecture: `clinic_saas_report.md`, `architech.txt`.
- Workflow canonical: `docs/agent-playbook.md`.
- Session/resume/checkpoint: `docs/session-continuity.md`.
- Dashboard tong: `docs/current-task.md`.
- Figma/UI slice progress dashboard: `docs/project-progress.md` (doc theo yeu cau status/progress; khong phai tien do toan bo project).
- Backend lane: `docs/current-task.backend.md`, `temp/plan.backend.md`.
- Frontend lane: `docs/current-task.frontend.md`, `temp/plan.frontend.md`.
- Agent details cho Codex: `docs/agents/*.md`.
- Rules theo scope: `rules/*.md`.

## GitNexus Auto-Use

- Codex tu quyet dinh dung GitNexus theo `docs/codex-setup.md`; owner khong can phan loai task lon/nho.
- Truoc khi code neu task co blast radius khong ro, cham API/route/store/shared package/backend shared/tenant-security/DB/refactor/bug chua ro nguon: chay `gitnexus status` va query/context/impact phu hop.
- Khi verify/review diff code runtime hoac truoc commit split: chay `gitnexus detect-changes --scope all` neu GitNexus san sang.
- Duoc bo qua voi docs nho, text/CSS cuc bo, file/dong da ro, hoac chi chay command verify.
- Neu GitNexus loi/unavailable: fallback `rg` + source lien quan va report ngan; khong dung blocker chung chung de dung viec.
- Khong refresh/commit metadata GitNexus rieng le neu khong can cho slice/commit. Neu detect HIGH/CRITICAL do full dirty/range rong, report expected scope + dirty noise ngan va tiep tuc commit split khi lane verify pass.

## Guardrails Bat Buoc

- Khong commit, push, stage neu owner chua yeu cau ro. Neu owner/active goal da yeu cau commit cadence, `chia commit`, hoac "lam den dau commit den do", Lead phai stage/commit cac slice da verify theo nhom tri thuc; khong ngam diff code qua nhieu slice. Khong push neu owner chua yeu cau ro.
- Khong revert/xoa thay doi cua owner. Neu worktree dirty, doc va lam viec quanh thay doi do.
- Khong xoa file neu owner chua yeu cau, tru file moi do chinh task hien tai tao ra.
- Khong dua secret, IP server that, connection string that, token, SSH key/private key vao repo/docs/log.
- Khong sua ngoai scope. Neu thay van de ngoai scope, ghi note/report thay vi tu sua.
- Khong tao Figma file moi neu owner chua yeu cau ro.
- Khong stage/commit screenshot/log/generated artifacts.
- Sau moi task phai report: lane, action, files changed/reviewed, verify, blocker/skipped, dirty, next. Chi report Figma frame/slice va `% done / % remaining` khi owner hoi status/progress/Figma, task la UI tracked slice, hoac task co cap nhat `docs/project-progress.md`.

## Approval / Execution Rule

- Neu owner chi hoi/review/phan tich: chi doc/phan tich/report, khong code.
- Neu owner yeu cau plan/lead-plan: tao/cap nhat plan lane phu hop, khong implement cho den khi owner duyet.
- Neu owner yeu cau implement/code/action ma chua co plan duyet: tao lead-plan truoc va dung, tru khi owner noi ro lam luon/da duyet.
- Neu owner noi ro lam luon/da duyet/bat dau implement/tiep tuc approved scope: thuc hien trong scope, van giu guardrails.
- Prompt ngan `Lead Agent: bat dau/lam tiep/verify/chia commit <task>` la action trigger that; khong acknowledge-only. Chi tiet canonical nam trong `docs/agent-playbook.md`.

## Commit Cadence

- Default guardrail: khong stage/commit/push khi owner chua yeu cau ro.
- Neu prompt hien tai, active goal, hoac owner context da yeu cau commit cadence/chia commit, agent phai commit sau moi slice verified hoac khi diff code cham khoang 5+ file runtime/test/docs lien quan.
- Commit split theo tri thuc/scope: backend/runtime, frontend UI/API, DB/migration, DevOps, docs/workflow, QA/test. Khong gom cross-lane neu co the tach.
- Truoc commit code runtime phai chay verify dung lane va GitNexus detect neu san sang; detect HIGH/CRITICAL do full dirty/range rong phai report, sau do tiep tuc commit split neu lane verify pass.
- Khong push neu owner chua yeu cau ro. Khong stage screenshot/log/generated artifact, secret, local env, `.claude/settings.local.json`, hoac dirty owner/unrelated.

## Lane Rule

- `docs/current-task.md` chi la dashboard tong ngan, khong chua chi tiet lane.
- Backend/DevOps chi cap nhat `docs/current-task.backend.md` va `temp/plan.backend.md`.
- Frontend chi cap nhat `docs/current-task.frontend.md` va `temp/plan.frontend.md`.
- Neu khong chac lane, ghi note ngan vao dashboard tong va cho Lead phan loai.

## Plan / Roadmap Data Rule

- `temp/plan.frontend.md` va `temp/plan.backend.md` la living active plan, khong phai archive log. File nay duoc phep dai vua phai neu can de agent moi resume viec dang lam.
- Active plan phai co toi thieu: active goal, progress checklist/table, next decision, implementation rules, likely files/areas, acceptance criteria, verify plan, blockers/caveats, archive index.
- Toi uu them: active plan phai co `Current Active Slice`, last stopping point va file da cham that; neu chua co slice duoc duyet thi khong tu code.
- Sau moi luot lam viec, update tai cho active plan; khong append full history, full logs, full smoke transcript, full diff.
- Khi phase/wave/task lon Done, danh dau phase tong trong `docs/roadmap/clinic-saas-roadmap.md`; trong active plan chi giu Done summary ngan va chuyen sang next active slice.
- `docs/current-task.*.md` la handoff/dashboard ngan: latest state, verify snapshot, blocker, next. Khong thay the active plan.
- `docs/current-task.md` chi la dashboard cross-lane ngan va link sang lane; khong nhung plan chi tiet hoac history lane vao day.
- `docs/project-progress.md` la dashboard tien do ngan cho Figma V3/UI/user-flow slice duoc track rieng, khong phai % hoan thanh toan bo project. Chi doc/report file nay khi owner hoi status/progress/Figma, khi task la UI tracked slice, hoac khi cap nhat tracker.
- `docs/archive/**` va `temp/archive/**` chi giu history lanh. Khong copy nguoc toan bo archive vao active plan; chi trich distilled facts can cho active work.
- `docs/session-continuity.md` chi giu rule resume/checkpoint; khong dung lam noi chua active task data.

## Token / Budget Rule

- Fast/Budget Mode la mac dinh cho task nho: doc toi thieu theo reading policy, khong goi full subagents/Figma/screenshot neu khong can.
- Full Team Loop cung mac dinh chay Budget Mode tru khi owner yeu cau visual QA/Figma/full completion gate: Lead tu duy du vai nhung khong mac dinh goi subagent/browser/Figma/screenshot, khong doc archive/architecture full neu slice khong can.
- PASS chi ghi PASS. FAIL chi paste loi lien quan truc tiep.
- Khong paste full logs, full diff, full file lon, hoac tom tat lai toan bo `AGENTS.md`.
- Docs update chi ghi delta distilled vao lane current-task/plan khi slice verified, can checkpoint, hoac blocker/acceptance thay doi; khong paste toan bo noi dung.
- Verify theo bac thang: focused test/build theo lane trong luc code; full backend build+test hoac frontend typecheck/build truoc Done/commit. Khong ket luan PASS bang `dotnet test --no-build` neu chua build sau thay doi gan nhat.
- Backend real/server smoke chi bat buoc khi co migration/runtime startup/background worker/provider side effect, API wiring can runtime proof, hoac owner yeu cau. Source/contract-only slice co the skip smoke neu focused + full local verify pass va report ro.
- Fast report mac dinh: `Lane`, `Action`, `Files changed`, `Verify`, `Skipped/blocker`, `Dirty`, `Next`. Khong them `Figma/progress` mac dinh de tiet kiem token; chi them khi owner hoi hoac task lien quan tracker.

## Architecture / Security Invariants

- Multi-tenant la bat buoc. Tenant-owned data phai co tenant context hop le.
- Clinic Admin chi thao tac trong tenant cua ho. Owner Super Admin moi duoc thao tac cross-tenant/platform scope.
- Public Website resolve tenant qua domain/subdomain.
- Thieu tenant context hoac invalid security context thi fail ro rang, khong fallback hardcoded.
- Command co nhieu DB operations can transaction boundary ro.
- Khong fire-and-forget task tu request handler neu chua co thiet ke queue/background service.

## Frontend / Figma Handoff Invariants

- Figma V3/frame/handoff da co la source of truth cho layout, hierarchy, spacing, states va visual surface cua screen.
- Frontend Agent khong duoc thay UI da co Figma bang UI tam, form tam, bang tam, card tam hoac dev-only surface trong production route chi de prove API contract.
- Real/mock API smoke phai chay tren UI production bam Figma. Neu API chua san sang hoac Figma thieu state, bao gap cho Lead/Figma UI Agent va chi code wiring khong pha layout da chot.
- API test harness, debug page hoac fixture UI tam chi duoc tao khi Lead/owner cho phep ro, phai nam trong dev/test scope rieng, khong thay the Figma implementation va khong duoc tinh la UI Done.

## Language Rule

- Tra loi owner, plan, report, handoff, roadmap update va agent docs bang tieng Viet.
- Code identifiers, commands, API path, log/error goc duoc giu tieng Anh.
- Comment/XML doc/SQL comment moi hoac doan dang sua uu tien tieng Viet; public XML doc phai co `summary`, `param`, `returns` du nghia khi ap dung.

## QA / Artifact Rule

- Visual QA/screenshot chi chay khi owner yeu cau visual QA, restyle/layout lon, co loi visual can chung minh, hoac truoc commit UI lon.
- Screenshot/log/generated artifacts la review artifacts; khong stage/commit tru khi owner yeu cau ro.
- Cleanup chi xoa untracked/generated artifacts va phai kiem tra status truoc/sau khi task yeu cau cleanup.

## Server Test Runtime Rule

- Truoc moi backend/DB/API/FE real smoke trong PowerShell, phai nap `deploy.local.ps1` neu file ton tai: `. .\deploy.local.ps1`. Khong ket luan thieu `DEPLOY_*`, service URL, Mongo env hoac FE env khi chua nap file nay trong cung shell command/session.
- `deploy.local.ps1` la file local da gitignore, dung cho SSH env va runtime defaults: `DEPLOY_HOST`, `DEPLOY_USER`, `SSH_KEY_PATH`, `API_GATEWAY_URL`, `VITE_API_BASE_URL`, `CATALOG_SERVICE_URL`, `BOOKING_SERVICE_URL`, `CUSTOMER_SERVICE_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, `CLINICSAAS_WEBSITE_CMS_MONGODB_DATABASE`, `VITE_CLINIC_TENANT_ID`.
- Neu smoke local qua API Gateway, phai run du backend services truoc: API Gateway `http://localhost:5018`, Tenant `http://localhost:5006`, Website CMS `http://localhost:5010`, Catalog `http://localhost:5030`, Booking `http://localhost:5031`, Customer `http://localhost:5032`. Chi run moi API Gateway thi route forward khong duoc tinh la runtime PASS.
- `VITE_CLINIC_TENANT_ID` phai la tenant GUID that tu runtime/auth/DB; khong dung `tenant-demo` hoac placeholder `<SET_REAL_TENANT_GUID>` cho real smoke.
- Neu PostgreSQL/MongoDB/service runtime chua co local, agent phai dung `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` de SSH vao server da cau hinh, kiem tra hoac cai Docker/container can thiet trong network noi bo, roi cap nhat `deploy.local.ps1` local bang endpoint/tunnel dung duoc. Khong ghi host/IP/key/password/connection string that vao docs/log/repo.

## Project Structure

```txt
frontend/
  apps/
  packages/
backend/
  services/
  shared/
infrastructure/
docs/
temp/
```

- Khong tao source moi o root-level `apps/`, `packages/`, `services/`.
- Frontend target: Vue 3, Vite, TypeScript, Pinia, Vue Router, shared UI package.
- Backend target: .NET microservices theo Clean Architecture.
- Data strategy: PostgreSQL, MongoDB, Redis, Kafka/Event Bus khi can scale, SignalR/WebSocket du kien cho realtime.

<!-- gitnexus:start -->
# GitNexus — Code Intelligence

This project is indexed by GitNexus as **hospital-management** (10175 symbols, 22446 relationships, 300 execution flows). Use the GitNexus MCP tools to understand code, assess impact, and navigate safely.

> If any GitNexus tool warns the index is stale, run `npx gitnexus analyze` in terminal first.

## Always Do

- **MUST run impact analysis before editing any symbol.** Before modifying a function, class, or method, run `gitnexus_impact({target: "symbolName", direction: "upstream"})` and report the blast radius (direct callers, affected processes, risk level) to the user.
- **MUST run `gitnexus_detect_changes()` before committing** to verify your changes only affect expected symbols and execution flows.
- **MUST warn the user** if impact analysis returns HIGH or CRITICAL risk before proceeding with edits.
- When exploring unfamiliar code, use `gitnexus_query({query: "concept"})` to find execution flows instead of grepping. It returns process-grouped results ranked by relevance.
- When you need full context on a specific symbol — callers, callees, which execution flows it participates in — use `gitnexus_context({name: "symbolName"})`.

## Never Do

- NEVER edit a function, class, or method without first running `gitnexus_impact` on it.
- NEVER ignore HIGH or CRITICAL risk warnings from impact analysis.
- NEVER rename symbols with find-and-replace — use `gitnexus_rename` which understands the call graph.
- NEVER commit changes without running `gitnexus_detect_changes()` to check affected scope.

## Resources

| Resource | Use for |
|----------|---------|
| `gitnexus://repo/hospital-management/context` | Codebase overview, check index freshness |
| `gitnexus://repo/hospital-management/clusters` | All functional areas |
| `gitnexus://repo/hospital-management/processes` | All execution flows |
| `gitnexus://repo/hospital-management/process/{name}` | Step-by-step execution trace |

## CLI

| Task | Read this skill file |
|------|---------------------|
| Understand architecture / "How does X work?" | `.claude/skills/gitnexus/gitnexus-exploring/SKILL.md` |
| Blast radius / "What breaks if I change X?" | `.claude/skills/gitnexus/gitnexus-impact-analysis/SKILL.md` |
| Trace bugs / "Why is X failing?" | `.claude/skills/gitnexus/gitnexus-debugging/SKILL.md` |
| Rename / extract / split / refactor | `.claude/skills/gitnexus/gitnexus-refactoring/SKILL.md` |
| Tools, resources, schema reference | `.claude/skills/gitnexus/gitnexus-guide/SKILL.md` |
| Index, status, clean, wiki CLI commands | `.claude/skills/gitnexus/gitnexus-cli/SKILL.md` |

<!-- gitnexus:end -->
