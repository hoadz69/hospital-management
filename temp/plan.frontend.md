# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-07 (MULTI-AGENT DEEP UI/UX & FIGMA OVERHAUL · 14 SLICES)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Active Slice: `DEEP-OVERHAUL-SLICE-14` — Tổng duyệt nghiệm thu xuyên cổng `:5173` ↔ `:5174` ↔ `:5175` + `hospital_management_overview.html`, Final `typecheck`/`build`/`sync-overview -Check`, cập nhật docs & Final Push.**
**Tiến độ tổng thể: `13 / 14` Slices hoàn tất — 100% 3 CỔNG WEB (58/58 trang) & 100% FIGMA PAGE `65:2` (95/95 Hi-Fi Medical Teal frames, 0 wireframe)!**

Last stopping point: Hoàn tất & push `SLICE-13` (nâng cấp toàn bộ 23/23 frame `(wireframe)` trên Figma File `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` — gồm 14 Clinic Admin + 2 Owner Admin + 7 phụ trợ — lên Hi-Fi Medical Teal 100% editable vector/auto-layout, 100% `Be Vietnam Pro`, 0 từ cấm trên 2.024 text nodes, 0 chồng lấn trong 4 Section, kiểm chứng trực quan bằng `get_screenshot` & 1 lượt polish; Page `0:1` & `36:2` nguyên vẹn 100%).

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Wave 1–4 + `UI-VN-TEAL-OVERHAUL-01` (Baseline 58 trang Medical Teal + 100% tiếng Việt) | ✅ Done | Baseline trước đợt Deep UI/UX Overhaul 14 Slices |
| `SLICE-01`: Gom 3 Phân hệ Figma `65:2` + Sync 7 frame đại diện + Chuẩn hóa UI Kit (`design-tokens` & `ui`) | ✅ Done | Figma 95/95 (`373:4/11/18/25`) verified; QC **A 9.0/10 · B 8.9/10**; `f9c012a` |
| `SLICE-02`: Cổng `:5173` — Header/Footer, Trang chủ `/` & Dịch vụ (`/services`, `/services/:slug`) | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.1/10 · B 9.2/10**; `98f1304` |
| `SLICE-03`: Cổng `:5173` — Đội ngũ Bác sĩ (`/doctors`, `/doctors/:id`) & Đặt lịch 3 bước 60 giây (`/booking`) | ✅ Done | E2E Đặt lịch thật HTTP 201 + Đổi/Hủy; QC **A 9.2/10 · B 9.1/10**; `4ae4b31` |
| `SLICE-04`: Cổng `:5173` — Sổ khám bệnh điện tử (`/auth/*`, `/patient/*`, `PatientMobileShell`) | ✅ Done | E2E Đăng ký + OTP 6 ô + JWT thật; QC **A 9.1/10 · B 8.9/10**; `13ad24e` |
| `SLICE-05`: Cổng `:5173` — Cụm trang Thông tin (`/about`, `/pricing`, `/blog`, `/faq`, `/contact`, `/search`, `/status/404`) | ✅ Done | **CHỐT 23/23 TRANG CỔNG 1**; QC **A 9.3/10 · B 9.2/10**; `90b8a1f` |
| `SLICE-06`: Cổng `:5174` — Shell Sidebar/Topbar, `/dashboard` & `/appointments` (+ Drawer chi tiết) | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.1/10 · B 9.0/10**; `bbc9288` |
| `SLICE-07`: Cổng `:5174` — `/website/builder` (thanh thoát + Menu Quản trị), `/website/brand`, `/website/sliders`, `/website/menu-content` | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.2/10 · B 9.1/10**; `ce46d7e` |
| `SLICE-08`: Cổng `:5174` — `/services` (form 2 cột + Live Preview chuẩn `:5173`), `/website/templates`, `/website/domain`, `/website/publish-history` | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.2/10 · B 9.3/10**; `f23853f` |
| `SLICE-09`: Cổng `:5174` — `/patients`, `/patients/:id/edit`, `/records` (EMR APSO & kê đơn), `/staff`, `/staff/new` | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.0/10 · B 8.9/10**; `3e59dd5` |
| `SLICE-10`: Cổng `:5174` — `/billing`, `/reports`, `/notifications`, `/settings/notifications`, `/settings` | ✅ Done | **CHỐT 21/21 TRANG CỔNG 2**; QC **A 9.1/10 · B 9.0/10**; `6bc2657` |
| `SLICE-11`: Cổng `:5175` — Phần A (Shell, `/overview`, `/dashboard`, `/clinics`, Drawer, `/clinics/new`, Wizard `/owner/tenants/onboard`) | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.1/10 · B 9.2/10**; `0caca60` |
| `SLICE-12`: Cổng `:5175` — Phần B (`/domains`, `/plans`, `/templates`, `/billing`, `/clinics/:id/billing`, `/monitoring`, `/audit-logs`, `/settings` + `hospital_management_overview.html`) | ✅ Done | **CHỐT 14/14 TRANG CỔNG 3**; `sync-overview.ps1 -Check` PASS; QC **A 9.2/10 · B 9.3/10**; `b71a49b` |
| `SLICE-13`: Figma Page `65:2` — Nâng cấp Hi-Fi Medical Teal toàn bộ các frame `(wireframe)` nhóm Clinic Admin & Owner Admin | ✅ Done | **23/23 wireframe → 95/95 Hi-Fi Medical Teal** (`get_screenshot` verified + `0` wireframe/overlap) |
| `SLICE-14`: Tổng duyệt nghiệm thu xuyên cổng `:5173` ↔ `:5174` ↔ `:5175` + Docs & Final Push | 🔄 In Progress | Full `typecheck` + `build` + QC ≥ 8.5/10 + `main == agentv3` |

## Implementation Rules

- Mọi giao diện bám đúng V3 Design Tokens (`--color-*`, `--space-*`, `--radius-*`) và Figma Page `65:2` (`95` frames).
- Không trộn dữ liệu mẫu vào phản hồi API thật; hiển thị rõ `"Nguồn: API"` vs `"Dữ liệu mẫu offline"`.
- `public-web` tuyệt đối không gửi `X-Clinic-Role: clinic.admin`; route `/patient/*` chỉ dùng `patientSession.ts` (`role === "patient"`).
- Cập nhật `docs/project-progress.md` khi thay đổi tracked UI/Figma slices.

## Acceptance & Verify Plan

- Typecheck: `npm --prefix frontend run typecheck` -> **0 errors** (3 apps + 5 packages).
- Build: `npm --prefix frontend run build` -> **0 errors** (`public-web` **23**, `clinic-admin` **21**, `owner-admin` **14** = **58 pages**).
- Tracker: `docs/project-progress.md` -> **61 / 61 = 100%** (`95` Figma V3 frames).

## Archive Index

- `docs/archive/frontend-history-2026-05.md`
- `temp/archive/plan.frontend.history.md`
- `temp/codex-token-workflow-audit.md`
