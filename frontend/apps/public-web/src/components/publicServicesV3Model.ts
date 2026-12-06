import type { ServiceCategory } from "@clinic-saas/shared-types";

export type PublicServiceIconKey =
  | "stethoscope"
  | "heart"
  | "smile"
  | "sparkles"
  | "apple"
  | "activity"
  | "flask"
  | "scan"
  | "shield";

export type PublicServiceSortKey = "popular" | "price-asc" | "price-desc" | "duration-asc";

export type PublicServiceCard = {
  id: string;
  slug: string;
  name: string;
  categoryLabel: string;
  description: string;
  durationLabel: string;
  priceLabel: string;
  icon: PublicServiceIconKey;
  iconTone: string;
  priceValue: number;
  durationMinutes: number;
  insuranceSupport: string[];
};

export type PublicServiceFilter = {
  label: string;
  count: number;
};

export type PublicServiceFilterCriteria = {
  query?: string;
  categories?: readonly string[];
  insuranceProviders?: readonly string[];
  sortBy?: PublicServiceSortKey;
};

export const serviceCategoryLabels: Record<ServiceCategory, string> = {
  general: "Nội tổng quát",
  specialist: "Chuyên khoa sâu",
  dental: "Răng hàm mặt",
  dermatology: "Da liễu",
  nutrition: "Dinh dưỡng",
  rehabilitation: "Vật lý trị liệu",
  laboratory: "Xét nghiệm",
  imaging: "Chẩn đoán hình ảnh",
  other: "Chuyên khoa sâu"
};

const categoryVisualMap: Record<ServiceCategory, { icon: PublicServiceIconKey; tone: string }> = {
  general: { icon: "stethoscope", tone: "service-tone-teal" },
  specialist: { icon: "heart", tone: "service-tone-rose" },
  dental: { icon: "smile", tone: "service-tone-violet" },
  dermatology: { icon: "sparkles", tone: "service-tone-amber" },
  nutrition: { icon: "apple", tone: "service-tone-emerald" },
  rehabilitation: { icon: "activity", tone: "service-tone-sky" },
  laboratory: { icon: "flask", tone: "service-tone-teal" },
  imaging: { icon: "scan", tone: "service-tone-sky" },
  other: { icon: "shield", tone: "service-tone-teal" }
};

export function normalizeVietnameseSearchText(input: string): string {
  return input
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .trim();
}

export function toPublicServiceSlug(service: { id: string; name: string }) {
  const slug = normalizeVietnameseSearchText(service.name)
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");

  return slug || service.id;
}

export function formatPublicServicePrice(price: number, currency = "VND") {
  if (!Number.isFinite(price) || price <= 0) {
    return "Liên hệ";
  }

  const formatted = new Intl.NumberFormat("vi-VN").format(Math.round(price));
  if (!currency || currency.toUpperCase() === "VND") {
    return `${formatted} ₫`;
  }

  return `${formatted} ${currency}`;
}

/**
 * Phân giải nhãn chuyên khoa cụ thể, tránh nhãn "Chuyên khoa" chung chung.
 */
