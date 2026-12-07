# Bản Đồ Tổ Chức Figma 3 Phân Hệ — Page `65:2` (95 Màn Hình)

- **Figma File:** `1nbJ5XkrlDgQ3BmzpXzhCC`
- **Page mục tiêu:** `65:2` → đổi tên thành **`Thiết Kế 3 Phân Hệ · Bệnh Nhân · Phòng Khám · Nền Tảng`**
- **Bảo toàn tuyệt đối:** KHÔNG tạo file Figma mới; KHÔNG chỉnh sửa hay xóa Page `0:1` (bản gốc tham chiếu) và Page `36:2`.
- **Ngôn ngữ & Bảng màu chuẩn:** 100% tiếng Việt có dấu (`Be Vietnam Pro`), chủ đạo **Medical Teal (`#0F766E` / `#0D9488`)**, nền sáng `#F8FAFC` / `#F0FDFA`, sidebar quản trị `#0F172A`, bỏ hoàn toàn cách chia `Phase/Wave` khỏi 3 phân hệ sản phẩm.
- **Script thực thi Figma MCP (`use_figma`):** [reorganize-figma-3-groups.js](file:///d:/project/hospital-management/scripts/figma/reorganize-figma-3-groups.js)

## Tổng Quan 4 Section Trên Page `65:2`

| # | Tên Section trên Figma (`65:2`) | Section Node ID | Ứng dụng / Cổng | Số frame | Màu nền Section | Bố cục lưới |
|---|---|---|---|---:|---|---|
| 1 | `1. Website & Cổng Bệnh nhân (User · localhost:5173)` | `373:4` | `public-web` (`:5173`) | **33** | `#F0FDFA` (Mint Teal dịu) | 5 cột · 7 hàng (Cột trái · `9660×17983`) |
| 2 | `2. Quản trị Phòng khám (Chủ phòng khám · localhost:5174)` | `373:11` | `clinic-admin` (`:5174`) | **29** | `#F0F9FF` (Clinical Sky dịu) | 5 cột · 6 hàng (Cột giữa · `8240×10220`) |
| 3 | `3. Quản trị viên Nền tảng (Nền tảng SaaS · localhost:5175 & /overview)` | `373:18` | `owner-admin` (`:5175`) | **22** | `#F5F3FF` (Platform Indigo dịu) | 5 cột · 5 hàng (Cột phải · `8240×7274`) |
| 4 | `4. Design System & Tài liệu (Medical Teal)` | `373:25` | Design System & Tài liệu lưu trữ | **11** | `#F8FAFC` (Neutral Slate dịu) | 6 cột · 2 hàng (Hàng dưới · `10160×6020`) |
| | **Tổng cộng** | `373:4/11/18/25` | **3 Phân hệ sản phẩm + 1 Design System** | **95** | | **Khớp 95/95 frame gốc · 0 unassigned · 0 errors** |

---

## Section 1: `1. Website & Cổng Bệnh nhân (User · localhost:5173)` — 33 Frames

> Ưu tiên hàng đầu: Trang chủ (Desktop/Mobile), Đặt lịch khám nhanh 3 bước (không cần đăng nhập), Dịch vụ, Bác sĩ, Sổ khám bệnh (Patient Portal) và Đăng nhập Sổ khám bệnh có phân tách rõ luồng Đặt lịch nhanh.

| STT | Node ID | Tên Tiếng Việt Mới | Tên Cũ Trên Page `65:2` | Kích thước | Route / Vai trò |
|---:|---|---|---|---|---|
| 1.01 | `68:2` | `1.01 · Trang chủ Phòng khám (Desktop)` | `V3 - Public Homepage Desktop` | 1440×5400 | `/` (Đại diện · Sync Medical Teal) |
| 1.02 | `78:2` | `1.02 · Trang chủ Phòng khám (Mobile)` | `V3 - Public Homepage Mobile` | 1900×2400 | `/` (Mobile) |
| 1.03 | `81:2` | `1.03 · Đặt lịch khám nhanh 3 bước (Desktop)` | `V3 - Public Booking Flow Desktop` | 2400×2400 | `/booking` (Đại diện · Sync Medical Teal) |
| 1.04 | `106:2` | `1.04 · Danh sách Dịch vụ khám` | `V3 - Public · Services List` | 1440×1800 | `/services` |
| 1.05 | `106:179` | `1.05 · Chi tiết Dịch vụ khám` | `V3 - Public · Service Detail` | 1440×2200 | `/services/:slug` |
| 1.06 | `107:2` | `1.06 · Đội ngũ Bác sĩ` | `V3 - Public · Doctors List` | 1440×1700 | `/doctors` |
| 1.07 | `107:180` | `1.07 · Hồ sơ Bác sĩ` | `V3 - Public · Doctor Profile` | 1440×2000 | `/doctors/:id` |
| 1.08 | `348:2` | `1.08 · Sổ khám bệnh · Tổng quan sức khỏe` | `V3 - Patient Portal · Dashboard` | 1440×1300 | `/patient/dashboard` (Đại diện · Sync Medical Teal) |
| 1.09 | `348:78` | `1.09 · Sổ khám bệnh · Lịch sử lịch hẹn` | `V3 - Patient Portal · Appointment History` | 1440×1200 | `/patient/appointments` |
| 1.10 | `348:145` | `1.10 · Sổ khám bệnh · Kết quả xét nghiệm & Đơn thuốc` | `V3 - Patient Portal · Lab Results` | 1440×1100 | `/patient/lab-results` |
| 1.11 | `348:209` | `1.11 · Sổ khám bệnh · Tin nhắn với Bác sĩ` | `V3 - Patient Portal · Messaging` | 1440×900 | `/patient/messages` |
| 1.12 | `348:254` | `1.12 · Sổ khám bệnh · Giao diện Mobile (375w)` | `V3 - Patient Portal · Mobile (375w)` | 375×1600 | `/patient/*` (Mobile) |
| 1.13 | `244:2` | `1.13 · Đăng nhập Sổ khám bệnh (Phân tách Đặt lịch nhanh)` | `V3 - Auth · Login` | 1440×900 | `/auth/login` (Đại diện · Sync Medical Teal) |
| 1.14 | `347:2` | `1.14 · Đăng ký tài khoản Sổ khám bệnh` | `V3 - Auth · Register` | 1440×1100 | `/auth/register` |
| 1.15 | `347:54` | `1.15 · Quên mật khẩu` | `V3 - Auth · Forgot Password` | 1440×900 | `/auth/forgot-password` |
| 1.16 | `347:74` | `1.16 · Xác thực mã OTP` | `V3 - Auth · OTP Verify` | 1440×900 | `/auth/verify-otp` |
| 1.17 | `110:2` | `1.17 · Đặt lịch · Trang mở đầu` | `V3 - Booking · Landing Entry` | 1440×1400 | `/booking` (Entry) |
| 1.18 | `110:91` | `1.18 · Đặt lịch · Bước Bảo hiểm y tế` | `V3 - Booking · Insurance Step` | 1440×1100 | `/booking` (Insurance) |
| 1.19 | `110:165` | `1.19 · Đặt lịch · Đổi lịch hẹn` | `V3 - Booking · Reschedule Flow` | 1440×1500 | `/booking/reschedule` |
| 1.20 | `110:251` | `1.20 · Đặt lịch · Hủy lịch hẹn` | `V3 - Booking · Cancel Flow` | 1440×900 | `/booking/cancel` |
| 1.21 | `111:2` | `1.21 · Đặt lịch · Toàn luồng Mobile` | `V3 - Booking · Mobile Full Flow 5-step` | 2400×2100 | `/booking` (Mobile) |
| 1.22 | `105:2` | `1.22 · Giới thiệu Phòng khám` | `V3 - Public · About Page` | 1440×2400 | `/about` |
| 1.23 | `108:2` | `1.23 · Bảng giá & Gói khám` | `V3 - Public · Pricing & Packages` | 1440×1800 | `/pricing` |
| 1.24 | `108:132` | `1.24 · Liên hệ & Bản đồ` | `V3 - Public · Contact + Map` | 1440×1500 | `/contact` |
| 1.25 | `108:197` | `1.25 · Câu hỏi thường gặp (FAQ)` | `V3 - Public · FAQ` | 1440×1700 | `/faq` |
| 1.26 | `109:2` | `1.26 · Tin tức & Kiến thức y khoa` | `V3 - Public · Blog List` | 1440×1082 | `/blog` |
| 1.27 | `109:70` | `1.27 · Chi tiết Bài viết y khoa` | `V3 - Public · Blog Detail` | 1440×1463 | `/blog/:slug` |
| 1.28 | `350:120` | `1.28 · Kết quả tìm kiếm` | `V3 - Public · Search Results` | 1440×1200 | `/search` |
| 1.29 | `108:250` | `1.29 · Trang Trạng thái & Lỗi (404 / 500 / Bảo trì / Tạm khóa)` | `V3 - Public · Error 404 + 500 + Maintenance + Tenant Suspended` | 2400×900 | `/status/:code` |
| 1.30 | `109:122` | `1.30 · Xem trước Trang chủ động (Dynamic Preview)` | `V3 - Public · Dynamic Homepage Preview (wireframe)` | 1440×1100 | Preview |
| 1.31 | `109:144` | `1.31 · Biến thể Bảng giá (Pricing Variants)` | `V3 - Public · Pricing Variants (wireframe)` | 1440×800 | Variants |
| 1.32 | `109:168` | `1.32 · Biến thể Mobile Responsive` | `V3 - Public · Mobile Responsive Variants (wireframe)` | 1700×2000 | Mobile Spec |
| 1.33 | `109:251` | `1.33 · Sơ đồ trang Website (Sitemap)` | `V3 - Public · Sitemap Tree (wireframe)` | 1600×800 | Sitemap |

---

## Section 2: `2. Quản trị Phòng khám (Chủ phòng khám · localhost:5174)` — 29 Frames

> Ưu tiên hàng đầu: Tổng quan vận hành, Thiết kế Website (có nút `← Quay lại Quản trị Phòng khám` & Menu), Quản lý Dịch vụ & Bảng giá, Lịch hẹn, Bệnh nhân, Bệnh án EMR, Bác sĩ, Thu ngân, Báo cáo, Cài đặt & Cấu hình Website.

| STT | Node ID | Tên Tiếng Việt Mới | Tên Cũ Trên Page `65:2` | Kích thước | Route / Vai trò |
|---:|---|---|---|---|---|
| 2.01 | `121:2` | `2.01 · Tổng quan vận hành Phòng khám` | `V3 - Clinic Admin · Dashboard Overview (wireframe)` | 1440×1300 | `/dashboard` |
| 2.02 | `83:2` | `2.02 · Thiết kế Website (Có nút Quay lại & Menu)` | `V3 - Clinic Admin Website Builder` | 1440×1700 | `/website/builder` (Đại diện · Sync Medical Teal) |
| 2.03 | `119:2` | `2.03 · Quản lý Dịch vụ & Bảng giá` | `V3 - Clinic Admin · Services & Pricing Editor` | 1440×1300 | `/services` (Đại diện · Sync Medical Teal) |
| 2.04 | `121:433` | `2.04 · Lịch hẹn khám (Lịch biểu)` | `V3 - Clinic Admin · Appointments Calendar (wireframe)` | 1440×1300 | `/appointments` |
| 2.05 | `122:2` | `2.05 · Chi tiết Lịch hẹn (Drawer)` | `V3 - Clinic Admin · Appointment Detail Drawer (wireframe)` | 480×1200 | `/appointments` (Drawer) |
| 2.06 | `122:81` | `2.06 · Danh sách Hồ sơ Bệnh nhân` | `V3 - Clinic Admin · Patients List (wireframe)` | 1440×1100 | `/patients` |
| 2.07 | `122:279` | `2.07 · Chi tiết Hồ sơ Bệnh nhân` | `V3 - Clinic Admin · Patient Detail Tabs (wireframe)` | 1440×1300 | `/patients/:id` |
| 2.08 | `349:108` | `2.08 · Chỉnh sửa đầy đủ Hồ sơ Bệnh nhân` | `V3 - Clinic Admin · Patient Full Profile Edit` | 1440×1400 | `/patients/:id/edit` |
| 2.09 | `123:171` | `2.09 · Bệnh án điện tử (EMR · APSO)` | `V3 - Clinic Admin · Records APSO (wireframe)` | 1440×1300 | `/records` |
| 2.10 | `122:377` | `2.10 · Đội ngũ Bác sĩ & Nhân sự` | `V3 - Clinic Admin · Doctors List (wireframe)` | 1440×1100 | `/staff` |
| 2.11 | `349:2` | `2.11 · Thêm & Sửa thông tin Bác sĩ` | `V3 - Clinic Admin · Doctor Create/Edit Form` | 1440×1350 | `/staff/new`, `/staff/:id/edit` |
| 2.12 | `123:2` | `2.12 · Lịch trực & Ca làm việc Bác sĩ` | `V3 - Clinic Admin · Doctor Schedule Grid (wireframe)` | 1440×1100 | `/staff` (Schedule) |
| 2.13 | `123:251` | `2.13 · Thu ngân & Hóa đơn khám` | `V3 - Clinic Admin · Payments & Invoices (wireframe)` | 1440×1100 | `/billing` |
| 2.14 | `123:398` | `2.14 · Báo cáo & Thống kê vận hành` | `V3 - Clinic Admin · Reports Analytics (wireframe)` | 1440×1200 | `/reports` |
| 2.15 | `123:490` | `2.15 · Trung tâm Thông báo` | `V3 - Clinic Admin · Notifications (wireframe)` | 1440×900 | `/notifications` |
| 2.16 | `349:189` | `2.16 · Cấu hình Thông báo & Outbox gửi tin` | `V3 - Clinic Admin · Notification Preferences & Delivery Outbox` | 1440×1350 | `/settings/notifications` |
| 2.17 | `123:594` | `2.17 · Cài đặt Hệ thống Phòng khám` | `V3 - Clinic Admin · System Settings (wireframe)` | 1440×1100 | `/settings` |
| 2.18 | `113:2` | `2.18 · Cài đặt Thương hiệu & Logo` | `V3 - Clinic Admin · Brand & Logo Settings` | 1440×1100 | `/website/brand` |
| 2.19 | `113:157` | `2.19 · Trình chỉnh sửa Slider Trang chủ` | `V3 - Clinic Admin · Slider Editor Standalone` | 1440×1100 | `/website/sliders` |
| 2.20 | `121:167` | `2.20 · Menu & Nội dung Website` | `V3 - Clinic Admin · Menu/Content Builder (wireframe)` | 1440×1100 | `/website/menu-content` |
| 2.21 | `116:2` | `2.21 · Kho Giao diện mẫu Phòng khám` | `V3 - Clinic Admin · Template Library` | 1440×1300 | `/website/templates` |
| 2.22 | `116:207` | `2.22 · Hộp thoại Áp dụng Giao diện mẫu` | `V3 - Clinic Admin · Template Apply Modes Dialog` | 1200×900 | `/website/templates` (Dialog) |
| 2.23 | `117:2` | `2.23 · Cài đặt Tên miền Phòng khám` | `V3 - Clinic Admin · Domain Settings` | 1440×1300 | `/website/domain` |
| 2.24 | `117:176` | `2.24 · Trạng thái Xác minh DNS Tên miền` | `V3 - Clinic Admin · DNS Verify State` | 1440×1100 | `/website/domain` (Verify) |
| 2.25 | `84:2` | `2.25 · Hộp thoại Xuất bản Website` | `V3 - Clinic Admin Builder · Publish dialog` | 1440×900 | `/website/builder` (Publish) |
| 2.26 | `84:28` | `2.26 · Trạng thái Xung đột Xuất bản` | `V3 - Clinic Admin Builder · Conflict state` | 1440×220 | `/website/builder` (Conflict) |
| 2.27 | `121:340` | `2.27 · Lịch sử Xuất bản Website` | `V3 - Clinic Admin · Publish History (wireframe)` | 1440×800 | `/website/publish-history` |
| 2.28 | `189:2` | `2.28 · Trạng thái API Hồ sơ Bệnh nhân` | `V3 - Clinic Admin · Patients API Handoff States - Codex 2026-05-19` | 1440×1680 | `/patients` (API States) |
| 2.29 | `84:40` | `2.29 · Ghi chú Trình thiết kế Website` | `Annotation - Clinic Builder` | 1440×220 | Builder Notes |

---

## Section 3: `3. Quản trị viên Nền tảng (Nền tảng SaaS · localhost:5175 & /overview)` — 22 Frames

> Ưu tiên hàng đầu: Toàn cảnh dự án `/overview`, Bảng điều khiển Cross-Tenant, Quản lý Phòng khám, Khởi tạo 5 bước, Tên miền/SSL, Gói & Module, Kho giao diện nền tảng, Thanh toán, Giám sát, Nhật ký, Cài đặt nền tảng.

| STT | Node ID | Tên Tiếng Việt Mới | Tên Cũ Trên Page `65:2` | Kích thước | Route / Vai trò |
|---:|---|---|---|---|---|
| 3.01 | `350:166` | `3.01 · Toàn cảnh Dự án & Vận hành Nền tảng (/overview)` | `V3 - Owner Admin · Platform Panorama & Operations Suite` | 1440×1350 | `/overview` (Đại diện · Sync Medical Teal) |
| 3.02 | `124:2` | `3.02 · Bảng điều khiển Đa phòng khám (Cross-Tenant)` | `V3 - Owner Admin · Dashboard Cross-Tenant` | 1440×1300 | `/dashboard` |
| 3.03 | `85:2` | `3.03 · Quản lý Danh sách Phòng khám (Tenants)` | `V3 - Owner Admin Tenant Operations` | 1440×1500 | `/clinics` |
| 3.04 | `87:2` | `3.04 · Chi tiết Phòng khám (Drawer)` | `V3 - Owner Admin · Tenant Detail Drawer` | 560×1200 | `/clinics/:id` |
| 3.05 | `350:82` | `3.05 · Khởi tạo Phòng khám mới (Quy trình 5 bước)` | `V3 - Owner Admin · Onboarding Wizard (5-Step Clinic Setup)` | 1440×960 | `/owner/tenants/onboard` |
| 3.06 | `88:2` | `3.06 · Tạo nhanh Phòng khám (Create Wizard)` | `V3 - Owner Admin · Create Tenant Wizard` | 1440×1100 | `/clinics/new` |
| 3.07 | `124:292` | `3.07 · Xác nhận Vòng đời Phòng khám (Modal)` | `V3 - Owner Admin · Tenant Lifecycle Confirm Modal` | 1200×800 | `/clinics` (Lifecycle) |
| 3.08 | `125:2` | `3.08 · Quản lý Tên miền & Thử lại DNS` | `V3 - Owner Admin · Domain DNS Retry State` | 1440×900 | `/domains` |
| 3.09 | `125:122` | `3.09 · Trạng thái Cấp chứng chỉ SSL` | `V3 - Owner Admin · SSL Pending State` | 1440×800 | `/domains` (SSL) |
| 3.10 | `126:2` | `3.10 · Danh mục Gói cước & Module` | `V3 - Owner Admin · Plan/Module Catalog (wireframe)` | 1440×1300 | `/plans` |
| 3.11 | `126:173` | `3.11 · Phân bổ Gói cước cho Phòng khám` | `V3 - Owner Admin · Plan Assignment (wireframe)` | 1440×900 | `/plans` (Assign) |
| 3.12 | `354:2` | `3.12 · Kho Giao diện Nền tảng (Global Templates)` | `V3 - Owner Admin · Global Template Library` | 1440×1664 | `/templates` |
| 3.13 | `126:612` | `3.13 · Thanh toán & Doanh thu tổng Nền tảng` | `V3 - Owner Admin · Billing Tổng` | 1440×1090 | `/billing` |
| 3.14 | `350:2` | `3.14 · Chi tiết Thanh toán Phòng khám & Hoàn tiền` | `V3 - Owner Admin · Tenant Billing Detail & Refund Outbox` | 1440×1400 | `/clinics/:id/billing` |
| 3.15 | `126:458` | `3.15 · Giám sát Hệ thống & Hỗ trợ` | `V3 - Owner Admin · Monitoring & Support` | 1440×1205 | `/monitoring` |
| 3.16 | `126:300` | `3.16 · Nhật ký Kiểm toán (Audit Log)` | `V3 - Owner Admin · Audit Log` | 1440×1009 | `/audit-logs` |
| 3.17 | `126:710` | `3.17 · Cài đặt Nền tảng SaaS` | `V3 - Owner Admin · System Settings Platform` | 1440×1059 | `/settings` |
| 3.18 | `88:127` | `3.18 · Bảng lệnh nhanh (Command Palette ⌘K)` | `V3 - Owner Admin · Command palette ⌘K` | 1440×900 | Global `⌘K` |
| 3.19 | `88:112` | `3.19 · Trạng thái Danh sách trống` | `V3 - Owner Admin · Empty state` | 680×380 | Empty State |
| 3.20 | `88:119` | `3.20 · Cảnh báo Trùng Slug / Tên miền` | `V3 - Owner Admin · Conflict slug/domain` | 760×160 | Conflict State |
| 3.21 | `88:180` | `3.21 · Ghi chú Vận hành Nền tảng` | `Annotation - Owner Admin` | 1440×240 | Ops Notes |
| 3.22 | `357:2` | `3.22 · Trạng thái Nguồn dữ liệu Vận hành` | `Annotation - Owner Ops Data Source States` | 1440×491 | Data Source States |

---

## Section 4: `4. Design System & Tài liệu (Medical Teal)` — 11 Frames

> Gom toàn bộ bảng Token, Component Inventory, Quy chuẩn lưới/A11y và các bảng tài liệu lịch sử (TOC cũ, Handoff, lộ trình, rủi ro) ra khỏi 3 Section sản phẩm chính.

| STT | Node ID | Tên Tiếng Việt Mới | Tên Cũ Trên Page `65:2` | Kích thước | Vai trò |
|---:|---|---|---|---|---|
| 4.01 | `66:2` | `4.01 · Bảng Token Thiết kế (Medical Teal)` | `V3 - Design Tokens Reference` | 1440×3220 | Design Tokens (Sync Medical Teal) |
| 4.02 | `127:2` | `4.02 · Thư viện Component (38 Components)` | `V3 - Design System · Component Inventory (38 components)` | 1600×2400 | Component Inventory |
| 4.03 | `127:410` | `4.03 · Hệ lưới Bố cục & Responsive` | `V3 - Design System · Layout Grid + Responsive Rules` | 1600×1300 | Grid & Breakpoints |
| 4.04 | `127:518` | `4.04 · Tiêu chuẩn Khả năng truy cập (WCAG 2.2)` | `V3 - Design System · Accessibility Checklist Poster` | 1440×1300 | A11y Poster |
| 4.05 | `128:2` | `4.05 · Quy chuẩn Chuyển động (Motion Timeline)` | `V3 - Design System · Motion Timeline (wireframe)` | 1440×900 | Motion Spec |
| 4.06 | `128:84` | `4.06 · Ngân sách Hiệu năng (Performance Budget)` | `V3 - Design System · Performance Budget (wireframe)` | 1440×900 | Perf Budget |
| 4.07 | `128:178` | `4.07 · Bản đồ Điều hướng & Route 3 Phân hệ` | `V3 - Design System · Route Mapping (wireframe)` | 1600×1500 | Route Map |
| 4.08 | `104:2` | `4.08 · Tài liệu Mục lục Tổng quan (Lưu trữ tham khảo)` | `V3 - OPEN HERE - V3 Overview & TOC` | 1600×2080 | Archived TOC |
| 4.09 | `89:2` | `4.09 · Ghi chú Bàn giao Kỹ thuật` | `V3 - Handoff Notes` | 1440×1100 | Handoff Notes |
| 4.10 | `129:2` | `4.10 · Lộ trình Triển khai (Tài liệu lịch sử)` | `V3 - Handoff · Implementation Waves` | 1600×1400 | Historical Archive |
| 4.11 | `129:197` | `4.11 · Câu hỏi Mở & Quản trị Rủi ro` | `V3 - Handoff · Open Questions & Risks` | 1440×1100 | Risk Register |

---

## Kiểm Chứng Tự Động & Thực Thi

- **Số lượng đối chiếu:** `33 + 29 + 22 + 11 = 95 / 95` frames (0 thiếu, 0 trùng lặp, **0 frame `(wireframe)` còn sót**, **0 chồng lấn**).
- **Đồng bộ Medical Teal (`#0F766E` / `#0D9488`) & Tiếng Việt trên 7 frame đại diện:** `68:2`, `81:2`, `244:2`, `348:2`, `119:2`, `83:2`, `350:166` (cộng `66:2` Design Tokens).
- **Trạng thái thực thi (Slice 1 — 2026-12-07):** **ĐÃ HOÀN TẤT & CHỤP ẢNH KIỂM CHỨNG (`get_screenshot`)**. Đã chạy [reorganize-figma-3-groups.js](file:///d:/project/hospital-management/scripts/figma/reorganize-figma-3-groups.js) (Pass 1: `216` colorUpdates + `22` textUpdates) + Pass 2 tinh chỉnh sâu (`112` mutations, `0` lỗi, `0` cảnh báo) qua `use_figma` trên file `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` (Page `0:1` & `36:2` bảo toàn nguyên vẹn). Đã xác nhận trực quan toàn cảnh 4 Section (`373:4`, `373:11`, `373:18`, `373:25`) và 7 frame chủ đạo (`68:2`, `81:2`, `244:2`, `348:2`, `83:2`, `119:2`, `350:166`) + `66:2`.
- **Trạng thái nâng cấp Hi-Fi toàn bộ 23 frame `(wireframe)` (Slice 13 — 2026-12-07):** **ĐÃ HOÀN TẤT 23/23 FRAMES (95/95 HI-FI MEDICAL TEAL) & XÁC NHẬN TRỰC QUAN (`get_screenshot`)**.
  - **14 frame Clinic Admin (`373:11`):** `121:2`, `121:433`, `122:2`, `122:81`, `122:279`, `123:171`, `122:377`, `123:2`, `123:251`, `123:398`, `123:490`, `123:594`, `121:167`, `121:340`.
  - **2 frame Owner Admin (`373:18`):** `126:2`, `126:173`.
  - **7 frame phụ trợ (`373:4` & `373:25`):** `109:122`, `109:144`, `109:168`, `109:251`, `128:2`, `128:84`, `128:178`.
  - **Audit tự động + Visual Polish:** `2.024` text nodes 100% `Be Vietnam Pro`, `0` từ cấm (`wireframe`/`Starter`/`Growth`/`Premium`/`V3`/`ActionDraft`/`MongoDB`), `0` ảnh bitmap phẳng (100% editable auto-layout/vector + biểu đồ Donut `arcData` native), `0` text cắt/tràn sau lượt polish (`textAutoResize = "HEIGHT"` cho 371 text nodes), `0` chồng lấn trong 4 Section; Page `0:1` & `36:2` nguyên vẹn 100%.
