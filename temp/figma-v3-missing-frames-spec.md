# Figma V3 — Missing Frames Spec

Ngày: 2026-05-20
Mục đích: Bổ sung các frame còn thiếu trong V3 page `65:2` để cover đầy đủ user flow.

## Research Summary

Dựa trên research healthcare SaaS 2025-2026 (Zocdoc, Doctolib, Practo, Hims, Cleveland Clinic) và architecture project:

### Trends 2026 cần áp dụng:
- **Intent-based routing** khi onboard (hỏi role → skip irrelevant)
- **Sub-3-click workflow** cho patient portal (60%+ adoption target)
- **Mobile-first patient portal** (80% patient dùng mobile)
- **Secure messaging** giữa patient-doctor (HIPAA-equivalent)
- **Real-time lab results** push notification
- **Predictive UX** — gợi ý slot dựa trên lịch sử

---

## Nhóm 1: Auth Flow (4 frame)

### Frame: V3 - Auth · Login
- **Size**: 1440×900
- **Layout**: Split 2 panel — Left brand (640w, clinical-blue bg) + Right form (800w, white)
- **Left panel**: Logo ClinicOS, tagline "Hệ thống quản lý phòng khám thông minh", trust badges (248 PK, 1200+ BN, 99.9% SLA)
- **Right panel**:
  - Title: "Đăng nhập" (32px Bold)
  - Subtitle: "Chào mừng trở lại" (15px gray)
  - Fields: Email, Password (V3 input style radius-10, border-subtle)
  - "Quên mật khẩu?" link (clinical-blue)
  - CTA: "Đăng nhập" (clinical-blue bg, white text, radius-12)
  - Divider: "── hoặc ──"
  - OAuth: "Đăng nhập với Google" (outline button)
  - Footer: "Chưa có tài khoản? Đăng ký ngay"
  - Note: "Redirect theo role: Owner→/owner · Admin→/admin · Patient→/patient"
- **Handoff**: Route /auth/login · identity-service · JWT + refresh token · tenant resolve by email domain · role-based redirect · 2FA optional Phase 8

### Frame: V3 - Auth · Register
- **Size**: 1440×1100
- **Layout**: Same split pattern
- **Left panel**: "Tạo tài khoản mới trong 2 phút", trial badges
- **Right panel**:
  - Title: "Đăng ký tài khoản" (32px Bold)
  - Fields: Họ tên*, Email*, SĐT*, Mật khẩu*, Xác nhận MK*, Tên phòng khám (optional)
  - Plan chip: "✓ Trial 14 ngày" (light blue bg)
  - CTA: "Tạo tài khoản →"
  - Terms: "Đồng ý Điều khoản + Chính sách bảo mật"
  - Footer: "Đã có tài khoản? Đăng nhập"
- **Handoff**: Route /auth/register · identity-service · auto-create tenant (Draft) + default subdomain · email verify required · Clinic Admin role · Owner approval for activation

### Frame: V3 - Auth · Forgot Password
- **Size**: 1440×900
- **Layout**: Centered card (600w) trên ivory bg
- **Content**:
  - Icon: 🔒 (48px)
  - Title: "Quên mật khẩu?" (28px Bold)
  - Subtitle: "Nhập email đã đăng ký"
  - Field: Email
  - CTA: "Gửi link đặt lại →"
  - Link: "← Quay lại đăng nhập"
  - Success state: "✓ Đã gửi! Kiểm tra email" (mint color)
- **Handoff**: Route /auth/forgot-password · rate limit 3/min · link expire 15 min · audit log

### Frame: V3 - Auth · OTP Verify
- **Size**: 1440×900
- **Layout**: Centered card (600w)
- **Content**:
  - Icon: 📱 (48px)
  - Title: "Xác thực OTP" (28px Bold)
  - Subtitle: "Mã đã gửi đến 0901***567"
  - 6 input boxes (44×56 each, radius-10)
  - CTA: "Xác nhận"
  - "Chưa nhận? Gửi lại (45s)" countdown
  - "Hoặc xác thực qua Email" fallback
- **Handoff**: Route /auth/verify-otp · SMS Twilio/Zalo ZNS · 6 digit · expire 5 min · max 3 attempts · Phase 8 TOTP app

---

## Nhóm 2: Patient Portal (5 frame) — Section 5 Wave E

