import type { ClinicService, ServiceCategory, StaffMember, UpdateStaffScheduleRequest, UpsertServiceRequest } from "@clinic-saas/shared-types";

export type ServicesPricingGroup = {
  category: ServiceCategory;
  label: string;
  services: ClinicService[];
};

export type DoctorAssignmentOption = {
  id: string;
  fullName: string;
  displayName: string;
  specialization: string;
  isAssigned: boolean;
};

export const categoryOptions: { value: ServiceCategory | "all"; label: string }[] = [
  { value: "all", label: "Tat ca" },
  { value: "general", label: "Tong quat" },
  { value: "specialist", label: "Chuyen khoa" },
  { value: "dental", label: "Nha khoa" },
  { value: "dermatology", label: "Da lieu" },
  { value: "nutrition", label: "Dinh duong" },
  { value: "rehabilitation", label: "Phuc hoi" },
  { value: "laboratory", label: "Xet nghiem" },
  { value: "imaging", label: "Chan doan hinh anh" },
  { value: "other", label: "Khac" }
];

export function categoryLabel(category: ServiceCategory): string {
  return categoryOptions.find((option) => option.value === category)?.label ?? category;
}

export function groupServicesForPricingEditor(services: ClinicService[]): ServicesPricingGroup[] {
  return categoryOptions
    .filter((option): option is { value: ServiceCategory; label: string } => option.value !== "all")
    .map((option) => ({
      category: option.value,
      label: option.label,
      services: services.filter((service) => service.category === option.value)
    }))
    .filter((group) => group.services.length > 0);
}

export function selectInitialServiceId(services: ClinicService[], currentServiceId: string | null): string | null {
  if (currentServiceId && services.some((service) => service.id === currentServiceId)) {
    return currentServiceId;
  }

  return services[0]?.id ?? null;
}

export function toServiceEditorDraft(service: ClinicService): UpsertServiceRequest {
  return {
    name: service.name,
    category: service.category,
    description: service.description,
    duration: service.duration,
    price: service.price,
    currency: service.currency,
    status: service.status
  };
}

export function getAssignedDoctorNames(staff: StaffMember[], serviceId: string): string[] {
  return staff
    .filter((member) => member.role === "doctor" && member.status === "active" && member.assignedServices.includes(serviceId))
    .map((member) => formatDoctorChip(member.fullName));
}

export function getDoctorAssignmentOptions(staff: StaffMember[], serviceId: string): DoctorAssignmentOption[] {
  return staff
    .filter((member) => member.role === "doctor" && member.status === "active")
    .map((member) => ({
      id: member.id,
      fullName: member.fullName,
      displayName: formatDoctorChip(member.fullName),
      specialization: member.specialization,
      isAssigned: member.assignedServices.includes(serviceId)
    }));
}

export function buildStaffServiceAssignmentRequest(
  member: StaffMember,
  serviceId: string,
  isAssigned: boolean,
  audit?: Pick<UpdateStaffScheduleRequest, "auditReason" | "requestedBy">
): UpdateStaffScheduleRequest {
  const assignedServices = new Set(member.assignedServices);
  if (isAssigned) {
    assignedServices.add(serviceId);
  } else {
    assignedServices.delete(serviceId);
  }

  return {
    schedule: member.schedule.map((item) => ({ ...item })),
    assignedServices: [...assignedServices],
    auditReason: audit?.auditReason,
    requestedBy: audit?.requestedBy
  };
}

function formatDoctorChip(fullName: string): string {
  const normalized = fullName.replace(/^BS\.\s*/i, "BS ").trim();
  const parts = normalized.split(/\s+/);
  if (parts.length <= 2) {
    return normalized;
  }

  return `${parts[0]} ${parts[parts.length - 1]}`;
}
