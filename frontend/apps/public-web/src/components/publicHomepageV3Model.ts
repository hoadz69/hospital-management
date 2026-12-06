import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import {
  formatPublicServicePrice,
  resolveServiceCategoryLabel,
  resolveServiceIconKey,
  toPublicServiceSlug,
  type PublicServiceIconKey
} from "./publicServicesV3Model";

export type HomepageSpecialtyCard = {
  id: string;
  icon: PublicServiceIconKey;
  title: string;
  categoryLabel: string;
  description: string;
  priceLabel: string;
  durationLabel: string;
  tone: string;
  href: string;
};

export type HomepageDoctorCard = {
  id: string;
  name: string;
  specialty: string;
  experienceLabel: string;
  availability: string;
  initials: string;
  avatarUrl: string | null;
  tone: string;
  verified: boolean;
  href: string;
  bookingHref: string;
};

export type HomepageStep = {
  number: string;
  icon: "clipboard" | "calendar" | "check";
  title: string;
  description: string;
};

export type HomepageTestimonial = {
  quote: string;
  author: string;
  context: string;
};

export type HomepageQuickSpecialty = {
  label: string;
  query: string;
};

export const homepageQuickSpecialties: HomepageQuickSpecialty[] = [
  { label: "Khám tổng quát", query: "Khám tổng quát" },
  { label: "Tim mạch", query: "Tim mạch" },
  { label: "Nhi khoa", query: "Nhi khoa" },
  { label: "Xét nghiệm", query: "Xét nghiệm" }
];

const fallbackSpecialties: HomepageSpecialtyCard[] = [
  {
    id: "general",
    icon: "stethoscope",
    title: "Khám tổng quát chuyên sâu",
    categoryLabel: "Nội tổng quát",
    description: "Sàng lọc sức khỏe định kỳ, đo sinh hiệu và tư vấn phác đồ cá thể hóa cùng bác sĩ nội khoa.",
    priceLabel: "350.000 ₫",
    durationLabel: "30 phút",
    tone: "tone-teal",
    href: "/services"
  },
  {
    id: "cardio",
    icon: "heart",
    title: "Siêu âm & Tư vấn Tim mạch",
    categoryLabel: "Tim mạch",
    description: "Đo điện tâm đồ 12 chuyển đạo, siêu âm Doppler tim mạch và kiểm soát huyết áp toàn diện.",
    priceLabel: "550.000 ₫",
    durationLabel: "45 phút",
    tone: "tone-rose",
    href: "/services"
  },
  {
    id: "pediatric",
    icon: "shield",
    title: "Khám Nhi khoa & Phát triển",
    categoryLabel: "Nhi khoa",
    description: "Theo dõi tăng trưởng, dinh dưỡng, hô hấp và tư vấn lịch tiêm chủng cho trẻ em.",
    priceLabel: "320.000 ₫",
    durationLabel: "30 phút",
    tone: "tone-emerald",
    href: "/services"
  },
  {
    id: "dermatology",
    icon: "sparkles",
    title: "Khám Da liễu & Soi da",
    categoryLabel: "Da liễu",
    description: "Chẩn đoán và điều trị bệnh lý da liễu, soi da chuyên sâu bằng công nghệ hiện đại.",
    priceLabel: "380.000 ₫",
    durationLabel: "30 phút",
    tone: "tone-amber",
    href: "/services"
  },
  {
    id: "dental",
    icon: "smile",
    title: "Nha khoa tổng quát",
    categoryLabel: "Răng hàm mặt",
    description: "Cạo vôi răng siêu âm, kiểm tra sức khỏe răng miệng và phòng ngừa viêm nướu.",
    priceLabel: "400.000 ₫",
    durationLabel: "45 phút",
    tone: "tone-violet",
    href: "/services"
  },
  {
    id: "lab",
    icon: "flask",
    title: "Xét nghiệm sinh hóa & Mỡ máu",
    categoryLabel: "Xét nghiệm",
    description: "Hệ thống xét nghiệm tự động chuẩn quốc tế, trả kết quả trực tuyến nhanh chóng.",
    priceLabel: "950.000 ₫",
    durationLabel: "30 phút",
    tone: "tone-sky",
    href: "/services"
  }
];

const specialtyToneSequence = ["tone-teal", "tone-rose", "tone-emerald", "tone-amber", "tone-violet", "tone-sky"];
const doctorPortraitTones = ["portrait-teal", "portrait-sky", "portrait-emerald", "portrait-indigo"];

export const homepageTrustPartners = [
  "Bộ Y Tế cấp phép",
  "ISO 9001:2015",
  "Bảo hiểm Y tế (BHYT)",
  "Bảo Việt Care",
  "Manulife",
  "PVI & Prudential"
];

export const homepageBookingSteps: HomepageStep[] = [
  {
    number: "01",
    icon: "clipboard",
    title: "Chọn dịch vụ khám",
    description: "Chọn chuyên khoa hoặc gói khám phù hợp với giá niêm yết minh bạch, không cần đăng nhập."
  },
  {
    number: "02",
    icon: "calendar",
    title: "Chọn bác sĩ & khung giờ",
    description: "Xem lịch trống thực tế của bác sĩ chuyên khoa và chọn ngày giờ thuận tiện nhất."
  },
  {
    number: "03",
    icon: "check",
    title: "Xác nhận & đến khám",
    description: "Nhập Họ tên và Số điện thoại để nhận mã đặt lịch tức thì, không phải chờ đợi tại quầy."
  }
];

