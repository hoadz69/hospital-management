import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  formatPublicServicePrice,
  normalizeVietnameseSearchText,
  resolveServiceCategoryLabel,
  resolveServiceIconKey,
  type PublicServiceIconKey
} from "./publicServicesV3Model";

export type BookingStepDefinition = {
  id: "service" | "doctor" | "time" | "patient" | "confirm";
  label: string;
};

export type BookingQuickStepDefinition = {
  step: 1 | 2 | 3;
  id: "service" | "schedule" | "confirm";
  label: string;
  helper: string;
};

export type BookingSpecialtyCard = {
  id: string;
  name: string;
  category: string;
  categoryLabel: string;
  description: string;
  icon: PublicServiceIconKey;
  tone: string;
  durationLabel: string;
  priceLabel: string;
  priceValue: number;
};

export type BookingDoctorCard = {
  id: string;
  name: string;
  specialty: string;
  ratingLabel: string;
  ratingScore: number;
  reviewCount: number;
  experienceYears: number;
  nextSlot: string;
  hasTodaySlot: boolean;
  avatarUrl: string | null;
  initials: string;
  tone: string;
  assignedServices: string[];
};

export type BookingSummaryRow = {
  label: string;
  value: string;
  strong?: boolean;
};

export type BookingManagementAction = "reschedule" | "cancel";

export type BookingManagementRequestDraft = {
  action: BookingManagementAction;
  actionLabel: string;
  appointmentId: string;
  requestedSlot?: string;
  cancelReason?: string;
  patientPhoneMasked: string;
  status: "recorded";
};

export type UpcomingScheduleDay = {
  isoDate: string;
  label: string;
  shortWeekday: string;
  date: string;
  fullDate: string;
  morningSlots: readonly string[];
  afternoonSlots: readonly string[];
  slots: readonly string[];
  unavailableSlots: readonly string[];
};

export type StoredPublicBookingStatus = "confirmed" | "rescheduled" | "cancelled";

export type StoredPublicBooking = {
  id: string;
  patientName: string;
  patientPhone: string;
  serviceId: string;
  serviceName: string;
  doctorId: string;
  doctorName: string;
  date: string;
  time: string;
  priceLabel: string;
  usesInsurance: boolean;
  notes: string;
  status: StoredPublicBookingStatus;
  cancelReason?: string;
  updatedAt: string;
};

export const PUBLIC_RECENT_BOOKINGS_STORAGE_KEY = "clinicos_public_recent_bookings";

export const bookingStepDefinitions = [
  { id: "service", label: "Dịch vụ" },
  { id: "doctor", label: "Bác sĩ" },
  { id: "time", label: "Thời gian" },
  { id: "patient", label: "Thông tin" },
  { id: "confirm", label: "Xác nhận" }
] as const satisfies readonly BookingStepDefinition[];

export const bookingQuickSteps = [
  { step: 1, id: "service", label: "Chọn dịch vụ", helper: "Chuyên khoa & mức giá minh bạch" },
  { step: 2, id: "schedule", label: "Chọn bác sĩ & giờ khám", helper: "Lịch trống theo ngày thực tế" },
  { step: 3, id: "confirm", label: "Thông tin & Xác nhận", helper: "Không cần đăng nhập tài khoản" }
] as const satisfies readonly BookingQuickStepDefinition[];

const categoryToneMap: Record<string, string> = {
  general: "teal",
  specialist: "rose",
  dental: "violet",
  dermatology: "amber",
  nutrition: "emerald",
  rehabilitation: "sky",
  laboratory: "teal",
  imaging: "sky",
  other: "teal"
};

const doctorTones = ["teal", "sky", "emerald", "violet", "amber", "rose"] as const;

const doctorUniversities = [
  "Đại học Y Dược TP. Hồ Chí Minh",
  "Đại học Y Hà Nội",
  "Đại học Y khoa Phạm Ngọc Thạch",
  "Đại học Y Dược Huế"
] as const;

const doctorPartnerHospitals = [
  "Bệnh viện Chợ Rẫy & Hệ thống Bệnh viện tuyến cuối",
  "Bệnh viện Đại học Y Dược TP.HCM",
  "Bệnh viện Nhân Dân 115",
  "Bệnh viện Từ Dũ & Hệ thống Sản – Nhi tuyến đầu"
] as const;

