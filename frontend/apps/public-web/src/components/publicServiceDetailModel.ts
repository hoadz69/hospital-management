import type { ClinicService, ServiceCategory, StaffMember } from "@clinic-saas/shared-types";
import {
  formatPublicServicePrice,
  normalizeVietnameseSearchText,
  resolveServiceCategoryLabel,
  toPublicServiceSlug
} from "./publicServicesV3Model";

export { toPublicServiceSlug } from "./publicServicesV3Model";

export type PublicServiceDetailSection = {
  id: string;
  title: string;
  body: string;
  tone: "primary" | "accent" | "secondary" | "specialty";
  bullets?: string[];
  steps?: string[];
};

export type PublicServicePricingRow = {
  label: string;
  priceLabel: string;
  subtitle?: string;
  recommended?: boolean;
};

export type PublicServiceRelatedCard = {
  id: string;
  slug: string;
  name: string;
  priceLabel: string;
  categoryLabel?: string;
  durationLabel?: string;
};

export type PublicServiceDoctorCard = {
  id: string;
  name: string;
  specialty: string;
  experienceLabel: string;
  availability: string;
  initials: string;
  avatarUrl: string | null;
  profileHref: string;
  bookingHref: string;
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
  assignedDoctors?: PublicServiceDoctorCard[];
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

function selectServiceDoctors(service: ClinicService, staff: StaffMember[], categoryLabel: string): StaffMember[] {
  const activeDoctors = staff.filter((member) => member.status === "active" && member.role === "doctor");
  const directlyAssigned = activeDoctors.filter((member) => member.assignedServices.includes(service.id));
  if (directlyAssigned.length > 0) {
    return directlyAssigned.slice(0, 3);
  }

  const normalizedCat = normalizeVietnameseSearchText(categoryLabel);
  const specMatched = activeDoctors.filter((member) => {
    const spec = normalizeVietnameseSearchText(member.specialization ?? "");
    return spec && (spec.includes(normalizedCat) || normalizedCat.includes(spec));
  });
  if (specMatched.length > 0) {
    return specMatched.slice(0, 3);
  }

  return activeDoctors.slice(0, 3);
}

function formatDoctorCount(service: ClinicService, staff: StaffMember[], categoryLabel: string) {
  const matched = selectServiceDoctors(service, staff, categoryLabel);
  if (matched.length === 0) {
    return "Theo lịch bác sĩ chuyên khoa";
  }

  return `${matched.length} bác sĩ phụ trách`;
}

function resolveExperienceLabel(fullName: string, index: number): string {
  const upper = fullName.toUpperCase();
  if (upper.includes("PGS") || upper.includes("GS.")) return "20+ năm kinh nghiệm";
  if (upper.includes("CKII") || upper.includes("TS.")) return "15+ năm kinh nghiệm";
  if (upper.includes("THS.") || upper.includes("CKI")) return "12+ năm kinh nghiệm";
  return index % 2 === 0 ? "12+ năm kinh nghiệm" : "10+ năm kinh nghiệm";
}

function buildAssignedDoctorCards(
  service: ClinicService,
  staff: StaffMember[],
  categoryLabel: string
): PublicServiceDoctorCard[] {
  return selectServiceDoctors(service, staff, categoryLabel).map((member, index) => {
    const parts = member.fullName.split(/\s+/).filter(Boolean).slice(-2);
    const initials = parts.map((part) => part[0]?.toUpperCase() ?? "").join("") || "BS";
    return {
      id: member.id,
      name: member.fullName,
      specialty: member.specialization || categoryLabel,
      experienceLabel: resolveExperienceLabel(member.fullName, index),
      availability: index % 2 === 0 ? "Hôm nay · 14:30" : "Ngày mai · 09:00",
      initials,
      avatarUrl: member.avatarUrl?.trim() || null,
      profileHref: `/doctors/${member.id}`,
      bookingHref: `/booking?service=${encodeURIComponent(service.id)}&doctor=${encodeURIComponent(member.id)}`
    };
  });
}

function buildPreparationBullets(service: ClinicService, categoryLabel: string): { body: string; bullets: string[] } {
  const key = normalizeVietnameseSearchText(`${categoryLabel} ${service.name}`);

  if (key.includes("xet nghiem") || key.includes("sinh hoa") || key.includes("mau")) {
    return {
      body: "Để chỉ số xét nghiệm đạt độ chính xác cao nhất, quý khách vui lòng tuân thủ hướng dẫn chuẩn bị trước khi lấy mẫu:",
      bullets: [
        "Nhịn ăn từ 8 – 10 giờ trước khi lấy máu (chỉ uống nước lọc tinh khiết).",
        "Tránh rượu bia, cà phê và đồ uống có đường tối thiểu 24 giờ trước giờ hẹn.",
        "Mang theo giấy tờ tùy thân, thẻ BHYT / bảo hiểm bảo lãnh và kết quả xét nghiệm cũ (nếu có).",
        "Thông báo cho điều dưỡng nếu bạn đang dùng thuốc điều trị huyết áp, tiểu đường hoặc thuốc chống đông."
      ]
    };
  }

  if (key.includes("tim mach") || key.includes("sieu am") || key.includes("hinh anh")) {
    return {
      body: "Chuẩn bị nhẹ nhàng giúp quá trình đo điện tâm đồ và siêu âm diễn ra thuận lợi, chính xác:",
      bullets: [
        "Mặc trang phục rộng rãi, thoải mái (ưu tiên áo rời) để thuận tiện thực hiện siêu âm hoặc gắn điện cực.",
        "Nghỉ ngơi thư giãn 10 – 15 phút trước khi đo huyết áp và nhịp tim; hạn chế cà phê trước 4 giờ.",
        "Mang theo đơn thuốc tim mạch/huyết áp đang dùng và kết quả siêu âm, điện tâm đồ gần nhất.",
        "Có mặt trước giờ hẹn 10 phút tại quầy ưu tiên khách đặt lịch trực tuyến."
      ]
    };
  }

  if (key.includes("nhi")) {
    return {
      body: "Chuẩn bị đầy đủ thông tin giúp bác sĩ Nhi khoa đánh giá sát tình trạng phát triển và sức khỏe của bé:",
      bullets: [
        "Mang theo sổ tiêm chủng, sổ khám bệnh cũ và biểu đồ theo dõi cân nặng/chiều cao của bé.",
        "Ghi chú thời điểm xuất hiện triệu chứng, nhiệt độ đo gần nhất và các loại thuốc bé đã dùng.",
        "Cho bé mặc quần áo thoáng nhẹ, mang theo nước uống hoặc đồ chơi nhỏ giúp bé thoải mái khi khám."
      ]
    };
  }

  if (key.includes("rang") || key.includes("nha khoa")) {
    return {
      body: "Vài lưu ý đơn giản giúp buổi khám và chăm sóc răng miệng diễn ra êm ái, an toàn:",
      bullets: [
        "Vệ sinh răng miệng nhẹ nhàng trước khi đến phòng khám; ăn nhẹ trước 1 giờ nếu có thủ thuật.",
        "Thông báo rõ tiền sử dị ứng thuốc tê, bệnh lý tim mạch hoặc đang mang thai (nếu có).",
        "Mang theo phim chụp X-quang răng hoặc hồ sơ chỉnh nha cũ để bác sĩ đối chiếu."
      ]
    };
  }

  if (key.includes("da lieu") || key.includes("soi da")) {
    return {
      body: "Giữ bề mặt da tự nhiên giúp thiết bị soi da phân tích chính xác tình trạng nang lông và sắc tố:",
      bullets: [
        "Không trang điểm hoặc thoa kem đặc trị lên vùng da cần thăm khám tối thiểu 6 giờ trước hẹn.",
        "Chụp lại ảnh tổn thương da tại thời điểm biểu hiện rõ nhất nếu triệu chứng thay đổi theo ngày.",
        "Liệt kê tên các loại mỹ phẩm, dược mỹ phẩm hoặc thuốc uống đang sử dụng gần đây."
      ]
    };
  }

  return {
    body: "Để thủ tục tiếp đón nhanh gọn và bác sĩ có đầy đủ dữ liệu đánh giá sức khỏe của bạn:",
    bullets: [
      "Mang theo CCCD/giấy tờ tùy thân, thẻ BHYT hoặc thẻ bảo hiểm sức khỏe bảo lãnh (nếu có).",
      "Chuẩn bị danh sách thuốc đang sử dụng, tiền sử dị ứng và hồ sơ khám/xét nghiệm trong 6 tháng gần nhất.",
      "Có mặt trước giờ hẹn khoảng 10 phút để được ưu tiên tiếp nhận không cần xếp hàng."
    ]
  };
}

function buildIndicationBullets(categoryLabel: string): string[] {
  return [
    `Khách hàng cần thăm khám, chẩn đoán chính xác các vấn đề thuộc nhóm ${categoryLabel}.`,
    "Người có triệu chứng kéo dài hoặc cần theo dõi diễn tiến sau đợt điều trị trước đó.",
    "Khách hàng chủ động tầm soát sức khỏe định kỳ 6 – 12 tháng/lần để phòng ngừa sớm."
  ];
}

export function findPublicServiceBySlug(services: ClinicService[], slug: string) {
  return (
    services.find(
      (service) => service.status === "active" && (toPublicServiceSlug(service) === slug || service.id === slug)
    ) ?? null
  );
}

export function buildPublicServiceDetail(service: ClinicService, staff: StaffMember[]): PublicServiceDetail {
  const categoryLabel = resolveServiceCategoryLabel(service.category, service.name);
  const preparation = buildPreparationBullets(service, categoryLabel);

  return {
    slug: toPublicServiceSlug(service),
    categoryLabel,
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    durationLabel: `${service.duration} phút`,
    doctorCountLabel: formatDoctorCount(service, staff, categoryLabel),
    imageUrl: categoryImages[service.category] ?? categoryImages.other,
    sections: [
      {
        id: "overview",
        title: "Tổng quan dịch vụ",
        body: `${service.description || "Khám lâm sàng và tư vấn chuyên sâu cùng bác sĩ chuyên khoa."} Quy trình thăm khám được chuẩn hóa giúp tối ưu thời gian chờ và theo dõi sức khỏe liền mạch trên Sổ khám bệnh điện tử.`,
        tone: "primary",
        bullets: [
          "Thăm khám 1:1 trực tiếp cùng bác sĩ chuyên khoa có chứng chỉ hành nghề.",
          "Chi phí niêm yết công khai trước khi thực hiện, không phát sinh ẩn.",
          "Tự động lưu kết quả, đơn thuốc và lịch tái khám vào Sổ khám bệnh điện tử."
        ]
      },
      {
        id: "indications",
        title: "Đối tượng chỉ định",
        body: `Dịch vụ ${service.name} được thiết kế phù hợp cho nhiều nhóm đối tượng cần chăm sóc chuyên khoa ${categoryLabel}:`,
        tone: "accent",
        bullets: buildIndicationBullets(categoryLabel)
      },
      {
        id: "preparation",
        title: "Chuẩn bị trước khi khám",
        body: preparation.body,
        tone: "secondary",
        bullets: preparation.bullets
      },
      {
        id: "procedure",
        title: "Quy trình thực hiện",
        body: `Toàn bộ quy trình được sắp xếp khép kín trong khoảng ${service.duration} phút, ưu tiên khung giờ cho khách đặt lịch trực tuyến:`,
        tone: "specialty",
        steps: [
          "Tiếp đón ưu tiên tại quầy: xuất trình mã đặt lịch, hoàn tất thủ tục trong 2 phút không cần chờ.",
          "Đo sinh hiệu cơ bản và khai thác tiền sử sức khỏe cùng điều dưỡng chuyên trách.",
          `Thăm khám lâm sàng chuyên sâu (${service.duration} phút) và thực hiện cận lâm sàng nếu được chỉ định.`,
          "Nhận giải thích kết quả rõ ràng, phác đồ chăm sóc và đồng bộ hồ sơ về Sổ khám bệnh."
        ]
      }
    ],
    pricingRows: [
      {
        label: service.name,
        subtitle: "Gói khám tiêu chuẩn · Đã gồm tư vấn phác đồ với bác sĩ",
        priceLabel: formatPublicServicePrice(service.price, service.currency),
        recommended: true
      },
      {
        label: `${service.name} nâng cao`,
        subtitle: "Bổ sung đánh giá chuyên sâu và theo dõi tái khám sau 14 ngày",
        priceLabel: formatPublicServicePrice(multiplyPrice(service, 1.3), service.currency)
      },
      {
        label: `Gói tầm soát + tư vấn chuyên sâu (${categoryLabel})`,
        subtitle: "Kết hợp cận lâm sàng mở rộng và tư vấn dinh dưỡng/phòng ngừa",
        priceLabel: formatPublicServicePrice(multiplyPrice(service, 1.6), service.currency)
      }
    ],
    relatedServices: [],
    assignedDoctors: buildAssignedDoctorCards(service, staff, categoryLabel)
  };
}

export function buildPublicRelatedServices(service: ClinicService, services: ClinicService[]): PublicServiceRelatedCard[] {
  return services
    .filter((item) => item.status === "active" && item.id !== service.id)
    .slice(0, 3)
    .map((item) => ({
      id: item.id,
      slug: toPublicServiceSlug(item),
      name: item.name,
      priceLabel: formatPublicServicePrice(item.price, item.currency),
      categoryLabel: resolveServiceCategoryLabel(item.category, item.name),
      durationLabel: `${item.duration} phút`
    }));
}