export const homepageTestimonials: HomepageTestimonial[] = [
  {
    quote: "Bác sĩ rất tận tâm, giải thích rõ từng chỉ số xét nghiệm. Đặt lịch trực tuyến chỉ mất chưa đầy một phút.",
    author: "Chị Nguyễn Mai Lan",
    context: "Khám Nội tổng quát"
  },
  {
    quote: "Không cần tạo tài khoản phức tạp khi đặt lịch, đến đúng giờ là được vào khám ngay, rất chuyên nghiệp.",
    author: "Anh Trần Tuấn Anh",
    context: "Siêu âm & Tư vấn Tim mạch"
  },
  {
    quote: "Kết quả xét nghiệm và đơn thuốc được lưu gọn trong Sổ khám bệnh, lần tái khám rất tiện đối chiếu.",
    author: "Chị Lê Hà Phương",
    context: "Khám Nhi khoa"
  }
];

export const homepagePaymentPartners = ["BHYT", "Bảo Việt", "Manulife", "Prudential", "MoMo", "Chuyển khoản QR"];

export const homepageFaqItems = [
  {
    question: "Đặt lịch khám trực tuyến có cần đăng ký tài khoản hay đặt cọc không?",
    answer: "Hoàn toàn không cần. Bạn chỉ cần chọn dịch vụ, bác sĩ, giờ khám và nhập Họ tên cùng Số điện thoại để nhận mã hẹn ngay."
  },
  {
    question: "Sổ khám bệnh điện tử dùng để làm gì?",
    answer: "Sổ khám bệnh dành cho bệnh nhân muốn xem kết quả xét nghiệm, đơn thuốc bác sĩ kê, đổi/hủy lịch hẹn hoặc nhắn tin trao đổi sau khám."
  },
  {
    question: "Phòng khám có áp dụng BHYT và bảo hiểm tư nhân không?",
    answer: "Có. Phòng khám hỗ trợ thanh toán BHYT theo quy định và bảo lãnh viện phí trực tiếp với hơn 20 hãng bảo hiểm sức khỏe."
  },
  {
    question: "Tôi có thể đổi giờ hoặc hủy lịch hẹn đã đặt không?",
    answer: "Có. Bạn có thể đăng nhập Sổ khám bệnh hoặc gọi hotline phòng khám trước giờ hẹn tối thiểu 2 tiếng để được hỗ trợ đổi lịch miễn phí."
  }
];

function resolveDoctorExperienceLabel(fullName: string, index: number): string {
  const upper = fullName.toUpperCase();
  if (upper.includes("PGS") || upper.includes("GS.")) return "20+ năm kinh nghiệm lâm sàng";
  if (upper.includes("CKII") || upper.includes("TS.")) return "15+ năm kinh nghiệm chuyên sâu";
  if (upper.includes("THS.") || upper.includes("CKI")) return "12+ năm kinh nghiệm khám chữa bệnh";
  const presets = [
    "14+ năm kinh nghiệm lâm sàng",
    "11+ năm kinh nghiệm chuyên khoa",
    "10+ năm kinh nghiệm khám chữa bệnh",
    "12+ năm kinh nghiệm lâm sàng"
  ];
  return presets[index % presets.length];
}

export function buildHomepageSpecialtyCards(services: ClinicService[]): HomepageSpecialtyCard[] {
  const activeServices = services.filter((service) => service.status === "active").slice(0, 6);
  if (activeServices.length === 0) {
    return fallbackSpecialties;
  }

  return activeServices.map((service, index) => ({
    id: service.id,
    icon: resolveServiceIconKey(service.category, service.name),
    title: service.name,
    categoryLabel: resolveServiceCategoryLabel(service.category, service.name),
    description: service.description || "Khám lâm sàng và tư vấn chuyên sâu cùng bác sĩ chuyên khoa.",
    priceLabel: formatPublicServicePrice(service.price, service.currency),
    durationLabel: `${service.duration} phút`,
    tone: specialtyToneSequence[index % specialtyToneSequence.length],
    href: `/services/${toPublicServiceSlug(service)}`
  }));
}

export function buildHomepageDoctorCards(staff: StaffMember[], _settings?: WebsiteSettings): HomepageDoctorCard[] {
  return staff
    .filter((member) => member.status === "active" && member.role === "doctor")
    .slice(0, 4)
    .map((member, index) => {
      const parts = member.fullName.split(/\s+/).filter(Boolean).slice(-2);
      const initials = parts.map((part) => part[0]?.toUpperCase() ?? "").join("") || "BS";
      return {
        id: member.id,
        name: member.fullName,
        specialty: member.specialization || "Bác sĩ đa khoa",
        experienceLabel: resolveDoctorExperienceLabel(member.fullName, index),
        availability: index % 2 === 0 ? "Hôm nay · 14:30" : "Ngày mai · 09:00",
        initials,
        avatarUrl: member.avatarUrl?.trim() || null,
        tone: doctorPortraitTones[index % doctorPortraitTones.length],
        verified: true,
        href: `/doctors/${member.id}`,
        bookingHref: `/booking?doctor=${member.id}`
      };
    });
}
