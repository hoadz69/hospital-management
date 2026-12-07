import type { StaffMember } from "@clinic-saas/shared-types";
import {
  buildUpcomingScheduleDays,
  formatVietnameseDate,
  resolveDoctorSeedMeta,
  toLocalIsoDate,
  type ResolvedDoctorSeedMeta,
  type UpcomingScheduleDay
} from "./publicBookingV3Model";

export { resolveDoctorSeedMeta, type ResolvedDoctorSeedMeta };

export type DoctorTimelineItem = {
  period: string;
  title: string;
  organization: string;
  detail: string;
};

export type DoctorPatientReview = {
  id: string;
  author: string;
  date: string;
  rating: number;
  serviceName: string;
  comment: string;
  highlights: readonly string[];
};

export type DoctorRatingBreakdownItem = {
  stars: 5 | 4 | 3 | 2 | 1;
  percentage: number;
};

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
  avatarUrl: string | null;
  tone: string;
  experienceYears: number;
  languages: readonly string[];
  insuranceSupport: readonly string[];
  educationTimeline: readonly DoctorTimelineItem[];
  careerTimeline: readonly DoctorTimelineItem[];
  certificates: readonly string[];
  reviews: readonly DoctorPatientReview[];
  ratingBreakdown: readonly DoctorRatingBreakdownItem[];
  scheduleDays: readonly UpcomingScheduleDay[];
  earliestDay: UpcomingScheduleDay;
  earliestSlot: string;
};

export type DoctorDirectoryItem = {
  id: string;
  name: string;
  specialty: string;
  avatarUrl: string | null;
  tone: string;
  rating: string;
  ratingScore: number;
  reviewCount: number;
  experienceYears: number;
  languages: readonly string[];
  insuranceSupport: readonly string[];
  availabilityTags: readonly string[];
  hasTodaySlots: boolean;
  hasTomorrowSlots: boolean;
  quickSlotDateIso: string;
  quickSlotDateLabel: string;
  quickSlots: readonly string[];
  earliestSortOrder: number;
  initials: string;
};

export const publicDoctorProfileTabs = ["Tổng quan", "Chuyên môn", "Lịch khám", "Đánh giá"];

export const publicDoctorScheduleDays: ReadonlyArray<UpcomingScheduleDay> = buildUpcomingScheduleDays();

export function findPublicDoctorById(staff: StaffMember[], doctorId: string) {
  return (
    staff.find(
      (member) => member.status === "active" && member.role === "doctor" && member.id === doctorId
    ) ?? null
  );
}

/**
 * Xây dựng dữ liệu thẻ bác sĩ cho trang danh sách /doctors từ nguồn sự thật duy nhất
 * resolveDoctorSeedMeta(doctor) (chỉ băm theo doctor.id, không phụ thuộc index mảng).
 */
export function buildDoctorDirectoryItem(
  doctor: StaffMember,
  _index = 0,
  baseDate: Date = new Date()
): DoctorDirectoryItem {
  const meta = resolveDoctorSeedMeta(doctor, baseDate);

  const cleanedName = doctor.fullName
    .replace(/^(PGS\.?|GS\.?|TS\.?|ThS\.?|BS\.?CKII\.?|BS\.?CKI\.?|BS\.?)\s*/gi, "")
    .trim();
  const initials =
    (cleanedName || doctor.fullName)
      .split(/\s+/)
      .filter(Boolean)
      .slice(-2)
      .map((part) => part[0]?.toUpperCase() ?? "")
      .join("") || "BS";

  return {
    id: doctor.id,
    name: doctor.fullName,
    specialty: doctor.specialization || "Chuyên khoa Mắt",
    avatarUrl: doctor.avatarUrl ?? null,
    tone: meta.tone,
    rating: meta.rating,
    ratingScore: meta.ratingScore,
    reviewCount: meta.reviewCount,
    experienceYears: meta.experienceYears,
    languages: meta.languages,
    insuranceSupport: meta.insurances,
    availabilityTags: meta.availabilityTags,
    hasTodaySlots: meta.hasTodaySlots,
    hasTomorrowSlots: meta.hasTomorrowSlots,
    quickSlotDateIso: meta.earliestDay.isoDate,
    quickSlotDateLabel: meta.quickSlotDateLabel,
    quickSlots: meta.quickSlots,
    earliestSortOrder: meta.earliestSortOrder,
    initials
  };
}

