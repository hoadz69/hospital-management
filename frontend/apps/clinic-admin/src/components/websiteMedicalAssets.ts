/**
 * Bộ tài sản vector SVG y tế nội tuyến cho Thương hiệu & Biểu ngữ phòng khám.
 * Đảm bảo giao diện luôn hiển thị sắc nét, không vỡ ảnh hoặc trống khung ngay cả khi
 * đường dẫn tĩnh trên máy chủ chưa được tải lên.
 */

export type MedicalLogoPresetId = "heart" | "cross" | "stethoscope" | "shield";

export type MedicalLogoPreset = {
  id: MedicalLogoPresetId;
  label: string;
  caption: string;
};

export type MedicalBannerPreset = {
  id: string;
  label: string;
  subtitle: string;
  badge: string;
  dataUri: string;
};

export const MEDICAL_LOGO_PRESETS: readonly MedicalLogoPreset[] = [
  { id: "heart", label: "Trái tim Y khoa", caption: "Đa khoa & Gia đình" },
  { id: "cross", label: "Chữ thập Nhãn khoa", caption: "Chuẩn bệnh viện" },
  { id: "stethoscope", label: "Ống nghe Đa khoa", caption: "Tận tâm chẩn đoán" },
  { id: "shield", label: "Lá chắn Sức khỏe", caption: "Bảo vệ toàn diện" }
] as const;

function toSvgDataUri(svg: string): string {
  return `data:image/svg+xml;charset=UTF-8,${encodeURIComponent(svg.trim())}`;
}

function normalizeHex(color: string | undefined, fallback = "#0D9488"): string {
  const trimmed = color?.trim() ?? "";
  return /^#[0-9a-fA-F]{3,8}$/.test(trimmed) ? trimmed : fallback;
}

function escapeXml(text: string): string {
  return text
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&apos;");
}

function renderCrestSymbol(presetId: MedicalLogoPresetId, strokeColor: string): string {
  switch (presetId) {
    case "heart":
      return `
        <path d="M24 34.5C24 34.5 13 27.6 13 19.6C13 15.8 15.9 13 19.4 13C21.6 13 23.2 14.1 24 15.6C24.8 14.1 26.4 13 28.6 13C32.1 13 35 15.8 35 19.6C35 27.6 24 34.5 24 34.5Z" fill="${strokeColor}" fill-opacity="0.16" stroke="${strokeColor}" stroke-width="2.3" stroke-linejoin="round"/>
        <path d="M16.5 23.2H20.2L22.2 19.2L25.4 26.2L27.4 22.4H31.5" stroke="${strokeColor}" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" fill="none"/>
      `;
    case "cross":
      return `
        <rect x="20" y="12" width="8" height="24" rx="3" fill="${strokeColor}"/>
        <rect x="12" y="20" width="24" height="8" rx="3" fill="${strokeColor}"/>
        <circle cx="24" cy="24" r="3" fill="#FFFFFF" fill-opacity="0.9"/>
      `;
    case "stethoscope":
      return `
        <path d="M16 13V21C16 25.4 19.6 29 24 29C28.4 29 32 25.4 32 21V13" stroke="${strokeColor}" stroke-width="2.4" stroke-linecap="round" fill="none"/>
        <path d="M14 13H18M30 13H34" stroke="${strokeColor}" stroke-width="2.4" stroke-linecap="round"/>
        <path d="M24 29V33C24 35.2 25.8 37 28 37C30.2 37 32 35.2 32 33V31" stroke="${strokeColor}" stroke-width="2.3" stroke-linecap="round" fill="none"/>
        <circle cx="32" cy="29.5" r="2.8" fill="${strokeColor}"/>
      `;
    case "shield":
      return `
        <path d="M24 11L35 15.2V23.4C35 29.8 30.3 34.9 24 37C17.7 34.9 13 29.8 13 23.4V15.2L24 11Z" fill="${strokeColor}" fill-opacity="0.16" stroke="${strokeColor}" stroke-width="2.3" stroke-linejoin="round"/>
        <path d="M24 18V28M19 23H29" stroke="${strokeColor}" stroke-width="2.5" stroke-linecap="round"/>
      `;
  }
}

