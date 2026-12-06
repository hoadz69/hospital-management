import type { ClinicService, ServiceCategory, StaffMember } from "@clinic-saas/shared-types";
import { formatPublicServicePrice, serviceCategoryLabels, toPublicServiceSlug } from "./publicServicesV3Model";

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
  const assigned = staff.filter(
    (member) => member.status === "active" && member.assignedServices.includes(service.id)
  );

  if (assigned.length === 0) {
    return "Theo lịch bác sĩ chuyên khoa";
  }

  return `${assigned.length} bác sĩ phụ trách`;
}

export function findPublicServiceBySlug(services: ClinicService[], slug: string) {
  return (
    services.find(
      (service) => service.status === "active" && (toPublicServiceSlug(service) === slug || service.id === slug)
    ) ?? null
  );
}

export function buildPublicServiceDetail(service: ClinicService, staff: StaffMember[]): PublicServiceDetail {
  const categoryLabel = serviceCategoryLabels[service.category] ?? serviceCategoryLabels.other;
  return {
    slug: toPublicServiceSlug(service),
    categoryLabel,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    durationLabel: `${service.duration} phút`,
    doctorCountLabel: formatDoctorCount(service, staff),
    imageUrl: categoryImages[service.category] ?? categoryImages.other,
    sections: [
      {
        id: "overview",
        title: "Tổng quan dịch vụ",
        body: `${service.description || "Khám lâm sàng và tư vấn chuyên sâu cùng bác sĩ chuyên khoa."} Quy trình thăm khám được chuẩn hóa nhằm giảm thời gian chờ đợi và đảm bảo theo dõi liên tục.`,
        tone: "primary"
      },
      {
        id: "indications",
        title: "Đối tượng chỉ định",
        body: `Phù hợp cho khách hàng cần thăm khám ${categoryLabel.toLowerCase()}, đánh giá triệu chứng hiện tại hoặc tầm soát sức khỏe định kỳ.`,
        tone: "accent"
      },
      {
        id: "preparation",
        title: "Chuẩn bị trước khi khám",
        body: "Vui lòng mang theo giấy tờ tùy thân, thẻ BHYT hoặc thẻ bảo hiểm tư nhân (nếu có), đơn thuốc đang sử dụng và kết quả xét nghiệm gần nhất.",
        tone: "secondary"
      },
      {
        id: "procedure",
        title: "Quy trình thực hiện",
        body: `Tiếp đón tại quầy ưu tiên cho khách đã đặt lịch, thăm khám chuyên sâu trong khoảng ${service.duration} phút, nhận tư vấn kết quả và lưu hồ sơ vào Sổ khám bệnh điện tử.`,
        tone: "specialty"
      }
    ],
    pricingRows: [
      {
        label: service.name,
        priceLabel: formatPublicServicePrice(service.price, service.currency)
      },
      {
        label: `${service.name} nâng cao`,
        priceLabel: formatPublicServicePrice(multiplyPrice(service, 1.3), service.currency)
      },
      {
        label: `Gói tầm soát + tư vấn chuyên sâu (${categoryLabel})`,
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
