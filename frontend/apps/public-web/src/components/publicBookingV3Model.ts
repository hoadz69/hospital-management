import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";

export type BookingStepDefinition = {
  id: "service" | "doctor" | "time" | "patient" | "confirm";
  label: string;
};

export type BookingSpecialtyCard = {
  id: string;
  name: string;
  category: string;
  description: string;
  icon: string;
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

const categoryPresentation: Record<string, { icon: string; tone: string; label: string }> = {
  dental: { icon: "🦷", tone: "violet", label: "Nha khoa" },
  eye: { icon: "👁", tone: "blue", label: "Mắt + LASIK" },
  dermatology: { icon: "🌿", tone: "peach", label: "Da liễu" },
  pediatric: { icon: "👶", tone: "mint", label: "Nhi khoa" },
  general: { icon: "🩺", tone: "green", label: "Tổng quát" },
  maternity: { icon: "🤰", tone: "amber", label: "Sản phụ khoa" },
  cardio: { icon: "♥", tone: "red", label: "Tim mạch" },
  default: { icon: "✚", tone: "blue", label: "Tổng quát" }
};

const doctorTones = ["red", "peach", "mint", "blue", "violet", "amber"] as const;

function presentationForCategory(category: string) {
  return categoryPresentation[category] ?? categoryPresentation.default;
}

function normalizeCurrency(currency: string) {
  return currency || "VND";
}

export function formatBookingPrice(value: number, currency: string) {
  if (value <= 0) return "Liên hệ";

  return new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency: normalizeCurrency(currency),
    maximumFractionDigits: 0
  }).format(value);
}

export function maskBookingPhone(phone: string) {
  const digits = phone.replace(/\D/g, "");
  if (digits.length < 7) return phone;

  return `${digits.slice(0, 4)}***${digits.slice(-3)}`;
}

export function toBookingSpecialtyCards(services: ClinicService[]): BookingSpecialtyCard[] {
  return services
    .filter((service) => service.status === "active")
    .map((service) => {
      const presentation = presentationForCategory(service.category);

      return {
        id: service.id,
        name: service.name || presentation.label,
        category: service.category,
        description: service.description || presentation.label,
        icon: presentation.icon,
        tone: presentation.tone,
        durationLabel: `${service.duration} phút`,
        priceLabel: formatBookingPrice(service.price, service.currency)
      };
    });
}

export function toBookingDoctorCards(doctors: StaffMember[]): BookingDoctorCard[] {
  return doctors
    .filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
    .map((doctor, index) => ({
      id: doctor.id,
      name: doctor.fullName,
      specialty: doctor.specialization || "Bác sĩ đa khoa",
      ratingLabel: `★ ${(4.8 + (index % 2) / 10).toFixed(1)} (${120 + index * 18})`,
      nextSlot: index % 2 === 0 ? "Hôm nay 14:30" : "Mai 09:00",
      initials: doctor.fullName
        .split(" ")
        .filter(Boolean)
        .slice(-2)
        .map((part) => part[0])
        .join("")
        .toUpperCase(),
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
  const price = input.service ? formatBookingPrice(input.service.price, input.service.currency) : "Chưa có";

  return [
    { label: "Dịch vụ", value: serviceName },
    { label: "Bác sĩ", value: doctorName },
    { label: "Thời gian", value: input.selectedDate && input.selectedTime ? `${input.selectedTime} · ${input.selectedDate}` : "Chưa chọn" },
    { label: "Bệnh nhân", value: `${input.patientName || "Chưa nhập"} · ${input.patientPhone ? maskBookingPhone(input.patientPhone) : "Chưa nhập"}` },
    { label: "BHYT", value: input.usesInsurance ? "Có sử dụng" : "Không sử dụng" },
    { label: "Tổng phí", value: price, strong: true }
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
    actionLabel: input.action === "reschedule" ? "Chuyen lich" : "Huy lich",
    appointmentId,
    requestedSlot: input.action === "reschedule" ? input.requestedSlot : undefined,
    cancelReason: input.action === "cancel" ? input.cancelReason : undefined,
    patientPhoneMasked: maskBookingPhone(input.patientPhone),
    status: "local-draft"
  };
}