/**
 * Tạo logo ngang dạng SVG data-URI cho nền sáng hoặc nền tối.
 */
export function buildMedicalLogoCrestDataUri(
  presetId: MedicalLogoPresetId,
  primaryColor = "#0D9488",
  variant: "light" | "dark" = "light",
  clinicName = "Phòng Khám Mắt Ánh Sáng"
): string {
  const color = normalizeHex(primaryColor);
  const textColor = variant === "dark" ? "#F8FAFC" : "#0F172A";
  const subColor = variant === "dark" ? "#94A3B8" : "#475569";
  const badgeBg = variant === "dark" ? "rgba(255,255,255,0.12)" : "#F0FDFA";
  const badgeStroke = variant === "dark" ? "rgba(45,212,191,0.45)" : "#99F6E4";
  const symbolColor = variant === "dark" ? "#5EEAD4" : color;
  const safeName = escapeXml(clinicName.slice(0, 32));

  const svg = `
<svg xmlns="http://www.w3.org/2000/svg" width="320" height="72" viewBox="0 0 320 72" fill="none">
  <rect x="8" y="12" width="48" height="48" rx="14" fill="${badgeBg}" stroke="${badgeStroke}" stroke-width="1.5"/>
  <g transform="translate(8, 12)">
    ${renderCrestSymbol(presetId, symbolColor)}
  </g>
  <text x="68" y="34" fill="${textColor}" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="14.5" font-weight="700">${safeName}</text>
  <text x="68" y="52" fill="${subColor}" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="10.5" font-weight="500">Y khoa chuẩn mực · Tận tâm</text>
</svg>`;
  return toSvgDataUri(svg);
}

/**
 * Tạo biểu tượng trình duyệt (Favicon) SVG vuông 64x64 theo màu thương hiệu.
 */
export function buildMedicalFaviconDataUri(
  presetId: MedicalLogoPresetId,
  primaryColor = "#0D9488"
): string {
  const color = normalizeHex(primaryColor);
  const svg = `
<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64" fill="none">
  <rect width="64" height="64" rx="16" fill="${color}"/>
  <rect x="3" y="3" width="58" height="58" rx="13.5" stroke="#FFFFFF" stroke-opacity="0.22" stroke-width="1.5"/>
  <g transform="translate(8, 8)">
    ${renderCrestSymbol(presetId, "#FFFFFF")}
  </g>
</svg>`;
  return toSvgDataUri(svg);
}

/**
 * Tạo ảnh chia sẻ mạng xã hội 1200x630 chuẩn y khoa làm mặc định hoặc fallback.
 */
