# Bộ Luật Thiết Kế UI/UX & Design System — Clinic SaaS

Tài liệu quy chuẩn bắt buộc toàn dự án `hospital-management` cho cả 3 phân hệ sản phẩm (`public-web :5173`, `clinic-admin :5174`, `owner-admin :5175` + `/overview`) và bản thiết kế Figma (`1nbJ5XkrlDgQ3BmzpXzhCC`). Mọi Frontend Developer, UI/UX Designer và QC Verifier bắt buộc tuân thủ trước khi bàn giao.

---

## 1. Triết lý Thiết kế & Chuẩn Tham chiếu Y tế

Ngôn ngữ thiết kế của Clinic SaaS kết hợp giữa **bản gốc Medical Teal trên Figma Page `0:1`** (`6:2 Design System`, `1:2 Client - Homepage Desktop`, `1:98 Client - Appointment Booking`, `1:147 Admin - Dashboard Overview`, `5:2 Admin - Dynamic Website Settings`) với chuẩn UX y tế và SaaS hàng đầu thế giới & Việt Nam:

- **Trải nghiệm Bệnh nhân (One Medical, Zocdoc, Doctolib, Vinmec, BookingCare, Medpro):**
  - *Giảm lo âu, tăng độ tin cậy y khoa*: Nền sáng thoáng (`#F8FAFC` / `#F0FDFA` / `#EFF8FF`), thẻ trắng bo tròn `16px–20px` đổ bóng dịu, hiển thị rõ bằng cấp bác sĩ, giá khám công khai minh bạch và cam kết bảo mật.
  - *Không bắt đăng nhập trước khi đặt lịch*: Bệnh nhân duyệt dịch vụ, bác sĩ, chọn giờ và hoàn tất đặt lịch trong 3 bước (60 giây) không cần tạo tài khoản.
  - *Điều hướng theo mục tiêu người bệnh*: Đặt lịch nhanh, Tra cứu kết quả khám, Đơn thuốc, Hỏi đáp bác sĩ — không dùng thuật ngữ quản trị kỹ thuật gây hoang mang.
- **Trải nghiệm Quản trị (Linear & Stripe Admin Clarity):**
  - *Rõ ràng, mật độ dữ liệu cao nhưng thoáng mắt*: Sidebar tối sang trọng (`#0F172A`) tạo tương phản rõ với vùng làm việc nền trắng/xám cực nhạt (`#F8FAFC`), điểm nhấn Medical Teal (`#0D9488` / `#0F766E`).
  - *Hàng bảng sạch sẽ*: Dùng đường kẻ mảnh `#E2E8F0` và hover dịu thay vì sọc vằn nặng nề; số liệu, giá tiền, KPI dùng `font-variant-numeric: tabular-nums`.
  - *Kỷ luật màu ngữ nghĩa (Semantic Color Discipline)*: Chỉ dùng màu đỏ (`#DC2626`) cho lỗi nghiêm trọng hoặc thao tác xóa hủy; không lạm dụng màu nóng gây mệt mỏi thị giác trong ca làm việc dài.

---

## 2. Luật Ngôn ngữ: 100% Tiếng Việt Có Dấu Chuẩn UTF-8

### 2.1. Quy tắc bắt buộc
1. **100% nội dung hiển thị cho người dùng cuối PHẢI là tiếng Việt có dấu đầy đủ chuẩn UTF-8** (tiêu đề trang `<title>`, menu, nút bấm, nhãn form, placeholder, thông báo lỗi/thành công, trạng thái, bảng dữ liệu, tooltip, breadcrumb, dữ liệu mẫu DB).
2. **CẤM TUYỆT ĐỐI tiếng Việt không dấu** trên mọi màn hình và dữ liệu hiển thị:
   - ❌ Cấm: `Dich vu`, `Bac si`, `Lich hen`, `Benh nhan`, `Kham tong quat`, `Thoi luong (phut)`, `Gia (VND)`, `Mo ta`, `Luu`, `+ Them`, `Chua gan`, `Khac`, `Ho so`.
   - ✅ Đúng: `Dịch vụ`, `Bác sĩ`, `Lịch hẹn`, `Bệnh nhân`, `Khám tổng quát`, `Thời lượng (phút)`, `Giá khám (VNĐ)`, `Mô tả chi tiết`, `Lưu thay đổi`, `+ Thêm dịch vụ`, `Chưa phân công`, `Chuyên khoa khác`, `Hồ sơ`.
