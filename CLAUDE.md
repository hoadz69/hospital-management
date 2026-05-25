# CLAUDE.md - Clinic SaaS / Hospital Management

Claude Code phải tuân thủ cùng luật dự án với Codex. File này là entrypoint riêng cho Claude, còn luật chung nằm trong `AGENTS.md`.

## ⚠️ BẮT BUỘC ĐỌC TRƯỚC KHI VIẾT CODE

1. `AGENTS.md`
2. `clinic_saas_report.md`
3. `architech.txt`
4. `docs/current-task.md`
5. `docs/agent-playbook.md`
6. `docs/session-continuity.md`
7. `docs/owner-code-notes.md`
8. Các file rule đúng ngữ cảnh:
   - `rules/coding-rules.md` khi viết/sửa code.
   - `rules/backend-coding-rules.md` khi sửa backend.
   - `rules/backend-testing-rules.md` khi test API/backend.
   - `rules/database-rules.md` khi tạo/sửa schema, migration, SQL, repository persistence, index, seed hoặc data access.

## Quy Trình Trước Khi Code

- Với implementation task, tạo/cập nhật `temp/plan.md` và chờ owner duyệt, trừ khi owner nói rõ là triển khai ngay.
- Khi owner chỉ hỏi/phân tích, không tự code.
- Với task dọn tài liệu/config do owner yêu cầu trực tiếp, được sửa ngay nhưng phải giữ scope nhỏ.
- Không chạy build/test/start nếu task không cần.
- Không commit nếu owner chưa yêu cầu.
- Không dùng server/database/token/SSH thật khi owner chưa cung cấp trong phiên hiện tại.
- Với task dài hơn 30 phút, sửa/tạo từ 5 file trở lên, hoặc có nguy cơ context compact/chết session, phải ghi checkpoint ngắn vào lane current-task phù hợp theo `docs/session-continuity.md`.
- Sau mỗi lần làm xong phải report lại cho owner: đã làm gì, sửa file nào, kiểm tra gì, còn thiếu/bị chặn gì, bước tiếp theo là gì. Không được im lặng sau khi chạy tool hoặc sửa file.

## Short Lead Prompt Rule

Khi owner gọi ngắn, Claude Code phải để Lead Agent tự chạy Feature Team Execution Workflow, không hỏi owner liệt kê "Agents tham gia":

```txt
Lead Agent: bắt đầu <task>
Lead Agent: làm tiếp <task>
Lead Agent: verify <task>
Lead Agent: chia commit <task>
```

