import { bookingRoutePath } from "../router/paths";

export const patientAppointmentFilters = [
  { id: "all", label: "Tất cả" },
  { id: "upcoming", label: "Sắp tới" },
  { id: "done", label: "Đã khám" },
  { id: "cancelled", label: "Đã hủy" }
] as const;

export type PatientAppointmentFilterId = (typeof patientAppointmentFilters)[number]["id"];
export type PatientAppointmentStatusGroup = Exclude<PatientAppointmentFilterId, "all">;
export type PatientAppointmentAction = "detail" | "rebook" | "rate";
export type PatientAppointmentRow = {
  id: string;
  date: string;
  time: string;
  doctorName: string;
  doctorInitials: string;
  service: string;
  status: string;
  statusGroup: PatientAppointmentStatusGroup;
  actions: readonly PatientAppointmentAction[];
};

export type PatientAppointmentRatingDraft = {
  appointmentId: string;
  service: string;
  doctorName: string;
  score: number;
  submitted: boolean;
};

export const patientAppointmentRows = [
  {
    id: "appt-upcoming-01",
    date: "24/05/2026",
    time: "09:30",
    doctorName: "BS.CKII Nguyễn Minh Khoa",
    doctorInitials: "MK",
    service: "Tái khám Nội tổng quát",
    status: "Sắp tới",
    statusGroup: "upcoming",
    actions: ["detail", "rebook"]
  },
  {
    id: "appt-done-01",
    date: "10/05/2026",
    time: "08:15",
    doctorName: "BS.CKII Nguyễn Minh Khoa",
    doctorInitials: "MK",
    service: "Khám tổng quát chuyên sâu",
    status: "Đã khám",
    statusGroup: "done",
    actions: ["detail", "rebook", "rate"]
  },
  {
    id: "appt-done-02",
    date: "18/04/2026",
    time: "14:00",
    doctorName: "BS.CKI Võ Thanh Tùng",
    doctorInitials: "TT",
    service: "Siêu âm ổ bụng tổng quát",
    status: "Đã khám",
    statusGroup: "done",
    actions: ["detail", "rebook", "rate"]
  },
  {
    id: "appt-done-03",
    date: "02/04/2026",
    time: "07:45",
    doctorName: "ThS.BS Trần Bảo Ngọc",
    doctorInitials: "BN",
    service: "Xét nghiệm sinh hóa & Mỡ máu",
    status: "Đã khám",
    statusGroup: "done",
    actions: ["detail", "rebook", "rate"]
  }
] as const;

export const patientAppointmentActionLabels: Record<PatientAppointmentAction, string> = {
  detail: "Xem chi tiết",
  rebook: "Đặt lại lịch",
  rate: "Đánh giá"
};

export const patientAppointmentRebookTarget = bookingRoutePath;

export const patientAppointmentUnavailableStatus =
  "Đang hiển thị lịch hẹn đã lưu trong Sổ khám bệnh của bạn.";

function cloneAppointment(row: PatientAppointmentRow): PatientAppointmentRow {
  return {
    ...row,
    actions: [...row.actions]
  };
}

export function findPatientAppointmentById(
  appointments: readonly PatientAppointmentRow[],
  appointmentId: string
): PatientAppointmentRow | null {
  const appointment = appointments.find((row) => row.id === appointmentId);
  return appointment ? cloneAppointment(appointment) : null;
}

export function createPatientAppointmentRatingDraft(
  appointments: readonly PatientAppointmentRow[],
  appointmentId: string
): PatientAppointmentRatingDraft | null {
  const appointment = appointments.find((row) => row.id === appointmentId);
  if (!appointment) {
    return null;
  }

  return {
    appointmentId: appointment.id,
    service: appointment.service,
    doctorName: appointment.doctorName,
    score: 5,
    submitted: false
  };
}

export function recordPatientAppointmentRating(
  draft: PatientAppointmentRatingDraft,
  score: number
): PatientAppointmentRatingDraft {
  const nextScore = Math.min(5, Math.max(1, Math.round(score)));
  return {
    ...draft,
    score: nextScore,
    submitted: true
  };
}
