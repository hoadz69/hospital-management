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

export const publicDoctorProfileTabs = ["Tổng quan", "Chuyên môn", "Lịch khám", "Đánh giá"];

export const publicDoctorScheduleDays = [
  { label: "Thứ 2", date: "12/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "Thứ 3", date: "13/05", slots: ["09:00", "14:30"] },
  { label: "Thứ 4", date: "14/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "Thứ 5", date: "15/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "Thứ 6", date: "16/05", slots: ["09:00", "14:00", "16:30"] },
  { label: "Thứ 7", date: "17/05", slots: ["09:00", "14:00"] },
  { label: "Chủ nhật", date: "18/05", slots: ["09:00"] }
];

export function findPublicDoctorById(staff: StaffMember[], doctorId: string) {
  return (
    staff.find(
      (member) => member.status === "active" && member.role === "doctor" && member.id === doctorId
    ) ?? null
  );
}

export function buildPublicDoctorProfile(doctor: StaffMember): PublicDoctorProfile {
  const specialty = doctor.specialization || "Bác sĩ đa khoa";

  return {
    id: doctor.id,
    name: doctor.fullName,
    title: doctor.fullName,
    specialty,
    rating: "4.9",
    reviewCount: 184,
    bookingHref: `/booking?doctor=${doctor.id}`,
    bio: `${doctor.fullName} là bác sĩ chuyên khoa ${specialty.toLocaleLowerCase("vi-VN")} với hơn 12 năm kinh nghiệm lâm sàng. Bác sĩ luôn chú trọng giải thích cặn kẽ chẩn đoán, phác đồ điều trị và hướng dẫn theo dõi sau khám cho từng người bệnh.`,
    facts: [
      { label: "Kinh nghiệm lâm sàng", value: "12+ năm" },
      { label: "Đào tạo chuyên môn", value: "ĐH Y Dược TP.HCM" },
      { label: "Học vị & Chứng chỉ", value: "Chứng chỉ hành nghề Bộ Y Tế" },
      { label: "Ngôn ngữ tư vấn", value: "Tiếng Việt · Tiếng Anh" },
      { label: "Đơn vị hợp tác", value: "Hệ thống Bệnh viện tuyến cuối" },
      { label: "Thanh toán bảo hiểm", value: "Hỗ trợ BHYT & Bảo hiểm tư nhân" }
    ],
    focusAreas: [
      specialty,
      "Tầm soát & phòng ngừa sớm",
      "Theo dõi bệnh lý mạn tính",
      "Tư vấn phác đồ cá thể hóa"
    ]
  };
}
