import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  formatPublicServicePrice,
  serviceCategoryLabels,
  toPublicServiceSlug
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
};

export type PublicSearchFilterInput = {
  query: string;
  tab: PublicSearchTab;
  specialties: ReadonlyArray<string>;
};

export const publicSearchTabs = ["Tất cả", "Bác sĩ", "Dịch vụ", "Bài viết"] as const;

function normalizeSearchText(value: string) {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase();
}

function getServiceSpecialty(service: ClinicService) {
  return serviceCategoryLabels[service.category] ?? serviceCategoryLabels.other;
}

function matchesQuery(card: PublicSearchResultCard, query: string) {
  const normalized = normalizeSearchText(query.trim());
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

  return card.specialties.some((specialty) => specialties.includes(specialty));
}

export function buildPublicSearchResults(
  services: ReadonlyArray<ClinicService>,
  staff: ReadonlyArray<StaffMember>
): PublicSearchResultCard[] {
  const doctorCards = staff
    .filter((member) => member.status === "active" && member.role === "doctor")
    .map((doctor): PublicSearchResultCard => {
      const specialty = doctor.specialization || "Bác sĩ đa khoa";
      return {
        id: `doctor:${doctor.id}`,
        kind: "doctor",
        title: doctor.fullName,
        subtitle: specialty,
        description: "Xem hồ sơ chuyên môn, lịch khám gần nhất và đặt lịch trực tuyến cùng bác sĩ.",
        href: `/doctors/${doctor.id}`,
        actionLabel: "Xem hồ sơ bác sĩ",
        meta: ["4.9/5 đánh giá", "Có lịch khám tuần này", "Hỗ trợ BHYT"],
        specialties: [specialty]
      };
    });

  const serviceCards = services
    .filter((service) => service.status === "active")
    .map((service): PublicSearchResultCard => {
      const specialty = getServiceSpecialty(service);
      return {
        id: `service:${service.id}`,
        kind: "service",
        title: service.name,
        subtitle: specialty,
        description: service.description || "Khám lâm sàng và tư vấn chuyên sâu cùng bác sĩ chuyên khoa.",
        href: `/services/${toPublicServiceSlug(service)}`,
        actionLabel: "Xem chi tiết dịch vụ",
        meta: [
          `${service.duration} phút`,
          formatPublicServicePrice(service.price, service.currency),
          "Đặt lịch trực tuyến"
        ],
        specialties: [specialty]
      };
    });

  return [...doctorCards, ...serviceCards];
}

export function buildPublicSearchSpecialties(results: ReadonlyArray<PublicSearchResultCard>) {
  return Array.from(new Set(results.flatMap((result) => result.specialties)))
    .filter(Boolean)
    .sort((left, right) => left.localeCompare(right, "vi"));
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