3. **CẤM tiêu đề, eyebrow, nút bấm tiếng Anh thô** trên giao diện tiếng Việt:
   - ❌ Cấm: `Services & Pricing Editor`, `Services / Categories`, `Live preview public site`, `Online booking`, `Owner Admin · Figma V3`, `Global Template Library`, `Offline / Online`, `Tenant`.
   - ✅ Đúng: `Quản lý Dịch vụ & Bảng giá`, `Danh sách dịch vụ / Danh mục`, `Xem trước trên Website`, `Cho phép đặt lịch trực tuyến`, `Quản trị viên Nền tảng`, `Kho giao diện mẫu`, `Đang trực tuyến / Ngoại tuyến`, `Phòng khám`.
   - *Ngoại lệ kỹ thuật được chấp nhận*: Thuật ngữ chuẩn phổ biến (`SSL`, `DNS`, `OTP`, `EMR`, `KPI`, `URL`, `API`, `PDF`, `SMS`, `ESC`, tên miền/email/mã hóa đơn).

### 2.2. Định dạng số liệu, tiền tệ & thời gian Việt Nam
- **Tiền tệ**: Phân tách hàng nghìn bằng dấu chấm + ký hiệu `₫` có 1 khoảng trắng phía trước — ví dụ: `350.000 ₫`, `1.250.000 ₫` (không viết `0 d`, `350000 VND` thô).
- **Thời gian**: `DD/MM/YYYY` (ví dụ `06/12/2026`) và `HH:mm` (ví dụ `09:30`).
- **Số liệu KPI / bảng giá / thống kê**: Bắt buộc áp dụng `font-variant-numeric: tabular-nums` để thẳng hàng dọc.

---

## 3. Bảng Màu Chuẩn Medical Teal (Figma Page `0:1`)

Mọi màu sắc lấy từ `@clinic-saas/design-tokens` (`frontend/packages/design-tokens/src/v3/v3.css`). Không hardcode màu xanh dương cũ (`#1E5BD6`) hoặc nền input xám đục.

| Nhóm | Token CSS | Mã màu | Mục đích sử dụng |
|---|---|---|---|
| **Thương hiệu chính** | `--color-brand-primary` | `#0D9488` | Nút CTA chính, trạng thái active, link nhấn, viền focus |
| **Thương hiệu đậm** | `--color-brand-primary-strong` | `#0F766E` | Hover nút chính, banner CTA đậm, chữ nhấn trên nền mint |
| **Điểm nhấn sáng** | `--color-brand-accent` | `#14B8A6` | Icon nổi bật, đường sparkline, điểm nhấn phụ |
| **Nền Teal dịu** | `--color-surface-teal-soft` | `#CCFBF1` | Nền badge, avatar chữ, icon container nhẹ |
| **Hero Mint** | `--color-surface-hero-mint` | `#F0FDFA` | Nền Hero trang chủ, thẻ nổi bật, hover nút phụ |
| **Hero Sky** | `--color-surface-hero-sky` | `#EFF8FF` | Gradient kết hợp Hero (`--gradient-hero-medical`) |
| **Nền trang** | `--color-surface-page` | `#F8FAFC` | Nền canvas tổng thể của cả 3 ứng dụng |
| **Bề mặt thẻ** | `--color-surface-elevated` | `#FFFFFF` | Card, bảng dữ liệu, modal, ô nhập liệu |
| **Nền phụ dịu** | `--color-surface-muted` | `#F1F5F9` | Vùng phân tách nhẹ, header bảng |
| **Viền thẻ** | `--color-border-subtle` | `#E2E8F0` | Viền card, đường kẻ bảng, phân tách section |
| **Viền input / nút phụ** | `--color-input-border` | `#CBD5E1` | Viền ô nhập liệu rõ nét (nền luôn là `#FFFFFF`) |
| **Chữ chính** | `--color-text-primary` | `#0F172A` | Tiêu đề, nội dung chính (tương phản cao WCAG AAA) |
| **Chữ phụ** | `--color-text-secondary` | `#475569` | Mô tả, nhãn form, nội dung phụ |
| **Chữ mờ** | `--color-text-muted` | `#64748B` | Dấu thời gian, ghi chú nhỏ (đạt WCAG AA trên nền trắng) |
| **Sidebar Admin** | `--color-admin-sidebar` | `#0F172A` | Thanh điều hướng trái `clinic-admin` & `owner-admin` |
| **Sidebar Active** | `--color-admin-sidebar-active-bg` / `-text` | `rgba(13,148,136,0.18)` / `#2DD4BF` | Mục đang chọn trên sidebar tối (hoặc pill `#0D9488` chữ trắng) |
| **Thành công** | `--color-status-success` | `#059669` | Đã xác nhận, Đang hoạt động, Hoàn tất, Đã thanh toán |
| **Cảnh báo** | `--color-status-warning` | `#D97706` | Chờ xác nhận, Sắp hết hạn, Đang xử lý |
| **Nguy hiểm** | `--color-status-danger` | `#DC2626` | Lỗi nghiêm trọng, Hủy lịch, Xóa dữ liệu, Quá hạn |
| **Thông tin** | `--color-status-info` | `#0284C7` | Thông tin hệ thống, Đã gửi, Đang đồng bộ |

