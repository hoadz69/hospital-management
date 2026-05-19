---
inclusion: auto
---

# GitNexus — Code Intelligence Rules

Project này được index bởi GitNexus là **hospital-management** (4529 symbols, 9376 relationships, 265 execution flows).

> Nếu GitNexus tool báo index stale, chạy `npx gitnexus analyze` trong terminal trước.

## Always Do

- **PHẢI chạy impact analysis trước khi sửa bất kỳ symbol nào.** Trước khi modify function, class, hoặc method, chạy `gitnexus_impact({target: "symbolName", direction: "upstream"})` và report blast radius (direct callers, affected processes, risk level).
- **PHẢI chạy `gitnexus_detect_changes()` trước khi commit** để verify thay đổi chỉ ảnh hưởng đúng symbols và execution flows dự kiến.
- **PHẢI warn user** nếu impact analysis trả về HIGH hoặc CRITICAL risk trước khi tiến hành edit.
- Khi explore code lạ, dùng `gitnexus_query({query: "concept"})` để tìm execution flows thay vì grep.
- Khi cần full context về một symbol — callers, callees, execution flows — dùng `gitnexus_context({name: "symbolName"})`.

## Never Do

- KHÔNG edit function, class, method mà không chạy `gitnexus_impact` trước.
- KHÔNG bỏ qua HIGH hoặc CRITICAL risk warnings từ impact analysis.
- KHÔNG rename symbols bằng find-and-replace — dùng `gitnexus_rename` để hiểu call graph.
- KHÔNG commit mà không chạy `gitnexus_detect_changes()` để check affected scope.

## Auto-Use Gate

Chạy GitNexus khi task code có blast radius không rõ, chạm:
- API/route/store/shared package
- Backend shared/tenant-security/DB
- Refactor/rename/bug chưa rõ nguồn
- Symbol có khả năng reuse cao

Được bỏ qua GitNexus với:
- Docs nhỏ, text/CSS cục bộ
- File/dòng đã rõ
- Chỉ chạy command verify

## Resources

| Resource | Dùng cho |
|----------|---------|
| `gitnexus://repo/hospital-management/context` | Codebase overview, check index freshness |
| `gitnexus://repo/hospital-management/clusters` | All functional areas |
| `gitnexus://repo/hospital-management/processes` | All execution flows |
| `gitnexus://repo/hospital-management/process/{name}` | Step-by-step execution trace |

## CLI Commands

```bash
# Kiểm tra nhanh
npx gitnexus status
npx gitnexus list

# Re-index sau thay đổi lớn (không update AGENTS.md)
npx gitnexus analyze --skip-agents-md --no-stats --name hospital-management

# Trước review/commit split
npx gitnexus detect-changes --scope all
```

## Skills

| Task | Skill file |
|------|---------------------|
| Hiểu architecture / "How does X work?" | `.kiro/skills/gitnexus/gitnexus-exploring/SKILL.md` |
| Blast radius / "What breaks if I change X?" | `.kiro/skills/gitnexus/gitnexus-impact-analysis/SKILL.md` |
| Trace bugs / "Why is X failing?" | `.kiro/skills/gitnexus/gitnexus-debugging/SKILL.md` |
| Rename / extract / split / refactor | `.kiro/skills/gitnexus/gitnexus-refactoring/SKILL.md` |
| Tools, resources, schema reference | `.kiro/skills/gitnexus/gitnexus-guide/SKILL.md` |
| Index, status, clean, wiki CLI | `.kiro/skills/gitnexus/gitnexus-cli/SKILL.md` |

## Fallback

Nếu GitNexus lỗi/unavailable: fallback `rg` + source liên quan và report ngắn; không dùng blocker chung chung để dừng việc.
