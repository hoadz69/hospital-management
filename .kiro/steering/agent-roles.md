---
inclusion: manual
---

# Agent Roles — Feature Team Execution Workflow

Đọc file này khi cần điều phối team agents, chạy feature team workflow, hoặc phân lane task.

## Agent Assembly Mặc Định

| Loại task | Agents tham gia |
|-----------|----------------|
| UI/component | Lead + Architect (nếu cần boundary) + Frontend + QA + Documentation; Figma UI Agent chỉ khi cần đối chiếu UI source |
| API/backend | Lead + Architect + Backend + Database (nếu chạm schema) + QA + Documentation |
| Full-stack | Lead + Architect + Figma UI + Frontend + Backend + Database + DevOps + QA + Documentation |
| DevOps/deploy | Lead + DevOps + Backend (nếu chạm runtime/API) + QA + Documentation |
| Docs/workflow | Lead + Documentation; Architect/QA nếu rule ảnh hưởng workflow lớn |

Web Research Agent được gọi thêm khi feature cần inspiration UI/UX trước Figma UI Agent.

## Short Lead Prompt Mapping

```txt
Lead Agent: bắt đầu <task>   → intake + lane classification + implement nếu scope rõ
Lead Agent: làm tiếp <task>  → resume từ git status + lane checkpoint
Lead Agent: verify <task>    → chạy Step 7 với QA Agent; không code thêm
Lead Agent: chia commit <task> → review/scope/secret check + đề xuất commit split
```

**Short prompt là action trigger thật — không acknowledge-only.**

## Feature Team Execution Workflow (10 Steps)

1. **Intake** — Owner mô tả yêu cầu; Lead xác định lane.
2. **Team Assembly** — Lead chọn agents theo loại feature.
3. **Source Of Truth** — Mỗi agent đọc đúng source trước khi làm.
4. **Joint Plan** — Lead ghi plan vào lane file phù hợp.
5. **Owner Approval Gate** — Feature lớn/cross-lane: chờ owner duyệt. Task nhỏ trong lane đã có plan: implement ngay.
6. **Parallel Execution** — Mỗi agent chỉ chạm lane của mình.
7. **Integration** — Lead gom kết quả, check API contract FE/BE, migration status, env notes.
8. **Verification** — QA Agent chạy checklist: build/typecheck/test, API smoke, UI route smoke, edge states, tenant isolation.
9. **Status Update** — Documentation Agent cập nhật dashboard, lane files, roadmap.
10. **Commit Split** — Lead đề xuất commit split theo lane; không commit nếu owner chưa yêu cầu.

## Agent Boundaries

- Frontend Agent: chỉ sửa `frontend/apps/*` và `frontend/packages/*`.
- Backend Agent: chỉ sửa `backend/services/*` và `backend/shared/*`.
- Database Agent: chỉ sửa migration/schema/index/seed/query docs.
- Figma UI Agent: chỉ đọc Figma; chỉ sửa Figma khi owner cho phép rõ.
- DevOps Agent: chỉ sửa file deployment/runtime/config được duyệt.
- QA Agent: không sửa source code trừ khi Lead cho phép vá nhỏ trong slice đang test.
- Documentation Agent: chỉ cập nhật docs đúng lane và dashboard tổng quan.

## Fast Mode vs Full Team Mode

**Fast Mode (mặc định):** Đọc tối thiểu, không gọi full subagents/Figma/screenshot nếu không cần. Dùng cho short prompt như `làm A7`, `tiếp tục A7`, `fix A7`, `verify A7`.

**Full Team Mode:** Chỉ chạy khi owner nói rõ `chạy Feature Team`, `full team`, `completion gate`, `visual QA`, `Figma check`, `screenshot verify`, hoặc task chạm nhiều vùng lớn/rủi ro cao.

## Plan File Convention

```txt
temp/plan.backend.md    → Backend lane active plan
temp/plan.frontend.md   → Frontend lane active plan
temp/plan.devops.md     → DevOps lane active plan
temp/plan.md            → Index trỏ sang lane plans (không chứa chi tiết)
```

Active plan phải có: active goal, progress checklist, next decision, implementation rules, likely files/areas, acceptance criteria, verify plan, blockers/caveats.

## Agent Docs Chi Tiết

```txt
docs/agents/lead-agent.md
docs/agents/architect-agent.md
docs/agents/backend-agent.md
docs/agents/database-agent.md
docs/agents/devops-agent.md
docs/agents/qa-agent.md
docs/agents/documentation-agent.md
docs/agents/frontend-agent.md
docs/agents/web-research-agent.md
docs/agents/figma-ui-agent.md
```