### Frame: V3 - Patient Portal · Dashboard
- **Size**: 1440×1300
- **Layout**: Topbar + content area (no sidebar — patient portal is simpler)
- **Topbar**: Logo + nav (Lịch hẹn, Kết quả XN, Đơn thuốc, Hồ sơ, Tin nhắn) + avatar
- **Content**:
  - Welcome: "Xin chào, Mai Lan 👋"
  - Upcoming appointment card (elevation/2, 16 radius)
  - Quick actions: 4 cards (Đặt lịch, Kết quả XN, Đơn thuốc, Nhắn BS)
  - Lịch sử khám: 3 rows (date, service, doctor, result, status pill)
  - Kết quả XN: 2 rows with PDF download
  - Đơn thuốc hiện tại: medication + dosage + refill date
  - Tin nhắn: latest message preview
  - Hồ sơ cá nhân: name, masked phone, BHYT, allergy warning
- **Handoff**: Route /patient/dashboard · customer-service + booking-service · mobile-first · sub-3-click

### Frame: V3 - Patient Portal · Appointment History
- **Size**: 1440×1200
- **Layout**: Topbar + filter bar + list
- **Content**:
  - Filter: Tất cả | Sắp tới | Đã khám | Đã hủy
  - List: card per appointment (date, time, doctor avatar+name, service, status pill, actions)
  - Actions per row: Xem chi tiết, Đặt lại, Đánh giá (nếu Done)
  - Empty state: "Chưa có lịch hẹn nào"
- **Handoff**: Route /patient/appointments · booking-service · pagination 20/page

### Frame: V3 - Patient Portal · Lab Results
- **Size**: 1440×1100
- **Layout**: Topbar + list + detail drawer
- **Content**:
  - List: lab name, date, ordering doctor, status (Bình thường/Bất thường/Chờ kết quả)
  - Detail drawer (right 480px): full result values, reference ranges, doctor notes, PDF download
  - Badge "MỚI" cho unread results
  - Push notification note: "Kết quả mới sẽ thông báo qua SMS/app"
- **Handoff**: Route /patient/lab-results · patient-service · PII audit log mỗi view

### Frame: V3 - Patient Portal · Messaging
- **Size**: 1440×900
- **Layout**: 2-panel — conversation list (left 360px) + chat area (right)
- **Content**:
  - Left: doctor conversations with unread badge, last message preview, timestamp
  - Right: chat bubbles (patient blue, doctor gray), timestamp, attachment support
  - Input: text + attach file + send button
  - Note: "Tin nhắn được mã hóa end-to-end. Không dùng cho cấp cứu."
- **Handoff**: Route /patient/messages · notification-service · SignalR realtime · E2E encryption Phase 8

### Frame: V3 - Patient Portal · Mobile (375w)
- **Size**: 375×1800
- **Layout**: Mobile-first responsive
- **Content**: Same as dashboard but stacked vertically
  - Bottom tab bar: Trang chủ, Lịch hẹn, XN, Thuốc, Tài khoản
  - Tap target ≥44px
  - Pull-to-refresh
  - Sticky "Đặt lịch" FAB bottom-right
- **Handoff**: Same routes, responsive breakpoint 375/414 · PWA installable · offline appointment view

---

## Nhóm 3: Clinic Admin bổ sung (3 frame)

### Frame: V3 - Clinic Admin · Doctor Create/Edit Form
- **Size**: 1440×1400
- **Layout**: Sidebar + main content (form)
- **Content**:
  - Title: "Thêm bác sĩ mới" / "Chỉnh sửa BS. Linh"
  - Tabs: Thông tin | Lịch làm việc | Dịch vụ | Tài khoản
  - Tab Thông tin: Portrait upload, Họ tên*, Chuyên khoa*, Học vị, Năm KN, Ngôn ngữ (multi-select), Bio (rich text), Chứng chỉ upload
  - Tab Lịch: Weekly grid (reuse 123:2 pattern) + Holiday exceptions
  - Tab Dịch vụ: Checkbox list services assigned + Online booking toggle
  - Tab Tài khoản: Email login, Role (Doctor), Active toggle, Invite link
  - CTA: "Lưu" + "Hủy"
- **Handoff**: Route /staff/create, /staff/:id/edit · doctor-service · image upload S3 · invite email

### Frame: V3 - Clinic Admin · Patient Full Profile Edit
- **Size**: 1440×1500
- **Layout**: Sidebar + tabs form
- **Content**:
  - Header: Avatar + name + tags + status
  - Tabs: Thông tin | Bảo hiểm | Liên hệ khẩn | Tiền sử | Dị ứng
  - Tab Thông tin: Họ tên, SĐT, Email, Ngày sinh, Giới tính, CMND/CCCD, Địa chỉ
  - Tab Bảo hiểm: Hãng, Mã HĐ, Ngày hết hạn, Gói, Verify status
  - Tab Liên hệ khẩn: Tên, Quan hệ, SĐT (2 contacts)
  - Tab Tiền sử: Bệnh mãn tính, Phẫu thuật, Gia đình
  - Tab Dị ứng: Drug allergies (red highlight), Food, Environmental
  - PII note: "Thông tin được mã hóa. Mỗi truy cập được ghi audit log."