export type ResolvedDoctorSeedMeta = {
  seed: number;
  seedOffset: number;
  tone: string;
  experienceYears: number;
  ratingScore: number;
  rating: string;
  reviewCount: number;
  languages: readonly string[];
  insurances: readonly string[];
  insuranceSupport: readonly string[];
  hasTodaySlots: boolean;
  hasTomorrowSlots: boolean;
  availabilityTags: readonly string[];
  university: string;
  hospital: string;
  scheduleDays: readonly UpcomingScheduleDay[];
  earliestDay: UpcomingScheduleDay;
  earliestSlot: string;
  quickSlots: readonly string[];
  quickSlotDateLabel: string;
  nextSlot: string;
  earliestSortOrder: number;
};

const vietnameseWeekdays = ["Chủ nhật", "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7"] as const;
const vietnameseShortWeekdays = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"] as const;

const standardMorningSlots = ["08:00", "08:30", "09:00", "09:30", "10:00", "10:30", "11:00"] as const;
const standardAfternoonSlots = ["14:00", "14:30", "15:00", "15:30", "16:00", "16:30"] as const;
const sundayMorningSlots = ["08:30", "09:00", "09:30", "10:00", "10:30"] as const;
const sundayAfternoonSlots = ["14:00", "14:30", "15:00"] as const;

function hashStableKey(input: string): number {
  let hash = 0;
  for (let index = 0; index < input.length; index += 1) {
    hash = (hash * 31 + input.charCodeAt(index)) >>> 0;
  }
  return hash;
}

/**
 * Chuyển đổi đối tượng Date sang chuỗi ngày cục bộ YYYY-MM-DD (không lệch múi giờ UTC).
 */
export function toLocalIsoDate(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

/**
 * Phân tích chuỗi ngày YYYY-MM-DD về mốc 00:00 giờ địa phương.
 */
export function parseLocalIsoDate(isoDate: string): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoDate.trim());
  if (!match) {
    return null;
  }
  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  const parsed = new Date(year, month - 1, day);
  if (
    parsed.getFullYear() !== year
    || parsed.getMonth() !== month - 1
    || parsed.getDate() !== day
  ) {
    return null;
  }
  return parsed;
}

/**
 * Định dạng chuỗi YYYY-MM-DD sang DD/MM/YYYY chuẩn Việt Nam.
 */
export function formatVietnameseDate(isoDate: string): string {
  const parsed = parseLocalIsoDate(isoDate);
  if (!parsed) {
    return isoDate.trim();
  }
  const day = String(parsed.getDate()).padStart(2, "0");
  const month = String(parsed.getMonth() + 1).padStart(2, "0");
  const year = parsed.getFullYear();
  return `${day}/${month}/${year}`;
}

/**
 * Định dạng chuỗi YYYY-MM-DD sang DD/MM ngắn gọn.
 */
export function formatVietnameseShortDate(isoDate: string): string {
  const parsed = parseLocalIsoDate(isoDate);
  if (!parsed) {
    return isoDate.trim();
  }
  const day = String(parsed.getDate()).padStart(2, "0");
  const month = String(parsed.getMonth() + 1).padStart(2, "0");
  return `${day}/${month}`;
}

/**
 * Định dạng chuỗi YYYY-MM-DD sang đầy đủ thứ và ngày: "Thứ 2, 07/12/2026".
 */
export function formatVietnameseFullDate(isoDate: string): string {
  const parsed = parseLocalIsoDate(isoDate);
  if (!parsed) {
    return isoDate.trim();
  }
  const weekday = vietnameseWeekdays[parsed.getDay()];
  return `${weekday}, ${formatVietnameseDate(isoDate)}`;
}

/**
 * Khởi tạo danh sách ngày khám thực tế theo giờ địa phương từ hôm nay.
 */