export function resolveServiceCategoryLabel(category: ServiceCategory | string, name = ""): string {
  const normalizedName = normalizeVietnameseSearchText(name);
  const normalizedCat = normalizeVietnameseSearchText(category);

  if (
    normalizedName.includes("nhi ")
    || normalizedName.includes("nhi khoa")
    || normalizedName.includes("tre em")
    || normalizedName.includes("tiem chung")
  ) {
    return "Nhi khoa";
  }

  if (
    normalizedName.includes("tim mach")
    || normalizedName.includes("dien tam do")
    || normalizedName.includes("huyet ap")
    || normalizedName.includes("doppler")
  ) {
    return "Tim mạch";
  }

  if (
    normalizedName.includes("san phu")
    || normalizedName.includes("phu khoa")
    || normalizedName.includes("thai ky")
    || normalizedName.includes("san khoa")
  ) {
    return "Sản phụ khoa";
  }

  if (
    normalizedName.includes("tai mui hong")
    || normalizedName.includes("tmh")
    || normalizedName.includes("noi soi tai")
  ) {
    return "Tai Mũi Họng";
  }

  if (
    normalizedName.includes("nhan khoa")
    || normalizedName.includes("kham mat")
    || normalizedName.includes("thi luc")
  ) {
    return "Nhãn khoa";
  }

  if (normalizedName.includes("nha khoa") || normalizedName.includes("rang") || normalizedCat === "dental") {
    return "Răng hàm mặt";
  }

  if (normalizedName.includes("da lieu") || normalizedName.includes("soi da") || normalizedCat === "dermatology") {
    return "Da liễu";
  }

  if (normalizedName.includes("xet nghiem") || normalizedName.includes("sinh hoa") || normalizedCat === "laboratory") {
    return "Xét nghiệm";
  }

  if (
    normalizedName.includes("sieu am")
    || normalizedName.includes("x-quang")
    || normalizedName.includes("chup ")
    || normalizedName.includes("hinh anh")
    || normalizedCat === "imaging"
  ) {
    return "Chẩn đoán hình ảnh";
  }

  if (normalizedName.includes("dinh duong") || normalizedCat === "nutrition") {
    return "Dinh dưỡng";
  }

  if (normalizedName.includes("tri lieu") || normalizedName.includes("phuc hoi") || normalizedCat === "rehabilitation") {
    return "Vật lý trị liệu";
  }

  if (normalizedCat === "general" || normalizedName.includes("tong quat") || normalizedName.includes("noi khoa")) {
    return "Nội tổng quát";
  }

  return serviceCategoryLabels[category as ServiceCategory] ?? "Chuyên khoa sâu";
}

export function resolveServiceIconKey(category: string, name = ""): PublicServiceIconKey {
  const lower = normalizeVietnameseSearchText(`${category} ${name}`);
  if (lower.includes("tim") || lower.includes("huyet ap")) return "heart";
  if (lower.includes("nhi") || lower.includes("tre em") || lower.includes("tiem chung")) return "shield";
  if (lower.includes("nha") || lower.includes("rang") || lower.includes("dental")) return "smile";
  if (lower.includes("da lieu") || lower.includes("soi da") || lower.includes("dermatology")) return "sparkles";
  if (lower.includes("dinh duong") || lower.includes("nutrition")) return "apple";
  if (lower.includes("xet nghiem") || lower.includes("sinh hoa") || lower.includes("laboratory")) return "flask";
  if (lower.includes("sieu am") || lower.includes("hinh anh") || lower.includes("imaging")) return "scan";
  if (lower.includes("tri lieu") || lower.includes("phuc hoi") || lower.includes("rehabilitation")) return "activity";
  return categoryVisualMap[category as ServiceCategory]?.icon ?? "stethoscope";
}

function resolveServiceIconTone(category: ServiceCategory, categoryLabel: string): string {
  if (categoryLabel === "Tim mạch") return "service-tone-rose";
  if (categoryLabel === "Nhi khoa") return "service-tone-emerald";
  if (categoryLabel === "Răng hàm mặt") return "service-tone-violet";
  if (categoryLabel === "Da liễu") return "service-tone-amber";
  if (categoryLabel === "Chẩn đoán hình ảnh" || categoryLabel === "Tai Mũi Họng") return "service-tone-sky";
  if (categoryLabel === "Xét nghiệm") return "service-tone-teal";
  return categoryVisualMap[category]?.tone ?? "service-tone-teal";
}

/**
 * Xác định danh sách đối tác bảo hiểm áp dụng theo nhóm dịch vụ thực tế.
 */
