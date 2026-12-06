import type { Appointment, AppointmentStatus, BookingSource } from "@clinic-saas/shared-types";

export type AppointmentCalendarMode = "day" | "week" | "month";
export type AppointmentCalendarFilter = {
  staffId: string;
  serviceId: string;
  status: AppointmentStatus | "all";
};
export type AppointmentCalendarTone = "pending" | "confirmed" | "checkedIn" | "done" | "noShow" | "cancelled";

export type AppointmentCalendarDay = {
  date: string;
  label: string;
};

export type AppointmentDateRange = {
  from: string;
  to: string;
  days: AppointmentCalendarDay[];
  label: string;
};

export type AppointmentCalendarEvent = {
  appointment: Appointment;
  title: string;
  tone: AppointmentCalendarTone;
};

export type AppointmentCalendarCell = {
  date: string;
  hour: string;
  events: AppointmentCalendarEvent[];
};

export type AppointmentCalendarRow = {
  hour: string;
  cells: AppointmentCalendarCell[];
};

export type AppointmentDetailSection = {
  label: string;
  value: string;
};

export type AppointmentTimelineStep = {
  label: string;
  value: string;
  tone: AppointmentCalendarTone | "muted" | "success";
  active: boolean;
};

export type AppointmentAction = {
  label: string;
  status?: AppointmentStatus;
  variant: "primary" | "secondary" | "danger" | "ghost";
  enabled: boolean;
};

export type AppointmentDetail = {
  title: string;
  statusLabel: string;
  tone: AppointmentCalendarTone;
  sections: AppointmentDetailSection[];
  timeline: AppointmentTimelineStep[];
  note: string;
  actions: AppointmentAction[];
};

export type CalendarDayHeaderParts = {
  weekday: string;
  dayMonth: string;
  isToday: boolean;
};

/**
 * Trả về ngày hiện tại theo múi giờ cục bộ định dạng YYYY-MM-DD.
 */
export function getTodayLocalIsoDate(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

/**
 * Cắt giây :00 và chuẩn hóa giờ về định dạng HH:mm.
 */
export function formatTimeShort(value: string): string {
  const trimmed = value.trim();
  const match = /^(\d{2}:\d{2})/.exec(trimmed);
  return match ? match[1] : trimmed;
}

/**
 * Chuyển đổi YYYY-MM-DD sang DD/MM/YYYY chuẩn Việt Nam.
 */
export function formatIsoDateVn(isoDate: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(isoDate.trim());
  if (match) {
    return `${match[3]}/${match[2]}/${match[1]}`;
  }
  return isoDate;
}

/**
 * Định dạng số điện thoại Việt Nam có khoảng trắng dễ đọc.
 */
export function formatPhoneVn(phone: string): string {
  const digits = phone.replace(/\D/g, "");
  if (digits.length === 10 || digits.length === 11) {
    return `${digits.slice(0, 4)} ${digits.slice(4, 7)} ${digits.slice(7)}`;
  }
  return phone.trim();
}

/**
 * Rút gọn mã UUID lịch hẹn về dạng #XXXXXXXX (8 ký tự đầu bỏ dấu gạch ngang).
 */
export function formatShortAppointmentId(id: string): string {
  const compact = id.replace(/-/g, "").trim().toUpperCase();
  return `#${compact.slice(0, 8) || "LICHHEN"}`;
}

/**
 * Nhãn tiếng Việt cho nguồn đặt lịch.
 */
export function bookingSourceLabel(source: BookingSource): string {
  switch (source) {
    case "online":
      return "Đặt trực tuyến";
    case "phone":
      return "Qua điện thoại";
    case "walk_in":
      return "Đến trực tiếp";
    case "referral":
      return "Giới thiệu";
    default:
      return "Đặt tại phòng khám";
  }
}

/**
 * Dịch chuyển ngày YYYY-MM-DD theo chế độ xem Ngày / Tuần / Tháng.
 */
export function shiftIsoDate(
  isoDate: string,
  mode: AppointmentCalendarMode,
  direction: -1 | 1
): string {
  const current = parseIsoDate(isoDate);
  if (mode === "day") {
    return toIsoDate(addDays(current, direction));
  }
  if (mode === "month") {
    const next = new Date(Date.UTC(current.getUTCFullYear(), current.getUTCMonth() + direction, 1));
    return toIsoDate(next);
  }
  return toIsoDate(addDays(current, direction * 7));
}

/**
 * Tách nhãn cột lịch thành 2 dòng: Thứ (Thứ 2..Chủ nhật) và DD/MM kèm cờ hôm nay.
 */
export function formatDayHeaderParts(isoDate: string): CalendarDayHeaderParts {
  const date = parseIsoDate(isoDate);
  const weekdayMap = ["Chủ nhật", "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7"];
  const weekday = weekdayMap[date.getUTCDay()] ?? "";
  const day = String(date.getUTCDate()).padStart(2, "0");
  const month = String(date.getUTCMonth() + 1).padStart(2, "0");
  return {
    weekday,
    dayMonth: `${day}/${month}`,
    isToday: isoDate === getTodayLocalIsoDate()
  };
}

export const appointmentCalendarDays: AppointmentCalendarDay[] = buildAppointmentDateRange(
  "week",
  getTodayLocalIsoDate()
).days;

export const appointmentCalendarHours = Array.from({ length: 13 }, (_, index) =>
  `${String(index + 8).padStart(2, "0")}:00`
);

export const appointmentLegendItems: { label: string; tone: AppointmentCalendarTone }[] = [
  { label: "Chờ xác nhận", tone: "pending" },
  { label: "Đã xác nhận", tone: "confirmed" },
  { label: "Đã tiếp nhận", tone: "checkedIn" },
  { label: "Hoàn thành", tone: "done" },
  { label: "Vắng mặt", tone: "noShow" },
  { label: "Đã hủy", tone: "cancelled" }
];

export function buildAppointmentDateRange(mode: AppointmentCalendarMode, selectedDate: string): AppointmentDateRange {
  const date = parseIsoDate(selectedDate);
  if (mode === "day") {
    const iso = toIsoDate(date);
    return {
      from: iso,
      to: iso,
      days: [{ date: iso, label: formatDayLabel(date) }],
      label: formatShortDate(date)
    };
  }

  if (mode === "month") {
    const start = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), 1));
    const end = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 0));
    return {
      from: toIsoDate(start),
      to: toIsoDate(end),
      days: buildDays(start, end),
      label: formatMonthLabel(date)
    };
  }

  const dayOfWeek = date.getUTCDay();
  const mondayOffset = dayOfWeek === 0 ? -6 : 1 - dayOfWeek;
  const start = addDays(date, mondayOffset);
  const end = addDays(start, 6);
  return {
    from: toIsoDate(start),
    to: toIsoDate(end),
    days: buildDays(start, end),
    label: formatRangeLabel(start, end)
  };
}