export function buildUpcomingScheduleDays(
  baseDate: Date = new Date(),
  count = 7,
  seedOffset = 0
): UpcomingScheduleDay[] {
  const anchor = new Date(baseDate.getFullYear(), baseDate.getMonth(), baseDate.getDate());
  const days: UpcomingScheduleDay[] = [];

  for (let index = 0; index < count; index += 1) {
    const current = new Date(anchor.getFullYear(), anchor.getMonth(), anchor.getDate() + index);
    const isoDate = toLocalIsoDate(current);
    const dayOfWeek = current.getDay();
    const isSunday = dayOfWeek === 0;

    const allMorning = isSunday ? [...sundayMorningSlots] : [...standardMorningSlots];
    const allAfternoon = isSunday ? [...sundayAfternoonSlots] : [...standardAfternoonSlots];

    const unavailableSet = new Set<string>();
    const morningUnavailableIdx = (index + seedOffset + 2) % allMorning.length;
    unavailableSet.add(allMorning[morningUnavailableIdx]);
    if (!isSunday) {
      const afternoonUnavailableIdx = (index + seedOffset + 3) % allAfternoon.length;
      unavailableSet.add(allAfternoon[afternoonUnavailableIdx]);
    }

    const availableSlots = [...allMorning, ...allAfternoon].filter((slot) => !unavailableSet.has(slot));
    const label = index === 0 ? "Hôm nay" : index === 1 ? "Ngày mai" : vietnameseWeekdays[dayOfWeek];
    const shortWeekday = index === 0 ? "Hôm nay" : index === 1 ? "Ngày mai" : vietnameseShortWeekdays[dayOfWeek];

    days.push({
      isoDate,
      label,
      shortWeekday,
      date: formatVietnameseShortDate(isoDate),
      fullDate: formatVietnameseFullDate(isoDate),
      morningSlots: allMorning,
      afternoonSlots: allAfternoon,
      slots: availableSlots,
      unavailableSlots: Array.from(unavailableSet)
    });
  }

  return days;
}

export function formatBookingPrice(value: number, currency: string) {
  return formatPublicServicePrice(value, currency);
}

export function maskBookingPhone(phone: string) {
  const digits = phone.replace(/\D/g, "");
  if (digits.length < 7) return phone;

  return `${digits.slice(0, 4)}***${digits.slice(-3)}`;
}

export function validateVietnamesePhone(phone: string): {
  valid: boolean;
  normalized: string;
  message: string;
} {
  const trimmed = phone.trim();
  if (!trimmed) {
    return {
      valid: false,
      normalized: "",
      message: "Vui lòng nhập số điện thoại để nhận mã xác nhận lịch hẹn."
    };
  }

  let digits = trimmed.replace(/[\s.-]/g, "");
  if (digits.startsWith("+84")) {
    digits = `0${digits.slice(3)}`;
  } else if (digits.startsWith("84") && digits.length >= 10) {
    digits = `0${digits.slice(2)}`;
  }

  if (!/^0\d{9,10}$/.test(digits)) {
    return {
      valid: false,
      normalized: digits,
      message: "Số điện thoại Việt Nam cần bắt đầu bằng số 0 và gồm 10–11 chữ số."
    };
  }

  return { valid: true, normalized: digits, message: "" };
}

/**
 * Kiểm tra bác sĩ có đúng chuyên khoa hoặc được phân công dịch vụ đang chọn hay không.
 */
export function doesDoctorMatchService(
  doctor: Pick<StaffMember, "specialization" | "assignedServices">,
  service: Pick<ClinicService, "id" | "category" | "name"> | null | undefined
): boolean {
  if (!service) {
    return false;
  }

  if (Array.isArray(doctor.assignedServices) && doctor.assignedServices.includes(service.id)) {
    return true;
  }

  const normalizedSpec = normalizeVietnameseSearchText(doctor.specialization || "");
  if (!normalizedSpec) {
    return false;
  }

  const categoryLabel = normalizeVietnameseSearchText(resolveServiceCategoryLabel(service.category, service.name));
  const normalizedServiceName = normalizeVietnameseSearchText(service.name);

  if (categoryLabel && (normalizedSpec.includes(categoryLabel) || categoryLabel.includes(normalizedSpec))) {
    return true;
  }

  const keywordGroups = [
    ["noi tong quat", "tong quat", "da khoa", "noi khoa"],
    ["tim mach", "huyet ap", "dien tam do"],
    ["nha khoa", "rang ham mat", "rang"],
    ["da lieu", "tham my da", "soi da"],
    ["nhi khoa", "tre em", "tiem chung"],
    ["san phu khoa", "san khoa", "phu khoa"],
    ["tai mui hong", "tmh"],
    ["dinh duong", "noi tiet"],
    ["xet nghiem", "sinh hoa"],
    ["chan doan hinh anh", "sieu am", "x-quang"],
    ["vat ly tri lieu", "phuc hoi"]
  ];

  return keywordGroups.some(
    (group) =>
      group.some((kw) => normalizedSpec.includes(kw))
      && group.some((kw) => normalizedServiceName.includes(kw) || categoryLabel.includes(kw))
  );
}