export function buildMedicalOgImageDataUri(
  clinicName = "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
  primaryColor = "#0D9488"
): string {
  const color = normalizeHex(primaryColor);
  const safeName = escapeXml(clinicName.slice(0, 34));
  const svg = `
<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="630" viewBox="0 0 1200 630" fill="none">
  <defs>
    <linearGradient id="ogBg" x1="0" y1="0" x2="1200" y2="630" gradientUnits="userSpaceOnUse">
      <stop offset="0%" stop-color="#0F172A"/>
      <stop offset="55%" stop-color="${color}"/>
      <stop offset="100%" stop-color="#134E4A"/>
    </linearGradient>
  </defs>
  <rect width="1200" height="630" fill="url(#ogBg)"/>
  <circle cx="1040" cy="110" r="220" fill="#FFFFFF" fill-opacity="0.06"/>
  <circle cx="960" cy="540" r="260" fill="#5EEAD4" fill-opacity="0.1"/>
  <rect x="76" y="76" width="84" height="84" rx="22" fill="#FFFFFF" fill-opacity="0.14" stroke="#5EEAD4" stroke-opacity="0.45" stroke-width="2"/>
  <g transform="translate(94, 94) scale(1.0)">
    ${renderCrestSymbol("heart", "#FFFFFF")}
  </g>
  <rect x="76" y="198" width="290" height="38" rx="19" fill="#FFFFFF" fill-opacity="0.16"/>
  <text x="102" y="223" fill="#CCFBF1" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="18" font-weight="600">Đặt lịch khám nhanh 60 giây</text>
  <text x="76" y="304" fill="#FFFFFF" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="44" font-weight="700">${safeName}</text>
  <text x="76" y="362" fill="#E2E8F0" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="23" font-weight="400">Đội ngũ bác sĩ chuyên khoa tận tâm</text>
  <text x="76" y="396" fill="#CCFBF1" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="21" font-weight="500">Minh bạch bảng giá · Hồ sơ điện tử</text>
  <rect x="76" y="446" width="268" height="62" rx="31" fill="#FFFFFF"/>
  <text x="122" y="485" fill="#0F766E" font-family="'Be Vietnam Pro', system-ui, sans-serif" font-size="21" font-weight="700">Đặt lịch khám ngay</text>
  <rect x="790" y="176" width="330" height="310" rx="28" fill="#FFFFFF" fill-opacity="0.1" stroke="#FFFFFF" stroke-opacity="0.2" stroke-width="1.5"/>
  <rect x="826" y="218" width="120" height="16" rx="8" fill="#5EEAD4" fill-opacity="0.7"/>
  <rect x="826" y="252" width="256" height="14" rx="7" fill="#FFFFFF" fill-opacity="0.35"/>
  <rect x="826" y="280" width="204" height="14" rx="7" fill="#FFFFFF" fill-opacity="0.22"/>
  <rect x="826" y="330" width="256" height="58" rx="14" fill="#FFFFFF" fill-opacity="0.14"/>
  <circle cx="860" cy="359" r="14" fill="#5EEAD4"/>
  <rect x="888" y="347" width="126" height="11" rx="5.5" fill="#FFFFFF" fill-opacity="0.8"/>
  <rect x="888" y="366" width="84" height="9" rx="4.5" fill="#CCFBF1" fill-opacity="0.65"/>
  <rect x="826" y="404" width="256" height="48" rx="12" fill="#FFFFFF" fill-opacity="0.12"/>
</svg>`;
  return toSvgDataUri(svg);
}

const familyCareBannerSvg = `
<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="520" viewBox="0 0 1200 520" fill="none">
  <defs>
    <linearGradient id="b1" x1="0" y1="0" x2="1200" y2="520" gradientUnits="userSpaceOnUse">
      <stop offset="0%" stop-color="#0F172A"/>
      <stop offset="50%" stop-color="#0F766E"/>
      <stop offset="100%" stop-color="#0D9488"/>
    </linearGradient>
  </defs>
  <rect width="1200" height="520" fill="url(#b1)"/>
  <circle cx="980" cy="90" r="240" fill="#5EEAD4" fill-opacity="0.12"/>
  <circle cx="1060" cy="460" r="210" fill="#FFFFFF" fill-opacity="0.06"/>
  <path d="M0 430C240 370 460 470 760 410C960 370 1090 340 1200 370V520H0V430Z" fill="#0F172A" fill-opacity="0.22"/>
  <!-- Kiến trúc phòng khám hiện đại -->
  <g transform="translate(740, 86)">
    <rect x="20" y="76" width="340" height="270" rx="22" fill="#FFFFFF" fill-opacity="0.12" stroke="#99F6E4" stroke-opacity="0.38" stroke-width="2"/>
    <rect x="138" y="28" width="104" height="58" rx="14" fill="#FFFFFF" fill-opacity="0.18" stroke="#5EEAD4" stroke-opacity="0.6" stroke-width="2"/>
    <rect x="184" y="40" width="12" height="34" rx="4" fill="#5EEAD4"/>
    <rect x="173" y="51" width="34" height="12" rx="4" fill="#5EEAD4"/>
    <rect x="56" y="118" width="76" height="54" rx="10" fill="#CCFBF1" fill-opacity="0.22"/>
    <rect x="152" y="118" width="76" height="54" rx="10" fill="#CCFBF1" fill-opacity="0.22"/>
    <rect x="248" y="118" width="76" height="54" rx="10" fill="#CCFBF1" fill-opacity="0.22"/>
    <rect x="56" y="194" width="76" height="54" rx="10" fill="#CCFBF1" fill-opacity="0.18"/>
    <rect x="248" y="194" width="76" height="54" rx="10" fill="#CCFBF1" fill-opacity="0.18"/>
    <rect x="152" y="210" width="76" height="136" rx="12" fill="#5EEAD4" fill-opacity="0.26" stroke="#99F6E4" stroke-opacity="0.5" stroke-width="1.5"/>
    <!-- Gia đình nhỏ bên cạnh -->
    <circle cx="48" cy="296" r="18" fill="#CCFBF1" fill-opacity="0.9"/>
    <rect x="30" y="318" width="36" height="38" rx="14" fill="#5EEAD4" fill-opacity="0.85"/>
    <circle cx="94" cy="306" r="14" fill="#FFFFFF" fill-opacity="0.88"/>
    <rect x="78" y="324" width="32" height="32" rx="12" fill="#99F6E4" fill-opacity="0.8"/>
  </g>
</svg>`;

