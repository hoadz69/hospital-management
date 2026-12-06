import type {
  ClinicService,
  ServiceCategory,
  StaffMember,
  UpdateStaffScheduleRequest,
  UpsertServiceRequest
} from "@clinic-saas/shared-types";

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

export type ServicePreviewIconKey =
  | "stethoscope"
  | "heart"
  | "smile"
  | "sparkles"
  | "apple"
  | "activity"
  | "flask"
  | "scan"
  | "shield";

export type ServicePreviewVisual = {
  icon: ServicePreviewIconKey;
  toneClass: string;
  categoryLabel: string;
  supportsBhyt: boolean;
};

export const categoryOptions: { value: ServiceCategory | "all"; label: string }[] = [
  { value: "all", label: "Tất cả" },
  { value: "general", label: "Khám tổng quát" },
  { value: "specialist", label: "Chuyên khoa" },
  { value: "dental", label: "Nha khoa" },
  { value: "dermatology", label: "Da liễu" },
  { value: "nutrition", label: "Dinh dưỡng" },
  { value: "rehabilitation", label: "Phục hồi chức năng" },
  { value: "laboratory", label: "Xét nghiệm" },
  { value: "imaging", label: "Chẩn đoán hình ảnh" },
  { value: "other", label: "Dịch vụ khác" }
];

const categoryVisualMap: Record<ServiceCategory, { icon: ServicePreviewIconKey; toneClass: string }> = {
  general: { icon: "stethoscope", toneClass: "service-tone-teal" },
  specialist: { icon: "heart", toneClass: "service-tone-rose" },
  dental: { icon: "smile", toneClass: "service-tone-violet" },
  dermatology: { icon: "sparkles", toneClass: "service-tone-amber" },
  nutrition: { icon: "apple", toneClass: "service-tone-emerald" },
  rehabilitation: { icon: "activity", toneClass: "service-tone-sky" },
  laboratory: { icon: "flask", toneClass: "service-tone-teal" },
  imaging: { icon: "scan", toneClass: "service-tone-sky" },
  other: { icon: "shield", toneClass: "service-tone-teal" }
};

/**
 * Chuẩn hóa chuỗi tìm kiếm tiếng Việt không phân biệt dấu và chữ hoa/thường.
 */
export function normalizeVietnameseSearchText(input: string): string {
  return input
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .trim();
}

export function categoryLabel(category: ServiceCategory): string {
  return categoryOptions.find((option) => option.value === category)?.label ?? category;
}

/**
 * Phân giải nhãn chuyên khoa hiển thị trên thẻ Website công khai (khớp 1:1 với public-web).
 */
export function resolvePublicServiceCategoryLabel(category: ServiceCategory, name = ""): string {
  const normalizedName = normalizeVietnameseSearchText(name);

  if (
    normalizedName.includes("nhi ")
    || normalizedName.includes("nhi khoa")
    || normalizedName.includes("tre em")
    || normalizedName.includes("tiem chung")
  ) {
    return "Nhi khoa";
  }

  if (
    normalizedName.includes("tim mach")
    || normalizedName.includes("dien tam do")
    || normalizedName.includes("huyet ap")
    || normalizedName.includes("doppler")
  ) {
    return "Tim mạch";
  }

  if (
    normalizedName.includes("san phu")
    || normalizedName.includes("phu khoa")
    || normalizedName.includes("thai ky")
    || normalizedName.includes("san khoa")
  ) {
    return "Sản phụ khoa";
  }

  if (
    normalizedName.includes("tai mui hong")
    || normalizedName.includes("tmh")
    || normalizedName.includes("noi soi tai")
  ) {
    return "Tai Mũi Họng";
  }

  if (
    normalizedName.includes("nhan khoa")
    || normalizedName.includes("kham mat")
    || normalizedName.includes("thi luc")
  ) {
    return "Nhãn khoa";
  }

  if (normalizedName.includes("nha khoa") || normalizedName.includes("rang") || category === "dental") {
    return "Răng hàm mặt";
  }

  if (normalizedName.includes("da lieu") || normalizedName.includes("soi da") || category === "dermatology") {
    return "Da liễu";
  }

  if (normalizedName.includes("xet nghiem") || normalizedName.includes("sinh hoa") || category === "laboratory") {
    return "Xét nghiệm";
  }

  if (
    normalizedName.includes("sieu am")
    || normalizedName.includes("x-quang")
    || normalizedName.includes("chup ")
    || normalizedName.includes("hinh anh")
    || category === "imaging"
  ) {
    return "Chẩn đoán hình ảnh";
  }

  if (normalizedName.includes("dinh duong") || category === "nutrition") {
    return "Dinh dưỡng";
  }

  if (normalizedName.includes("tri lieu") || normalizedName.includes("phuc hoi") || category === "rehabilitation") {
    return "Vật lý trị liệu";
  }

  if (category === "general" || normalizedName.includes("tong quat") || normalizedName.includes("noi khoa")) {
    return "Nội tổng quát";
  }

  return categoryLabel(category);
}

