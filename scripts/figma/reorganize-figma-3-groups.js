// Reorganize Figma File 1nbJ5XkrlDgQ3BmzpXzhCC · Page 65:2 into 3 Product Sections + 1 Design System Section
// Tuân thủ figma-use: top-level await, await figma.setCurrentPageAsync(page), figma.createSection(),
// fills = [] cho mọi wrapper auto-layout không nền, KHÔNG đụng Page 0:1 / 36:2, return { sectionIds, counts, errors }.

const TARGET_PAGE_ID = '65:2';
const TARGET_PAGE_NAME = 'Thiết Kế 3 Phân Hệ · Bệnh Nhân · Phòng Khám · Nền Tảng';

const GROUPS = [
  {
    key: 'section1',
    name: '1. Website & Cổng Bệnh nhân (User · localhost:5173)',
    badge: 'PHÂN HỆ 1 · WEBSITE & CỔNG BỆNH NHÂN',
    subtitle: 'localhost:5173 · 33 màn hình · Đặt lịch khám nhanh 3 bước (không cần tài khoản) & Sổ khám bệnh điện tử',
    bgHex: '#F0FDFA',
    accentHex: '#0D9488',
    accentDarkHex: '#0F766E',
    cols: 5,
    placement: 'top',
    frames: [
      { id: '68:2', name: '1.01 · Trang chủ Phòng khám (Desktop)' },
      { id: '78:2', name: '1.02 · Trang chủ Phòng khám (Mobile)' },
      { id: '81:2', name: '1.03 · Đặt lịch khám nhanh 3 bước (Desktop)' },
      { id: '106:2', name: '1.04 · Danh sách Dịch vụ khám' },
      { id: '106:179', name: '1.05 · Chi tiết Dịch vụ khám' },
      { id: '107:2', name: '1.06 · Đội ngũ Bác sĩ' },
      { id: '107:180', name: '1.07 · Hồ sơ Bác sĩ' },
      { id: '348:2', name: '1.08 · Sổ khám bệnh · Tổng quan sức khỏe' },
      { id: '348:78', name: '1.09 · Sổ khám bệnh · Lịch sử lịch hẹn' },
      { id: '348:145', name: '1.10 · Sổ khám bệnh · Kết quả xét nghiệm & Đơn thuốc' },
      { id: '348:209', name: '1.11 · Sổ khám bệnh · Tin nhắn với Bác sĩ' },
      { id: '348:254', name: '1.12 · Sổ khám bệnh · Giao diện Mobile (375w)' },
      { id: '244:2', name: '1.13 · Đăng nhập Sổ khám bệnh (Phân tách Đặt lịch nhanh)' },
      { id: '347:2', name: '1.14 · Đăng ký tài khoản Sổ khám bệnh' },
      { id: '347:54', name: '1.15 · Quên mật khẩu' },
      { id: '347:74', name: '1.16 · Xác thực mã OTP' },
      { id: '110:2', name: '1.17 · Đặt lịch · Trang mở đầu' },
      { id: '110:91', name: '1.18 · Đặt lịch · Bước Bảo hiểm y tế' },
      { id: '110:165', name: '1.19 · Đặt lịch · Đổi lịch hẹn' },
      { id: '110:251', name: '1.20 · Đặt lịch · Hủy lịch hẹn' },
      { id: '111:2', name: '1.21 · Đặt lịch · Toàn luồng Mobile' },
      { id: '105:2', name: '1.22 · Giới thiệu Phòng khám' },
      { id: '108:2', name: '1.23 · Bảng giá & Gói khám' },
      { id: '108:132', name: '1.24 · Liên hệ & Bản đồ' },
      { id: '108:197', name: '1.25 · Câu hỏi thường gặp (FAQ)' },
      { id: '109:2', name: '1.26 · Tin tức & Kiến thức y khoa' },
      { id: '109:70', name: '1.27 · Chi tiết Bài viết y khoa' },
      { id: '350:120', name: '1.28 · Kết quả tìm kiếm' },
      { id: '108:250', name: '1.29 · Trang Trạng thái & Lỗi (404 / 500 / Bảo trì / Tạm khóa)' },
      { id: '109:122', name: '1.30 · Xem trước Trang chủ động (Dynamic Preview)' },
      { id: '109:144', name: '1.31 · Biến thể Bảng giá (Pricing Variants)' },
      { id: '109:168', name: '1.32 · Biến thể Mobile Responsive' },
      { id: '109:251', name: '1.33 · Sơ đồ trang Website (Sitemap)' },
    ],
  },
  {
    key: 'section2',
    name: '2. Quản trị Phòng khám (Chủ phòng khám · localhost:5174)',
    badge: 'PHÂN HỆ 2 · QUẢN TRỊ PHÒNG KHÁM',
    subtitle: 'localhost:5174 · 29 màn hình · Tổng quan, Thiết kế Website (có nút Quay lại & Menu), Dịch vụ & Bảng giá, Lịch hẹn, Bệnh án EMR',
    bgHex: '#F0F9FF',
    accentHex: '#0F766E',
    accentDarkHex: '#115E59',
    cols: 5,
    placement: 'top',
    frames: [
      { id: '121:2', name: '2.01 · Tổng quan vận hành Phòng khám' },
      { id: '83:2', name: '2.02 · Thiết kế Website (Có nút Quay lại & Menu)' },
      { id: '119:2', name: '2.03 · Quản lý Dịch vụ & Bảng giá' },
      { id: '121:433', name: '2.04 · Lịch hẹn khám (Lịch biểu)' },
      { id: '122:2', name: '2.05 · Chi tiết Lịch hẹn (Drawer)' },
      { id: '122:81', name: '2.06 · Danh sách Hồ sơ Bệnh nhân' },
      { id: '122:279', name: '2.07 · Chi tiết Hồ sơ Bệnh nhân' },
      { id: '349:108', name: '2.08 · Chỉnh sửa đầy đủ Hồ sơ Bệnh nhân' },
      { id: '123:171', name: '2.09 · Bệnh án điện tử (EMR · APSO)' },
      { id: '122:377', name: '2.10 · Đội ngũ Bác sĩ & Nhân sự' },
      { id: '349:2', name: '2.11 · Thêm & Sửa thông tin Bác sĩ' },
      { id: '123:2', name: '2.12 · Lịch trực & Ca làm việc Bác sĩ' },
      { id: '123:251', name: '2.13 · Thu ngân & Hóa đơn khám' },
      { id: '123:398', name: '2.14 · Báo cáo & Thống kê vận hành' },
      { id: '123:490', name: '2.15 · Trung tâm Thông báo' },
      { id: '349:189', name: '2.16 · Cấu hình Thông báo & Outbox gửi tin' },
      { id: '123:594', name: '2.17 · Cài đặt Hệ thống Phòng khám' },
      { id: '113:2', name: '2.18 · Cài đặt Thương hiệu & Logo' },
      { id: '113:157', name: '2.19 · Trình chỉnh sửa Slider Trang chủ' },
      { id: '121:167', name: '2.20 · Menu & Nội dung Website' },
      { id: '116:2', name: '2.21 · Kho Giao diện mẫu Phòng khám' },
      { id: '116:207', name: '2.22 · Hộp thoại Áp dụng Giao diện mẫu' },
      { id: '117:2', name: '2.23 · Cài đặt Tên miền Phòng khám' },
      { id: '117:176', name: '2.24 · Trạng thái Xác minh DNS Tên miền' },
      { id: '84:2', name: '2.25 · Hộp thoại Xuất bản Website' },
      { id: '84:28', name: '2.26 · Trạng thái Xung đột Xuất bản' },
      { id: '121:340', name: '2.27 · Lịch sử Xuất bản Website' },
      { id: '189:2', name: '2.28 · Trạng thái API Hồ sơ Bệnh nhân' },
      { id: '84:40', name: '2.29 · Ghi chú Trình thiết kế Website' },
    ],
  },
  {
    key: 'section3',
    name: '3. Quản trị viên Nền tảng (Nền tảng SaaS · localhost:5175 & /overview)',
    badge: 'PHÂN HỆ 3 · QUẢN TRỊ VIÊN NỀN TẢNG SAAS',
    subtitle: 'localhost:5175 & /overview · 22 màn hình · Toàn cảnh dự án, Đa phòng khám, Tên miền/SSL, Gói cước, Thanh toán, Giám sát',
    bgHex: '#F5F3FF',
    accentHex: '#0F766E',
    accentDarkHex: '#0F172A',
    cols: 5,
    placement: 'top',
    frames: [
      { id: '350:166', name: '3.01 · Toàn cảnh Dự án & Vận hành Nền tảng (/overview)' },
      { id: '124:2', name: '3.02 · Bảng điều khiển Đa phòng khám (Cross-Tenant)' },
      { id: '85:2', name: '3.03 · Quản lý Danh sách Phòng khám (Tenants)' },
      { id: '87:2', name: '3.04 · Chi tiết Phòng khám (Drawer)' },
      { id: '350:82', name: '3.05 · Khởi tạo Phòng khám mới (Quy trình 5 bước)' },
      { id: '88:2', name: '3.06 · Tạo nhanh Phòng khám (Create Wizard)' },
      { id: '124:292', name: '3.07 · Xác nhận Vòng đời Phòng khám (Modal)' },
      { id: '125:2', name: '3.08 · Quản lý Tên miền & Thử lại DNS' },
      { id: '125:122', name: '3.09 · Trạng thái Cấp chứng chỉ SSL' },
      { id: '126:2', name: '3.10 · Danh mục Gói cước & Module' },
      { id: '126:173', name: '3.11 · Phân bổ Gói cước cho Phòng khám' },
      { id: '354:2', name: '3.12 · Kho Giao diện Nền tảng (Global Templates)' },
      { id: '126:612', name: '3.13 · Thanh toán & Doanh thu tổng Nền tảng' },
      { id: '350:2', name: '3.14 · Chi tiết Thanh toán Phòng khám & Hoàn tiền' },
      { id: '126:458', name: '3.15 · Giám sát Hệ thống & Hỗ trợ' },
      { id: '126:300', name: '3.16 · Nhật ký Kiểm toán (Audit Log)' },
      { id: '126:710', name: '3.17 · Cài đặt Nền tảng SaaS' },
      { id: '88:127', name: '3.18 · Bảng lệnh nhanh (Command Palette ⌘K)' },
      { id: '88:112', name: '3.19 · Trạng thái Danh sách trống' },
      { id: '88:119', name: '3.20 · Cảnh báo Trùng Slug / Tên miền' },
      { id: '88:180', name: '3.21 · Ghi chú Vận hành Nền tảng' },
      { id: '357:2', name: '3.22 · Trạng thái Nguồn dữ liệu Vận hành' },
    ],
  },
  {
    key: 'section4',
    name: '4. Design System & Tài liệu (Medical Teal)',
    badge: 'DESIGN SYSTEM & TÀI LIỆU THAM KHẢO',
    subtitle: 'Medical Teal #0F766E / #0D9488 · 11 bảng · Token thiết kế, Thư viện Component, Quy chuẩn A11y & Tài liệu lưu trữ',
    bgHex: '#F8FAFC',
    accentHex: '#0F766E',
    accentDarkHex: '#334155',
    cols: 6,
    placement: 'bottom',
    frames: [
      { id: '66:2', name: '4.01 · Bảng Token Thiết kế (Medical Teal)' },
      { id: '127:2', name: '4.02 · Thư viện Component (38 Components)' },
      { id: '127:410', name: '4.03 · Hệ lưới Bố cục & Responsive' },
      { id: '127:518', name: '4.04 · Tiêu chuẩn Khả năng truy cập (WCAG 2.2)' },
      { id: '128:2', name: '4.05 · Quy chuẩn Chuyển động (Motion Timeline)' },
      { id: '128:84', name: '4.06 · Ngân sách Hiệu năng (Performance Budget)' },
      { id: '128:178', name: '4.07 · Bản đồ Điều hướng & Route 3 Phân hệ' },
      { id: '104:2', name: '4.08 · Tài liệu Mục lục Tổng quan (Lưu trữ tham khảo)' },
      { id: '89:2', name: '4.09 · Ghi chú Bàn giao Kỹ thuật' },
      { id: '129:2', name: '4.10 · Lộ trình Triển khai (Tài liệu lịch sử)' },
      { id: '129:197', name: '4.11 · Câu hỏi Mở & Quản trị Rủi ro' },
    ],
  },
];

