# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-07 (MULTI-AGENT DEEP UI/UX & FIGMA OVERHAUL · 14 SLICES)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Active Slice: `DEEP-OVERHAUL-SLICE-8` — Quản trị Phòng khám `:5174`: Đập đi làm đẹp `/services` (danh sách gọn, form 2 cột sạch sẽ, Live Preview khớp thẻ dịch vụ thật `:5173`), `/website/templates`, `/website/domains` (+ alias `/website/domain`), `/website/publish-history`.**
**Tiến độ tổng thể: `7 / 14` Slices hoàn tất (`SLICE-01` `9.0/8.9` · `SLICE-02` `9.1/9.2` · `SLICE-03` `9.2/9.1` · `SLICE-04` `9.1/8.9` · `SLICE-05` `9.3/9.2` · `SLICE-06` `9.1/9.0` · `SLICE-07` `9.2/9.1`).**

Last stopping point: Hoàn tất & push `SLICE-07` (thêm route alias `/website/brand`, `WebsiteSubpageHeader` 3 cấp + `websiteMedicalAssets` SVG y tế nội tuyến; `/website/builder` auto-mobile + 3 tab chuyển vùng Mobile, Live Preview căn giữa 0 cắt phải, 9 khối không trùng lặp, 4 tab Inspector 40px 1 hàng, hộp thoại xác nhận xuất bản; `/website/brand-logo` thanh lưu thống nhất, tải ảnh cục bộ + 4 biểu tượng SVG 2×2 + 4 bộ màu tiếng Việt + Live Preview icon Lucide & thẻ chia sẻ MXH; `/website/sliders` 100% tiếng Việt, ảnh SVG thật, PUT 200 OK khi `↑/↓/Ẩn/Xóa`, Hero Preview bấm mũi tên/chấm; `/website/menu-content` `Trang chủ` #1, loại bỏ xung đột `Tạm ẩn` vs `Chân trang`, cây menu 2 tầng hoạt động thực tế).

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
| `SLICE-07`: Cổng `:5174` — `/website/builder` (thanh thoát + Menu Quản trị), `/website/brand`, `/website/sliders`, `/website/menu-content` | ✅ Done | Desktop 1440 + Mobile 390 QC **A 9.2/10 · B 9.1/10** |
| `SLICE-08`: Cổng `:5174` — `/services` (form 2 cột + Live Preview chuẩn `:5173`), `/website/templates`, `/website/domain`, `/website/publish-history` | 🔄 In Progress | Desktop 1440 + Mobile 390 QC ≥ 8.5/10 |
| `SLICE-09`: Cổng `:5174` — `/patients`, `/patients/:id/edit`, `/records` (EMR APSO & kê đơn), `/staff`, `/staff/new` | ⬜ Pending | Góc nhìn Bác sĩ/Điều dưỡng + QC ≥ 8.5/10 |
| `SLICE-10`: Cổng `:5174` — `/billing`, `/reports`, `/notifications`, `/settings/notifications`, `/settings` | ⬜ Pending | Desktop 1440 + Mobile 390 QC ≥ 8.5/10 |
| `SLICE-11`: Cổng `:5175` — Phần A (Shell, `/overview`, `/dashboard`, `/clinics`, Drawer, `/clinics/new`, Wizard `/owner/tenants/onboard`) | ⬜ Pending | Desktop 1440 + Mobile 390 QC ≥ 8.5/10 |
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
