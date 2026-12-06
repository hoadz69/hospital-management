import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { canonicalizeVietnameseSpecialty, type BlogArticle } from "./publicEditorialV3Model";
import {
  formatPublicServicePrice,
  resolveServiceCategoryLabel,
  resolveServiceIconKey,
  toPublicServiceSlug,
  type PublicServiceIconKey
} from "./publicServicesV3Model";

export type PublicSearchTab = "Tất cả" | "Bác sĩ" | "Dịch vụ" | "Bài viết";

export type PublicSearchResultKind = "doctor" | "service";

export type PublicSearchResultCard = {
  id: string;
  kind: PublicSearchResultKind;
  title: string;
  subtitle: string;
  description: string;
  href: string;
  actionLabel: string;
  meta: ReadonlyArray<string>;
  specialties: ReadonlyArray<string>;
  avatarUrl?: string | null;
  priceLabel?: string;
  durationLabel?: string;
  serviceId?: string;
  serviceIcon?: PublicServiceIconKey;
};

export type PublicSearchFilterInput = {
  query: string;
  tab: PublicSearchTab;
  specialties: ReadonlyArray<string>;
};

export const publicSearchTabs = ["Tất cả", "Bác sĩ", "Dịch vụ", "Bài viết"] as const;

export const publicSearchQuickKeywords = [
  "Tim mạch",
  "Khám tổng quát",
  "Nhi khoa",
  "Da liễu",
  "Xét nghiệm",
  "Răng hàm mặt"
] as const;

export function normalizeSearchText(value: string) {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim();
}

function getServiceSpecialty(service: ClinicService) {
  return canonicalizeVietnameseSpecialty(resolveServiceCategoryLabel(service.category, service.name));
}

function matchesQuery(card: PublicSearchResultCard, query: string) {
  const normalized = normalizeSearchText(query);
  if (normalized.length === 0) {
    return true;
  }

  return [
    card.title,
    card.subtitle,
    card.description,
    ...card.meta,
    ...card.specialties
  ].some((value) => normalizeSearchText(value).includes(normalized));
}

function matchesTab(card: PublicSearchResultCard, tab: PublicSearchTab) {
  if (tab === "Tất cả") {
    return true;
  }

  return (tab === "Bác sĩ" && card.kind === "doctor") || (tab === "Dịch vụ" && card.kind === "service");
}

function matchesSpecialty(card: PublicSearchResultCard, specialties: ReadonlyArray<string>) {
  if (specialties.length === 0) {
    return true;
  }

  const selectedKeys = new Set(
    specialties.map((item) => normalizeSearchText(canonicalizeVietnameseSpecialty(item)))
  );

  return card.specialties.some((specialty) =>
    selectedKeys.has(normalizeSearchText(canonicalizeVietnameseSpecialty(specialty)))
  );
}

export function buildPublicSearchResults(
  services: ReadonlyArray<ClinicService>,
  staff: ReadonlyArray<StaffMember>
): PublicSearchResultCard[] {
  const doctorCards = staff
    .filter((member) => member.status === "active" && member.role === "doctor")
    .map((doctor): PublicSearchResultCard => {
      const specialty = canonicalizeVietnameseSpecialty(doctor.specialization || "Nội tổng quát");
      return {
        id: `doctor:${doctor.id}`,
        kind: "doctor",
        title: doctor.fullName,
        subtitle: specialty,
        description: "Xem hồ sơ chuyên môn, lịch khám gần nhất và đặt lịch trực tuyến cùng bác sĩ.",
        href: `/doctors/${doctor.id}`,
        actionLabel: "Xem hồ sơ bác sĩ",
        meta: ["4.9/5 đánh giá", "Có lịch khám tuần này", "Hỗ trợ BHYT"],
        specialties: [specialty],
        avatarUrl: doctor.avatarUrl
      };
    });

  const serviceCards = services
    .filter((service) => service.status === "active")
    .map((service): PublicSearchResultCard => {
      const specialty = getServiceSpecialty(service);
      const priceLabel = formatPublicServicePrice(service.price, service.currency);
      const durationLabel = `${service.duration} phút`;
      return {
        id: `service:${service.id}`,
        kind: "service",
        title: service.name,
        subtitle: specialty,
        description: service.description || "Khám lâm sàng và tư vấn chuyên sâu cùng bác sĩ chuyên khoa.",
        href: `/services/${toPublicServiceSlug(service)}`,
        actionLabel: "Xem chi tiết dịch vụ",
        meta: [durationLabel, priceLabel, "Đặt lịch trực tuyến"],
        specialties: [specialty],
        priceLabel,
        durationLabel,
        serviceId: service.id,
        serviceIcon: resolveServiceIconKey(service.category, service.name)
      };
    });

  return [...doctorCards, ...serviceCards];
}

export function buildPublicSearchSpecialties(results: ReadonlyArray<PublicSearchResultCard>) {
  const deduped = new Map<string, string>();
  for (const result of results) {
    for (const rawSpecialty of result.specialties) {
      const canonical = canonicalizeVietnameseSpecialty(rawSpecialty);
      const key = normalizeSearchText(canonical);
      if (key && !deduped.has(key)) {
        deduped.set(key, canonical);
      }
    }
  }

  return Array.from(deduped.values()).sort((left, right) => left.localeCompare(right, "vi"));
}

export function filterPublicSearchResults(
  results: ReadonlyArray<PublicSearchResultCard>,
  filters: PublicSearchFilterInput
) {
  if (filters.tab === "Bài viết") {
    return [];
  }

  return results.filter(
    (card) =>
      matchesTab(card, filters.tab)
      && matchesQuery(card, filters.query)
      && matchesSpecialty(card, filters.specialties)
  );
}

export function filterPublicBlogSearchResults(
  articles: ReadonlyArray<BlogArticle>,
  query: string,
  specialties: ReadonlyArray<string>
): BlogArticle[] {
  const normalizedQuery = normalizeSearchText(query);
  const selectedKeys = specialties.map((item) => normalizeSearchText(canonicalizeVietnameseSpecialty(item)));

  return articles.filter((article) => {
    const articleSpecialtyKey = normalizeSearchText(canonicalizeVietnameseSpecialty(article.category));
    const haystack = normalizeSearchText(
      `${article.title} ${article.excerpt} ${article.category} ${article.doctorName} ${article.doctorTitle}`
    );

    const matchSpecialty =
      selectedKeys.length === 0
      || selectedKeys.some((key) => articleSpecialtyKey === key || haystack.includes(key));

    if (!matchSpecialty) {
      return false;
    }

    if (!normalizedQuery) {
      return true;
    }

    return haystack.includes(normalizedQuery);
  });
}
