# Codex Setup - Clinic SaaS

File nay chi giu setup/tooling cho Codex. Workflow canonical nam trong `AGENTS.md` va `docs/agent-playbook.md`; khong lap lai full workflow tai day.

Phan biet nhanh:
- `AGENTS.md`: bootstrap rule bat buoc, guardrails, reading policy, lane policy. Doc dau tien trong moi task.
- `docs/codex-setup.md`: huong dan tool cho Codex nhu code navigation, MCP, Figma/browser, fallback khi tool loi. Chi doc khi task cham setup/tooling hoac `AGENTS.md` tro toi.

## File Can Biet

- `AGENTS.md`: bootstrap guardrails va reading policy, doc dau tien.
- `docs/agent-playbook.md`: Feature Team Execution Workflow, Short Lead Prompt, Fast/Budget Mode, Full Team Mode, report format.
- `docs/session-continuity.md`: checkpoint/resume protocol.
- `docs/current-task.md`: dashboard tong ngan.
- Lane files: `docs/current-task.frontend.md`, `temp/plan.frontend.md`, `docs/current-task.backend.md`, `temp/plan.backend.md`.

## MCP / Tooling

- Figma MCP dung khi owner yeu cau Figma/visual, task restyle lon, screenshot cho thay UI lech, hoac chuan bi commit UI lon.
- Browser/Playwright MCP dung cho UI smoke/visual QA khi task yeu cau; khong chup screenshot mac dinh cho task nho.
- Web research dung khi owner yeu cau research/latest/inspiration hoac thong tin co the thay doi.
- Khong tao Figma file moi neu owner chua yeu cau ro.

## Code Navigation

- GitNexus da go khoi repo va may (2026-12-05): khong trace duoc DI/CQRS C# va HTTP giua microservices, index hay stale va ton token.
- Tim symbol/caller: `git grep -n "<symbol>"` (hoac `rg` neu co), sau do doc source lien quan.
- Sua interface/contract/DTO/shared package: grep noi implement/inject/goi, ke ca frontend API client neu la HTTP contract.
- Impact check chinh la compiler: `dotnet build backend/ClinicSaaS.Backend.sln`, `npm --prefix frontend run typecheck`.
- Truoc review/commit split: `git diff --stat` + `git diff --check`.

## Archive Policy

- `docs/archive/**` va `temp/archive/**` la cold storage.
- Khong doc archive trong task thuong ngay va khong dua vao default context.
- Chi doc archive khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Runtime / Secret Notes

- Khong ghi secret, token, private key, server IP that, connection string that vao repo/docs/log.
- Backend/API smoke uu tien runtime server test khi owner/session cung cap env phu hop; chi ghi ten bien/session, khong ghi gia tri nhay cam.
- Generated screenshots/logs/test artifacts khong stage/commit neu owner chua yeu cau ro.

## Fast Report Reminder

```txt
Lane:
Action:
Files changed:
Verify:
Skipped/blocker:
Dirty:
Next:
```