### Luật chống "Input xám nặng nề"
- Mọi `<input>`, `<select>`, `<textarea>` trong form nhập liệu PHẢI có nền trắng tinh `#FFFFFF` (`--color-input-bg`), viền `#CBD5E1` (`--color-input-border`), bo góc `10px–12px` (`--radius-input`), khi focus đổi viền sang `#0D9488` kèm vòng sáng mềm `--shadow-focus-ring` (`0 0 0 3px rgba(13, 148, 136, 0.22)`).
- Cấm đặt nền xám đậm hoặc viền dày gây cảm giác ô bị vô hiệu hóa (disabled).

---

## 4. Typography & Thang kích thước (`Be Vietnam Pro`)

- **Font chính**: `"Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif` (nhúng sẵn Google Fonts `400;500;600;700;800` trong `index.html` của cả 3 app, kèm `<html lang="vi">`).
- **Font kỹ thuật**: `"JetBrains Mono", monospace` cho mã lịch hẹn, mã hóa đơn, tên miền, nhật ký kỹ thuật.
- **Tối ưu dấu tiếng Việt**:
  - Ưu tiên `font-weight: 600` (SemiBold) cho nút bấm, nhãn, badge, tiêu đề nhỏ và `700/800` cho tiêu đề lớn; tránh dùng `font-weight: 900` làm bết dấu tiếng Việt (`ệ`, `ổ`, `ữ`).
  - `line-height` tối thiểu `1.35` cho tiêu đề và `1.5–1.6` cho đoạn văn để dấu không chạm dòng trên/dưới.
- **Thang chữ chuẩn**:
  - Display (Hero H1): `40px–44px` / `line-height: 50px–54px` / `weight: 800`
  - Headline (Tiêu đề trang): `26px–30px` / `line-height: 36px–38px` / `weight: 700`
  - Title (Tiêu đề thẻ/khối): `18px–22px` / `line-height: 26px–30px` / `weight: 700`
  - Body: `14px–15px` / `line-height: 22px–24px` / `weight: 400–500`
  - Caption / Metadata: `12px` / `line-height: 18px` / `weight: 500–600`

---

## 5. Hệ thống Icon SVG Chuẩn (`lucide-vue-next`)

1. **Bắt buộc dùng icon vector SVG từ `lucide-vue-next`** (đã cài sẵn trong `frontend/package.json` và `@clinic-saas/ui`).
2. **CẤM TUYỆT ĐỐI** dùng ký tự Unicode hình học thô hoặc chữ cái làm icon (`◈`, `▥`, `▣`, `▦`, `◎`, `◫`, `▤`, `▧`, `☷`, `⚙`, `⌕`, `□`, `⌄`, `x`, `☰` dạng text thô) và không dùng emoji màu làm icon điều hướng chính.
3. **Thông số đồng bộ**:
   - Kích thước chuẩn: `16px` (inline nút/badge/breadcrumb), `18px` (sidebar/topbar), `20px–24px` (thẻ tính năng/chuyên khoa), `28px–32px` (EmptyState).
   - Nét vẽ chuẩn: `stroke-width="1.75"` hoặc `2` (`:stroke-width="1.8"`).

