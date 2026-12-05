# Figma/UI Slice Progress - Figma V3 / Full Team Loop

Ngay cap nhat: 2026-12-06 (review vong 2)

File nay la dashboard tri thuc tien do ngan cho Figma V3/UI/user-flow slice dang duoc track rieng. Day khong phai % hoan thanh toan bo project va khong thay the `docs/current-task.md` hoac lane plan.

## Reporting Rule

Khi owner hoi status/progress/Figma, hoac khi task hoan tat/thay doi tracked UI slice, report nen co:
- **Current Figma frame/slice**: ten frame, node id neu co, route/app.
- **Progress**: so frame/slice Done tren tong tracked, %, con lai %.
- **Evidence**: verify chinh da chay.
- **Next**: frame/slice tiep theo.

Neu frame den tu `temp/figma-v3-missing-frames-spec.md` va chua co node id trong Figma, ghi `Source spec only, no Figma node id yet`.
Neu task khong lien quan UI/Figma va owner khong hoi progress, khong dua muc nay vao final report de tiet kiem token.

## Progress Formula

Current tracked scope = Figma V3 frontend/user-flow frames va runtime FE slices dang duoc full-team loop track trong active docs. Scope nay khong bao gom toan bo backend, DevOps, database, billing, production hardening, security, QA, docs va cac milestone chua dua vao tracker.

```txt
percent_done = round(done_tracked_items / total_tracked_items * 100, 1)
percent_remaining = 100 - percent_done
```

Backend/platform milestones van duoc track trong `docs/current-task.backend.md` va roadmap rieng; chi cong vao file nay khi co active full-team tracking item ro rang.

## Current Snapshot

| Metric | Value |
|---|---:|
| Total tracked items | 53 |
| Done / Verified | 49 |
| Remaining | 4 |
| Percent done | 92.5% |
| Percent remaining | 7.5% |
| Total Figma V3 Page `65:2` Frames | 95 (78 cũ + 15 vẽ 2026-12-05 + 2 vẽ review vòng 2) |

> Review vòng 2 (2026-12-06): tách item "Owner Admin Operations Suite" cũ. 4 trang `/templates`, `/monitoring`, `/audit-logs`, `/settings` chỉ có dữ liệu tĩnh, chưa có API owner nên chuyển về Remaining (theo rule không tính UI preview là Done).

Last completed:
- **Frame/slice**: `V3 - Owner Admin · Platform Panorama & Operations Suite` + 14 missing frames V3 trên Figma Page `65:2`
- **Source**: Figma file `1nbJ5XkrlDgQ3BmzpXzhCC` · Page `65:2` (Node IDs `347:2` .. `350:166`)
- **Route/app**: `owner-admin /overview`, `/domains`, `/templates`, `/billing`, `/monitoring`, `/audit-logs`, `/settings`
- **Status**: Done/Verified (Figma screenshot verified + Vue 3 strict typecheck/build PASS)

Current next candidate:
- **Frame/slice**: Owner Admin `/audit-logs` (Figma `126:300` wireframe) — cần `GET /api/owner/audit-logs` trước.
- **Status**: Chờ backend Owner API; xem bảng Remaining.

## Tracked Remaining Items

| Item | Source | Target | Status |
|---|---|---|---|
| Owner Global Template Library | Figma `354:2` "V3 - Owner Admin · Global Template Library" (vẽ review vòng 2) | `owner-admin /templates` + `GET /api/owner/templates` | Preview (dữ liệu mẫu) |
| Owner Audit Log | Figma `126:300` (wireframe) | `owner-admin /audit-logs` + `GET /api/owner/audit-logs` | Preview (dữ liệu mẫu) |
| Owner Monitoring & Support | Figma `126:458` (wireframe) | `owner-admin /monitoring` + `GET /api/owner/monitoring/health` | Preview (dữ liệu mẫu) |
| Owner System Settings Platform | Figma `126:710` (wireframe) | `owner-admin /settings` + `GET/PUT /api/owner/platform-settings` | Preview (chưa lưu server) |

## Recently Completed Figma/User-Flow Items (Đầy Đủ Figma Node IDs)

| Item | Figma Node ID (Page `65:2`) | Target Route / App | Status |
|---|---|---|---|
| Owner Admin Platform Panorama + Domains/SSL + Billing tổng (`/overview`, `/domains`, `/billing`) | `350:166`, `125:2`, `125:122`, `126:612` | `owner-admin` (Domains/Billing đọc API thật từ review vòng 2) | Done/Verified |
| Owner Admin Onboarding Wizard (5-Step) | `350:82` | `owner-admin /owner/tenants/onboard` | Done/Verified |
| Owner Admin Tenant Billing Detail & Refund Outbox | `350:2` | `owner-admin /clinics/:tenantId/billing` | Done/Verified |
| Clinic Admin Notification Preferences & Delivery Outbox | `349:189` | `clinic-admin /settings/notifications` | Done/Verified |
| Clinic Admin Patient Full Profile Edit | `349:108` | `clinic-admin /patients/:patientId/edit` | Done/Verified |
| Clinic Admin Doctor Create/Edit Form | `349:2` | `clinic-admin /staff/new`, `/staff/:staffId/edit` | Done/Verified |
| Public Search Results | `350:120` | `public-web /search` | Done/Verified |
| Patient Portal Mobile (375w) | `348:254` | `public-web /patient/* (mobile)` | Done/Verified |
| Patient Portal Messaging | `348:209` | `public-web /patient/messages` | Done/Verified |
| Patient Portal Lab Results | `348:145` | `public-web /patient/lab-results` | Done/Verified |
| Patient Portal Appointment History | `348:78` | `public-web /patient/appointments` | Done/Verified |
| Patient Portal Dashboard | `348:2` | `public-web /patient/dashboard` | Done/Verified |
| Public Auth Login / Register / Forgot / OTP | `244:2`, `347:2`, `347:54`, `347:74` | `public-web /auth/*` | Done/Verified |
| Clinic Admin V3 core screens | Figma V3 page `65:2` (`119:*`, `121:*`, `122:*`, `123:*`, `189:2`) | dashboard, appointments, patients, staff, records, billing, reports, notifications, settings | Done/Verified |
| Public Website V3 core screens | Figma V3 frames `68:*`, `78:2`, `81:2`, `105:*`, `106:*`, `107:*`, `108:*`, `110:*`, `111:*` | public-web routes | Done/Verified |
| Website Builder V3 screens | Figma V3 frames `83:*`, `84:*`, `113:*`, `116:*`, `117:*`, `121:*` | clinic-admin website routes | Done/Verified |

## Update Checklist

When finishing a slice:
1. Move completed item from Remaining to Recently Completed if it is tracked here.
2. Update `Total tracked items`, `Done / Verified`, `Remaining`, `Percent done`, `Percent remaining`.
3. Update `Last completed` and `Current next candidate`.
4. Mention this file in final report under progress.
