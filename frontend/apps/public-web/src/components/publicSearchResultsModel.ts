import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  formatPublicServicePrice,
  toPublicServiceSlug
} from "./publicServicesV3Model";

export type PublicSearchTab = "Tat ca" | "Bac si" | "Dich vu" | "Bai viet";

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

export const publicSearchTabs = ["Tat ca", "Bac si", "Dich vu", "Bai viet"] as const;

const categoryLabels = new Map<string, string>([
  ["general", "Tong quat"],
  ["specialist", "Chuyen khoa"],
  ["dental", "Rang ham mat"],
  ["dermatology", "Da lieu"],
  ["nutrition", "Dinh duong"],
  ["rehabilitation", "Vat ly tri lieu"],
  ["laboratory", "Xet nghiem"],
  ["imaging", "Chan doan hinh anh"],
  ["other", "Khac"]
]);

function normalizeSearchText(value: string) {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase();
}

function getServiceSpecialty(service: ClinicService) {
  return categoryLabels.get(service.category) ?? "Khac";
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
  if (tab === "Tat ca") {
    return true;
  }

  return (tab === "Bac si" && card.kind === "doctor")
    || (tab === "Dich vu" && card.kind === "service");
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
      const specialty = doctor.specialization || "Bac si da khoa";
      return {
        id: `doctor:${doctor.id}`,
        kind: "doctor",
        title: doctor.fullName,
        subtitle: specialty,
        description: "Ho so bac si, lich kham gan nhat va duong dat lich cong khai.",
        href: `/doctors/${doctor.id}`,
        actionLabel: "Xem ho so",
        meta: ["4.9 danh gia", "Lich trong hom nay", "BHYT"],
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
        description: service.description,
        href: `/services/${toPublicServiceSlug(service)}`,
        actionLabel: "Xem dich vu",
        meta: [
          `${service.duration} phut`,
          formatPublicServicePrice(service.price, service.currency),
          "Dat lich online"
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
  if (filters.tab === "Bai viet") {
    return [];
  }

  return results.filter((card) =>
    matchesTab(card, filters.tab)
    && matchesQuery(card, filters.query)
    && matchesSpecialty(card, filters.specialties)
  );
}
