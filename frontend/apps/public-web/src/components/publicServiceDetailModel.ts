import type { ClinicService, ServiceCategory, StaffMember } from "@clinic-saas/shared-types";
import { formatPublicServicePrice, toPublicServiceSlug } from "./publicServicesV3Model";

export { toPublicServiceSlug } from "./publicServicesV3Model";

export type PublicServiceDetailSection = {
  id: string;
  title: string;
  body: string;
  tone: "primary" | "accent" | "secondary" | "specialty";
};

export type PublicServicePricingRow = {
  label: string;
  priceLabel: string;
};

export type PublicServiceRelatedCard = {
  id: string;
  slug: string;
  name: string;
  priceLabel: string;
};

export type PublicServiceDetail = {
  slug: string;
  categoryLabel: string;
  priceLabel: string;
  durationLabel: string;
  doctorCountLabel: string;
  imageUrl: string;
  sections: PublicServiceDetailSection[];
  pricingRows: PublicServicePricingRow[];
  relatedServices: PublicServiceRelatedCard[];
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

const categoryImages: Record<ServiceCategory, string> = {
  general: "https://images.unsplash.com/photo-1576091160550-2173dba999ef?auto=format&fit=crop&w=1200&q=80",
  specialist: "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80",
  dental: "https://images.unsplash.com/photo-1606811971618-4486d14f3f99?auto=format&fit=crop&w=1200&q=80",
  dermatology: "https://images.unsplash.com/photo-1570172619644-dfd03ed5d881?auto=format&fit=crop&w=1200&q=80",
  nutrition: "https://images.unsplash.com/photo-1490645935967-10de6ba17061?auto=format&fit=crop&w=1200&q=80",
  rehabilitation: "https://images.unsplash.com/photo-1571019613914-85f342c6a11e?auto=format&fit=crop&w=1200&q=80",
  laboratory: "https://images.unsplash.com/photo-1579154204601-01588f351e67?auto=format&fit=crop&w=1200&q=80",
  imaging: "https://images.unsplash.com/photo-1519494026892-80bbd2d6fd0d?auto=format&fit=crop&w=1200&q=80",
  other: "https://images.unsplash.com/photo-1579684385127-1ef15d508118?auto=format&fit=crop&w=1200&q=80"
};

function multiplyPrice(service: ClinicService, multiplier: number) {
  return Math.round((service.price * multiplier) / 1000) * 1000;
}

function formatDoctorCount(service: ClinicService, staff: StaffMember[]) {
  const assigned = staff.filter((member) =>
    member.status === "active" && member.assignedServices.includes(service.id)
  );

  if (assigned.length === 0) {
    return "Theo lich phong kham";
  }

  return `${assigned.length} BS phu trach`;
}

export function findPublicServiceBySlug(services: ClinicService[], slug: string) {
  return services.find((service) =>
    service.status === "active" && (toPublicServiceSlug(service) === slug || service.id === slug)
  ) ?? null;
}

export function buildPublicServiceDetail(service: ClinicService, staff: StaffMember[]): PublicServiceDetail {
  return {
    slug: toPublicServiceSlug(service),
    categoryLabel: categoryLabels[service.category] ?? categoryLabels.other,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    durationLabel: `${service.duration} phut`,
    doctorCountLabel: formatDoctorCount(service, staff),
    imageUrl: categoryImages[service.category] ?? categoryImages.other,
    sections: [
      {
        id: "overview",
        title: "Tong quan",
        body: `${service.description} Quy trinh duoc thiet ke cho lich kham cong khai, co xac nhan lai truoc khi den phong kham.`,
        tone: "primary"
      },
      {
        id: "indications",
        title: "Chi dinh",
        body: `Phu hop khi can danh gia ${categoryLabels[service.category] ?? categoryLabels.other} theo hen, theo doi trieu chung hoac tam soat dinh ky.`,
        tone: "accent"
      },
      {
        id: "preparation",
        title: "Chuan bi",
        body: "Mang theo giay to tuy than, the bao hiem neu co, toa thuoc dang dung va ket qua kham gan nhat de bac si co du thong tin.",
        tone: "secondary"
      },
      {
        id: "procedure",
        title: "Quy trinh",
        body: `Tiep nhan tai quay, xac nhan ho so, thuc hien dich vu trong khoang ${service.duration} phut, sau do nhan tu van va huong dan tiep theo.`,
        tone: "specialty"
      }
    ],
    pricingRows: [
      {
        label: service.name,
        priceLabel: formatPublicServicePrice(service.price, service.currency)
      },
      {
        label: `${service.name} nang cao`,
        priceLabel: formatPublicServicePrice(multiplyPrice(service, 1.3), service.currency)
      },
      {
        label: `Goi tam soat + tu van ${categoryLabels[service.category] ?? categoryLabels.other}`,
        priceLabel: formatPublicServicePrice(multiplyPrice(service, 1.6), service.currency)
      }
    ],
    relatedServices: []
  };
}

export function buildPublicRelatedServices(service: ClinicService, services: ClinicService[]) {
  return services
    .filter((item) => item.status === "active" && item.id !== service.id)
    .slice(0, 3)
    .map((item) => ({
      id: item.id,
      slug: toPublicServiceSlug(item),
      name: item.name,
      priceLabel: formatPublicServicePrice(item.price, item.currency)
    }));
}
