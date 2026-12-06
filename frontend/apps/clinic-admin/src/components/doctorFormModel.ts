import type {
  ClinicService,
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

export type DoctorServiceOption = {
  id: string;
  name: string;
  category: string;
  isAssigned: boolean;
};

export type DoctorFormDraft = {
  fullName: string;
  role: "doctor";
  specialization: string;
  phone: string;
  email: string;
  status: StaffStatus;
  assignedServiceIds: string[];
  schedule: DoctorFormScheduleDraft[];
};

type StaffScheduleAuditMetadata = Pick<UpdateStaffScheduleRequest, "auditReason" | "requestedBy">;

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
    assignedServiceIds: [...new Set(member?.assignedServices ?? [])],
    schedule: createScheduleDraft(member?.schedule ?? [])
  };
}

export function buildDoctorServiceOptions(services: ClinicService[], selectedServiceIds: string[]): DoctorServiceOption[] {
  const selected = new Set(selectedServiceIds);
  return services.map((service) => ({
    id: service.id,
    name: service.name,
    category: service.category,
    isAssigned: selected.has(service.id)
  }));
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

export function createDoctorStaffScheduleRequest(
  draft: DoctorFormDraft,
  audit?: StaffScheduleAuditMetadata
): UpdateStaffScheduleRequest {
  return {
    schedule: draft.schedule.map((item) => ({
      dayOfWeek: item.dayOfWeek,
      startTime: item.enabled ? item.startTime : "",
      endTime: item.enabled ? item.endTime : "",
      isAvailable: item.enabled
    })),
    assignedServices: Array.from(new Set(draft.assignedServiceIds.filter(Boolean))),
    auditReason: audit?.auditReason,
    requestedBy: audit?.requestedBy
  };
}

export function formatDoctorFormMode(mode: DoctorFormMode): string {
  return mode === "create" ? "Thêm bác sĩ mới" : "Chỉnh sửa hồ sơ bác sĩ";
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