const REPRESENTATIVE_IDS = new Set(['68:2', '81:2', '244:2', '348:2', '119:2', '83:2', '350:166', '66:2']);

function hexToRgb(hex) {
  const clean = hex.replace('#', '');
  return {
    r: parseInt(clean.slice(0, 2), 16) / 255,
    g: parseInt(clean.slice(2, 4), 16) / 255,
    b: parseInt(clean.slice(4, 6), 16) / 255,
  };
}

function colorDist(a, b) {
  return Math.sqrt((a.r - b.r) ** 2 + (a.g - b.g) ** 2 + (a.b - b.b) ** 2);
}

const LEGACY_PRIMARY_BLUES = ['#1E5BD6', '#2563EB', '#1D4ED8', '#3B82F6', '#0284C7'].map(hexToRgb);
const LEGACY_TINT_BLUES = ['#EFF6FF', '#DBEAFE', '#E0F2FE'].map(hexToRgb);
const TEAL_PRIMARY = hexToRgb('#0D9488');
const TEAL_DARK = hexToRgb('#0F766E');
const MINT_TINT = hexToRgb('#F0FDFA');

function mapBlueToTeal(rgb) {
  for (let i = 0; i < LEGACY_PRIMARY_BLUES.length; i++) {
    if (colorDist(rgb, LEGACY_PRIMARY_BLUES[i]) < 0.085) {
      return i <= 2 ? TEAL_DARK : TEAL_PRIMARY;
    }
  }
  for (const tint of LEGACY_TINT_BLUES) {
    if (colorDist(rgb, tint) < 0.05) {
      return MINT_TINT;
    }
  }
  return null;
}

