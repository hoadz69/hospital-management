import type { StaffMember } from "@clinic-saas/shared-types";

export type PublicDoctorProfile = {
  id: string;
  name: string;
  title: string;
  specialty: string;
  rating: string;
  reviewCount: number;
  bookingHref: string;
  bio: string;
  facts: ReadonlyArray<{ label: string; value: string }>;
  focusAreas: ReadonlyArray<string>;
};

export const publicDoctorProfileTabs = ["Tong quan", "Chuyen mon", "Lich kham", "Danh gia"];

export const publicDoctorScheduleDays = [
  { label: "T2", date: "12/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "T3", date: "13/05", slots: ["09:00"] },
  { label: "T4", date: "14/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "T5", date: "15/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "T6", date: "16/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "T7", date: "17/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "CN", date: "18/05", slots: ["09:00", "14:00", "16:30"] }
];

export function findPublicDoctorById(staff: StaffMember[], doctorId: string) {
  return staff.find((member) =>
    member.status === "active" && member.role === "doctor" && member.id === doctorId
  ) ?? null;
}

export function buildPublicDoctorProfile(doctor: StaffMember): PublicDoctorProfile {
  const specialty = doctor.specialization || "Bac si da khoa";

  return {
    id: doctor.id,
    name: doctor.fullName,
    title: `${doctor.fullName}, CK II`,
    specialty,
    rating: "4.9",
    reviewCount: 184,
    bookingHref: `/booking?doctor=${doctor.id}`,
    bio: `${doctor.fullName} la bac si ${specialty.toLocaleLowerCase("vi-VN")} voi 12 nam kinh nghiem. Bac si uu tien giai thich ro chan doan, ke hoach dieu tri va cac buoc theo doi sau kham cho tung benh nhan.`,
    facts: [
      { label: "Nam kinh nghiem", value: "12 nam" },
      { label: "Tot nghiep", value: "DH Y Duoc TP.HCM 2012" },
      { label: "Hoc vi", value: "Tien si chuyen khoa (Phap 2018)" },
      { label: "Ngon ngu", value: "Viet · Anh · Phap" },
      { label: "Benh vien hop tac", value: "Tam Duc · Vinmec" },
      { label: "BHYT chap nhan", value: "Co" }
    ],
    focusAreas: [
      specialty,
      "Can thiep chuyen sau",
      "Theo doi dinh ky",
      "Tang huyet ap kho kiem soat"
    ]
  };
}