export function resolveServiceInsuranceSupport(category: ServiceCategory, name = ""): string[] {
  const label = resolveServiceCategoryLabel(category, name);

  if (category === "dental" || label === "Răng hàm mặt") {
    return ["Bảo Việt", "Manulife"];
  }

  if (category === "dermatology" || label === "Da liễu") {
    return ["Bảo Việt", "Prudential"];
  }

  if (category === "nutrition" || label === "Dinh dưỡng") {
    return ["Manulife", "Prudential"];
  }

  if (category === "imaging" || label === "Chẩn đoán hình ảnh") {
    return ["BHYT", "Bảo Việt", "Manulife"];
  }

  if (category === "rehabilitation" || label === "Vật lý trị liệu") {
    return ["BHYT", "Bảo Việt", "Prudential"];
  }

  if (label === "Sản phụ khoa" || label === "Tai Mũi Họng" || label === "Nhãn khoa") {
    return ["BHYT", "Bảo Việt", "Manulife"];
  }

  return ["BHYT", "Bảo Việt", "Manulife", "Prudential"];
}

export function toPublicServiceCard(
  service: {
    id: string;
    name: string;
    category: ServiceCategory;
    description: string;
    duration: number;
    price: number;
    currency: string;
  },
  _index: number
): PublicServiceCard {
  const categoryLabel = resolveServiceCategoryLabel(service.category, service.name);
  return {
    id: service.id,
    slug: toPublicServiceSlug(service),
    name: service.name,
    categoryLabel,
    description: service.description || "Khám và tư vấn chuyên sâu cùng đội ngũ bác sĩ chuyên khoa.",
    durationLabel: `${service.duration} phút`,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    icon: resolveServiceIconKey(service.category, service.name),
    iconTone: resolveServiceIconTone(service.category, categoryLabel),
    priceValue: Number.isFinite(service.price) ? service.price : 0,
    durationMinutes: Number.isFinite(service.duration) ? service.duration : 30,
    insuranceSupport: resolveServiceInsuranceSupport(service.category, service.name)
  };
}

export function buildPublicServiceFilters(cards: PublicServiceCard[]): PublicServiceFilter[] {
  const counts = new Map<string, number>();
  for (const card of cards) {
    counts.set(card.categoryLabel, (counts.get(card.categoryLabel) ?? 0) + 1);
  }

  return Array.from(counts.entries())
    .map(([label, count]) => ({ label, count }))
    .sort((left, right) => left.label.localeCompare(right.label, "vi"));
}

export function filterPublicServiceCards(cards: PublicServiceCard[], selectedCategories: string[]) {
  if (selectedCategories.length === 0) {
    return cards;
  }

  const selected = new Set(selectedCategories);
  return cards.filter((card) => selected.has(card.categoryLabel));
}

export function filterPublicServicesByCriteria(
  cards: PublicServiceCard[],
  criteria: PublicServiceFilterCriteria
): PublicServiceCard[] {
  const normalizedQuery = normalizeVietnameseSearchText(criteria.query ?? "");
  const selectedCategories = criteria.categories ?? [];
  const selectedInsurance = criteria.insuranceProviders ?? [];
  const categorySet = new Set(selectedCategories);

  const filtered = cards.filter((card) => {
    if (categorySet.size > 0 && !categorySet.has(card.categoryLabel)) {
      return false;
    }

    if (selectedInsurance.length > 0) {
      const supportsAll = selectedInsurance.every((provider) => card.insuranceSupport.includes(provider));
      if (!supportsAll) {
        return false;
      }
    }

    if (normalizedQuery) {
      const haystack = normalizeVietnameseSearchText(
        `${card.name} ${card.categoryLabel} ${card.description} ${card.insuranceSupport.join(" ")}`
      );
      if (!haystack.includes(normalizedQuery)) {
        return false;
      }
    }

    return true;
  });

  const sortBy = criteria.sortBy ?? "popular";
  if (sortBy === "price-asc") {
    return [...filtered].sort((left, right) => left.priceValue - right.priceValue);
  }
  if (sortBy === "price-desc") {
    return [...filtered].sort((left, right) => right.priceValue - left.priceValue);
  }
  if (sortBy === "duration-asc") {
    return [...filtered].sort((left, right) => left.durationMinutes - right.durationMinutes);
  }

  return filtered;
}