const cardiologyBannerSvg = `
<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="520" viewBox="0 0 1200 520" fill="none">
  <defs>
    <linearGradient id="b2" x1="0" y1="0" x2="1200" y2="520" gradientUnits="userSpaceOnUse">
      <stop offset="0%" stop-color="#0F172A"/>
      <stop offset="48%" stop-color="#115E59"/>
      <stop offset="100%" stop-color="#0284C7"/>
    </linearGradient>
  </defs>
  <rect width="1200" height="520" fill="url(#b2)"/>
  <circle cx="940" cy="250" r="220" fill="#38BDF8" fill-opacity="0.12"/>
  <circle cx="940" cy="250" r="145" stroke="#5EEAD4" stroke-opacity="0.28" stroke-width="2" stroke-dasharray="8 8"/>
  <!-- Đường ECG sống động -->
  <path d="M580 280H720L755 215L795 348L845 142L895 330L935 250H1160" stroke="#5EEAD4" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/>
  <path d="M580 280H720L755 215L795 348L845 142L895 330L935 250H1160" stroke="#FFFFFF" stroke-opacity="0.45" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
  <!-- Biểu tượng trái tim y khoa nổi bật -->
  <g transform="translate(888, 134)">
    <path d="M52 94C52 94 6 66 6 34C6 18.5 18 7 32.5 7C41.5 7 48.2 11.4 52 17.5C55.8 11.4 62.5 7 71.5 7C86 7 98 18.5 98 34C98 66 52 94 52 94Z" fill="#FFFFFF" fill-opacity="0.16" stroke="#99F6E4" stroke-width="3"/>
  </g>
  <!-- Thẻ chỉ số tim mạch -->
  <rect x="772" y="370" width="320" height="82" rx="18" fill="#FFFFFF" fill-opacity="0.12" stroke="#FFFFFF" stroke-opacity="0.24" stroke-width="1.5"/>
  <circle cx="814" cy="411" r="18" fill="#14B8A6"/>
  <rect x="848" y="396" width="128" height="12" rx="6" fill="#FFFFFF" fill-opacity="0.85"/>
  <rect x="848" y="418" width="196" height="10" rx="5" fill="#CCFBF1" fill-opacity="0.6"/>
</svg>`;

