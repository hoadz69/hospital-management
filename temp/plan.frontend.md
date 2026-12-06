# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-07 (MULTI-AGENT DEEP UI/UX & FIGMA OVERHAUL · 14 SLICES)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Active Slice: `DEEP-OVERHAUL-SLICE-11` — Quản trị viên Nền tảng `:5175` (Phần A): Tinh chỉnh Shell, `/overview`, `/dashboard`, `/clinics`, Drawer chi tiết, `/clinics/:tenantId`, `/clinics/new` (thêm route trước `:tenantId`) và Wizard `/owner/tenants/onboard`.**
**Tiến độ tổng thể: `10 / 14` Slices hoàn tất — CHỐT 100% CỔNG 1 (`:5173`) & CỔNG 2 (`:5174`) (`SLICE-01` `9.0/8.9` · `SLICE-02` `9.1/9.2` · `SLICE-03` `9.2/9.1` · `SLICE-04` `9.1/8.9` · `SLICE-05` `9.3/9.2` · `SLICE-06` `9.1/9.0` · `SLICE-07` `9.2/9.1` · `SLICE-08` `9.2/9.3` · `SLICE-09` `9.0/8.9` · `SLICE-10` `9.1/9.0`).**

Last stopping point: Hoàn tất & push `SLICE-10` (**CHỐT 21/21 TRANG CỔNG 2 `:5174`**): `ClinicAdminLayout` highlight Sidebar `/settings/notifications` + `@media print`; `/billing` biểu đồ cột SVG trục Y 4 bước chẵn + co trọn 30 ngày Mobile + Card Stack + Drawer Phiếu thu in được; `/reports` đập bỏ 2 hộp placeholder → Donut + Area/Line SVG sống động cập nhật theo tab/kỳ + CSV UTF-8 BOM; `/notifications` xóa sạch tên giả, giữ chấm chưa đọc trên Mobile + nút sang `/settings/notifications`; `/settings/notifications` ma trận 2×2 Mobile + chọn giờ yên lặng 24h; `/settings` dịch `system.bootstrap` → `Hệ thống khởi tạo`, 1 nút `Lưu thay đổi`, chip ngang Mobile & thẻ lối tắt Thông báo.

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
| `SLICE-10`: Cổng `:5174` — `/billing`, `/reports`, `/notifications`, `/settings/notifications`, `/settings` | ✅ Done | **CHỐT 21/21 TRANG CỔNG 2**; QC **A 9.1/10 · B 9.0/10** |
| `SLICE-11`: Cổng `:5175` — Phần A (Shell, `/overview`, `/dashboard`, `/clinics`, Drawer, `/clinics/new`, Wizard `/owner/tenants/onboard`) | 🔄 In Progress | Desktop 1440 + Mobile 390 QC ≥ 8.5/10 |
| `SLICE-12`: Cổng `:5175` — Phần B (`/domains`, `/plans`, `/templates`, `/billing`, `/clinics/:id/billing`, `/monitoring`, `/audit-logs`, `/settings` + `hospital_management_overview.html`) | ⬜ Pending | `sync-overview.ps1 -Check` PASS + QC ≥ 8.5/10 |
| `SLICE-13`: Figma Page `65:2` — Nâng cấp Hi-Fi Medical Teal toàn bộ các frame `(wireframe)` nhóm Clinic Admin & Owner Admin | ⬜ Pending | Figma `get_screenshot` verified + cập nhật `docs/figma-3-groups-map.md` |
| `SLICE-14`: Tổng duyệt nghiệm thu xuyên cổng `:5173` ↔ `:5174` ↔ `:5175` + Docs & Final Push | ⬜ Pending | Full `typecheck` + `build` + QC ≥ 8.5/10 + `main == agentv3` |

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