function upgradePaintsToMedicalTeal(paints) {
  if (!Array.isArray(paints) || paints.length === 0) return { changed: false, paints };
  let changed = false;
  const next = paints.map((p) => {
    if (p && p.type === 'SOLID' && p.color) {
      const mapped = mapBlueToTeal(p.color);
      if (mapped) {
        changed = true;
        return Object.assign({}, p, { color: mapped });
      }
    }
    return p;
  });
  return { changed, paints: next };
}

const TEXT_REPLACEMENTS_BY_FRAME = {
  '68:2': [
    ['Book Appointment', 'Đặt lịch khám ngay'],
    ['Book Now', 'Đặt lịch khám ngay'],
    ['Patient Portal', 'Sổ khám bệnh'],
    ['Our Services', 'Dịch vụ nổi bật'],
    ['Our Doctors', 'Đội ngũ Bác sĩ'],
    ['#1E5BD6', '#0F766E'],
  ],
  '81:2': [
    ['Book Appointment', 'Đặt lịch khám nhanh 3 bước'],
    ['Select Service', '1. Chọn dịch vụ khám'],
    ['Select Doctor', '2. Chọn bác sĩ & khung giờ'],
    ['Patient Details', '3. Xác nhận thông tin'],
    ['Confirm Booking', 'Xác nhận đặt lịch ngay'],
  ],
  '244:2': [
    ['Patient Portal', 'Sổ khám bệnh điện tử'],
    ['Cổng bệnh nhân', 'Sổ khám bệnh điện tử'],
    ['Sign In', 'Đăng nhập Sổ khám bệnh'],
    ['Clinic Admin', 'Dành cho nhân sự phòng khám'],
  ],
  '348:2': [
    ['Patient Portal', 'Sổ khám bệnh điện tử'],
    ['Cổng bệnh nhân', 'Sổ khám bệnh điện tử'],
    ['Lab Results', 'Kết quả xét nghiệm & Đơn thuốc'],
    ['Appointments', 'Lịch sử lịch hẹn'],
    ['Messages', 'Tin nhắn với Bác sĩ'],
  ],
  '119:2': [
    ['Services & Pricing Editor', 'Quản lý Dịch vụ & Bảng giá'],
    ['Services & Pricing', 'Quản lý Dịch vụ & Bảng giá'],
    ['Live preview public site', 'Xem trước trên Website'],
    ['Online booking', 'Cho phép đặt lịch trực tuyến'],
    ['Dich vu', 'Dịch vụ'],
    ['Ten dich vu', 'Tên dịch vụ'],
    ['Thoi luong (phut)', 'Thời lượng (phút)'],
    ['Gia (VND)', 'Giá khám (VNĐ)'],
    ['Luu phan cong', 'Lưu phân công'],
    ['Bac si duoc phep kham', 'Bác sĩ phụ trách'],
  ],
  '83:2': [
    ['Website Builder', 'Thiết kế Website · ← Quay lại Quản trị'],
    ['Back to Dashboard', '← Quay lại Quản trị Phòng khám'],
    ['Publish', 'Xuất bản Website'],
    ['Preview', '↗ Xem Website thực tế'],
  ],
  '350:166': [
    ['93 Frames', '95 Màn hình · 3 Phân hệ'],
    ['76 Frames', '95 Màn hình · 3 Phân hệ'],
    ['Platform Panorama', 'Toàn cảnh Dự án & Vận hành Nền tảng'],
    ['Owner Admin', 'Quản trị viên Nền tảng'],
  ],
  '66:2': [
    ['#1E5BD6', '#0F766E'],
    ['Clinical Blue', 'Medical Teal'],
    ['Inter', 'Be Vietnam Pro'],
  ],
};

