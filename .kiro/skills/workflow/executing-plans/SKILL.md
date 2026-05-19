---
name: executing-plans
description: "Use when the user has an approved plan and wants to implement it. Examples: \"Plan đã duyệt, làm luôn\", \"Tiếp tục Current Active Slice\", \"Implement theo plan\""
---

# Executing Plans — Clinic SaaS

## When to Use

- Owner đã duyệt plan và yêu cầu implement
- Owner nói "làm luôn", "đã duyệt", "tiếp tục", "bắt đầu implement"
- Resume từ checkpoint sau khi session bị gián đoạn

## Workflow

```
1. Đọc lane plan file → xác định Current Active Slice
2. Chạy git status --branch --short và git diff --stat
3. Áp dụng GitNexus auto-use gate nếu task có blast radius không rõ
4. Implement đúng scope trong Current Active Slice
5. Verify theo verify plan trong lane plan file
6. Cập nhật progress checklist trong lane plan file
7. Report theo format AGENTS.md
```

## Resume Protocol

Khi resume sau session gián đoạn:

```
1. git status --branch --short
2. git diff --stat
3. Đọc lane current-task file (docs/current-task.frontend.md hoặc docs/current-task.backend.md)
4. Đọc lane plan file → tìm last stopping point
5. Tiếp tục từ đúng điểm dừng
```

## Scope Rules

- Chỉ làm trong Current Active Slice đã được duyệt.
- Không lan sang slice khác hoặc lane khác.
- Nếu phát hiện vấn đề ngoài scope, ghi note và report cho owner.
- Không commit nếu owner chưa yêu cầu rõ.

## Verify Before Done

Trước khi báo Done, phải chạy verify commands trong plan:

**Frontend:**
```bash
cd frontend && npm run typecheck
cd frontend && npm run build
```

**Backend:**
```bash
cd backend && dotnet build --no-restore -v q
```

**API smoke (nếu có env):**
```bash
. .\deploy.local.ps1  # nạp env trước
# Sau đó chạy smoke theo plan
```

## Report Format

```
Lane: [frontend/backend/devops]
Action: implement/resume
Files changed: [danh sách file]
Verify: PASS / FAIL + lỗi liên quan
Skipped/blocker: [nếu có]
Dirty: [untracked/modified còn lại]
Next: [bước tiếp theo]
```

## Checklist

```
- [ ] Đọc Current Active Slice trong lane plan
- [ ] git status + git diff --stat
- [ ] GitNexus impact check nếu cần
- [ ] Implement đúng scope
- [ ] Chạy verify commands
- [ ] Cập nhật progress checklist trong plan
- [ ] Report theo format AGENTS.md
- [ ] Không commit nếu owner chưa yêu cầu
```
