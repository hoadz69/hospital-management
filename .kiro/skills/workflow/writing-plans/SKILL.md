---
name: writing-plans
description: "Use when the user needs to create or update a plan before implementing. Examples: \"Tạo plan cho feature này\", \"Cập nhật plan frontend\", \"Lead Agent: lập plan cho A5.2\""
---

# Writing Plans — Clinic SaaS

## When to Use

- Trước khi implement feature mới
- Khi task cross-lane hoặc scope chưa rõ
- Khi owner yêu cầu plan/lead-plan
- Khi cần cập nhật active plan sau khi hoàn thành một slice

## Workflow

```
1. Đọc docs/current-task.md → xác định lane và trạng thái hiện tại
2. Đọc lane plan file (temp/plan.frontend.md hoặc temp/plan.backend.md)
3. Đọc docs/roadmap/clinic-saas-roadmap.md → xác định phase/task trong roadmap
4. Tạo/cập nhật plan với đầy đủ sections bắt buộc
5. Dừng lại chờ owner duyệt (trừ khi owner đã nói làm luôn)
```

## Plan File Convention

| Lane | File |
|------|------|
| Frontend | `temp/plan.frontend.md` |
| Backend | `temp/plan.backend.md` |
| DevOps | `temp/plan.devops.md` |
| Index | `temp/plan.md` (chỉ trỏ sang lane plans) |

## Required Sections trong Active Plan

```markdown
## Current Active Slice
[Tên slice/task đang làm]

## Active Goal
[Mục tiêu cụ thể của slice này]

## Progress Checklist
- [ ] Step 1
- [ ] Step 2
- [x] Step 3 (done)

## Next Decision
[Quyết định tiếp theo cần owner duyệt hoặc agent thực hiện]

## Implementation Rules
[Rules cụ thể cho slice này]

## Likely Files / Areas
[Danh sách file/folder dự kiến sẽ chạm]

## Acceptance Criteria
[Tiêu chí để xem slice là Done]

## Verify Plan
[Lệnh verify cụ thể]

## Blockers / Caveats
[Blocker hoặc điều kiện cần chú ý]

## Archive Index
[Link sang history nếu cần]
```

## Rules

- Không implement khi đang viết plan.
- Không commit khi đang viết plan.
- Sau khi tạo plan xong, dừng lại và report cho owner.
- Khi phase/wave/task lớn Done, đánh dấu trong `docs/roadmap/clinic-saas-roadmap.md`.
- Không append full history vào active plan; chỉ giữ Done summary ngắn và chuyển sang next active slice.

## Checklist

```
- [ ] Đọc docs/current-task.md
- [ ] Đọc lane plan file hiện tại
- [ ] Xác định phase trong roadmap
- [ ] Tạo/cập nhật plan với đầy đủ sections
- [ ] Ghi rõ scope, out-of-scope, agents, allowed files
- [ ] Ghi acceptance criteria và verify commands
- [ ] Dừng lại chờ owner duyệt
```
