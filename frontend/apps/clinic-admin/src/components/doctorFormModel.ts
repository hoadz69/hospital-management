import type {
  CreateStaffRequest,
  StaffMember,
  StaffStatus,
  UpdateStaffRequest,
  UpdateStaffScheduleRequest,
  WorkSchedule
} from "@clinic-saas/shared-types";

export const doctorFormModes = {
  create: "create",
  edit: "edit"
} as const;

export type DoctorFormMode = (typeof doctorFormModes)[keyof typeof doctorFormModes];

export type DoctorFormScheduleDraft = {
  dayOfWeek: number;
  label: string;
  enabled: boolean;
  startTime: string;
  endTime: string;
};

export type DoctorFormDraft = {
  fullName: string;
  role: "doctor";
  specialization: string;
  phone: string;
  email: string;
  status: StaffStatus;
  assignedServiceText: string;
  schedule: DoctorFormScheduleDraft[];
};

const weekdays = [
  { dayOfWeek: 1, label: "T2" },
  { dayOfWeek: 2, label: "T3" },
  { dayOfWeek: 3, label: "T4" },
  { dayOfWeek: 4, label: "T5" },
  { dayOfWeek: 5, label: "T6" },
  { dayOfWeek: 6, label: "T7" },
  { dayOfWeek: 7, label: "CN" }
] as const;

export function createDoctorFormDraft(member?: StaffMember): DoctorFormDraft {
  return {
    fullName: member?.fullName ?? "",
    role: "doctor",
    specialization: member?.specialization ?? "",
    phone: member?.phone ?? "",
    email: member?.email ?? "",
    status: member?.status ?? "active",
    assignedServiceText: member?.assignedServices.join(", ") ?? "",
    schedule: createScheduleDraft(member?.schedule ?? [])
  };
}

export function countEnabledScheduleDays(draft: DoctorFormDraft): number {
  return draft.schedule.filter((item) => item.enabled).length;
}

export function createDoctorStaffRequest(draft: DoctorFormDraft): CreateStaffRequest & { role: "doctor" } {
  return {
    fullName: draft.fullName,
    role: "doctor",
    specialization: draft.specialization,
    phone: draft.phone,
    email: draft.email
  };
}

export function createDoctorStaffUpdateRequest(draft: DoctorFormDraft): UpdateStaffRequest & { role: "doctor" } {
  return {
    ...createDoctorStaffRequest(draft),
    status: draft.status
  };
}

export function createDoctorStaffScheduleRequest(draft: DoctorFormDraft): UpdateStaffScheduleRequest {
  return {
    schedule: draft.schedule.map((item) => ({
      dayOfWeek: item.dayOfWeek,
      startTime: item.enabled ? item.startTime : "",
      endTime: item.enabled ? item.endTime : "",
      isAvailable: item.enabled
    })),
    assignedServices: parseAssignedServices(draft.assignedServiceText)
  };
}

export function formatDoctorFormMode(mode: DoctorFormMode): string {
  return mode === "create" ? "Create doctor" : "Edit doctor";
}

function parseAssignedServices(value: string): string[] {
  return Array.from(new Set(
    value
      .split(",")
      .map((item) => item.trim())
      .filter(Boolean)
  ));
}

function createScheduleDraft(schedule: WorkSchedule[]): DoctorFormScheduleDraft[] {
  return weekdays.map((day) => {
    const existing = schedule.find((item) => item.dayOfWeek === day.dayOfWeek);
    return {
      dayOfWeek: day.dayOfWeek,
      label: day.label,
      enabled: existing?.isAvailable ?? day.dayOfWeek <= 5,
      startTime: existing?.startTime ?? "08:00",
      endTime: existing?.endTime ?? "17:00"
    };
  });
}
