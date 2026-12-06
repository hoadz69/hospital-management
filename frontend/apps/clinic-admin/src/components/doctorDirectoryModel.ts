import type { StaffMember, StaffStatus } from "@clinic-saas/shared-types";
import {
  formatDateVn,
  getVietnameseNameInitials,
  normalizeDoctorDisplayName
} from "../utils/vietnameseName";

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
  shortDay: string;
  dateNumber: string;
  dateFull: string;
  label: string;
  isToday: boolean;
  isHoliday: boolean;
};

export type DoctorScheduleBlockTone = "morning" | "afternoon" | "consult" | "holiday" | "vip";

export type DoctorScheduleBlock = {
  label: string;
  tone: DoctorScheduleBlockTone;
};

export type DoctorScheduleCell = {
  dayOfWeek: number;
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

const scheduleHours = ["07:00", "09:00", "11:00", "13:00", "15:00", "17:00", "19:00"];

const shortDayLabels = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"] as const;

const FIXED_VN_HOLIDAYS: Record<string, string> = {
  "01-01": "Tết Dương lịch",
  "30-04": "Ngày Giải phóng miền Nam",
  "01-05": "Quốc tế Lao động",
  "02-09": "Quốc khánh 2/9"
};

export const oneOffScheduleRows: OneOffScheduleRow[] = [
  {
    id: "override-2026-05-16",
    label: "Nghỉ buổi chiều",
    dateLabel: "T6 16/05/2026",
    timeWindow: "13:00 - 17:00",
    status: "blocked",
    statusLabel: "Trùng ngày lễ",
    helper: "Tự động chặn ca khám trùng ngày lễ để tránh đặt lịch nhầm.",
    selected: false
  },
  {
    id: "override-2026-05-18",
    label: "Mở ca khám bù",
    dateLabel: "CN 18/05/2026",
    timeWindow: "09:00 - 11:00",
    status: "open",
    statusLabel: "Mở bổ sung",
    helper: "Ca khám bổ sung cuối tuần, sẵn sàng tiếp nhận bệnh nhân đặt hẹn.",
    selected: false
  },
  {
    id: "override-2026-05-20",
    label: "Chờ xác nhận phòng khám",
    dateLabel: "T3 20/05/2026",
    timeWindow: "15:00 - 17:00",
    status: "pending",
    statusLabel: "Chờ xếp phòng",
    helper: "Đang chờ điều phối phòng khám trước khi mở lịch tiếp nhận.",
    selected: false
  }
];

export function createDoctorCards(staff: StaffMember[]): DoctorCard[] {
  return staff
    .filter((member) => member.role === "doctor")
    .map((member, index) => ({
      id: member.id,
      displayName: formatDoctorName(member.fullName),
      specialty: member.specialization || "Chưa cập nhật chuyên khoa",
      experienceLabel: formatProfileAge(member.createdAt),
      initial: getVietnameseNameInitials(member.fullName),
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

export function buildDoctorScheduleGrid(member: StaffMember, weekOffset = 0): DoctorScheduleGrid {
  const days = buildDynamicWeekDays(weekOffset);
  const firstDay = days[0]!;
  const lastDay = days[days.length - 1]!;
  const startShort = firstDay.dateFull.slice(0, 5);
  const weekLabel = `Tuần ${startShort} – ${lastDay.dateFull}`;

  const holidayConflict = days.find((day) => {
    if (!day.isHoliday) return false;
    return member.schedule.some((slot) => slot.isAvailable && slot.dayOfWeek === day.dayOfWeek);
  });

  const conflictMessage = holidayConflict
    ? `Lưu ý ngày lễ: ${holidayConflict.shortDay} (${holidayConflict.dateFull}) trùng lịch nghỉ lễ. Vui lòng kiểm tra hoặc điều chỉnh ca trực nếu cần.`
    : "";

  return {
    doctorName: formatDoctorName(member.fullName),
    weekLabel,
    days,
    rows: scheduleHours.map((hour) => ({
      hour,
      cells: days.map((day) => ({
        dayOfWeek: day.dayOfWeek,
        dayLabel: day.label,
        hour,
        block: resolveScheduleBlock(member, day, hour)
      }))
    })),
    conflictMessage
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

function buildDynamicWeekDays(weekOffset: number): DoctorScheduleDay[] {
  const now = new Date();
  const todayKey = `${now.getFullYear()}-${now.getMonth()}-${now.getDate()}`;
  const jsDay = now.getDay(); // 0 = CN, 1 = T2 ... 6 = T7
  const diffToMonday = jsDay === 0 ? -6 : 1 - jsDay;

  const monday = new Date(now.getFullYear(), now.getMonth(), now.getDate() + diffToMonday + weekOffset * 7);

  return shortDayLabels.map((shortDay, index) => {
    const date = new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + index);
    const dd = String(date.getDate()).padStart(2, "0");
    const mm = String(date.getMonth() + 1).padStart(2, "0");
    const dateFull = formatDateVn(date);
    const dayKey = `${date.getFullYear()}-${date.getMonth()}-${date.getDate()}`;
    const holidayKey = `${dd}-${mm}`;
    const isHoliday = Boolean(FIXED_VN_HOLIDAYS[holidayKey]);
    const isToday = dayKey === todayKey;

    return {
      dayOfWeek: index + 1,
      shortDay,
      dateNumber: dd,
      dateFull,
      label: isHoliday ? `${shortDay} ${dd}/${mm} · Lễ` : `${shortDay} ${dd}/${mm}`,
      isToday,
      isHoliday
    };
  });
}

function formatDoctorName(fullName: string): string {
  const normalized = normalizeDoctorDisplayName(fullName);
  return normalized || "Bác sĩ";
}

function statusLabel(status: StaffStatus): string {
  if (status === "active") return "Đang làm việc";
  if (status === "on_leave") return "Đang nghỉ phép";
  return "Tạm ngưng";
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
    return { label: "Nghỉ lễ", tone: "holiday" };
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
