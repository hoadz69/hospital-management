---
name: systematic-debugging
description: "Use when the user is debugging a bug or error. Find root cause before fixing. Examples: \"Debug lỗi này\", \"Tìm root cause\", \"Tại sao X bị lỗi\""
---

# Systematic Debugging — Clinic SaaS

## When to Use

- Có lỗi cụ thể cần tìm root cause
- Behavior không đúng như mong đợi
- Regression sau khi thay đổi code
- Lỗi tenant isolation hoặc security

## Workflow

```
1. Hiểu symptom rõ ràng (error message, log, behavior)
2. Reproduce lỗi nếu có thể
3. Dùng GitNexus để trace execution flow liên quan
4. Xác định root cause trước khi fix
5. Chỉ fix sau khi có root cause rõ
```

## GitNexus Debugging Flow

```
1. gitnexus_query({query: "<error text hoặc symptom>"})
   → Tìm execution flows liên quan

2. gitnexus_context({name: "<suspect symbol>"})
   → Xem callers, callees, processes

3. READ gitnexus://repo/hospital-management/process/{name}
   → Trace step-by-step execution

4. Đọc source files để confirm root cause
```

## Common Patterns

| Symptom | Approach |
|---------|---------|
| 500 Internal Server Error | Query endpoint name → context on handler → trace callees |
| 403 Forbidden | Check tenant context middleware → validateTenantAccess callers |
| 409 Conflict | Check unique constraint handling → duplicate slug/domain logic |
| Null reference | Check null-check trước khi đọc property từ external payload |
| Tenant data leak | Trace tenant_id filter trong repository queries |

## Rules

- Tìm root cause trước, không fix ngay khi chưa rõ nguyên nhân.
- Không thêm workaround che lỗi mà không fix root cause.
- Nếu lỗi liên quan tenant isolation hoặc security, escalate ngay cho owner.
- Ghi rõ root cause trong report trước khi đề xuất fix.

## Report Format

```
Symptom: [mô tả lỗi]
Reproduce: [cách reproduce]
Root cause: [nguyên nhân gốc]
Affected: [files/symbols bị ảnh hưởng]
Fix proposal: [đề xuất fix]
Risk: [LOW/MEDIUM/HIGH]
```

## Checklist

```
- [ ] Hiểu symptom rõ ràng
- [ ] Reproduce lỗi nếu có thể
- [ ] gitnexus_query cho error text/symptom
- [ ] gitnexus_context trên suspect symbol
- [ ] Trace execution flow
- [ ] Đọc source files để confirm
- [ ] Xác định root cause
- [ ] Report root cause trước khi fix
- [ ] Chỉ fix sau khi owner duyệt (nếu scope lớn)
```
