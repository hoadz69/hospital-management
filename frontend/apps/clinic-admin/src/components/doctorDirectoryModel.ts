import type { StaffMember, StaffStatus } from "@clinic-saas/shared-types";

export type DoctorCardTone = "danger" | "warning" | "secondary" | "specialty" | "info" | "accent";

export type DoctorCard = {
  id: string;
  displayName: string;
  specialty: string;
  experienceLabel: string;
  initial: string;
  active: boolean;
  status: StaffStatus;
  statusLabel: string;
  tone: DoctorCardTone;
  serviceCount: number;
  scheduleSummary: string;
};

export type DoctorScheduleDay = {
  dayOfWeek: number;
  label: string;
  isHoliday: boolean;
};

export type DoctorScheduleBlockTone = "morning" | "afternoon" | "consult" | "holiday" | "vip";

export type DoctorScheduleBlock = {
  label: string;
  tone: DoctorScheduleBlockTone;
};

export type DoctorScheduleCell = {
  dayLabel: string;
  hour: string;
  block: DoctorScheduleBlock | null;
};

export type DoctorScheduleRow = {
  hour: string;
  cells: DoctorScheduleCell[];
};

export type DoctorScheduleGrid = {
  doctorName: string;
  weekLabel: string;
  days: DoctorScheduleDay[];
  rows: DoctorScheduleRow[];
  conflictMessage: string;
};

export type OneOffScheduleStatus = "open" | "pending" | "blocked";

export type OneOffScheduleRow = {
  id: string;
  label: string;
  dateLabel: string;
  timeWindow: string;
  status: OneOffScheduleStatus;
  statusLabel: string;
  helper: string;
  selected: boolean;
};

const doctorTones: DoctorCardTone[] = ["danger", "warning", "secondary", "specialty", "info", "accent"];

const scheduleDays: DoctorScheduleDay[] = [
  { dayOfWeek: 1, label: "T2 12", isHoliday: false },
  { dayOfWeek: 2, label: "T3 13", isHoliday: false },
  { dayOfWeek: 3, label: "T4 14", isHoliday: false },
  { dayOfWeek: 4, label: "T5 15", isHoliday: false },
  { dayOfWeek: 5, label: "T6 16 · Holiday", isHoliday: true },
  { dayOfWeek: 6, label: "T7 17", isHoliday: false },
  { dayOfWeek: 7, label: "CN 18", isHoliday: false }
];

const scheduleHours = ["07:00", "09:00", "11:00", "13:00", "15:00", "17:00", "19:00"];

export const oneOffScheduleRows: OneOffScheduleRow[] = [
  {
    id: "override-2026-05-16",
    label: "Nghi buổi chiều",
    dateLabel: "T6 16/05/2026",
    timeWindow: "13:00-17:00",
    status: "blocked",
    statusLabel: "Holiday conflict",
    helper: "Chặn ca trùng ngày lễ trước khi mở staff availability exception API.",
    selected: false
  },
  {
    id: "override-2026-05-18",
    label: "Mở ca khám bù",
    dateLabel: "CN 18/05/2026",
    timeWindow: "09:00-11:00",
    status: "open",
    statusLabel: "Draft open",
    helper: "Ca khám bù chỉ nằm trong draft local, chưa lưu availability exception.",
    selected: false
  },
  {
    id: "override-2026-05-20",
    label: "Chờ xác nhận phòng",
    dateLabel: "T3 20/05/2026",
    timeWindow: "15:00-17:00",
    status: "pending",
    statusLabel: "Pending room",
    helper: "Cần contract điều phối phòng trước khi gửi lịch một lần.",
    selected: false
  }
];

export function createDoctorCards(staff: StaffMember[]): DoctorCard[] {
  return staff
    .filter((member) => member.role === "doctor")
    .map((member, index) => ({
      id: member.id,
      displayName: formatDoctorName(member.fullName),
      specialty: member.specialization || "Chua co chuyen khoa",
      experienceLabel: formatProfileAge(member.createdAt),
      initial: getInitial(member.fullName),
      active: member.status === "active",
      status: member.status,
      statusLabel: statusLabel(member.status),
      tone: doctorTones[index % doctorTones.length]!,
      serviceCount: member.assignedServices.length,
      scheduleSummary: formatScheduleSummary(member)
    }));
}

