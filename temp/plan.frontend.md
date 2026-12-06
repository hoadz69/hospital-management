# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-06 (Waves 1–5 · LIVE-CONTROL-AND-REPORT-01)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Completed Waves 1–4 & M5.1B: 3 Vue 3 apps (`public-web` 23, `clinic-admin` 21, `owner-admin` 14 = 58 pages) + 5 shared packages (`typecheck` & `build` PASS 0 lỗi); Figma V3 Page `65:2` đạt 95 frames (bao gồm `109:2` Blog List & `109:70` Blog Detail nâng cấp Hi-Fi V3, screenshot-verified); `docs/project-progress.md` = 61/61 (100%).**
**Next Active Slice: `M5.2` — Live Daemon Verify trên Control Center (`:5199`) với `:5173`, `:5174`, `:5175` nối API Gateway (`:5018`) & DB thật.**

Last stopping point: hoàn tất Waves 1–4 (`public-web`, `clinic-admin`, `owner-admin`, `@clinic-saas/api-client`, `@clinic-saas/shared-types`, Figma `109:2`/`109:70`) và đồng bộ docs Wave 5 (`M5.1B`).

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Wave 1: Align Vite proxies (`owner-admin` `:5018`, `clinic-admin` `/hubs` WS `:5035`) + `clinicRealtimeClient` relative URL | ✅ Done | `typecheck` & `build` PASS |
| Wave 2 (`CLINIC-ADMIN-REAL-DB-01`): 5 trang `clinic-admin` (`/records`, `/billing`, `/dashboard`, `/settings`, `/website/builder`) nối PostgreSQL/MongoDB thật + đồng bộ `public-web/HomePage.vue` | ✅ Done | Giữ layout Figma V3; hiển thị `"Nguồn: API"` rõ ràng; SignalR live dashboard |
| Wave 3 (`PUBLIC-WEB-COMPLETE-01`): Figma Hi-Fi V3 `109:2` & `109:70` + `patientSession.ts` + Patient Auth/OTP & Portal + anonymous `/api/public/*` + 6 trang public mới (`About`, `Pricing`, `Faq`, `BlogList`, `BlogDetail`, `ErrorStatus`) | ✅ Done | Bỏ `X-Clinic-Role` trên `public-web`; Figma screenshots verified; **23** trang `public-web` |
| Wave 4 (`PHASE-8-HARDENING-01`): Bearer JWT + single-flight refresh token rotation (`clinic-admin`, `owner-admin`, `@clinic-saas/api-client`) | ✅ Done | Tương thích cả local Dev & Production header lockdown |
| Workspace Typecheck & Production Build (3 Apps · **58 Trang** + 5 Packages) | ✅ Done | `npm --prefix frontend run typecheck` & `build` PASS (0 errors) |
| Wave 5 (`LIVE-CONTROL-AND-REPORT-01`): Overview Interactive Showcase + Live Daemon Smoke (`M5.2`) | 🟡 In Progress | Docs M5.1B Done; sẵn sàng M5.2 live boot |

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