export function filterAppointmentsForCalendar(
  appointments: Appointment[],
  filters: AppointmentCalendarFilter
): Appointment[] {
  return appointments.filter((appointment) => {
    const staffMatches = filters.staffId === "all" || appointment.staffId === filters.staffId;
    const serviceMatches = filters.serviceId === "all" || appointment.serviceId === filters.serviceId;
    const statusMatches = filters.status === "all" || appointment.status === filters.status;
    return staffMatches && serviceMatches && statusMatches;
  });
}

export function appointmentStatusTone(status: AppointmentStatus): AppointmentCalendarTone {
  switch (status) {
    case "waiting":
      return "pending";
    case "confirmed":
      return "confirmed";
    case "in_progress":
      return "checkedIn";
    case "completed":
      return "done";
    case "no_show":
      return "noShow";
    case "cancelled":
      return "cancelled";
    default:
      return "cancelled";
  }
}

export function appointmentStatusLabel(status: AppointmentStatus): string {
  switch (status) {
    case "waiting":
      return "Chờ xác nhận";
    case "confirmed":
      return "Đã xác nhận";
    case "in_progress":
      return "Đã tiếp nhận";
    case "completed":
      return "Hoàn thành";
    case "no_show":
      return "Vắng mặt";
    case "cancelled":
      return "Đã hủy";
    default:
      return status;
  }
}

export function buildAppointmentCalendarRows(
  appointments: Appointment[],
  days: AppointmentCalendarDay[] = appointmentCalendarDays
): AppointmentCalendarRow[] {
  return appointmentCalendarHours.map((hour) => ({
    hour,
    cells: days.map((day) => ({
      date: day.date,
      hour,
      events: appointments
        .filter((appointment) => appointment.date === day.date && appointment.startTime.slice(0, 2) === hour.slice(0, 2))
        .map((appointment) => ({
          appointment,
          title: `${formatTimeShort(appointment.startTime)} · ${appointment.patientName}`,
          tone: appointmentStatusTone(appointment.status)
        }))
    }))
  }));
}

export function buildAppointmentDetail(appointment: Appointment): AppointmentDetail {
  const startShort = formatTimeShort(appointment.startTime);
  const endShort = formatTimeShort(appointment.endTime);

  return {
    title: `Lịch hẹn ${formatShortAppointmentId(appointment.id)}`,
    statusLabel: appointmentStatusLabel(appointment.status),
    tone: appointmentStatusTone(appointment.status),
    sections: [
      { label: "Bệnh nhân", value: appointment.patientName },
      { label: "Số điện thoại", value: formatPhoneVn(appointment.patientPhone) },
      { label: "Dịch vụ khám", value: appointment.serviceName },
      { label: "Bác sĩ phụ trách", value: appointment.staffName },
      {
        label: "Thời gian khám",
        value: `${formatIsoDateVn(appointment.date)} · ${startShort} – ${endShort}`
      },
      { label: "Nguồn đặt lịch", value: bookingSourceLabel(appointment.source) }
    ],
    timeline: buildTimeline(appointment),
    note: appointment.notes?.trim() || "Chưa có ghi chú nội bộ.",
    actions: buildActions(appointment.status)
  };
}

