---
name: verification-before-completion
description: "Use before marking any task as done. Run verify commands and confirm acceptance criteria pass. Examples: \"Verify trước khi báo xong\", \"Chạy verify\", \"Kiểm tra trước khi Done\""
---

# Verification Before Completion — Clinic SaaS

## When to Use

- Trước khi báo task Done
- Trước khi đề xuất commit
- Sau khi implement để confirm acceptance criteria

## Verification Checklist

### Frontend

```bash
# Bắt buộc
cd frontend && npm run typecheck   # PHẢI PASS
cd frontend && npm run build       # PHẢI PASS

# Nếu có
cd frontend && npm run lint        # SKIP nếu script không tồn tại
```

### Backend

```bash
# Bắt buộc
cd backend && dotnet build --no-restore -v q   # PHẢI PASS

# Nếu có test
cd backend && dotnet test --no-build -v q
```

### API Smoke (nếu có env)

```powershell
# Nạp env trước
. .\deploy.local.ps1

# Smoke theo plan
# POST /api/tenants
# GET /api/tenants
# GET /api/tenants/{id}
# PATCH /api/tenants/{id}/status
```

### Tenant Isolation Check

- [ ] Clinic Admin không thể truy cập data tenant khác
- [ ] Owner Super Admin cross-tenant là explicit use case
- [ ] Public Website resolve tenant từ domain/subdomain đúng

### UI Smoke (nếu có UI)

- [ ] Desktop layout không bị vỡ
- [ ] Mobile layout không bị vỡ
- [ ] Loading state hiển thị đúng
- [ ] Empty state hiển thị đúng
- [ ] Error state hiển thị đúng
- [ ] 409 Conflict state hiển thị đúng (nếu có form)

## Report Format

```
Verify: PASS
```

hoặc nếu FAIL:

```
Verify: FAIL
Lỗi: [chỉ paste lỗi liên quan trực tiếp]
File: [file bị lỗi]
Command: [lệnh đã chạy]
```

## Rules

- Không báo PASS khi chưa chạy verify commands.
- Không báo Done khi verify FAIL.
- Nếu không thể chạy verify (thiếu env, thiếu runtime), ghi rõ lý do và mark "pending verify".
- PASS chỉ ghi PASS — không paste full output.
- FAIL chỉ paste lỗi liên quan — không paste full log.

## Checklist

```
- [ ] Chạy typecheck/build cho lane liên quan
- [ ] Chạy API smoke nếu có env
- [ ] Kiểm tra tenant isolation nếu task chạm data
- [ ] Kiểm tra UI smoke nếu task có UI
- [ ] Acceptance criteria từng item: pass/fail/blocker
- [ ] Report theo format ngắn gọn
```
