---
inclusion: auto
---

# Project Bootstrap — Clinic SaaS / Hospital Management

Đọc file này trước mọi task. Đây là guardrails và reading policy bắt buộc cho toàn bộ project.

## Source Of Truth

- Product/architecture: `clinic_saas_report.md`, `architech.txt`
- Workflow canonical: `docs/agent-playbook.md`
- Session/resume/checkpoint: `docs/session-continuity.md`
- Dashboard tổng: `docs/current-task.md`
- Backend lane: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend lane: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Agent details: `docs/agents/*.md`
- Rules theo scope: `rules/*.md`

## Reading Policy

- Task nhỏ frontend: đọc `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`, `rules/coding-rules.md`, và source liên quan.
- Task nhỏ backend: đọc `docs/current-task.md`, `docs/current-task.backend.md`, `temp/plan.backend.md`, `rules/coding-rules.md`, `rules/backend-coding-rules.md`; thêm `rules/database-rules.md` nếu scope cần.
- Task docs/workflow/Lead/full-team/cross-lane: đọc `docs/agent-playbook.md` và agent docs liên quan.
- `docs/archive/**` và `temp/archive/**` là cold storage — không đọc trong task thường ngày.
- `clinic_saas_report.md` và `architech.txt` chỉ đọc full khi đổi hướng product/architecture.

## Guardrails Bắt Buộc

- Không commit, push, stage nếu owner chưa yêu cầu rõ.
- Không revert/xóa thay đổi của owner. Nếu worktree dirty, đọc và làm việc quanh thay đổi đó.
- Không xóa file nếu owner chưa yêu cầu, trừ file mới do chính task hiện tại tạo ra.
- Không đưa secret, IP server thật, connection string thật, token, SSH key/private key vào repo/docs/log.
- Không sửa ngoài scope. Nếu thấy vấn đề ngoài scope, ghi note/report thay vì tự sửa.
- Không tạo Figma file mới nếu owner chưa yêu cầu rõ.
- Không stage/commit screenshot/log/generated artifacts.
- Sau mỗi task phải report: lane, action, files changed/reviewed, verify, blocker/skipped, dirty, next.

## Approval / Execution Rule

- Nếu owner chỉ hỏi/review/phân tích: chỉ đọc/phân tích/report, không code.
- Nếu owner yêu cầu plan/lead-plan: tạo/cập nhật plan lane phù hợp, không implement cho đến khi owner duyệt.
- Nếu owner yêu cầu implement/code/action mà chưa có plan duyệt: tạo lead-plan trước và dừng, trừ khi owner nói rõ làm luôn/đã duyệt.
- Nếu owner nói rõ làm luôn/đã duyệt/bắt đầu implement/tiếp tục approved scope: thực hiện trong scope, vẫn giữ guardrails.
- Prompt ngắn `Lead Agent: bắt đầu/làm tiếp/verify/chia commit <task>` là action trigger thật; không acknowledge-only.

## Lane Rule

- `docs/current-task.md` chỉ là dashboard tổng ngắn, không chứa chi tiết lane.
- Backend/DevOps chỉ cập nhật `docs/current-task.backend.md` và `temp/plan.backend.md`.
- Frontend chỉ cập nhật `docs/current-task.frontend.md` và `temp/plan.frontend.md`.
- Nếu không chắc lane, ghi note ngắn vào dashboard tổng và cho Lead phân loại.

## Token / Budget Rule

- Fast/Budget Mode là mặc định cho task nhỏ: đọc tối thiểu theo reading policy.
- PASS chỉ ghi PASS. FAIL chỉ paste lỗi liên quan trực tiếp.
- Không paste full logs, full diff, full file lớn.
- Fast report mặc định: `Lane`, `Action`, `Files changed`, `Verify`, `Skipped/blocker`, `Dirty`, `Next`.

## Architecture / Security Invariants

- Multi-tenant là bắt buộc. Tenant-owned data phải có tenant context hợp lệ.
- Clinic Admin chỉ thao tác trong tenant của họ. Owner Super Admin mới được thao tác cross-tenant/platform scope.
- Public Website resolve tenant qua domain/subdomain.
- Thiếu tenant context hoặc invalid security context thì fail rõ ràng, không fallback hardcoded.
- Command có nhiều DB operations cần transaction boundary rõ.
- Không fire-and-forget task từ request handler nếu chưa có thiết kế queue/background service.

## Language Rule

- Trả lời owner, plan, report, handoff, roadmap update và agent docs bằng tiếng Việt.
- Code identifiers, commands, API path, log/error gốc được giữ tiếng Anh.
- Comment/XML doc/SQL comment mới hoặc đoạn đang sửa ưu tiên tiếng Việt.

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

- Không tạo source mới ở root-level `apps/`, `packages/`, `services/`.
- Frontend target: Vue 3, Vite, TypeScript, Pinia, Vue Router, shared UI package.
- Backend target: .NET microservices theo Clean Architecture.
- Data strategy: PostgreSQL, MongoDB, Redis, Kafka/Event Bus khi cần scale, SignalR/WebSocket dự kiến cho realtime.