### Bảng Mapping Icon Chuẩn Cho 3 Phân Hệ

| Mục đích / Menu | Component `lucide-vue-next` |
|---|---|
| Quay lại / Điều hướng | `ArrowLeft`, `ChevronRight`, `ChevronDown`, `ExternalLink`, `Menu`, `X` |
| Trang chủ / Tổng quan | `Home`, `LayoutDashboard`, `Activity`, `BarChart3` |
| Đặt lịch / Lịch hẹn | `Calendar`, `CalendarCheck`, `CalendarClock`, `Clock` |
| Bác sĩ / Nhân sự / Chuyên khoa | `Stethoscope`, `HeartPulse`, `UserRound`, `Users`, `Award`, `ShieldCheck` |
| Dịch vụ & Bảng giá | `ClipboardList`, `Tag`, `BadgeDollarSign`, `Sparkles` |
| Sổ khám bệnh / Hồ sơ / EMR / Đơn thuốc | `FileHeart`, `FileText`, `FlaskConical`, `Pill`, `MessageSquareHeart` |
| Thiết kế Website / CMS / Slider / Giao diện | `Paintbrush`, `Globe`, `LayoutTemplate`, `Images`, `Palette`, `Rocket`, `History` |
| Thu ngân & Hóa đơn / Thanh toán | `Receipt`, `CreditCard`, `Wallet`, `Building2` |
| Cài đặt / Bảo mật / Thông báo / Tìm kiếm | `Settings`, `Bell`, `Search`, `Lock`, `KeyRound`, `SlidersHorizontal`, `ScrollText` |
| Trạng thái / Thao tác | `Plus`, `Pencil`, `Trash2`, `CheckCircle2`, `AlertTriangle`, `AlertCircle`, `Info`, `Loader2`, `RefreshCw` |

---

## 6. Quy tắc Điều hướng Chống Kẹt (Anti-Trap Navigation)

Không một màn hình nào trong cả 3 ứng dụng được phép trở thành **"ngõ cụt"** khiến người dùng phải bấm nút Back của trình duyệt để thoát.

1. **Mọi trang con, form tạo/sửa, trang chi tiết, trang xác thực PHẢI có ở góc trên trái**:
   - Nút **`← Quay lại <Tên trang cha>`** dùng icon `ArrowLeft` từ `lucide-vue-next` (có fallback route tường minh khi người dùng mở thẳng URL trực tiếp, không phụ thuộc mù vào `router.back()`).
   - **Breadcrumb tiếng Việt rõ ràng** (ví dụ: `Trang chủ / Dịch vụ / Khám tổng quát chuyên sâu` hoặc `Quản trị Phòng khám / Thiết kế Website`).
2. **Quy tắc riêng cho màn hình toàn màn hình (Fullscreen Workspace — đặc biệt `/website/builder` trên `clinic-admin :5174`)**:
   - **KHÔNG BAO GIỜ ẩn hoàn toàn đường về menu quản trị!**
   - Thanh Topbar cố định của `/website/builder` BẮT BUỘC có đủ 4 neo điều hướng:
     1. Nút **`← Quay lại Quản trị Phòng khám`** (trở về `/dashboard`).
     2. Breadcrumb **`Quản trị Phòng khám / Thiết kế Website`**.
     3. Nút **`Menu Quản trị`** (icon `Menu`) mở Drawer chứa toàn bộ danh mục `clinic-admin` để chuyển nhanh sang Lịch hẹn, Dịch vụ, Bác sĩ, Bệnh nhân... mà không cần thoát vòng vèo.
     4. Nút **`Xem Website thực tế`** (icon `ExternalLink`, mở `http://localhost:5173/` ở tab mới).