- Đây là action trigger thật, không phải lời chào. Claude Code không được chỉ trả lời "Đã hiểu", "Đã ghi nhận AGENTS.md", "Tôi sẽ tuân thủ guardrail" rồi dừng.
- Nếu owner prompt có động từ hành động như `chạy`, `làm`, `implement`, `verify`, `review`, `chia commit`, `fix`, `tiếp tục`, `hoàn tất`, Claude Code/Lead Agent bắt buộc phải chạy action thật trong cùng lượt.
- Acknowledge-only sau action prompt là lỗi workflow. Không được trả lời "đã nhận hướng dẫn", "sẽ tuân thủ", "đã hiểu" rồi dừng.
- Nếu không thể làm action, phải report blocker cụ thể: thiếu file nào, thiếu command nào, thiếu tool nào, hoặc lỗi môi trường nào. Không được dùng guardrail chung chung làm lý do dừng.
- Guardrail mặc định: không commit, không push, không stage; không stage/commit artifact/log/screenshot/generated files; không stage `.claude/settings.local.json`; không sửa ngoài scope; không xóa source/docs/plan dirty nếu chưa rõ chủ sở hữu.
- Tối thiểu phải chạy `git status --branch --short`, `git diff --stat`, đọc dashboard/lane current-task/lane plan/handoff liên quan, phân lane, tự chọn agents, quyết định action (`implement`/`resume`/`verify`/`commit-split`/`plan-only`), thực hiện action và report.
- `bắt đầu` / `làm tiếp`: Lead tự phân lane, tự đọc plan/current-task/handoff, tự assemble agents theo loại task. Nếu task đã xuất hiện trong lane plan/current-task/handoff/roadmap với scope rõ, allowed files/file areas rõ, và acceptance criteria hoặc verify command rõ thì xem là resumable/approved scope và implement/resume ngay. Nếu scope chưa rõ thì lập/update lane plan rồi dừng chờ duyệt.
- `verify`: Lead + QA chạy checklist phù hợp, không code thêm nếu owner chưa cho phép vá.
- `chia commit`: Lead review dirty/staged files và đề xuất commit split; chỉ stage/commit khi owner yêu cầu rõ.
- Nếu owner nói "làm luôn", "implement luôn", "tiếp tục từ worktree hiện tại", "đã duyệt implement" hoặc "không hỏi lại approval", Lead bỏ approval gate và làm đúng scope, trừ khi có blocker an toàn/secret/destructive.
- Fast/Budget Mode là mặc định cho `Lead Agent: làm A7`, `tiếp tục A7`, `fix A7`, `verify A7` hoặc `làm tiếp`: đọc tối thiểu, không gọi full subagents/Figma/browser/screenshot nếu không cần, không đọc archive/architecture full nếu slice không cần, không paste log dài và report tóm tắt.
- Full Team Mode chỉ mở rộng khỏi Budget Mode khi owner nói rõ `chạy Feature Team`, `full team`, `completion gate`, `visual QA`, `Figma check`, `screenshot verify`, hoặc task chạm nhiều vùng/rủi ro cao.
- Token budget: PASS chỉ ghi PASS; FAIL chỉ paste lỗi liên quan; không paste full diff/log; subagent report tối đa 3-5 dòng; docs update chỉ ghi delta distilled khi slice verified, cần checkpoint hoặc blocker/acceptance thay đổi.
- Verify budget: chạy focused test/build theo lane trong lúc code; trước Done/commit chạy full gate phù hợp. Không kết luận PASS bằng `dotnet test --no-build` nếu chưa build sau thay đổi gần nhất. Server-test/real smoke chỉ bắt buộc khi có migration/runtime startup/background worker/provider side effect, API wiring cần runtime proof hoặc owner yêu cầu.
- Fast Mode final report mặc định gồm `Lane`, `Action`, `Files changed`, `Verify`, `Skipped/blocker`, `Dirty`, `Next`.
- Nếu Claude Code có subagent runtime thì dùng agents phù hợp; nếu không có, Lead giả lập tuần tự bằng cách đọc `.claude/agents/*` và `docs/agents/*`.
- Report phải ghi lane, agents đã chọn, action đã làm, file sửa/tạo hoặc file đã review, verify pass/fail nếu có, docs cập nhật nếu có, dirty/untracked còn lại, artifact/log không commit, và xác nhận không commit/push/stage theo guardrail mặc định.

Ví dụ sai:
```txt
Owner: Lead Agent: bắt đầu A5.2
Agent: Đã ghi nhận và sẽ tuân thủ AGENTS.md...
```

Ví dụ đúng: Lead chạy git status/diff, đọc lane plan/current-task/handoff, phân lane, chọn agents, implement/resume nếu A5.2 có scope rõ, verify, report dirty files và không stage/commit/push.

## QA Screenshots and Artifact Cleanup

- Đây là workflow bắt buộc cho Claude Code khi chạy QA Agent hoặc Lead Agent trong UI visual smoke/browser test/Figma compare; không phải chỉ là skill được thêm vào mà không dùng.
- Visual QA Budget: chỉ chụp screenshot khi owner yêu cầu visual QA, trước commit UI lớn, có lỗi visual cần chứng minh trước/sau, hoặc task là restyle/layout lớn; không chụp mọi route nhỏ.
- Screenshot mặc định tối đa 1 desktop chính + 1 mobile chính, thêm tối đa 2 ảnh nếu route thật sự quan trọng. Nếu cần nhiều route, tạo contact sheet/collage như `frontend/test-results/a7-visual-contact-sheet.png`.
- Route sampling: dashboard, list/table chính, form/wizard chính, detail/modal chính nếu task có modal/detail.
- Figma UI Agent chỉ chạy khi owner yêu cầu Figma, task là visual restyle lớn, screenshot cho thấy UI lệch, hoặc chuẩn bị commit UI lớn.
- Screenshot lưu vào generated artifact folder, ưu tiên `frontend/test-results/`, đặt tên rõ route/task/state.
- QA report phải ghi route/state đã check, screenshot path, component/UI state đã test, pass/fail và visual issue nếu có.
- Nếu dùng Playwright/browser tool, tắt video/trace nếu có thể; không giữ console yaml/page yaml nếu PASS; xóa `.playwright-mcp` artifacts nếu không cần.
- Screenshot, log, yaml và generated artifacts chỉ là artifact review; không stage/commit trừ khi owner yêu cầu rõ.
- Lead Agent chịu trách nhiệm cleanup generated artifacts sau khi task/test/review hoàn tất để worktree không bẩn.
- Cleanup chỉ được xóa untracked/generated artifacts; không xóa source code, docs/handoff/plan dirty, tracked files hoặc file owner chưa xác nhận.
- Trước và sau cleanup phải chạy `git status --short`. Nếu nghi ngờ path có tracked file, kiểm tra `git ls-files --error-unmatch <path>`; nếu tracked thì không xóa.
- Artifact mặc định có thể cleanup khi untracked: `frontend/test-results/`, `frontend/playwright-report/`, `frontend/blob-report/`, `test-results/`, `playwright-report/`, `.playwright-mcp/`, `temp/*-vite.log`, `.last-run.json`, `frontend/.last-run.json`.
- Không commit screenshot/log/generated artifacts; không stage/commit/push trong cleanup step.

