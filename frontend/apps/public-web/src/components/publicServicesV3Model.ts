import type { ServiceCategory } from "@clinic-saas/shared-types";

export type PublicServiceCard = {
  id: string;
  slug: string;
  name: string;
  categoryLabel: string;
  description: string;
  durationLabel: string;
  priceLabel: string;
  icon: string;
  iconTone: string;
};

export type PublicServiceFilter = {
  label: string;
  count: number;
};

const categoryLabels: Record<ServiceCategory, string> = {
  general: "Tong quat",
  specialist: "Chuyen khoa",
  dental: "Rang ham mat",
  dermatology: "Da lieu",
  nutrition: "Dinh duong",
  rehabilitation: "Vat ly tri lieu",
  laboratory: "Xet nghiem",
  imaging: "Chan doan hinh anh",
  other: "Khac"
};

const visualSequence = [
  { icon: "+", tone: "service-tone-blue" },
  { icon: "/", tone: "service-tone-amber" },
  { icon: "*", tone: "service-tone-coral" },
  { icon: "o", tone: "service-tone-teal" },
  { icon: "O", tone: "service-tone-sky" },
  { icon: "#", tone: "service-tone-violet" }
];

export function toPublicServiceSlug(service: { id: string; name: string }) {
  const slug = service.name
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");

  return slug || service.id;
}

export function formatPublicServicePrice(price: number, currency: string) {
  const value = price >= 1_000_000
    ? `${Number((price / 1_000_000).toFixed(1))}M`
    : `${Math.round(price / 1000)}K`;

  return currency === "VND" ? `Tu ${value}` : `Tu ${value} ${currency}`;
}

export function toPublicServiceCard(service: {
  id: string;
  name: string;
  category: ServiceCategory;
  description: string;
  duration: number;
  price: number;
  currency: string;
}, index: number): PublicServiceCard {
  const visual = visualSequence[index % visualSequence.length];
  return {
    id: service.id,
    slug: toPublicServiceSlug(service),
    name: service.name,
    categoryLabel: categoryLabels[service.category] ?? categoryLabels.other,
    description: service.description,
    durationLabel: `${service.duration} phut`,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    icon: visual.icon,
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