3. **Chống tràn ngang & cắt nút**:
   - Mọi layout, topbar, form 2 cột, bảng dữ liệu đều dùng `min-width: 0`, `overflow-x: auto` cục bộ cho bảng rộng, không để nút Lưu/Hủy hoặc tên phòng khám ở góc phải bị cắt khỏi khung nhìn ở cả `1280px`, `1440px` và mobile `375px`.

---

## 7. Kiến trúc Hành trình Bệnh nhân: Đặt lịch Nhanh vs Sổ khám bệnh

Giải quyết triệt để thắc mắc phổ biến của người bệnh Việt Nam (*"Vào website phòng khám chỉ để đặt lịch thì cần gì tài khoản?"*):

### 7.1. Luồng chính (90% khách truy cập — KHÔNG cần đăng nhập)
- **Tên hiển thị**: **`Đặt lịch khám ngay`** (hoặc **`Đặt lịch khám nhanh`**) — trỏ tới `/booking`.
- **Vị trí**: Nút CTA chính màu Medical Teal (`#0D9488`, bo pill) nổi bật nhất trên Header và Hero trang chủ.
- **Trải nghiệm 3 bước trong 60 giây**:
  1. Chọn dịch vụ / chuyên khoa (hiển thị giá công khai + thời lượng).
  2. Chọn bác sĩ & khung giờ trống thực tế.
  3. Nhập Họ tên, Số điện thoại, ghi chú triệu chứng → Xác nhận đặt lịch ngay, nhận mã đặt lịch.
- Ghi rõ ngay trên giao diện: ***"Không cần đăng ký tài khoản — Xác nhận lịch tức thì"***.

### 7.2. Luồng phụ (Bệnh nhân đã/đang khám tại phòng khám)
- **Tên hiển thị thân thiện**: Đổi nhãn điều hướng chung chung `"Cổng bệnh nhân"` sang **`Sổ khám bệnh`** (hoặc **`Sổ khám bệnh / Tra cứu kết quả`**) trên Header (`public-web`), trỏ tới `/auth/login?tab=patient` (hoặc thẳng `/patient` nếu đã đăng nhập).
- **Màn hình đăng nhập `/auth/login`**:
  - Phải hiển thị **Thẻ giải thích rõ ràng 4 tiện ích của Sổ khám bệnh điện tử**:
    1. Xem kết quả xét nghiệm & chẩn đoán trực tuyến.
    2. Xem đơn thuốc bác sĩ đã kê và hướng dẫn dùng thuốc.
    3. Theo dõi, đổi giờ hoặc hủy lịch hẹn đã đặt.
    4. Nhắn tin hỏi bác sĩ tư vấn sau khám & lưu hồ sơ sức khỏe cá nhân.
  - Phải đặt **khối chuyển hướng nổi bật cho khách chỉ muốn đặt lịch**: *"Bạn chỉ cần đặt lịch khám mới? Không cần đăng nhập!"* kèm nút **`Đặt lịch khám ngay →`** (`/booking`).
  - **GỠ HẲN tab đăng nhập "Quản trị phòng khám" khỏi giao diện bệnh nhân** để tránh gây nhầm lẫn; thay bằng 1 liên kết nhỏ tinh tế ở chân trang/cuối thẻ: **`Dành cho nhân sự phòng khám`** (`http://localhost:5174/`).

---

## 8. Chuẩn Component Dùng Chung (`@clinic-saas/ui`)

Các component trong `frontend/packages/ui` đã được chuẩn hóa Medical Teal và giữ 100% tương thích TypeScript props:

- **`AppButton`**: Hỗ trợ `variant` (`primary | secondary | danger | ghost`), `size` (`sm | md | lg`), `pill`, `loading`, slot `#icon`. Nút chính dùng gradient Medical Teal (`#0D9488 → #0F766E`), nút phụ nền trắng viền `#CBD5E1`.
- **`AppCard`**: Card trắng bo `16px`, viền `#E2E8F0`, bóng `--shadow-elevation-1`, hỗ trợ `tone` (`default | muted | danger`) và `interactive`.
- **`KPITile` & `MetricCard`**: Số liệu lớn dùng `tabular-nums`, nhãn `600`, trend badge dạng pill, viền hover nhấn màu tone.
- **`StatusPill`**: Badge bo tròn pill kèm chấm màu (`dot`), nền pha màu nhẹ `10%`, dễ đọc.
- **`StatePanel`**: Dùng icon SVG `lucide-vue-next` tự động theo `tone` (`loading`, `info`, `success`, `warning`, `danger`, `specialty`, `neutral`), thanh nhấn trái `4px`.
- **`EmptyState`**: Icon SVG `Inbox` trong vòng halo Medical Teal dịu, khung nét đứt bo `20px`.
- **`PlanBadge`**, **`ModuleChips`**, **`DomainStateRow`**, **`CommandPalette`**, **`TenantSwitcher`**: Toàn bộ đã loại bỏ ký tự Unicode thô (`⌕`, `□`, `⌄`) và chuẩn hóa tiếng Việt có dấu.

