# Dashboard toàn cảnh dự án

`hospital_management_overview.html` là trang tổng quan trực quan (XMind tương tác, kiến trúc, Figma V3, Git, FE/BE, Database, Runbook) cho owner theo dõi dự án.

## Cách xem

- Mở trực tiếp file trong Chrome/Edge (`file:///.../docs/overview/hospital_management_overview.html`).
- Hoặc trong Owner Admin: `npm --prefix frontend run dev:overview` → `http://localhost:5175/overview` (trang `PlatformPanoramaPage.vue` nhúng file qua iframe).

## Quy tắc cập nhật

1. **Nguồn duy nhất** là `docs/overview/hospital_management_overview.html`. Không sửa trực tiếp bản trong `frontend/apps/owner-admin/public/`.
2. Sau khi sửa, chạy `.\scripts\docs\sync-overview.ps1`; trước commit chạy `.\scripts\docs\sync-overview.ps1 -Check` (exit 1 nếu lệch).
3. Chỉ ghi số liệu **đã kiểm chứng trong cùng phiên** (output thật của `dotnet test`, `npm run typecheck/build`, `get_metadata` Figma, `git log`). Không làm tròn "100%" khi còn hạng mục preview/chưa nối API; ghi rõ phần còn thiếu.
4. Không chứa host/IP/SSH key/mật khẩu/connection string thật.
5. CSS dùng `var(--token, fallback)` để chạy được cả khi mở `file:///` lẫn khi nhúng trong app; không khai báo đè màu trên `:root`.
6. Khi đổi số liệu, cập nhật đồng thời `docs/project-progress.md`, `docs/current-task*.md` để tránh lệch thông tin.
