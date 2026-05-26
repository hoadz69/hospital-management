# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**No active frontend implementation slice.**

Frontend local-draft cleanup đang tạm dừng. Chỉ làm FE khi có một trong các điều kiện:
- backend/API contract đã tồn tại và cần wiring thật;
- owner yêu cầu visual/Figma/UI bug cụ thể;
- cần sửa lỗi source frontend rõ ràng trong phạm vi hẹp.

## Current State

- Public Patient Dashboard/Appointments đã đọc action audit history qua Customer/Booking contracts.
- Clinic Admin Notification Preferences, Template Library apply, Owner Billing refund ledger, Patient profile-access audit, Appointments detail/status audit timeline đều đã có wiring source-local theo current-task.
- Các slice FE gần nhất đều đang ở trạng thái source-local/no-test theo owner override.

## Frontend Rules For Current Goal

- Không tạo thêm FE-only local draft cards mặc định.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke trong no-test override.
- Khi có FE slice mới, vẫn phải giữ API fallback/mock hiện có, tenant context ở API client layer, và không thay layout Figma bằng harness tạm.
- FE docs/handoff chỉ cập nhật delta ngắn sau khi có source-local slice xong.

## Allowed Next FE Work

| Priority | Candidate | Trigger |
|---:|---|---|
| 1 | `FE-CAT-STAFF-SCHEDULE-AUDIT-WIRE-01` | Sau khi backend staff schedule audit contract có optional `auditReason/requestedBy`. |
| 2 | Runtime/UI smoke các wiring đã có | Chỉ khi owner bỏ no-test override và runtime seed/migration đã sẵn. |
| 3 | Visual/Figma correction | Chỉ khi owner yêu cầu visual QA/Figma hoặc có lỗi UI cụ thể. |

## Blockers / Caveats

- FE typecheck/build/browser smoke đang bị skip theo owner no-test instruction.
- Runtime smoke cần migration/seed data tương ứng cho Booking/Customer/Billing/Notification/Template.
- Không push. Chỉ commit khi owner yêu cầu rõ; hiện owner đã yêu cầu commit sau một lượt Full Team.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