function buildDoctorReviews(doctorName: string, specialty: string, baseDate: Date): DoctorPatientReview[] {
  const daysAgo = (offset: number) => {
    const date = new Date(baseDate.getFullYear(), baseDate.getMonth(), baseDate.getDate() - offset);
    return formatVietnameseDate(toLocalIsoDate(date));
  };

  const lowerSpec = specialty.toLocaleLowerCase("vi-VN");

  return [
    {
      id: "rev-1",
      author: "Chị Nguyễn Thu Hằng",
      date: daysAgo(3),
      rating: 5,
      serviceName: `Khám & tư vấn ${lowerSpec}`,
      comment: `${doctorName} thăm khám mắt rất nhẹ nhàng, hỏi kỹ tiền sử thị lực và giải thích rõ từng chỉ số chụp OCT, đo nhãn áp. Tôi đặt lịch trực tuyến trước nên tới là được vào khám ngay, không phải chờ lâu.`,
      highlights: ["Tư vấn tận tâm", "Đúng giờ hẹn", "Giải thích dễ hiểu"]
    },
    {
      id: "rev-2",
      author: "Anh Trần Quốc Bảo",
      date: daysAgo(9),
      rating: 5,
      serviceName: "Tái khám định kỳ theo phác đồ",
      comment: `Sau 2 tuần theo hướng dẫn của bác sĩ, tình trạng khô mỏi mắt và thị lực của tôi cải thiện rõ rệt. Bác sĩ dặn dò chi tiết cách nhỏ thuốc, chăm sóc mắt và lịch tái khám nên gia đình rất yên tâm.`,
      highlights: ["Phác đồ hiệu quả", "Theo dõi sát sao"]
    },
    {
      id: "rev-3",
      author: "Cô Lê Thị Thanh Mai",
      date: daysAgo(16),
      rating: 5,
      serviceName: `Tầm soát chuyên khoa ${lowerSpec}`,
      comment: `Phòng khám sạch sẽ, điều dưỡng hỗ trợ nhiệt tình. Bác sĩ kê đơn hợp lý, không lạm dụng thuốc và chủ động giải đáp hết các thắc mắc của người lớn tuổi.`,
      highlights: ["Kê đơn hợp lý", "Thân thiện với người cao tuổi", "Không gian sạch sẽ"]
    },
    {
      id: "rev-4",
      author: "Anh Phạm Hoàng Nam",
      date: daysAgo(24),
      rating: 4,
      serviceName: "Tư vấn & tầm soát thị lực tổng quát",
      comment: `Bác sĩ chuyên môn nhãn khoa vững, tư vấn kỹ càng và minh bạch chi phí trước khi chỉ định chụp OCT hay đo bản đồ giác mạc. Rất đáng tin cậy khi cần khám mắt chuyên sâu.`,
      highlights: ["Chuyên môn cao", "Chi phí minh bạch"]
    }
  ];
}