export function toBookingSpecialtyCards(services: ClinicService[]): BookingSpecialtyCard[] {
  return services
    .filter((service) => service.status === "active")
    .map((service) => ({
      id: service.id,
      name: service.name || "Khám tổng quát",
      category: service.category,
      categoryLabel: resolveServiceCategoryLabel(service.category, service.name),
      description: service.description || "Khám và tư vấn trực tiếp cùng bác sĩ chuyên khoa.",
      icon: resolveServiceIconKey(service.category, service.name),
      tone: categoryToneMap[service.category] ?? "teal",
      durationLabel: `${service.duration} phút`,
      priceLabel: formatBookingPrice(service.price, service.currency),
      priceValue: Number.isFinite(service.price) ? service.price : 0
    }));
}

/**
 * Nguồn sự thật duy nhất (chỉ băm theo doctor.id, không phụ thuộc index mảng)
 * cho metadata, đánh giá, bảo hiểm và lịch khám trống 7 ngày của mỗi bác sĩ.
 */
export function resolveDoctorSeedMeta(
  doctor: Pick<StaffMember, "id" | "fullName">,
  baseDate: Date = new Date()
): ResolvedDoctorSeedMeta {
  const key = (doctor.id || "").trim() || (doctor.fullName || "").trim() || "doctor";
  const seed = hashStableKey(key);
  const seedOffset = seed % 5;
  const tone = doctorTones[seed % doctorTones.length];
  const experienceYears = 7 + (seed % 12); // 7 -> 18 năm (bao phủ >5, >10, >15 năm)
  const ratingPool = [4.8, 4.9, 4.9, 5.0] as const;
  const ratingScore = ratingPool[seed % ratingPool.length];
  const rating = ratingScore.toFixed(1);
  const reviewCount = 124 + (seed % 156);

  const languages: string[] = ["Tiếng Việt"];
  if (seed % 3 !== 2) {
    languages.push("Tiếng Anh");
  }

  const insurances: string[] = [];
  if (seed % 4 !== 3) {
    insurances.push("BHYT");
  }
  if (seed % 3 !== 1) {
    insurances.push("Bảo Việt");
  }
  if (seed % 2 === 0 || insurances.length === 0) {
    insurances.push("Manulife");
  }
  if (!insurances.includes("BHYT") && insurances.length < 2) {
    insurances.unshift("BHYT");
  }

  const hasTodaySlots = seed % 3 !== 2;
  const hasTomorrowSlots = true;
  const availabilityTags = [
    ...(hasTodaySlots ? ["Hôm nay"] : []),
    "Ngày mai",
    "Trong tuần này"
  ];

  const scheduleDays = buildUpcomingScheduleDays(baseDate, 7, seedOffset);
  const earliestDay = hasTodaySlots ? scheduleDays[0] : scheduleDays[1];
  const quickSlots = earliestDay.slots.slice(0, 4);
  const earliestSlot = quickSlots[0] ?? "09:00";
  const quickSlotDateLabel = hasTodaySlots
    ? `Hôm nay (${earliestDay.date})`
    : `Ngày mai (${earliestDay.date})`;
  const nextSlot = `${quickSlotDateLabel} · ${earliestSlot}`;

  const [hour, minute] = earliestSlot.split(":").map(Number);
  const earliestSortOrder = (hasTodaySlots ? 0 : 24 * 60) + (hour || 9) * 60 + (minute || 0);

  return {
    seed,
    seedOffset,
    tone,
    experienceYears,
    ratingScore,
    rating,
    reviewCount,
    languages,
    insurances,
    insuranceSupport: insurances,
    hasTodaySlots,
    hasTomorrowSlots,
    availabilityTags,
    university: doctorUniversities[seed % doctorUniversities.length],
    hospital: doctorPartnerHospitals[(seed + 1) % doctorPartnerHospitals.length],
    scheduleDays,
    earliestDay,
    earliestSlot,
    quickSlots,
    quickSlotDateLabel,
    nextSlot,
    earliestSortOrder
  };
}

