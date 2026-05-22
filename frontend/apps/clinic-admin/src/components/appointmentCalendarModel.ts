import type { Appointment, AppointmentStatus } from "@clinic-saas/shared-types";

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

export const appointmentCalendarDays: AppointmentCalendarDay[] = [
  { date: "2026-05-12", label: "T2 12" },
  { date: "2026-05-13", label: "T3 13" },
  { date: "2026-05-14", label: "T4 14" },
  { date: "2026-05-15", label: "T5 15" },
  { date: "2026-05-16", label: "T6 16" },
  { date: "2026-05-17", label: "T7 17" },
  { date: "2026-05-18", label: "CN 18" }
];

export const appointmentCalendarHours = Array.from({ length: 13 }, (_, index) =>
  `${String(index + 8).padStart(2, "0")}:00`
);

export const appointmentLegendItems: { label: string; tone: AppointmentCalendarTone }[] = [
  { label: "Pending", tone: "pending" },
  { label: "Confirmed", tone: "confirmed" },
  { label: "Checked-in", tone: "checkedIn" },
  { label: "Done", tone: "done" },
  { label: "No-show", tone: "noShow" },
  { label: "Cancelled", tone: "cancelled" }
];

export function buildAppointmentDateRange(mode: AppointmentCalendarMode, selectedDate: string): AppointmentDateRange {
  const date = parseIsoDate(selectedDate);
  if (mode === "day") {
    const iso = toIsoDate(date);
    return {
      from: iso,
      to: iso,
      days: [{ date: iso, label: formatDayLabel(date) }],
      label: formatRangeLabel(date, date)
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
      return "Pending confirmation";
    case "confirmed":
      return "Confirmed";
    case "in_progress":
      return "Checked-in";
    case "completed":
      return "Done";
    case "no_show":
      return "No-show";
    case "cancelled":
      return "Cancelled";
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
          title: `${appointment.staffName} · ${appointment.serviceName} · ${appointment.startTime}`,
          tone: appointmentStatusTone(appointment.status)
        }))
    }))
  }));
}

export function buildAppointmentDetail(appointment: Appointment): AppointmentDetail {
  return {
    title: `Appointment #${appointment.id.toUpperCase()}`,
    statusLabel: appointmentStatusLabel(appointment.status),
    tone: appointmentStatusTone(appointment.status),
    sections: [
      { label: "Benh nhan", value: appointment.patientName },
      { label: "So dien thoai", value: appointment.patientPhone },
      { label: "Nam sinh", value: "Chua co trong appointment contract" },
      { label: "Dich vu", value: appointment.serviceName },
      { label: "Bac si", value: appointment.staffName },
      { label: "Ngay gio", value: `${appointment.date} ${appointment.startTime} - ${appointment.endTime}` },
      { label: "Bao hiem", value: "Chua co trong appointment contract" },
      { label: "Tong phi", value: "Chua co trong appointment contract" }
    ],
    timeline: buildTimeline(appointment),
    note: appointment.notes || "Chua co ghi chu noi bo.",
    actions: buildActions(appointment.status)
  };
}

function buildTimeline(appointment: Appointment): AppointmentTimelineStep[] {
  const status = appointment.status;
  return [
    {
      label: "Booked",
      value: formatShortDateTime(appointment.createdAt),
      tone: "success",
      active: true
    },
    {
      label: "Confirmed",
      value: status === "waiting" ? "Pending..." : formatShortDateTime(appointment.updatedAt),
      tone: status === "waiting" ? "pending" : "success",
      active: status !== "waiting"
    },
    {
      label: "Checked-in",
      value: status === "in_progress" || status === "completed" ? formatShortDateTime(appointment.updatedAt) : "-",
      tone: status === "in_progress" || status === "completed" ? "checkedIn" : "muted",
      active: status === "in_progress" || status === "completed"
    },
    {
      label: "In progress",
      value: status === "in_progress" ? "Now" : "-",
      tone: status === "in_progress" ? "checkedIn" : "muted",
      active: status === "in_progress"
    },
    {
      label: "Completed",
      value: status === "completed" ? formatShortDateTime(appointment.updatedAt) : "-",
      tone: status === "completed" ? "done" : "muted",
      active: status === "completed"
    }
  ];
}

function buildActions(status: AppointmentStatus): AppointmentAction[] {
  return [
    { label: "Confirm appointment", status: "confirmed", variant: "primary", enabled: status === "waiting" },
    { label: "Check-in patient", status: "in_progress", variant: "secondary", enabled: status === "confirmed" },
    { label: "Mark completed", status: "completed", variant: "secondary", enabled: status === "in_progress" },
    { label: "Mark no-show", status: "no_show", variant: "danger", enabled: status === "waiting" || status === "confirmed" },
    { label: "Reschedule", variant: "ghost", enabled: false },
    { label: "Cancel", status: "cancelled", variant: "secondary", enabled: status === "waiting" || status === "confirmed" }
  ];
}

function formatShortDateTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit"
  }).format(date);
}

function parseIsoDate(value: string): Date {
  const date = new Date(`${value}T00:00:00.000Z`);
  return Number.isNaN(date.getTime()) ? new Date("2026-05-18T00:00:00.000Z") : date;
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
  return new Intl.DateTimeFormat("vi-VN", {
    weekday: "short",
    day: "2-digit"
  }).format(value);
}

function formatRangeLabel(from: Date, to: Date): string {
  return `${formatShortDate(from)} - ${formatShortDate(to)}`;
}

function formatMonthLabel(value: Date): string {
  return new Intl.DateTimeFormat("vi-VN", {
    month: "2-digit",
    year: "numeric"
  }).format(value);
}

function formatShortDate(value: Date): string {
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric"
  }).format(value);
}