export function buildPublicDoctorProfile(doctor: StaffMember): PublicDoctorProfile {
  const specialty = doctor.specialization || "Chuyên khoa Mắt";
  const lowerSpec = specialty.toLocaleLowerCase("vi-VN");
  const now = new Date();
  const meta = resolveDoctorSeedMeta(doctor, now);
  const currentYear = now.getFullYear();
  const gradYear = currentYear - meta.experienceYears - 2;
  const specGradYear = gradYear + 3;

  return {
    id: doctor.id,
    name: doctor.fullName,
    title: doctor.fullName,
    specialty,
    rating: meta.rating,
    reviewCount: meta.reviewCount,
    bookingHref: `/booking?doctor=${doctor.id}`,
    bio: `${doctor.fullName} là bác sĩ chuyên khoa ${lowerSpec} với hơn ${meta.experienceYears} năm kinh nghiệm lâm sàng tại các cơ sở y tế tuyến cuối. Bác sĩ chú trọng thăm khám kỹ lưỡng, giải thích cặn kẽ kết quả chẩn đoán, xây dựng phác đồ cá thể hóa và đồng hành theo dõi phục hồi cho từng người bệnh.`,
    facts: [
      { label: "Kinh nghiệm lâm sàng", value: `${meta.experienceYears}+ năm` },
      { label: "Đào tạo chuyên môn", value: meta.university },
      { label: "Học vị & Chứng chỉ", value: "Chứng chỉ hành nghề Bộ Y tế" },
      { label: "Ngôn ngữ tư vấn", value: meta.languages.join(" · ") },
      { label: "Đơn vị hợp tác", value: meta.hospital },
      { label: "Thanh toán bảo hiểm", value: `Hỗ trợ ${meta.insurances.join(", ")}` }
    ],
    focusAreas: [
      specialty,
      "Tầm soát & phát hiện sớm bệnh lý mắt",
      "Kiểm soát tật khúc xạ & bảo vệ thị lực",
      "Tư vấn phác đồ nhãn khoa cá thể hóa",
      "Theo dõi phục hồi sau điều trị & phẫu thuật"
    ],
    avatarUrl: doctor.avatarUrl ?? null,
    tone: meta.tone,
    experienceYears: meta.experienceYears,
    languages: meta.languages,
    insuranceSupport: meta.insurances,
    educationTimeline: [
      {
        period: `${specGradYear - 2} – ${specGradYear}`,
        title: `Bác sĩ Chuyên khoa ${specialty}`,
        organization: meta.university,
        detail: `Hoàn thành chương trình đào tạo sau đại học chuyên sâu về chẩn đoán và điều trị các bệnh lý ${lowerSpec}.`
      },
      {
        period: `${gradYear - 6} – ${gradYear}`,
        title: "Bác sĩ Đa khoa chính quy",
        organization: meta.university,
        detail: "Tốt nghiệp loại Giỏi, tham gia nghiên cứu lâm sàng và thực hành nội trú tại bệnh viện thực hành trực thuộc."
      }
    ],
    careerTimeline: [
      {
        period: `${currentYear - 4} – Nay`,
        title: `Bác sĩ phụ trách chuyên khoa ${specialty}`,
        organization: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
        detail: "Trực tiếp thăm khám nhãn khoa, hội chẩn ca phức tạp và xây dựng quy trình theo dõi thị lực dài hạn cho người bệnh."
      },
      {
        period: `${specGradYear} – ${currentYear - 4}`,
        title: `Bác sĩ điều trị khoa ${specialty}`,
        organization: meta.hospital,
        detail: "Tham gia điều trị nội – ngoại trú, cập nhật hướng dẫn thực hành lâm sàng quốc tế mới nhất."
      }
    ],
    certificates: [
      "Chứng chỉ hành nghề khám bệnh, chữa bệnh chuyên khoa Mắt do Bộ Y tế cấp",
      `Chứng nhận đào tạo liên tục (CME) chuyên ngành ${specialty}`,
      "Chứng chỉ đọc kết quả chụp OCT võng mạc, bản đồ giác mạc & sinh hiển vi đèn khe",
      "Thành viên Hội Nhãn khoa Việt Nam & tham gia hội thảo nhãn khoa thường niên"
    ],
    reviews: buildDoctorReviews(doctor.fullName, specialty, now),
    ratingBreakdown: [
      { stars: 5, percentage: 91 },
      { stars: 4, percentage: 7 },
      { stars: 3, percentage: 2 },
      { stars: 2, percentage: 0 },
      { stars: 1, percentage: 0 }
    ],
    scheduleDays: meta.scheduleDays,
    earliestDay: meta.earliestDay,
    earliestSlot: meta.earliestSlot
  };
}
