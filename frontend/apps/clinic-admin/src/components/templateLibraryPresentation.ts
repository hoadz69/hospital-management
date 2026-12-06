import type { TemplateLibraryTemplate } from "../services/templateLibraryClient";

export const templateFilterSpecialties = ["Tất cả", "Nha khoa", "Mắt", "Da liễu", "Nhi", "Đa khoa"] as const;
export type TemplateFilterSpecialty = (typeof templateFilterSpecialties)[number];
export type NormalizedTemplateSpecialty = Exclude<TemplateFilterSpecialty, "Tất cả">;

export type TemplatePresentation = {
  id: string;
  displayName: string;
  specialty: NormalizedTemplateSpecialty;
  layoutLabel: string;
  colorThemeLabel: string;
  tagline: string;
  description: string;
  heroTitle: string;
  heroSubtitle: string;
  sampleServices: [string, string, string];
  palette: [string, string, string];
  surfaceTint: string;
  isDarkTheme: boolean;
};

type TemplateCatalogPreset = {
  displayName: string;
  specialty: NormalizedTemplateSpecialty;
  tagline: string;
  description: string;
  heroTitle: string;
  heroSubtitle: string;
  sampleServices: [string, string, string];
  palette: [string, string, string];
  surfaceTint: string;
  isDarkTheme?: boolean;
};