export function selectInitialDoctorId(staff: StaffMember[], selectedId: string | null): string | null {
  const cards = createDoctorCards(staff);
  if (selectedId && cards.some((card) => card.id === selectedId)) {
    return selectedId;
  }

  return cards[0]?.id ?? null;
}

export function buildDoctorScheduleGrid(member: StaffMember): DoctorScheduleGrid {
  return {
    doctorName: formatDoctorName(member.fullName),
    weekLabel: "Tuần 12-18/05/2026",
    days: scheduleDays,
    rows: scheduleHours.map((hour) => ({
      hour,
      cells: scheduleDays.map((day) => ({
        dayLabel: day.label,
        hour,
        block: resolveScheduleBlock(member, day, hour)
      }))
    })),
    conflictMessage:
      "Conflict: T6 16/05 14:00-16:00 trùng với holiday 'Quốc tế lao động + Phật đản'. Vui lòng adjust hoặc bỏ qua."
  };
}

export function createOneOffScheduleDraft(rows: readonly OneOffScheduleRow[]): OneOffScheduleRow[] {
  return rows.map((row) => ({ ...row, selected: false }));
}

export function selectOneOffScheduleRow(rows: readonly OneOffScheduleRow[], rowId: string): OneOffScheduleRow[] {
  const hasRow = rows.some((row) => row.id === rowId);
  if (!hasRow) {
    return rows.map((row) => ({ ...row }));
  }

  return rows.map((row) => ({ ...row, selected: row.id === rowId }));
}

function formatDoctorName(fullName: string): string {
  const normalized = fullName.replace(/^BS\.\s*/i, "BS ").trim();
  return normalized || "Bac si";
}

function getInitial(fullName: string): string {
  const name = fullName.replace(/^BS\.?\s*/i, "").trim();
  return (name.charAt(0) || "D").toUpperCase();
}

function statusLabel(status: StaffStatus): string {
  if (status === "active") return "Active";
  if (status === "on_leave") return "On leave";
  return "Inactive";
}

function formatProfileAge(createdAt: string): string {
  const year = new Date(createdAt).getFullYear();
  return Number.isFinite(year) ? `Hồ sơ từ ${year}` : "Hồ sơ bác sĩ";
}

function formatScheduleSummary(member: StaffMember): string {
  const availableDays = member.schedule.filter((item) => item.isAvailable).length;
  if (availableDays === 0) {
    return "Chưa có lịch";
  }

  return `${availableDays} ca/tuần`;
}

function resolveScheduleBlock(member: StaffMember, day: DoctorScheduleDay, hour: string): DoctorScheduleBlock | null {
  if (day.isHoliday && (hour === "15:00" || hour === "17:00")) {
    return { label: "Holiday — block", tone: "holiday" };
  }

  const hourValue = Number.parseInt(hour.slice(0, 2), 10);
  const matched = member.schedule.some((slot) => {
    if (!slot.isAvailable || slot.dayOfWeek !== day.dayOfWeek) {
      return false;
    }

    const startHour = Number.parseInt(slot.startTime.slice(0, 2), 10);
    const endHour = Number.parseInt(slot.endTime.slice(0, 2), 10);
    return hourValue >= startHour && hourValue < endHour;
  });

  if (!matched) {
    return null;
  }

  if (day.dayOfWeek === 4 && hour === "09:00") {
    return { label: "Hội chẩn", tone: "consult" };
  }

  if (day.dayOfWeek === 6 && hour === "17:00") {
    return { label: "Khám VIP", tone: "vip" };
  }

  return hourValue < 13
    ? { label: "Khám sáng", tone: "morning" }
    : { label: "Khám chiều", tone: "afternoon" };
}