### Chuẩn Responsive & Accessibility (WCAG AA)
- Kích thước chạm tối thiểu trên Mobile (`≤ 768px`): `44px × 44px` (khuyến nghị `48px` cho nút CTA chính).
- Hỗ trợ bàn phím đầy đủ (`:focus-visible` với `--shadow-focus-ring`) và tôn trọng `@media (prefers-reduced-motion: reduce)`.

---

## 9. Quy chuẩn Tổ chức Figma theo 3 Phân Hệ

Trên Figma file `1nbJ5XkrlDgQ3BmzpXzhCC` (Page `65:2`), toàn bộ màn hình sản phẩm được tổ chức thành **đúng 3 nhóm đối tượng người dùng** (không trộn nhãn Phase/Wave trong 3 nhóm sản phẩm chính):

1. **Nhóm 1 — Website & Cổng Bệnh nhân (`User · localhost:5173`)**: Trang chủ, Đặt lịch nhanh 3 bước, Dịch vụ, Bác sĩ, Sổ khám bệnh & Đăng nhập bệnh nhân, Kết quả xét nghiệm, Tin nhắn, Blog/Bảng giá/FAQ.
2. **Nhóm 2 — Quản trị Phòng khám (`Chủ phòng khám · localhost:5174`)**: Tổng quan vận hành, Thiết kế Website (có nút Quay lại & Menu quản trị), Dịch vụ & Bảng giá, Lịch hẹn, Bệnh nhân, Bệnh án EMR, Bác sĩ, Thu ngân, Báo cáo, Cài đặt.
3. **Nhóm 3 — Quản trị viên Nền tảng (`Nền tảng SaaS · localhost:5175 & /overview`)**: Toàn cảnh dự án, Tổng quan Cross-Tenant, Quản lý Phòng khám, Tạo mới 5 bước, Tên miền/SSL, Gói & Module, Kho giao diện, Thanh toán, Giám sát, Nhật ký, Cài đặt.
4. **Nhóm 4 (Tách riêng ở cuối) — Design System & Tài liệu (Medical Teal)**: Tokens, component kit và tài liệu kỹ thuật.

---

## 10. Checklist Nghiệm Thu UI/UX Trước Khi Đóng Task

- [ ] **0 chuỗi tiếng Việt không dấu** và **0 nhãn tiếng Anh thô** trên toàn bộ giao diện & dữ liệu API hiển thị.
- [ ] **0 ký tự Unicode thô** (`◈`, `▥`, `▣`, `⚙`, `⌕`, `□`, `⌄`, `x`) dùng làm icon — 100% dùng `lucide-vue-next`.
- [ ] Đúng bảng màu **Medical Teal (`#0D9488` / `#0F766E`)**, font **`Be Vietnam Pro`**, input nền trắng `#FFFFFF` focus viền teal.
- [ ] Mọi trang con, form và `/website/builder` đều có nút **`← Quay lại ...`** + breadcrumb tiếng Việt + không mất menu.
- [ ] `public-web` phân tách rõ **`Đặt lịch khám ngay` (không cần đăng nhập)** vs **`Sổ khám bệnh`** (giải thích 4 tiện ích, bỏ tab quản trị khỏi form bệnh nhân).
- [ ] Không tràn ngang, không cắt chữ/nút ở Desktop (`1280px–1440px`) và Mobile (`375px`).
- [ ] `npm --prefix frontend run typecheck` đạt **0 lỗi**.