export function toBookingDoctorCards(doctors: StaffMember[]): BookingDoctorCard[] {
  const now = new Date();

  return doctors
    .filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
    .map((doctor) => {
      const meta = resolveDoctorSeedMeta(doctor, now);
      const cleanedName = doctor.fullName
        .replace(/^(PGS\.?|GS\.?|TS\.?|ThS\.?|BS\.?CKII\.?|BS\.?CKI\.?|BS\.?)\s*/gi, "")
        .trim();

      return {
        id: doctor.id,
        name: doctor.fullName,
        specialty: doctor.specialization || "Bác sĩ đa khoa",
        ratingLabel: `${meta.rating} (${meta.reviewCount} đánh giá)`,
        ratingScore: meta.ratingScore,
        reviewCount: meta.reviewCount,
        experienceYears: meta.experienceYears,
        nextSlot: meta.nextSlot,
        hasTodaySlot: meta.hasTodaySlots,
        avatarUrl: doctor.avatarUrl ?? null,
        initials:
          (cleanedName || doctor.fullName)
            .split(/\s+/)
            .filter(Boolean)
            .slice(-2)
            .map((part) => part[0])
            .join("")
            .toUpperCase() || "BS",
        tone: meta.tone,
        assignedServices: Array.isArray(doctor.assignedServices) ? doctor.assignedServices : []
      };
    });
}

export function buildBookingSummaryRows(input: {
  service: ClinicService | null | undefined;
  doctor: StaffMember | null | undefined;
  selectedDate: string;
  selectedTime: string;
  patientName: string;
  patientPhone: string;
  usesInsurance: boolean;
}): BookingSummaryRow[] {
  const serviceName = input.service?.name ?? "Chưa chọn";
  const doctorName = input.doctor?.fullName ?? "Chưa chọn";
  const price = input.service ? formatBookingPrice(input.service.price, input.service.currency) : "Chưa chọn";

  const formattedDate = input.selectedDate ? formatVietnameseDate(input.selectedDate) : "";
  const dateTimeValue =
    formattedDate && input.selectedTime
      ? `${input.selectedTime} · ${formattedDate}`
      : formattedDate
        ? `${formattedDate} · Chưa chọn giờ`
        : "Chưa chọn";

  const trimmedName = input.patientName.trim();
  const trimmedPhone = input.patientPhone.trim();
  let patientValue = "Chưa nhập thông tin";
  if (trimmedName && trimmedPhone) {
    patientValue = `${trimmedName} · ${maskBookingPhone(trimmedPhone)}`;
  } else if (trimmedName) {
    patientValue = trimmedName;
  } else if (trimmedPhone) {
    patientValue = maskBookingPhone(trimmedPhone);
  }

  return [
    { label: "Dịch vụ khám", value: serviceName },
    { label: "Bác sĩ phụ trách", value: doctorName },
    { label: "Ngày & giờ khám", value: dateTimeValue },
    { label: "Người bệnh", value: patientValue },
    { label: "Bảo hiểm y tế", value: input.usesInsurance ? "Có sử dụng" : "Không sử dụng" },
    { label: "Chi phí dự kiến", value: price, strong: true }
  ];
}

export function createBookingManagementRequestDraft(input: {
  action: BookingManagementAction;
  appointmentId: string | null | undefined;
  patientPhone: string;
  requestedSlot?: string;
  cancelReason?: string;
}): BookingManagementRequestDraft | null {
  const appointmentId = input.appointmentId?.trim();
  if (!appointmentId) {
    return null;
  }

  return {
    action: input.action,
    actionLabel: input.action === "reschedule" ? "Chuyển lịch" : "Hủy lịch",
    appointmentId,
    requestedSlot: input.action === "reschedule" ? input.requestedSlot : undefined,
    cancelReason: input.action === "cancel" ? input.cancelReason : undefined,
    patientPhoneMasked: maskBookingPhone(input.patientPhone),
    status: "recorded"
  };
}

export function loadStoredPublicBookings(): StoredPublicBooking[] {
  if (typeof window === "undefined") {
    return [];
  }
  try {
    const raw = window.localStorage.getItem(PUBLIC_RECENT_BOOKINGS_STORAGE_KEY);
    if (!raw) {
      return [];
    }
    const parsed = JSON.parse(raw);
    if (!Array.isArray(parsed)) {
      return [];
    }
    return parsed.filter(
      (item): item is StoredPublicBooking =>
        typeof item === "object"
        && item !== null
        && typeof item.id === "string"
        && typeof item.patientName === "string"
    );
  } catch {
    return [];
  }
}

export function saveStoredPublicBookings(items: readonly StoredPublicBooking[]): void {
  if (typeof window === "undefined") {
    return;
  }
  try {
    window.localStorage.setItem(PUBLIC_RECENT_BOOKINGS_STORAGE_KEY, JSON.stringify(items.slice(0, 15)));
  } catch {
    // Bỏ qua khi trình duyệt chặn lưu trữ cục bộ
  }
}