const healthRecordBannerSvg = `
<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="520" viewBox="0 0 1200 520" fill="none">
  <defs>
    <linearGradient id="b3" x1="0" y1="0" x2="1200" y2="520" gradientUnits="userSpaceOnUse">
      <stop offset="0%" stop-color="#0F172A"/>
      <stop offset="52%" stop-color="#0F766E"/>
      <stop offset="100%" stop-color="#14B8A6"/>
    </linearGradient>
  </defs>
  <rect width="1200" height="520" fill="url(#b3)"/>
  <circle cx="1010" cy="120" r="230" fill="#FFFFFF" fill-opacity="0.08"/>
  <!-- Sổ khám bệnh điện tử & máy tính bảng y khoa -->
  <g transform="translate(752, 74)">
    <rect x="0" y="0" width="340" height="372" rx="26" fill="#FFFFFF" fill-opacity="0.14" stroke="#99F6E4" stroke-opacity="0.45" stroke-width="2"/>
    <rect x="28" y="32" width="144" height="18" rx="9" fill="#5EEAD4" fill-opacity="0.8"/>
    <rect x="28" y="64" width="248" height="12" rx="6" fill="#FFFFFF" fill-opacity="0.35"/>
    <rect x="28" y="102" width="284" height="72" rx="16" fill="#FFFFFF" fill-opacity="0.15"/>
    <circle cx="64" cy="138" r="18" fill="#5EEAD4"/>
    <path d="M56 138L62 144L73 132" stroke="#0F172A" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>
    <rect x="98" y="124" width="140" height="12" rx="6" fill="#FFFFFF" fill-opacity="0.88"/>
    <rect x="98" y="146" width="184" height="10" rx="5" fill="#CCFBF1" fill-opacity="0.65"/>
    <rect x="28" y="194" width="284" height="72" rx="16" fill="#FFFFFF" fill-opacity="0.12"/>
    <rect x="52" y="218" width="110" height="12" rx="6" fill="#99F6E4" fill-opacity="0.8"/>
    <rect x="52" y="240" width="218" height="10" rx="5" fill="#FFFFFF" fill-opacity="0.4"/>
    <rect x="28" y="286" width="132" height="54" rx="14" fill="#14B8A6" fill-opacity="0.4"/>
    <rect x="176" y="286" width="136" height="54" rx="14" fill="#FFFFFF" fill-opacity="0.14"/>
  </g>
</svg>`;

const pediatricsBannerSvg = `
<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="520" viewBox="0 0 1200 520" fill="none">
  <defs>
    <linearGradient id="b4" x1="0" y1="0" x2="1200" y2="520" gradientUnits="userSpaceOnUse">
      <stop offset="0%" stop-color="#134E4A"/>
      <stop offset="50%" stop-color="#0D9488"/>
      <stop offset="100%" stop-color="#0369A1"/>
    </linearGradient>
  </defs>
  <rect width="1200" height="520" fill="url(#b4)"/>
  <circle cx="940" cy="240" r="200" fill="#CCFBF1" fill-opacity="0.11"/>
  <circle cx="1090" cy="110" r="90" fill="#FDE68A" fill-opacity="0.18"/>
  <!-- Minh họa Nhi khoa dịu nhẹ -->
  <g transform="translate(768, 92)">
    <rect x="16" y="24" width="320" height="294" rx="28" fill="#FFFFFF" fill-opacity="0.13" stroke="#99F6E4" stroke-opacity="0.42" stroke-width="2"/>
    <circle cx="176" cy="128" r="56" fill="#CCFBF1" fill-opacity="0.24" stroke="#5EEAD4" stroke-width="2.5"/>
    <circle cx="158" cy="120" r="6" fill="#FFFFFF"/>
    <circle cx="194" cy="120" r="6" fill="#FFFFFF"/>
    <path d="M158 144C164 154 188 154 194 144" stroke="#FFFFFF" stroke-width="3.5" stroke-linecap="round"/>
    <path d="M176 58C184 42 204 42 208 58" stroke="#FDE68A" stroke-width="4" stroke-linecap="round"/>
    <rect x="64" y="216" width="224" height="16" rx="8" fill="#FFFFFF" fill-opacity="0.72"/>
    <rect x="96" y="246" width="160" height="12" rx="6" fill="#CCFBF1" fill-opacity="0.58"/>
    <rect x="116" y="274" width="120" height="26" rx="13" fill="#5EEAD4" fill-opacity="0.4"/>
  </g>
</svg>`;