- **Handoff**: Route /patients/:id/edit · customer-service · field-level encryption · audit log

### Frame: V3 - Clinic Admin · Notification Preferences
- **Size**: 1440×1100
- **Layout**: Sidebar + settings form
- **Content**:
  - Title: "Cài đặt thông báo"
  - Channel matrix table:
    - Rows: Booking mới, Booking hủy, Payment received, No-show, Reschedule, Lab result ready, System alert
    - Columns: In-app, Email, SMS, Zalo OA
    - Each cell: toggle on/off
  - Quiet hours: 22:00 - 07:00 (toggle)
  - Digest mode: Realtime | Hourly | Daily summary
  - Test notification button
- **Handoff**: Route /settings/notifications · notification-service · per-user preference · channel routing

---

## Nhóm 4: Owner Admin bổ sung (2 frame)

### Frame: V3 - Owner Admin · Tenant Billing Detail
- **Size**: 1440×1200
- **Layout**: Sidebar + main
- **Content**:
  - Header: Tenant name + plan badge + MRR
  - Tabs: Invoices | Payment history | Plan changes | Usage
  - Tab Invoices: monthly invoice list with status (Paid/Pending/Overdue/Failed)
  - Tab Payment history: transaction log (date, amount, method, status, receipt link)
  - Tab Plan changes: upgrade/downgrade history timeline
  - Tab Usage: module usage metrics, API calls, storage, bandwidth
  - Actions: Change plan, Suspend for non-payment, Send reminder, Export
- **Handoff**: Route /owner/tenants/:id/billing · billing-service · Stripe/VNPay webhook

### Frame: V3 - Owner Admin · Onboarding Wizard (Clinic Setup)
- **Size**: 1440×900
- **Layout**: Full-screen wizard (no sidebar)
- **Content**:
  - Stepper: 5 steps (Thông tin PK → Chọn gói → Cấu hình → Domain → Hoàn tất)
  - Step 1: Clinic name, address, specialty, logo upload, contact
  - Step 2: Plan selection (3 cards Starter/Growth/Premium)
  - Step 3: Template selection (grid 6 templates with preview)
  - Step 4: Domain setup (auto subdomain + optional custom)
  - Step 5: Review + "Kích hoạt phòng khám" CTA
  - Progress: "Bước 3/5 · Cấu hình"
  - Skip option for optional steps
- **Handoff**: Route /owner/tenants/onboard · tenant-service + domain-service + template-service · atomic create · email invite to Clinic Admin

---

## Nhóm 5: Public Website bổ sung (1 frame)

### Frame: V3 - Public · Search Results
- **Size**: 1440×1200
- **Layout**: Topbar + search bar + filter rail + results grid
- **Content**:
  - Search bar: "Tìm bác sĩ, dịch vụ, chuyên khoa..."
  - Tabs: Tất cả | Bác sĩ | Dịch vụ | Bài viết
  - Filter rail (left 280px): Chuyên khoa, Ngôn ngữ, BHYT, Giờ trống
  - Results: mixed cards (doctor card, service card, blog card)
  - "Hiển thị 1-20 trong 86 kết quả"
  - Empty: "Không tìm thấy kết quả cho 'xyz'. Thử từ khóa khác."
- **Handoff**: Route /search?q= · Elasticsearch/Meilisearch · tenant-scoped · fuzzy match · Wave B+

---

## Token Reference (từ frame 66:2)

| Token | Value | Use |
|-------|-------|-----|
| clinical-blue/500 | #1E5BD6 | CTA, links, active states |
| mint/500 | #14B8A6 | Success, accent |
| peach/300 | #FFB7A0 | Secondary CTA |
| surface/ivory | #F8FAFC | Page bg |
| surface/elevated | #FFFFFF | Card bg |
| border/subtle | #E2E8F0 | Input border, card stroke |
| text/primary | #0F172A | Headlines, body |
| text/secondary | #475569 | Sub copy |
| text/muted | #94A3B8 | Helper, caption |
| radius/card | 16px | Card corners |
| radius/button | 12px | Button corners |
| radius/input | 10px | Input corners |
| elevation/2 | 0 8px 24px rgba(15,23,42,.06) | Card shadow |
| font | Inter | All text |

---

## Priority Order

1. **Auth Login** — blocking cho mọi flow
2. **Auth Register** — onboarding new clinic
3. **Patient Portal Dashboard** — Section 5 core
4. **Patient Portal Mobile** — 80% patient traffic
5. **Clinic Admin Doctor Form** — staff management gap
6. **Owner Onboarding Wizard** — tenant creation UX
7. **Auth OTP/Forgot** — security flow
8. **Patient Lab Results + Messaging** — engagement features
9. **Notification Preferences** — channel config
10. **Public Search Results** — discovery UX
11. **Owner Billing Detail** — revenue management