async function loadFontSafe(preferred) {
  const candidates = [
    ...preferred,
    { family: 'Be Vietnam Pro', style: 'Bold' },
    { family: 'Be Vietnam Pro', style: 'SemiBold' },
    { family: 'Be Vietnam Pro', style: 'Regular' },
    { family: 'Inter', style: 'Bold' },
    { family: 'Inter', style: 'Semi Bold' },
    { family: 'Inter', style: 'Medium' },
    { family: 'Inter', style: 'Regular' },
    { family: 'Roboto', style: 'Bold' },
    { family: 'Roboto', style: 'Regular' },
  ];
  for (const font of candidates) {
    try {
      await figma.loadFontAsync(font);
      return font;
    } catch (_) {}
  }
  return null;
}

async function syncRepresentativeFrame(rootFrame, warnings) {
  let colorUpdates = 0;
  let textUpdates = 0;
  const rules = TEXT_REPLACEMENTS_BY_FRAME[rootFrame.id] || [];

  const stack = [rootFrame];
  while (stack.length > 0) {
    const node = stack.pop();
    if ('fills' in node && node.fills !== figma.mixed) {
      const res = upgradePaintsToMedicalTeal(node.fills);
      if (res.changed) {
        try {
          node.fills = res.paints;
          colorUpdates++;
        } catch (e) {
          warnings.push(`fill:${node.id}:${String(e)}`);
        }
      }
    }
    if ('strokes' in node && node.strokes !== figma.mixed) {
      const res = upgradePaintsToMedicalTeal(node.strokes);
      if (res.changed) {
        try {
          node.strokes = res.paints;
          colorUpdates++;
        } catch (e) {
          warnings.push(`stroke:${node.id}:${String(e)}`);
        }
      }
    }
    if (node.type === 'TEXT' && rules.length > 0 && typeof node.characters === 'string' && node.characters.length > 0) {
      let nextText = node.characters;
      for (const [from, to] of rules) {
        if (nextText.includes(from)) {
          nextText = nextText.split(from).join(to);
        }
      }
      if (nextText !== node.characters) {
        try {
          const fonts = node.getRangeAllFontNames(0, node.characters.length);
          for (const f of fonts) {
            await figma.loadFontAsync(f);
          }
          node.characters = nextText;
          textUpdates++;
        } catch (e) {
          warnings.push(`text:${node.id}:${String(e)}`);
        }
      }
    }
    if ('children' in node && Array.isArray(node.children)) {
      for (const child of node.children) {
        stack.push(child);
      }
    }
  }
  return { colorUpdates, textUpdates };
}