/**
 * Xác định dịch vụ có áp dụng hỗ trợ BHYT (đồng bộ quy tắc với Website công khai).
 */
export function serviceSupportsBhyt(category: ServiceCategory, name = ""): boolean {
  const publicLabel = resolvePublicServiceCategoryLabel(category, name);
  if (category === "dental" || publicLabel === "Răng hàm mặt") {
    return false;
  }
  if (category === "dermatology" || publicLabel === "Da liễu") {
    return false;
  }
  if (category === "nutrition" || publicLabel === "Dinh dưỡng") {
    return false;
  }
  return true;
}

/**
 * Trả về bộ thông số trực quan (icon, màu nền, nhãn chuyên khoa, BHYT) đồng bộ với public-web.
 */
export function resolveServicePreviewVisual(category: ServiceCategory, name = ""): ServicePreviewVisual {
  const lower = normalizeVietnameseSearchText(`${category} ${name}`);
  const publicLabel = resolvePublicServiceCategoryLabel(category, name);

  let icon: ServicePreviewIconKey = categoryVisualMap[category]?.icon ?? "stethoscope";
  if (lower.includes("tim") || lower.includes("huyet ap")) icon = "heart";
  else if (lower.includes("nhi") || lower.includes("tre em") || lower.includes("tiem chung")) icon = "shield";
  else if (lower.includes("nha") || lower.includes("rang") || lower.includes("dental")) icon = "smile";
  else if (lower.includes("da lieu") || lower.includes("soi da") || lower.includes("dermatology")) icon = "sparkles";
  else if (lower.includes("dinh duong") || lower.includes("nutrition")) icon = "apple";
  else if (lower.includes("xet nghiem") || lower.includes("sinh hoa") || lower.includes("laboratory")) icon = "flask";
  else if (lower.includes("sieu am") || lower.includes("hinh anh") || lower.includes("imaging")) icon = "scan";
  else if (lower.includes("tri lieu") || lower.includes("phuc hoi") || lower.includes("rehabilitation")) icon = "activity";

  let toneClass = categoryVisualMap[category]?.toneClass ?? "service-tone-teal";
  if (publicLabel === "Tim mạch") toneClass = "service-tone-rose";
  else if (publicLabel === "Nhi khoa") toneClass = "service-tone-emerald";
  else if (publicLabel === "Răng hàm mặt") toneClass = "service-tone-violet";
  else if (publicLabel === "Da liễu") toneClass = "service-tone-amber";
  else if (publicLabel === "Chẩn đoán hình ảnh" || publicLabel === "Tai Mũi Họng") toneClass = "service-tone-sky";
  else if (publicLabel === "Xét nghiệm") toneClass = "service-tone-teal";

  return {
    icon,
    toneClass,
    categoryLabel: publicLabel,
    supportsBhyt: serviceSupportsBhyt(category, name)
  };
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

/**
 * Ưu tiên giữ dịch vụ đang chọn; nếu chưa chọn thì lấy dịch vụ đầu tiên của nhóm đầu tiên
 * (ví dụ nhóm Khám tổng quát) để khớp đúng thứ tự hiển thị trên cột trái.
 */
export function selectInitialServiceId(services: ClinicService[], currentServiceId: string | null): string | null {
  if (currentServiceId && services.some((service) => service.id === currentServiceId)) {
    return currentServiceId;
  }

  const grouped = groupServicesForPricingEditor(services);
  return grouped[0]?.services[0]?.id ?? services[0]?.id ?? null;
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
