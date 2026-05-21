import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import { formatPublicServicePrice, toPublicServiceSlug } from "./publicServicesV3Model";

export type HomepageSpecialtyCard = {
  id: string;
  icon: string;
  title: string;
  description: string;
  tone: string;
  href: string;
};

export type HomepageDoctorCard = {
  id: string;
  name: string;
  specialty: string;
  availability: string;
  href: string;
  bookingHref: string;
};

export type HomepageStep = {
  number: string;
  icon: string;
  title: string;
  description: string;
};

export type HomepageTestimonial = {
  quote: string;
  author: string;
  context: string;
};

const fallbackSpecialties: HomepageSpecialtyCard[] = [
  {
    id: "dental",
    icon: "DN",
    title: "Nha khoa",
    description: "Giam 30% thoi gian cho voi quy trinh hen ro rang.",
    tone: "tone-violet",
    href: "/services"
  },
  {
    id: "eye",
    icon: "EY",
    title: "Mat",
    description: "Kham thi luc, LASIK va theo doi can thi theo lich.",
    tone: "tone-blue",
    href: "/services"
  },
  {
    id: "skin",
    icon: "SK",
    title: "Da lieu",
    description: "Tu van dieu tri mun, tham my va cham soc da.",
    tone: "tone-peach",
    href: "/services"
  },
  {
    id: "kids",
    icon: "KD",
    title: "Nhi khoa",
    description: "Tu van dinh duong, tiem chung va theo doi phat trien.",
    tone: "tone-mint",
    href: "/services"
  },
  {
    id: "general",
    icon: "GN",
    title: "Tong quat",
    description: "Kham tong quat, xet nghiem va tu van suc khoe dinh ky.",
    tone: "tone-green",
    href: "/services"
  },
  {
    id: "women",
    icon: "WM",
    title: "San phu khoa",
    description: "Theo doi thai ky, sieu am va cham soc phu khoa.",
    tone: "tone-danger",
    href: "/services"
  }
];

const specialtyToneSequence = ["tone-violet", "tone-blue", "tone-peach", "tone-mint", "tone-green", "tone-danger"];

export const homepageTrustPartners = [
  "Benh vien Bach Mai",
  "Benh vien Viet Duc",
  "Vinmec",
  "Hong Ngoc",
  "BHYT",
  "ISO 9001"
];

export const homepageBookingSteps: HomepageStep[] = [
  {
    number: "1",
    icon: "SR",
    title: "Chon dich vu",
    description: "Chon chuyen khoa hoac dich vu phu hop voi nhu cau kham."
  },
  {
    number: "2",
    icon: "DR",
    title: "Chon bac si & lich",
    description: "Xem lich tiep nhan va khung gio gan nhat dang mo."
  },
  {
    number: "3",
    icon: "OK",
    title: "Xac nhan & den kham",
    description: "Nhan xac nhan lich hen va reminder truoc gio kham."
  }
];

export const homepageTestimonials: HomepageTestimonial[] = [
  {
    quote: "Bac si tan tam, giai thich ro quy trinh. Dat lich online rat tien.",
    author: "Chi Mai Lan",
    context: "Nha khoa"
  },
  {
    quote: "Toi dat lich trong 2 phut, den dung gio va khong phai cho lau.",
    author: "Anh Tuan Anh",
    context: "Kham tong quat"
  },
  {
    quote: "Reminder truoc lich kham giup gia dinh toi khong bi lo hen.",
    author: "Chi Ha Phuong",
    context: "Nhi khoa"
  }
];

export const homepagePaymentPartners = ["BHYT", "Bao Viet", "Manulife", "Prudential", "MoMo", "ZaloPay"];

export const homepageFaqItems = [
  {
    question: "Dat lich online can dat coc khong?",
    answer: "Khong can dat coc. Phong kham se xac nhan lai lich qua dien thoai hoac tin nhan."
  },
  {
    question: "Toi co dung duoc BHYT khong?",
    answer: "Mot so dich vu ho tro BHYT hoac bao hiem tu nhan tuy goi kham va chinh sach phong kham."
  },
  {
    question: "Co the huy hoac doi lich da dat khong?",
    answer: "Co. Ban co the lien he phong kham de doi lich truoc gio hen."
  },
  {
    question: "Phong kham co nhan tre em khong?",
    answer: "Co. Lich nhi khoa va tiem chung duoc tiep nhan theo khung gio rieng."
  }
];

export function buildHomepageSpecialtyCards(services: ClinicService[]): HomepageSpecialtyCard[] {
  const activeServices = services.filter((service) => service.status === "active").slice(0, 6);
  if (activeServices.length === 0) {
    return fallbackSpecialties;
  }

  return activeServices.map((service, index) => ({
    id: service.id,
    icon: service.name.slice(0, 2).toUpperCase(),
    title: service.name,
    description: `${formatPublicServicePrice(service.price, service.currency)} · ${service.duration} phut · ${service.description}`,
    tone: specialtyToneSequence[index % specialtyToneSequence.length],
    href: `/services/${toPublicServiceSlug(service)}`
  }));
}

export function buildHomepageDoctorCards(staff: StaffMember[], _settings?: WebsiteSettings): HomepageDoctorCard[] {
  return staff
    .filter((member) => member.status === "active" && member.role === "doctor")
    .slice(0, 4)
    .map((member, index) => ({
      id: member.id,
      name: member.fullName,
      specialty: member.specialization || "Bac si da khoa",
      availability: index % 2 === 0 ? "Hom nay 14:30" : "Mai 09:00",
      href: "/doctors",
      bookingHref: `/booking?doctor=${member.id}`
    }));
}
