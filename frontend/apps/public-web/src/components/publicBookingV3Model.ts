import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { formatPublicServicePrice, resolveServiceIconKey, type PublicServiceIconKey } from "./publicServicesV3Model";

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
  description: string;
  icon: PublicServiceIconKey;
  tone: string;
  durationLabel: string;
  priceLabel: string;
};

export type BookingDoctorCard = {
  id: string;
  name: string;
  specialty: string;
  ratingLabel: string;
  nextSlot: string;
  initials: string;
  tone: string;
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
  status: "local-draft";
};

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

export function formatBookingPrice(value: number, currency: string) {
  return formatPublicServicePrice(value, currency);
}

export function maskBookingPhone(phone: string) {
  const digits = phone.replace(/\D/g, "");
  if (digits.length < 7) return phone;

  return `${digits.slice(0, 4)}***${digits.slice(-3)}`;
}

export function toBookingSpecialtyCards(services: ClinicService[]): BookingSpecialtyCard[] {
  return services
    .filter((service) => service.status === "active")
    .map((service) => ({
      id: service.id,
      name: service.name || "Khám tổng quát",
      category: service.category,
      description: service.description || "Khám và tư vấn trực tiếp cùng bác sĩ chuyên khoa.",
      icon: resolveServiceIconKey(service.category, service.name),
      tone: categoryToneMap[service.category] ?? "teal",
      durationLabel: `${service.duration} phút`,
      priceLabel: formatBookingPrice(service.price, service.currency)
    }));
}

export function toBookingDoctorCards(doctors: StaffMember[]): BookingDoctorCard[] {
  return doctors
    .filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
    .map((doctor, index) => ({
      id: doctor.id,
      name: doctor.fullName,
      specialty: doctor.specialization || "Bác sĩ đa khoa",
      ratingLabel: `${(4.8 + (index % 2) / 10).toFixed(1)} (${120 + index * 18} đánh giá)`,
      nextSlot: index % 2 === 0 ? "Hôm nay · 14:30" : "Ngày mai · 09:00",
      initials:
        doctor.fullName
          .split(" ")
          .filter(Boolean)
          .slice(-2)
          .map((part) => part[0])
          .join("")
          .toUpperCase() || "BS",
      tone: doctorTones[index % doctorTones.length]
    }));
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

  return [
    { label: "Dịch vụ khám", value: serviceName },
    { label: "Bác sĩ phụ trách", value: doctorName },
    {
      label: "Ngày & giờ khám",
      value: input.selectedDate && input.selectedTime ? `${input.selectedTime} · ${input.selectedDate}` : "Chưa chọn"
    },
    {
      label: "Người bệnh",
      value: `${input.patientName || "Chưa nhập"} · ${input.patientPhone ? maskBookingPhone(input.patientPhone) : "Chưa nhập"}`
    },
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
    status: "local-draft"
  };
}