export const MEDICAL_BANNER_PRESETS: readonly MedicalBannerPreset[] = [
  {
    id: "family-care",
    label: "Chăm sóc Đa khoa Gia đình",
    subtitle: "Khám tổng quát, tầm soát định kỳ và đặt lịch nhanh trong 60 giây.",
    badge: "Đa khoa chuẩn y khoa",
    dataUri: toSvgDataUri(familyCareBannerSvg)
  },
  {
    id: "cardiology",
    label: "Tầm soát Tim mạch Chuyên sâu",
    subtitle: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm, thiết bị chẩn đoán hiện đại.",
    badge: "Chuyên khoa Tim mạch",
    dataUri: toSvgDataUri(cardiologyBannerSvg)
  },
  {
    id: "health-record",
    label: "Sổ khám bệnh Điện tử",
    subtitle: "Tra cứu kết quả xét nghiệm, đơn thuốc và lịch tái khám mọi lúc mọi nơi.",
    badge: "Hồ sơ trực tuyến",
    dataUri: toSvgDataUri(healthRecordBannerSvg)
  },
  {
    id: "pediatrics",
    label: "Chăm sóc Nhi khoa Tận tâm",
    subtitle: "Không gian thân thiện cho bé, bác sĩ nhi khoa theo sát từng giai đoạn phát triển.",
    badge: "Chuyên khoa Nhi",
    dataUri: toSvgDataUri(pediatricsBannerSvg)
  }
] as const;

/**
 * Lấy đường dẫn minh họa SVG y tế mặc định theo chỉ số biểu ngữ.
 */
export function getBannerFallbackDataUri(fallbackIndex = 0): string {
  const safeIndex = Math.abs(Math.floor(fallbackIndex)) % MEDICAL_BANNER_PRESETS.length;
  return MEDICAL_BANNER_PRESETS[safeIndex].dataUri;
}

/**
 * Chuẩn hóa nguồn ảnh biểu ngữ: nếu URL trống hoặc trỏ vào đường dẫn /assets/ chưa có file cục bộ
 * thì tự động dùng ảnh minh họa y tế SVG nội tuyến sắc nét để đảm bảo 0 ảnh vỡ, 0 khung trống.
 */
export function resolveSafeSlideImage(url: string | null | undefined, fallbackIndex = 0): string {
  const trimmed = url?.trim() ?? "";
  if (!trimmed) {
    return getBannerFallbackDataUri(fallbackIndex);
  }

  if (
    trimmed.startsWith("data:image/") ||
    trimmed.startsWith("blob:") ||
    trimmed.startsWith("http://") ||
    trimmed.startsWith("https://")
  ) {
    return trimmed;
  }

  // Các đường dẫn /assets/clinic-slide-... từ dữ liệu mẫu backend chưa tồn tại trên server tĩnh local
  if (trimmed.startsWith("/assets/")) {
    const numberedMatch = trimmed.match(/clinic-slide-(\d+)/i);
    if (numberedMatch) {
      const parsedIndex = Math.max(0, Number.parseInt(numberedMatch[1], 10) - 1);
      return getBannerFallbackDataUri(parsedIndex);
    }
    return getBannerFallbackDataUri(fallbackIndex);
  }

  return trimmed;
}

/**
 * Kiểm tra xem URL logo/favicon/ảnh chia sẻ có thể hiển thị trực tiếp hay cần fallback SVG.
 */
export function isDisplayableImageUrl(url: string | null | undefined): boolean {
  const trimmed = url?.trim() ?? "";
  if (!trimmed || trimmed.startsWith("/assets/")) {
    return false;
  }
  return (
    trimmed.startsWith("data:image/") ||
    trimmed.startsWith("blob:") ||
    trimmed.startsWith("http://") ||
    trimmed.startsWith("https://")
  );
}