function buildTimeline(appointment: Appointment): AppointmentTimelineStep[] {
  const status = appointment.status;
  const isTerminalCancelled = status === "cancelled" || status === "no_show";

  if (isTerminalCancelled) {
    return [
      {
        label: "Đã đặt lịch",
        value: formatShortDateTime(appointment.createdAt),
        tone: "success",
        active: true
      },
      {
        label: status === "cancelled" ? "Đã hủy lịch hẹn" : "Đánh dấu vắng mặt",
        value: formatShortDateTime(appointment.updatedAt),
        tone: status === "cancelled" ? "cancelled" : "noShow",
        active: true
      }
    ];
  }

  return [
    {
      label: "Đã đặt lịch",
      value: formatShortDateTime(appointment.createdAt),
      tone: "success",
      active: true
    },
    {
      label: "Đã xác nhận",
      value: status === "waiting" ? "Đang chờ..." : formatShortDateTime(appointment.updatedAt),
      tone: status === "waiting" ? "pending" : "success",
      active: status !== "waiting"
    },
    {
      label: "Đã tiếp nhận",
      value: status === "in_progress" || status === "completed" ? formatShortDateTime(appointment.updatedAt) : "—",
      tone: status === "in_progress" || status === "completed" ? "checkedIn" : "muted",
      active: status === "in_progress" || status === "completed"
    },
    {
      label: "Đang khám",
      value: status === "in_progress" ? "Hiện tại" : status === "completed" ? "Đã xong" : "—",
      tone: status === "in_progress" ? "checkedIn" : status === "completed" ? "success" : "muted",
      active: status === "in_progress" || status === "completed"
    },
    {
      label: "Hoàn thành",
      value: status === "completed" ? formatShortDateTime(appointment.updatedAt) : "—",
      tone: status === "completed" ? "done" : "muted",
      active: status === "completed"
    }
  ];
}

function buildActions(status: AppointmentStatus): AppointmentAction[] {
  return [
    { label: "Xác nhận lịch hẹn", status: "confirmed", variant: "primary", enabled: status === "waiting" },
    { label: "Tiếp nhận bệnh nhân", status: "in_progress", variant: "primary", enabled: status === "confirmed" },
    { label: "Hoàn thành khám", status: "completed", variant: "primary", enabled: status === "in_progress" },
    { label: "Đánh dấu vắng mặt", status: "no_show", variant: "danger", enabled: status === "waiting" || status === "confirmed" },
    { label: "Hủy lịch hẹn", status: "cancelled", variant: "secondary", enabled: status === "waiting" || status === "confirmed" }
  ];
}

function formatShortDateTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  const month = String(date.getMonth() + 1).padStart(2, "0");
  return `${hours}:${minutes} ${day}/${month}`;
}

function parseIsoDate(value: string): Date {
  const trimmed = value?.trim();
  const date = trimmed ? new Date(`${trimmed}T00:00:00.000Z`) : new Date(NaN);
  if (!Number.isNaN(date.getTime())) {
    return date;
  }
  return new Date(`${getTodayLocalIsoDate()}T00:00:00.000Z`);
}

function addDays(value: Date, days: number): Date {
  const next = new Date(value);
  next.setUTCDate(next.getUTCDate() + days);
  return next;
}

function buildDays(from: Date, to: Date): AppointmentCalendarDay[] {
  const days: AppointmentCalendarDay[] = [];
  for (let cursor = new Date(from); cursor <= to; cursor = addDays(cursor, 1)) {
    days.push({ date: toIsoDate(cursor), label: formatDayLabel(cursor) });
  }

  return days;
}

function toIsoDate(value: Date): string {
  return value.toISOString().slice(0, 10);
}

function formatDayLabel(value: Date): string {
  const weekdayMap = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];
  const day = String(value.getUTCDate()).padStart(2, "0");
  const month = String(value.getUTCMonth() + 1).padStart(2, "0");
  return `${weekdayMap[value.getUTCDay()]} ${day}/${month}`;
}

function formatRangeLabel(from: Date, to: Date): string {
  return `${formatShortDate(from)} – ${formatShortDate(to)}`;
}

function formatMonthLabel(value: Date): string {
  const month = String(value.getUTCMonth() + 1).padStart(2, "0");
  return `Tháng ${month}/${value.getUTCFullYear()}`;
}

function formatShortDate(value: Date): string {
  const day = String(value.getUTCDate()).padStart(2, "0");
  const month = String(value.getUTCMonth() + 1).padStart(2, "0");
  return `${day}/${month}/${value.getUTCFullYear()}`;
}