const templatePresetByKey: Record<string, TemplateCatalogPreset> = {
  "dental-care": {
    displayName: "Nha khoa Thẩm mỹ",
    specialty: "Nha khoa",
    tagline: "Chăm sóc nụ cười chuẩn quốc tế",
    description: "Bố cục sáng thoáng tôn vinh dịch vụ chỉnh nha, bọc răng sứ và đặt lịch hẹn nhanh trong 60 giây.",
    heroTitle: "Kiến tạo nụ cười khỏe đẹp chuẩn y khoa",
    heroSubtitle: "Đội ngũ bác sĩ Răng Hàm Mặt hơn 15 năm kinh nghiệm cùng trang thiết bị chụp CT ConeBeam.",
    sampleServices: ["Khám răng tổng quát", "Tẩy trắng răng Laser", "Niềng răng thẩm mỹ"],
    palette: ["#0284C7", "#38BDF8", "#E0F2FE"],
    surfaceTint: "#F0F9FF"
  },
  "general-clinic": {
    displayName: "Đa khoa Chuẩn mực",
    specialty: "Đa khoa",
    tagline: "Chăm sóc sức khỏe toàn diện cho gia đình",
    description: "Giao diện Medical Teal thân thiện, hiển thị rõ bảng giá công khai, bác sĩ và nút đặt lịch tức thì.",
    heroTitle: "Đồng hành chăm sóc sức khỏe gia đình bạn",
    heroSubtitle: "Đặt lịch khám nhanh không cần chờ đợi, tra cứu kết quả xét nghiệm và hồ sơ sức khỏe trực tuyến.",
    sampleServices: ["Khám nội tổng quát", "Xét nghiệm sinh hóa", "Siêu âm ổ bụng"],
    palette: ["#0D9488", "#14B8A6", "#CCFBF1"],
    surfaceTint: "#F0FDFA"
  },
  "general-health-hub": {
    displayName: "Trung tâm Đa khoa Toàn diện",
    specialty: "Đa khoa",
    tagline: "Đa chuyên khoa hội tụ — Đặt lịch 60 giây",
    description: "Phù hợp phòng khám quy mô lớn với nhiều chuyên khoa, gói tầm soát sức khỏe và đội ngũ bác sĩ chuyên sâu.",
    heroTitle: "Trung tâm khám chữa bệnh đa chuyên khoa",
    heroSubtitle: "Quy trình thăm khám khép kín, liên kết bảo lãnh viện phí và theo dõi bệnh án điện tử an toàn.",
    sampleServices: ["Gói tầm soát tổng quát", "Tim mạch chuyên sâu", "Chẩn đoán hình ảnh"],
    palette: ["#0F766E", "#14B8A6", "#CCFBF1"],
    surfaceTint: "#F0FDFA"
  },
  "vision-plus": {
    displayName: "Nhãn khoa Tinh Anh",
    specialty: "Mắt",
    tagline: "Đo khúc xạ & điều trị mắt công nghệ cao",
    description: "Thiết kế hiện đại độ tương phản tối ưu cho người bệnh mắt, nổi bật dịch vụ đo thị lực và phẫu thuật khúc xạ.",
    heroTitle: "Bảo vệ đôi mắt sáng khỏe mỗi ngày",
    heroSubtitle: "Hệ thống máy đo khúc xạ tự động, khám đáy mắt chuyên sâu và tư vấn kính chuẩn y khoa.",
    sampleServices: ["Đo khúc xạ chuyên sâu", "Khám võng mạc đáy mắt", "Kiểm soát cận thị trẻ em"],
    palette: ["#6D28D9", "#8B5CF6", "#EDE9FE"],
    surfaceTint: "#F5F3FF"
  },
  "dermatology-studio": {
    displayName: "Da liễu & Thẩm mỹ",
    specialty: "Da liễu",
    tagline: "Phác đồ chuẩn y khoa cho làn da khỏe đẹp",
    description: "Phong cách tối giản thanh lịch, tối ưu trình bày phác đồ soi da, trị mụn và chăm sóc da liễu chuyên sâu.",
    heroTitle: "Làn da khỏe đẹp cùng bác sĩ Da liễu",
    heroSubtitle: "Soi da phân tích đa tầng, cá nhân hóa phác đồ điều trị an toàn và theo dõi tiến triển sau khám.",
    sampleServices: ["Soi da công nghệ cao", "Điều trị mụn y khoa", "Phục hồi da chuyên sâu"],
    palette: ["#BE185D", "#F472B6", "#FCE7F3"],
    surfaceTint: "#FDF2F8"
  },
  "pediatric-sunshine": {
    displayName: "Nhi khoa Ánh Dương",
    specialty: "Nhi",
    tagline: "Đồng hành chăm sóc sức khỏe trẻ nhỏ tận tâm",
    description: "Tông xanh dịu ấm áp giúp phụ huynh an tâm đặt lịch khám nhi, tư vấn dinh dưỡng và nhắc lịch tiêm chủng.",
    heroTitle: "Chăm sóc nhẹ nhàng cho từng bước khôn lớn",
    heroSubtitle: "Bác sĩ Nhi khoa giàu kinh nghiệm, không gian thân thiện và nhắc lịch tiêm chủng tự động cho bé.",
    sampleServices: ["Khám Nhi tổng quát", "Tư vấn dinh dưỡng bé", "Tiêm chủng định kỳ"],
    palette: ["#059669", "#34D399", "#D1FAE5"],
    surfaceTint: "#ECFDF5"
  },
  "custom-premium": {
    displayName: "Phòng khám Cao cấp",
    specialty: "Đa khoa",
    tagline: "Trải nghiệm thăm khám chuẩn quốc tế",
    description: "Diện mạo sang trọng kết hợp nền tối tinh tế và điểm nhấn Medical Teal dành cho phòng khám cao cấp.",
    heroTitle: "Dịch vụ y tế chuẩn mực & riêng tư tuyệt đối",
    heroSubtitle: "Bác sĩ đồng hành 1-1, tầm soát chuyên sâu toàn diện và lưu trữ hồ sơ sức khỏe bảo mật.",
    sampleServices: ["Gói tầm soát VIP", "Khám bác sĩ riêng 1-1", "Hồ sơ EMR bảo mật"],
    palette: ["#0F172A", "#0D9488", "#CBD5E1"],
    surfaceTint: "#F8FAFC",
    isDarkTheme: true
  }
};