async function createSectionHeaderBanner(group, width, boldFont, regularFont) {
  const banner = figma.createFrame();
  banner.name = `[GroupHeader] ${group.key}`;
  banner.resize(Math.max(width, 1600), 160);
  banner.layoutMode = 'HORIZONTAL';
  banner.primaryAxisSizingMode = 'FIXED';
  banner.counterAxisSizingMode = 'AUTO';
  banner.itemSpacing = 24;
  banner.paddingTop = 28;
  banner.paddingBottom = 28;
  banner.paddingLeft = 36;
  banner.paddingRight = 36;
  banner.counterAxisAlignItems = 'CENTER';
  banner.cornerRadius = 20;
  banner.fills = [{ type: 'SOLID', color: hexToRgb('#FFFFFF') }];
  banner.strokes = [{ type: 'SOLID', color: hexToRgb('#E2E8F0') }];
  banner.strokeWeight = 2;

  // Medical Teal vertical accent pill
  const accentBar = figma.createRectangle();
  accentBar.name = 'AccentBar';
  accentBar.resize(10, 76);
  accentBar.cornerRadius = 999;
  accentBar.fills = [{ type: 'SOLID', color: hexToRgb(group.accentHex) }];
  banner.appendChild(accentBar);

  // Wrapper auto-layout không nền: BẮT BUỘC đặt fills = []
  const textCol = figma.createFrame();
  textCol.name = 'HeaderTextStack';
  textCol.fills = [];
  textCol.layoutMode = 'VERTICAL';
  textCol.primaryAxisSizingMode = 'AUTO';
  textCol.counterAxisSizingMode = 'AUTO';
  textCol.itemSpacing = 8;

  const badgeText = figma.createText();
  if (boldFont) badgeText.fontName = boldFont;
  badgeText.fontSize = 18;
  badgeText.characters = group.badge;
  badgeText.fills = [{ type: 'SOLID', color: hexToRgb(group.accentHex) }];
  textCol.appendChild(badgeText);

  const titleText = figma.createText();
  if (boldFont) titleText.fontName = boldFont;
  titleText.fontSize = 36;
  titleText.characters = group.name;
  titleText.fills = [{ type: 'SOLID', color: hexToRgb('#0F172A') }];
  textCol.appendChild(titleText);

  const subText = figma.createText();
  if (regularFont) subText.fontName = regularFont;
  subText.fontSize = 20;
  subText.characters = group.subtitle;
  subText.fills = [{ type: 'SOLID', color: hexToRgb('#475569') }];
  textCol.appendChild(subText);

  banner.appendChild(textCol);
  return banner;
}