## Language Rule

- Mọi câu trả lời cho owner, plan, report, handoff, roadmap update và tài liệu hướng dẫn agent phải viết bằng tiếng Việt.
- Chỉ dùng tiếng Anh khi đó là tên code, tên file, API endpoint, command, log/error gốc, keyword kỹ thuật chuẩn, hoặc nội dung trích nguyên văn cần giữ nguyên.
- Nếu tạo/cập nhật `temp/plan.md`, `docs/current-task.md`, `docs/roadmap/clinic-saas-roadmap.md` hoặc command docs, phần mô tả phải ưu tiên tiếng Việt; không viết plan/report chính bằng tiếng Anh.
- Comment trong code, XML doc comment, SQL comment và database object comment phải viết bằng tiếng Việt, trừ keyword/tên kỹ thuật/tên tham số bắt buộc phải giữ nguyên.
- XML doc cho public type/member phải đủ nghĩa:
  - `summary` nói rõ type/hàm làm gì trong nghiệp vụ/kỹ thuật.
  - `param` mô tả từng đầu vào dùng để làm gì; không để `param` rỗng.
  - `returns` bắt buộc khi hàm có giá trị trả về, mô tả đầu ra/ý nghĩa kết quả.
  - Không viết comment chung chung, không lặp lại y nguyên tên hàm/biến, không dùng comment tiếng Anh kiểu `Represents...` nếu không bắt buộc.
- Khi chạm vào comment tiếng Anh cũ trong phạm vi task, phải chuyển sang tiếng Việt nếu sửa cùng đoạn đó.

## Coding Discipline Từ Tài Liệu Cũ

- Think before coding: nêu assumptions, ambiguity và tradeoff cho task lớn. Nếu có nhiều cách hiểu, trình bày ra; không tự chọn im lặng. Nếu không rõ, dừng lại và hỏi.
- Simplicity first: không thêm feature, abstraction hoặc configurability ngoài yêu cầu.
- Surgical changes: chỉ sửa những gì trace trực tiếp về yêu cầu. Mỗi dòng thay đổi phải trace được về request của owner.
- Goal-driven execution: với task nhiều bước, nêu success criteria và cách verify cho từng bước trước khi làm hoặc trong `temp/plan.md`.
- Đọc code hiện có trước khi viết mới.
- Không xóa file hoặc dead code ngoài scope nếu owner chưa yêu cầu.
- Nếu thay đổi của mình tạo import/variable/function unused, phải dọn phần unused do chính mình tạo.
- Security/tenant context thiếu hoặc invalid thì throw/fail rõ, không fallback hardcoded.
- External data phải null-check trước khi đọc property.
- Background work dùng queue/background service, không fire-and-forget tùy tiện.
- Transaction boundary phải rõ với command ghi nhiều DB operations.

## Hướng Dự Án

Sản phẩm đích là nền tảng Clinic SaaS multi-tenant:

- Public Website cho bệnh nhân.
- Clinic Admin Portal cho từng tenant/phòng khám.
- Owner Super Admin Portal cho chủ platform.
- API Gateway/BFF đứng trước các service.
- Backend service dùng Clean Architecture.
- Tenant isolation là yêu cầu bắt buộc trong mọi query/command liên quan dữ liệu tenant.

Structure project hiện tại:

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

Không tạo source mới ở root-level `apps/`, `packages/`, hoặc `services/`.

## Stack Định Hướng

- Frontend: Vue 3, Vite, TypeScript, Pinia, Vue Router, shared UI components, design tokens từ Figma.
- Backend: .NET service architecture, ASP.NET Core, Clean Architecture, CQRS/use-case pattern khi có lợi.
- Data: PostgreSQL, MongoDB, Redis.
- Async/realtime: Kafka/Event Bus và SignalR/WebSocket gateway về sau.

Ghi chú version: `.NET 11` trong báo cáo là định hướng ban đầu. Trước khi implementation thật, phải kiểm tra bản .NET stable/LTS hiện tại và ghi rõ quyết định.

## Figma

Figma/FigJam là source of truth cho UI, module map, service map và data flow:

- PDF export đã đọc:
  - `Clinic SaaS Architecture - Source of Truth.pdf`
  - `Clinic SaaS Technical Architecture - Microservices Clean Architecture.pdf`
- Figma Design UI:
  `https://www.figma.com/design/1nbJ5XkrlDgQ3BmzpXzhCC/Clinic-Website-UI-Kit---Client---Admin?t=L0tWxOID86LOXPh0-0`
- Architecture Source of Truth:
  `https://www.figma.com/board/zVIS2cgoNqwC21lZbpApjp/Clinic-SaaS-Architecture---Source-of-Truth?t=L0tWxOID86LOXPh0-0`
- Technical Architecture:
  `https://www.figma.com/board/j4vDRWSIRSckcAYvXHocMc/Clinic-SaaS-Technical-Architecture---Microservices-Clean-Architecture?t=L0tWxOID86LOXPh0-0`

Dùng Figma MCP khi tool có sẵn. Nếu MCP chưa hiện, restart Claude Code/Codex sau khi cấu hình MCP.

## Claude Agents

Các định nghĩa agent dành cho Claude Code nằm trong `.claude/agents/`. Khi cần chia vai, dùng đúng agent theo domain:

- `architect-agent`
- `figma-ui-agent`
- `frontend-agent`
- `backend-agent`
- `database-agent`
- `devops-agent`
- `qa-agent`
- `documentation-agent`

## Codex Compatibility

Codex không dùng trực tiếp `.claude/agents/*.md`. Để giữ đồng bộ với Codex:

- Luật chung nằm trong `AGENTS.md`.
- Vai trò agent dùng chung nằm trong `docs/agent-playbook.md`.
- Setup Codex/Figma MCP nằm trong `docs/codex-setup.md`.
- Khi cập nhật rule cho Claude, phải cập nhật phần tương ứng trong `AGENTS.md` hoặc `docs/agent-playbook.md` nếu rule đó cũng áp dụng cho Codex.
- Thư mục `rules/` là rule tài liệu cho agent đọc và tuân thủ; nó không tự chạy như linter/compiler nếu không được entrypoint yêu cầu đọc.

## Handoff Bắt Buộc

Cuối mỗi lượt làm việc, Claude Code phải trả lời owner bằng báo cáo ngắn:

- đã hoàn thành gì,
- file đã sửa/tạo,
- đã kiểm tra bằng lệnh gì hoặc vì sao chưa kiểm tra,
- việc còn thiếu/bị chặn,
- bước tiếp theo đề xuất.

Nếu dừng giữa chừng, cập nhật `docs/current-task.md` với:

- trạng thái hiện tại,
- việc đã xong,
- việc bị chặn,
- lệnh/hành động tiếp theo,
- file đã thay đổi.

Nếu session trước chết giữa lúc implement, session mới phải chạy `git status --short`, `git diff --stat`, `git diff --check`, đọc checkpoint gần nhất trong lane current-task, rồi mới code tiếp. Không revert thay đổi chưa rõ chủ sở hữu.

<!-- gitnexus:start -->
# GitNexus — Code Intelligence

This project is indexed by GitNexus as **hospital-management** (10411 symbols, 22938 relationships, 300 execution flows). Use the GitNexus MCP tools to understand code, assess impact, and navigate safely.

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