const templateNameAliases: Record<string, string> = {
  "dental care": "dental-care",
  "general clinic": "general-clinic",
  "general health hub": "general-health-hub",
  "vision plus": "vision-plus",
  "dermatology studio": "dermatology-studio",
  "pediatric sunshine": "pediatric-sunshine",
  "custom premium": "custom-premium"
};

const layoutStyleLabels: Record<TemplateLibraryTemplate["layoutStyle"], string> = {
  Modern: "Hiện đại",
  Classic: "Cổ điển",
  Minimal: "Tối giản"
};

const colorThemeLabels: Record<TemplateLibraryTemplate["colorTheme"], string> = {
  Blue: "Xanh dương",
  Green: "Xanh ngọc y khoa",
  Pink: "Hồng dịu",
  Purple: "Tím nhã nhặn",
  Dark: "Tối sang trọng"
};

const diffAreaTranslations: Record<string, string> = {
  "theme-colors": "Bảng màu thương hiệu",
  "brand-colors": "Bảng màu thương hiệu",
  "theme-tokens": "Phông chữ & giao diện",
  typography: "Phông chữ",
  spacing: "Khoảng cách bố cục",
  "homepage-layout": "Bố cục trang chủ",
  "homepage-sections": "Bố cục trang chủ",
  "homepage-content": "Nội dung trang chủ",
  "sample-services": "Dịch vụ mẫu",
  "sample-doctors": "Đội ngũ bác sĩ mẫu",
  "sample-content": "Nội dung mẫu",
  "sample-copy": "Nội dung minh họa",
  "hero-slider": "Biểu ngữ đầu trang",
  sliders: "Biểu ngữ đầu trang",
  slider: "Biểu ngữ đầu trang",
  navigation: "Menu điều hướng",
  "navigation-items": "Menu điều hướng",
  footer: "Chân trang Website",
  "seo-meta": "Thông tin tối ưu tìm kiếm (SEO)",
  "contact-info": "Thông tin liên hệ",
  logo: "Biểu trưng phòng khám"
};

/**
 * Chuẩn hóa chuỗi tiếng Việt không phân biệt dấu cho bộ tìm kiếm kho giao diện.
 */
export function normalizeTemplateSearchText(input: string): string {
  return input
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .trim();
}

/**
 * Chuẩn hóa nhãn chuyên khoa về đúng 5 giá trị bộ lọc tiếng Việt.
 */
export function normalizeTemplateSpecialty(rawSpecialty: string, keyOrName = ""): NormalizedTemplateSpecialty {
  const combined = normalizeTemplateSearchText(`${rawSpecialty} ${keyOrName}`);

  if (combined.includes("nha khoa") || combined.includes("dental") || combined.includes("rang")) {
    return "Nha khoa";
  }

  if (
    combined.includes("nhan khoa")
    || combined.includes("vision")
    || combined.includes("ophthalmology")
    || combined.includes("eye")
    || combined === "mat"
    || combined.includes(" mat")
  ) {
    return "Mắt";
  }

  if (combined.includes("da lieu") || combined.includes("dermatology") || combined.includes("skin")) {
    return "Da liễu";
  }

  if (combined.includes("nhi") || combined.includes("pediatric")) {
    return "Nhi";
  }

  return "Đa khoa";
}

/**
 * Chuyển đổi mã vùng thay đổi (cả camelCase lẫn kebab-case) từ API sang nhãn tiếng Việt rõ nghĩa.
 */