async function createBuilderBackNavBadge(builderFrame, boldFont) {
  const existing = builderFrame.children.find((c) => c.name === '[NavProof] Quay lại Quản trị');
  if (existing) existing.remove();

  const badge = figma.createFrame();
  badge.name = '[NavProof] Quay lại Quản trị';
  badge.layoutMode = 'HORIZONTAL';
  badge.primaryAxisSizingMode = 'AUTO';
  badge.counterAxisSizingMode = 'AUTO';
  badge.itemSpacing = 12;
  badge.paddingTop = 10;
  badge.paddingBottom = 10;
  badge.paddingLeft = 18;
  badge.paddingRight = 18;
  badge.cornerRadius = 999;
  badge.fills = [{ type: 'SOLID', color: hexToRgb('#0F766E') }];

  const label = figma.createText();
  if (boldFont) label.fontName = boldFont;
  label.fontSize = 14;
  label.characters = '← Quay lại Quản trị Phòng khám  ·  ☰ Menu Quản trị  ·  ↗ Xem Website';
  label.fills = [{ type: 'SOLID', color: hexToRgb('#FFFFFF') }];
  badge.appendChild(label);

  builderFrame.appendChild(badge);
  if (builderFrame.layoutMode && builderFrame.layoutMode !== 'NONE') {
    badge.layoutPositioning = 'ABSOLUTE';
  }
  badge.x = 24;
  badge.y = 14;
}

// ===== MAIN EXECUTION =====
const errors = [];
const warnings = [];
const sectionIds = {};
const counts = {};
const syncStats = {};

const page = figma.root.children.find((p) => p.id === TARGET_PAGE_ID);
if (!page) {
  return { error: `Page ${TARGET_PAGE_ID} not found`, sectionIds, counts, errors };
}
if (typeof page.loadAsync === 'function') {
  await page.loadAsync();
}
await figma.setCurrentPageAsync(page);
page.name = TARGET_PAGE_NAME;

// Load fonts once
const boldFont = await loadFontSafe([
  { family: 'Be Vietnam Pro', style: 'Bold' },
  { family: 'Inter', style: 'Bold' },
]);
const regularFont = await loadFontSafe([
  { family: 'Be Vietnam Pro', style: 'Regular' },
  { family: 'Inter', style: 'Regular' },
]);

// Idempotency: rescue children from any previously created sections matching our group names
const managedSectionNames = new Set(GROUPS.map((g) => g.name));
for (const child of [...page.children]) {
  if (child.type === 'SECTION' && managedSectionNames.has(child.name)) {
    for (const inner of [...child.children]) {
      if (inner.name.startsWith('[GroupHeader]')) {
        inner.remove();
      } else {
        page.appendChild(inner);
      }
    }
    child.remove();
  } else if (child.name.startsWith('[GroupHeader]')) {
    child.remove();
  }
}

