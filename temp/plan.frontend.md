# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-06 (UI-VN-TEAL-OVERHAUL-01 → FE-OVERNIGHT-SLICE-1..6)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Completed `UI-VN-TEAL-OVERHAUL-01`: Toàn bộ 58 trang (`public-web` 23, `clinic-admin` 21, `owner-admin` 14) + 5 packages đã chuyển sang Medical Teal (`#0D9488`/`#0F766E`), font `Be Vietnam Pro`, icon SVG `lucide-vue-next`, 100% tiếng Việt có dấu, nút `← Quay lại` & menu thoát `/website/builder`, chuẩn hóa DB thật (`normalize-vietnamese-db.sql`, `normalize-vietnamese-mongo.js`), `typecheck` & `build` PASS 0 lỗi.**
**Next Active Slice: `FE-OVERNIGHT-SLICE-1..6` — Hoàn thiện tuần tự Frontend & Figma theo từng phần nhỏ (mở trình duyệt thật soi Desktop/Mobile, tinh chỉnh thẩm mỹ khớp Figma `0:1`, `typecheck` + `build` + `commit & push` sau mỗi slice).**

Last stopping point: hoàn tất và push `UI-VN-TEAL-OVERHAUL-01` (`6` commits sạch theo từng scope); sẵn sàng bắt đầu từ `FE-OVERNIGHT-SLICE-1`.

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Wave 1: Align Vite proxies (`owner-admin` `:5018`, `clinic-admin` `/hubs` WS `:5035`) + `clinicRealtimeClient` relative URL | ✅ Done | `typecheck` & `build` PASS |
| Wave 2 (`CLINIC-ADMIN-REAL-DB-01`): 5 trang `clinic-admin` (`/records`, `/billing`, `/dashboard`, `/settings`, `/website/builder`) nối PostgreSQL/MongoDB thật + đồng bộ `public-web/HomePage.vue` | ✅ Done | Giữ layout Figma V3; hiển thị `"Nguồn: API"` rõ ràng; SignalR live dashboard |
| Wave 3 (`PUBLIC-WEB-COMPLETE-01`): Figma Hi-Fi V3 `109:2` & `109:70` + `patientSession.ts` + Patient Auth/OTP & Portal + anonymous `/api/public/*` + 6 trang public mới (`About`, `Pricing`, `Faq`, `BlogList`, `BlogDetail`, `ErrorStatus`) | ✅ Done | Bỏ `X-Clinic-Role` trên `public-web`; Figma screenshots verified; **23** trang `public-web` |
| Wave 4 (`PHASE-8-HARDENING-01`): Bearer JWT + single-flight refresh token rotation (`clinic-admin`, `owner-admin`, `@clinic-saas/api-client`) | ✅ Done | Tương thích cả local Dev & Production header lockdown |
| Workspace Typecheck & Production Build (3 Apps · **58 Trang** + 5 Packages) | ✅ Done | `npm --prefix frontend run typecheck` & `build` PASS (0 errors) |
| `UI-VN-TEAL-OVERHAUL-01`: Medical Teal tokens, `lucide-vue-next`, `Be Vietnam Pro`, 100% tiếng Việt có dấu 58 trang + DB thật, sửa bẫy `/website/builder` & router TDZ | ✅ Done | `typecheck` & `build` PASS; `rules/ui-ux-design-system-rules.md` & `docs/ux-audit-and-user-flows.md` |
| `FE-OVERNIGHT-SLICE-1`: Bật stack local (`:5199`/`:5018`/`:5173`–`:5175`) + chạy `scripts/figma/reorganize-figma-3-groups.js` trên Figma `65:2` + đồng bộ các frame V3 lệch tông về chuẩn Medical Teal `0:1` | ⬜ Pending | Chụp ảnh Figma verified, commit & push |
| `FE-OVERNIGHT-SLICE-2`: Visual QA & Polish Cổng Người dùng `:5173` Phần A (Trang chủ, Dịch vụ, Bác sĩ, Giới thiệu, Bảng giá, Tin tức, FAQ, Liên hệ — Desktop + Mobile) | ⬜ Pending | Browser QC + `typecheck` + `build` + commit & push |
| `FE-OVERNIGHT-SLICE-3`: Visual QA & Polish Cổng Người dùng `:5173` Phần B (Đặt lịch 3 bước `/booking` + Sổ khám bệnh `/auth/login?tab=patient` & `/patient/*`) | ⬜ Pending | Browser QC + `typecheck` + `build` + commit & push |
| `FE-OVERNIGHT-SLICE-4`: Visual QA & Polish Quản trị Phòng khám `:5174` Phần A (Nhóm Website, `/website/builder`, `/services`, Brand, Sliders, Templates, Domains) | ⬜ Pending | Browser QC + `typecheck` + `build` + commit & push |
| `FE-OVERNIGHT-SLICE-5`: Visual QA & Polish Quản trị Phòng khám `:5174` Phần B (Dashboard, Lịch hẹn, Bệnh nhân, Bệnh án APSO, Bác sĩ, Thu ngân, Báo cáo, Cài đặt) | ⬜ Pending | Browser QC + `typecheck` + `build` + commit & push |
| `FE-OVERNIGHT-SLICE-6`: Visual QA & Polish Quản trị Nền tảng `:5175` + Toàn cảnh `/overview` + Tổng nghiệm thu docs & build | ⬜ Pending | Browser QC + `sync-overview.ps1 -Check` + `build` + commit & push |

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
