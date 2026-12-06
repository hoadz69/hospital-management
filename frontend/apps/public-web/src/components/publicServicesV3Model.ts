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
};

export type PublicServiceFilter = {
  label: string;
  count: number;
};

export const serviceCategoryLabels: Record<ServiceCategory, string> = {
  general: "Nội tổng quát",
  specialist: "Chuyên khoa",
  dental: "Răng hàm mặt",
  dermatology: "Da liễu",
  nutrition: "Dinh dưỡng",
  rehabilitation: "Vật lý trị liệu",
  laboratory: "Xét nghiệm",
  imaging: "Chẩn đoán hình ảnh",
  other: "Chuyên khoa khác"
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

export function toPublicServiceSlug(service: { id: string; name: string }) {
  const slug = service.name
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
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

export function resolveServiceIconKey(category: string, name = ""): PublicServiceIconKey {
  const lower = `${category} ${name}`.toLowerCase();
  if (lower.includes("tim")) return "heart";
  if (lower.includes("nha") || lower.includes("răng") || lower.includes("dental")) return "smile";
  if (lower.includes("da") || lower.includes("dermatology")) return "sparkles";
  if (lower.includes("dinh") || lower.includes("nutrition")) return "apple";
  if (lower.includes("xét") || lower.includes("laboratory")) return "flask";
  if (lower.includes("siêu âm") || lower.includes("hình ảnh") || lower.includes("imaging")) return "scan";
  if (lower.includes("trị liệu") || lower.includes("rehabilitation")) return "activity";
  return categoryVisualMap[category as ServiceCategory]?.icon ?? "stethoscope";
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
  const visual = categoryVisualMap[service.category] ?? categoryVisualMap.other;
  return {
    id: service.id,
    slug: toPublicServiceSlug(service),
    name: service.name,
    categoryLabel: serviceCategoryLabels[service.category] ?? serviceCategoryLabels.other,
    description: service.description || "Khám và tư vấn chuyên sâu cùng đội ngũ bác sĩ chuyên khoa.",
    durationLabel: `${service.duration} phút`,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    icon: resolveServiceIconKey(service.category, service.name),
    iconTone: visual.tone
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