export function translateTemplateDiffArea(area: string): string {
  const trimmed = area.trim();
  if (!trimmed) {
    return "Cấu hình giao diện";
  }

  // Nếu đã là tiếng Việt có dấu, giữ nguyên gọn gàng.
  if (/[àáảãạăắằẳẵặâấầẩẫậèéẻẽẹêếềểễệìíỉĩịòóỏõọôốồổỗộơớờởỡợùúủũụưứừửữựỳýỷỹỵđ]/i.test(trimmed)) {
    return trimmed;
  }

  const kebabKey = trimmed
    .replace(/([a-z0-9])([A-Z])/g, "$1-$2")
    .replace(/[\s_]+/g, "-")
    .toLowerCase();

  if (diffAreaTranslations[kebabKey]) {
    return diffAreaTranslations[kebabKey];
  }

  if (kebabKey.includes("color")) return "Bảng màu thương hiệu";
  if (kebabKey.includes("token") || kebabKey.includes("font") || kebabKey.includes("type")) return "Phông chữ & giao diện";
  if (kebabKey.includes("section") || kebabKey.includes("layout")) return "Bố cục trang chủ";
  if (kebabKey.includes("copy") || kebabKey.includes("content")) return "Nội dung minh họa";
  if (kebabKey.includes("slider") || kebabKey.includes("banner")) return "Biểu ngữ đầu trang";
  if (kebabKey.includes("service")) return "Dịch vụ mẫu";
  if (kebabKey.includes("doctor") || kebabKey.includes("staff")) return "Đội ngũ bác sĩ mẫu";
  if (kebabKey.includes("nav") || kebabKey.includes("menu")) return "Menu điều hướng";

  return "Cấu hình giao diện phòng khám";
}

/**
 * Trả về thông tin hiển thị tiếng Việt chuẩn y khoa cho từng mẫu giao diện.
 */
export function presentTemplateLibraryItem(template: TemplateLibraryTemplate): TemplatePresentation {
  const normalizedId = template.id.trim().toLowerCase();
  const normalizedName = template.name.trim().toLowerCase();
  const presetKey = templatePresetByKey[normalizedId]
    ? normalizedId
    : templateNameAliases[normalizedName] ?? "";
  const preset = presetKey ? templatePresetByKey[presetKey] : undefined;

  const specialty = preset?.specialty ?? normalizeTemplateSpecialty(template.specialty, `${template.id} ${template.name}`);
  const layoutLabel = layoutStyleLabels[template.layoutStyle] ?? "Hiện đại";
  const colorThemeLabel = colorThemeLabels[template.colorTheme] ?? "Xanh ngọc y khoa";

  if (preset) {
    return {
      id: template.id,
      displayName: preset.displayName,
      specialty,
      layoutLabel,
      colorThemeLabel,
      tagline: preset.tagline,
      description: preset.description,
      heroTitle: preset.heroTitle,
      heroSubtitle: preset.heroSubtitle,
      sampleServices: preset.sampleServices,
      palette: preset.palette,
      surfaceTint: preset.surfaceTint,
      isDarkTheme: Boolean(preset.isDarkTheme)
    };
  }

  const fallbackPalette: [string, string, string] =
    template.colorTheme === "Purple"
      ? ["#6D28D9", "#8B5CF6", "#EDE9FE"]
      : template.colorTheme === "Pink"
        ? ["#BE185D", "#F472B6", "#FCE7F3"]
        : template.colorTheme === "Green"
          ? ["#059669", "#10B981", "#D1FAE5"]
          : template.colorTheme === "Dark"
            ? ["#0F172A", "#0D9488", "#CBD5E1"]
            : ["#0D9488", "#14B8A6", "#CCFBF1"];

  return {
    id: template.id,
    displayName: template.name,
    specialty,
    layoutLabel,
    colorThemeLabel,
    tagline: `Mẫu giao diện chuyên khoa ${specialty}`,
    description:
      template.description?.trim()
      || `Bố cục tối ưu trải nghiệm bệnh nhân cho phòng khám chuyên khoa ${specialty}.`,
    heroTitle: `Chăm sóc sức khỏe chuyên khoa ${specialty}`,
    heroSubtitle: "Đặt lịch khám trực tuyến nhanh chóng, bảng giá minh bạch và đội ngũ bác sĩ giàu kinh nghiệm.",
    sampleServices: [`Khám ${specialty} tổng quát`, "Tư vấn chuyên sâu 1-1", "Theo dõi hồ sơ sau khám"],
    palette: fallbackPalette,
    surfaceTint: "#F0FDFA",
    isDarkTheme: template.colorTheme === "Dark"
  };
}
