# CLAUDE.md - Clinic SaaS / Hospital Management

Entry point cho Claude Code. Luật chung chỉ nằm ở **một nơi** là `AGENTS.md` (dùng chung với Codex/agent khác); file này import nó và chỉ ghi phần riêng của Claude Code. Không copy lại rule chung vào đây để tránh lệch rule giữa các tool.

@AGENTS.md

## Riêng Cho Claude Code

- Subagent definitions: `.claude/agents/*.md` (wrapper mỏng). Checklist chi tiết từng vai: `docs/agents/*.md`. Nếu không có subagent runtime, Lead giả lập tuần tự theo `docs/agents/*.md`.
- Slash commands: `.claude/commands/*.md`.
- Workflow canonical (Short Lead Prompt, Fast/Budget Mode, Full Team Mode, verify, commit split, QA screenshot + artifact cleanup): `docs/agent-playbook.md`.
- Coding discipline + debugging root cause: `rules/coding-rules.md`.
- Figma sources (Design UI, Architecture, Technical Architecture): `docs/agents/figma-ui-agent.md`.
- Resume khi session chết giữa chừng: `docs/session-continuity.md`.
- `.claude/settings.local.json` là file local (đã gitignore), không stage/commit.

Khi cập nhật rule dùng chung: sửa `AGENTS.md` hoặc `docs/agent-playbook.md`, không thêm vào file này.
