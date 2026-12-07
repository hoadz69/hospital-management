# Figma/UI Slice Progress - Figma V3 / Full Team Loop

Ngay cap nhat: 2026-12-07 (DEEP-UI-UX-FIGMA-OVERHAUL · 14/14 SLICES DONE & VERIFIED)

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
| Total tracked items | 61 |
| Done / Verified | 61 |
| Remaining | 0 |
| Percent done | 100% |
| Percent remaining | 0% |
| Total Figma Page `65:2` Frames | **95 / 95 Hi-Fi Medical Teal** (`373:4/11/18/25` — gom 3 Phân hệ sản phẩm + 1 Design System; nâng cấp toàn bộ **23/23 frame `(wireframe)`** sang Hi-Fi Medical Teal 100% editable vector/auto-layout, `0` wireframe còn sót, Page `0:1` & `36:2` nguyên vẹn) |

> **Multi-Agent Deep UI/UX & Figma Overhaul (`SLICE-01..14` — 2026-12-07):** Hoàn tất đại tu thương mại & kiểm định độc lập (Desktop `1440×900` + Mobile `390×844`, QC `8.9–9.3/10`) trên toàn bộ **58/58 trang** (`public-web :5173` 23 trang · `clinic-admin :5174` 21 trang · `owner-admin :5175` 14 trang + `hospital_management_overview.html`) và nâng cấp **95/95 frames** Figma Page `65:2` thành 3 Phân hệ Hi-Fi Medical Teal (`0` wireframe).

Last completed:
- **Frame/slice**: `DEEP-OVERHAUL-SLICE-14` (Tổng duyệt xuyên cổng `:5173` ↔ `:5174` ↔ `:5175` + Hero `:5173/` fix + `SLICE-13` nâng cấp 23/23 wireframe Figma Page `65:2` sang Hi-Fi Medical Teal)
- **Source**: Figma file `1nbJ5XkrlDgQ3BmzpXzhCC` · Page `65:2` (`95/95` Hi-Fi frames trong 4 Section `373:4/11/18/25`)
- **Route/app**: `public-web` (**23** trang), `clinic-admin` (**21** trang), `owner-admin` (**14** trang + `/hospital_management_overview.html`) — tổng **58 trang** + 5 packages
- **Status**: Done/Verified (`npm --prefix frontend run typecheck` & `build` PASS 0 lỗi, `sync-overview.ps1 -Check` PASS, Live QA 20/20 PASS, Independent QC Tổng duyệt cuối **A 9.1/10 · B 9.2/10 → PASS**, Figma `get_screenshot` verified)

Current next candidate:
- **Frame/slice**: Không còn hạng mục UI/Figma tồn đọng (`0 remaining`, `14/14` Slices hoàn tất).
- **Status**: Sẵn sàng bàn giao owner & vận hành thực tế qua Local Control Center (`:5199`) hoặc Docker (`docker-compose.prod.yml`).

## Tracked Remaining Items

_Không còn hạng mục UI/Figma tồn đọng (`Remaining: 0 / 61`)._

## Recently Completed Figma/User-Flow Items (Đầy Đủ Figma Node IDs)

| Item | Figma Node ID (Page `65:2`) | Target Route / App | Status |
|---|---|---|---|
| Public About Page (`PUBLIC-WEB-COMPLETE-01`) | `105:2` | `public-web /about` | Done/Verified |
| Public Pricing Page (`PUBLIC-WEB-COMPLETE-01`) | `108:2` | `public-web /pricing` | Done/Verified |
| Public FAQ Page (`PUBLIC-WEB-COMPLETE-01`) | `108:197` | `public-web /faq` | Done/Verified |
| Public Blog List Page (`PUBLIC-WEB-COMPLETE-01`) | `109:2` (Hi-Fi V3, screenshot-verified) | `public-web /blog` | Done/Verified |
| Public Blog Detail Page (`PUBLIC-WEB-COMPLETE-01`) | `109:70` (Hi-Fi V3, screenshot-verified) | `public-web /blog/:slug` | Done/Verified |
| Public Error & Tenant Status Page (`PUBLIC-WEB-COMPLETE-01`) | `108:250` | `public-web /status/:code` + catch-all (`GET /api/public/tenants/{id}/status`) | Done/Verified |
| Patient Auth/OTP & Portal Real API + Guard (`PUBLIC-WEB-COMPLETE-01`) | `244:2`, `347:*`, `348:*` | `public-web /auth/*` + `/patient/*` (`patientSession.ts`) | Done/Verified |
| Clinic Admin Wave 2 Real-DB Wiring + Home Sync (`CLINIC-ADMIN-REAL-DB-01`) | `119:*`, `121:*`, `122:*`, `123:*`, `83:*`, `84:*`, `68:2` | `clinic-admin /records`, `/billing`, `/dashboard`, `/settings`, `/website/builder` + `public-web /` | Done/Verified |
| Clinic Admin Realtime SignalR Status & Live Refresh Hooks (`REALTIME-JWT-FE-01`) | `119:*`, `121:*`, `123:*` (`ClinicAdminLayout`, `NotificationsPage`, `AppointmentsPage`) | `clinic-admin` topbar + `/notifications` + `/appointments` | Done/Verified |
| Owner Global Template Library (`OWNER-OPS-FE-WIRE-01`) | `354:2` | `owner-admin /templates` + `GET /api/owner/templates` | Done/Verified |
| Owner Audit Log (`OWNER-OPS-FE-WIRE-01`) | `126:300` (Hi-Fi V3) | `owner-admin /audit-logs` + `GET /api/owner/audit-logs` | Done/Verified |
| Owner Monitoring & Support (`OWNER-OPS-FE-WIRE-01`) | `126:458` (Hi-Fi V3) | `owner-admin /monitoring` + `GET /api/owner/monitoring/health` | Done/Verified |
| Owner System Settings Platform (`OWNER-OPS-FE-WIRE-01`) | `126:710` (Hi-Fi V3) | `owner-admin /settings` + `GET/PUT /api/owner/platform-settings` | Done/Verified |
| Owner Admin Platform Panorama + Domains/SSL + Billing tổng (`/overview`, `/domains`, `/billing`) | `350:166`, `125:2`, `125:122`, `126:612` (Hi-Fi V3) | `owner-admin` (API thật + đồng bộ KPI) | Done/Verified |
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