// Resolve all 95 nodes up front via getNodeByIdAsync
const resolvedByGroup = new Map();
const assignedIds = new Set();

for (const group of GROUPS) {
  const list = [];
  for (const item of group.frames) {
    const node = await figma.getNodeByIdAsync(item.id);
    if (!node) {
      errors.push(`Missing node ${item.id} (${item.name})`);
      continue;
    }
    node.name = item.name;
    assignedIds.add(node.id);

    if (REPRESENTATIVE_IDS.has(node.id)) {
      syncStats[node.id] = await syncRepresentativeFrame(node, warnings);
      if (node.id === '83:2' && boldFont) {
        try {
          await createBuilderBackNavBadge(node, boldFont);
        } catch (e) {
          warnings.push(`builderBadge:${String(e)}`);
        }
      }
    }
    list.push(node);
  }
  resolvedByGroup.set(group.key, list);
}

// Layout geometry constants
const PAD_X = 200;
const HEADER_Y = 72;
const GRID_START_Y = 340;
const PAD_BOTTOM = 200;
const GAP_X = 160;
const GAP_Y = 180;
const SECTION_GAP_X = 640;
const SECTION_GAP_Y = 640;

const createdSections = {};

for (const group of GROUPS) {
  const nodes = resolvedByGroup.get(group.key) || [];
  const section = figma.createSection();
  section.name = group.name;
  section.fills = [{ type: 'SOLID', color: hexToRgb(group.bgHex) }];
  page.appendChild(section);

  let cursorY = GRID_START_Y;
  let maxContentRight = 2400;

  for (let i = 0; i < nodes.length; i += group.cols) {
    const rowNodes = nodes.slice(i, i + group.cols);
    let cursorX = PAD_X;
    let rowMaxH = 0;

    for (const n of rowNodes) {
      section.appendChild(n);
      n.x = cursorX;
      n.y = cursorY;
      cursorX += n.width + GAP_X;
      if (n.height > rowMaxH) rowMaxH = n.height;
    }

    const rowRight = cursorX - GAP_X + PAD_X;
    if (rowRight > maxContentRight) maxContentRight = rowRight;
    cursorY += rowMaxH + GAP_Y;
  }

  const secWidth = maxContentRight;
  const secHeight = Math.max(cursorY - GAP_Y + PAD_BOTTOM, 1200);
  section.resizeWithoutConstraints(secWidth, secHeight);

  if (boldFont && regularFont) {
    try {
      const header = await createSectionHeaderBanner(group, secWidth - PAD_X * 2, boldFont, regularFont);
      section.appendChild(header);
      header.x = PAD_X;
      header.y = HEADER_Y;
    } catch (e) {
      warnings.push(`header:${group.key}:${String(e)}`);
    }
  }

  createdSections[group.key] = section;
  sectionIds[group.key] = { id: section.id, name: section.name, width: Math.round(secWidth), height: Math.round(secHeight) };
  counts[group.key] = nodes.length;
}

// Position Sections cleanly: 1, 2, 3 side-by-side at top; Section 4 cleanly underneath
const s1 = createdSections.section1;
const s2 = createdSections.section2;
const s3 = createdSections.section3;
const s4 = createdSections.section4;

s1.x = 0;
s1.y = 0;

s2.x = Math.round(s1.x + s1.width + SECTION_GAP_X);
s2.y = 0;

s3.x = Math.round(s2.x + s2.width + SECTION_GAP_X);
s3.y = 0;

const topRowMaxHeight = Math.max(s1.height, s2.height, s3.height);
s4.x = 0;
s4.y = Math.round(topRowMaxHeight + SECTION_GAP_Y);

// Report any leftover unassigned top-level nodes on page 65:2 (never deleted)
const managedSectionIds = new Set([s1.id, s2.id, s3.id, s4.id]);
const unassigned = page.children
  .filter((c) => !managedSectionIds.has(c.id))
  .map((c) => ({ id: c.id, name: c.name, type: c.type }));

figma.viewport.scrollAndZoomIntoView([s1, s2, s3, s4]);

return {
  pageId: page.id,
  pageName: page.name,
  sectionIds,
  counts,
  totalAssigned: counts.section1 + counts.section2 + counts.section3 + counts.section4,
  syncStats,
  unassigned,
  warningsCount: warnings.length,
  warnings: warnings.slice(0, 20),
  errors,
};