---

## Ghi chú cho Figma UI Agent

- Đặt frame mới vào cuối canvas V3 page (sau frame cuối hiện tại)
- Dùng đúng V3 token, không invent hex literal
- Font Inter only (Regular/Semi Bold/Bold)
- Mỗi frame phải có handoff annotation ở bottom
- Không tạo Figma file mới — append vào file `1nbJ5XkrlDgQ3BmzpXzhCC` page `65:2`
- Frame naming convention: `V3 - {Section} · {Screen name}`


---

## Bảng Đối Chiếu Figma Node ID Thực Tế (Đã Vẽ Trên Page `65:2` — 2026-12-05)

Toàn bộ 15 frame bổ sung (cộng thêm `V3 - Owner Admin · Platform Panorama & Operations Suite`) đã được vẽ hoàn chỉnh trực tiếp trên file `1nbJ5XkrlDgQ3BmzpXzhCC` · Page `65:2` (`UI Redesign V3 - 2026-05-10`, tổng **93 frames**):

| Nhóm | Tên Frame trên Figma Page `65:2` | Figma Node ID | Route / App |
|---|---|---|---|
| Auth | `V3 - Auth · Login` | `244:2` | `public-web /auth/login` |
| Auth | `V3 - Auth · Register` | `347:2` | `public-web /auth/register` |
| Auth | `V3 - Auth · Forgot Password` | `347:54` | `public-web /auth/forgot-password` |
| Auth | `V3 - Auth · OTP Verify` | `347:74` | `public-web /auth/verify-otp` |
| Patient Portal | `V3 - Patient Portal · Dashboard` | `348:2` | `public-web /patient/dashboard` |
| Patient Portal | `V3 - Patient Portal · Appointment History` | `348:78` | `public-web /patient/appointments` |
| Patient Portal | `V3 - Patient Portal · Lab Results` | `348:145` | `public-web /patient/lab-results` |
| Patient Portal | `V3 - Patient Portal · Messaging` | `348:209` | `public-web /patient/messages` |
| Patient Portal | `V3 - Patient Portal · Mobile (375w)` | `348:254` | `public-web /patient/* (mobile)` |
| Clinic Admin | `V3 - Clinic Admin · Doctor Create/Edit Form` | `349:2` | `clinic-admin /staff/new`, `/staff/:staffId/edit` |
| Clinic Admin | `V3 - Clinic Admin · Patient Full Profile Edit` | `349:108` | `clinic-admin /patients/:patientId/edit` |
| Clinic Admin | `V3 - Clinic Admin · Notification Preferences & Delivery Outbox` | `349:189` | `clinic-admin /settings/notifications` |
| Owner Admin | `V3 - Owner Admin · Tenant Billing Detail & Refund Outbox` | `350:2` | `owner-admin /clinics/:tenantId/billing` |
| Owner Admin | `V3 - Owner Admin · Onboarding Wizard (5-Step Clinic Setup)` | `350:82` | `owner-admin /owner/tenants/onboard` |
| Public Web | `V3 - Public · Search Results` | `350:120` | `public-web /search` |
| Owner Admin (Mới) | `V3 - Owner Admin · Platform Panorama & Operations Suite` | `350:166` | `owner-admin /overview`, `/domains`, `/templates`, `/billing`, `/monitoring`, `/audit-logs`, `/settings` |


## Review vòng 2 (2026-12-06) — frame bổ sung

| Frame | Node ID (Page `65:2`) | Vị trí | Ghi chú |
|---|---|---|---|
| V3 - Owner Admin · Global Template Library | `354:2` | x=21060, y=5550, 1440×1679 | Bám `OwnerTemplatesPage.vue`, có pill "Bản xem trước" vì chưa có API owner |
| Annotation - Owner Ops Data Source States | `357:2` | x=21060, y=7390, 1440×491 | 4 trạng thái nguồn dữ liệu + quy tắc không trộn mock |
| V3 - Design System · Component Inventory (38 components) | `127:2` | (đổi tên, trước đó tên rỗng) | Chỉ đổi name |
| TOC Addendum 2026-12-05 | `357:41` (trong `104:2`) | x=50, y=1144 trong TOC | Liệt kê 17 frame mới; đồng thời sửa list `147:3` bị co 1px làm ẩn 7 card |

Còn tồn: hero/thống kê TOC `104:2` vẫn ghi "76 frame"; pill KPI trong `350:166` vẫn ghi "93 Frames"; file không có component/variable/text style local nên frame mới dựng bằng frame thô (clone sidebar/footer từ `350:166`). Owner Audit `126:300`, Monitoring `126:458`, System Settings `126:710` vẫn là wireframe.
