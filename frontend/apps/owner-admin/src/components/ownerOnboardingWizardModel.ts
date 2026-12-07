import type { TenantCreateRequest, TenantModuleCode, TenantPlanCode } from "@clinic-saas/shared-types";

export type OwnerOnboardingStepId = "clinic" | "plan" | "template" | "domain" | "review";

export type OwnerOnboardingStep = {
  id: OwnerOnboardingStepId;
  label: string;
  shortLabel: string;
};

export type OwnerOnboardingPlanCard = {
  code: TenantPlanCode;
  label: string;
  price: string;
  helper: string;
  modules: TenantModuleCode[];
};

export type OwnerOnboardingTemplate = {
  id: string;
  name: string;
  specialty: string;
  palette: string;
  sections: string;
};

export type OwnerOnboardingDraft = TenantCreateRequest & {
  ownerName: string;
  logoFileName: string;
  selectedTemplateId: string;
  customDomainName: string;
};

export const ownerOnboardingSteps: OwnerOnboardingStep[] = [
  { id: "clinic", label: "Thông tin phòng khám", shortLabel: "Thông tin" },
  { id: "plan", label: "Chọn gói dịch vụ", shortLabel: "Gói cước" },
  { id: "template", label: "Chọn mẫu giao diện", shortLabel: "Giao diện" },
  { id: "domain", label: "Cấu hình tên miền", shortLabel: "Tên miền" },
  { id: "review", label: "Xác nhận & kích hoạt", shortLabel: "Hoàn tất" }
];

export const ownerOnboardingPlans: OwnerOnboardingPlanCard[] = [
  {
    code: "starter",
    label: "Gói Khởi đầu",
    price: "1.225.000 ₫/tháng",
    helper: "Website giới thiệu phòng khám và tên miền phụ mặc định",
    modules: ["website"]
  },
  {
    code: "growth",
    label: "Gói Tăng trưởng",
    price: "3.225.000 ₫/tháng",
    helper: "Đặt lịch trực tuyến, danh mục dịch vụ và vận hành phòng khám",
    modules: ["website", "booking", "catalog"]
  },
  {
    code: "premium",
    label: "Gói Chuyên nghiệp",
    price: "7.475.000 ₫/tháng",
    helper: "Đầy đủ thu ngân, báo cáo phân tích và thông báo tự động",
    modules: ["website", "booking", "catalog", "payments", "reports", "notifications"]
  }
];

export const ownerOnboardingTemplates: OwnerOnboardingTemplate[] = [
  {
    id: "modern-dental",
    name: "Nha khoa Hiện đại",
    specialty: "Răng Hàm Mặt",
    palette: "Xanh ngọc y khoa",
    sections: "Trang đầu, bác sĩ, đặt lịch, đánh giá khách hàng"
  },
  {
    id: "skin-lab",
    name: "Phòng khám Da liễu",
    specialty: "Da liễu & Thẩm mỹ",
    palette: "Hồng phấn dịu nhẹ",
    sections: "Dịch vụ, liệu trình chuyên sâu, bảng giá"
  },
  {
    id: "eye-center",
    name: "Trung tâm Nhãn khoa",
    specialty: "Nhãn khoa",
    palette: "Xanh ngọc lâm sàng",
    sections: "Chuyên khoa, chẩn đoán khúc xạ, đội ngũ bác sĩ"
  },
  {
    id: "pediatric-care",
    name: "Nhi khoa Thân thiện",
    specialty: "Nhi khoa",
    palette: "Sáng ấm gia đình",
    sections: "Đặt lịch cho bé, tiêm chủng, hỏi đáp phụ huynh"
  },
  {
    id: "ent-clinic",
    name: "Tai Mũi Họng Chuẩn mực",
    specialty: "Tai Mũi Họng",
    palette: "Xanh lá trung tính",
    sections: "Triệu chứng, thủ thuật, hướng dẫn bảo hiểm"
  },
  {
    id: "multi-specialty",
    name: "Đa khoa Tiêu chuẩn",
    specialty: "Đa khoa",
    palette: "Xanh ngọc nền tảng",
    sections: "Chuyên khoa, bác sĩ, gói khám sức khỏe"
  }
];

export function modulesForPlan(planCode: TenantPlanCode): TenantModuleCode[] {
  return ownerOnboardingPlans.find((plan) => plan.code === planCode)?.modules ?? ["website"];
}

/**
 * Khởi tạo biểu mẫu trắng sạch để quản trị viên nhập thông tin phòng khám mới.
 */
export function createOwnerOnboardingDraft(): OwnerOnboardingDraft {
  return {
    slug: "",
    displayName: "",
    clinicName: "",
    ownerName: "",
    planCode: "growth",
    specialty: "",
    contactEmail: "",
    phoneNumber: "",
    addressLine: "",
    defaultDomainName: "",
    moduleCodes: modulesForPlan("growth"),
    logoFileName: "",
    selectedTemplateId: "multi-specialty",
    customDomainName: ""
  };
}

/**
 * Tạo bộ dữ liệu mẫu tiếng Việt chuẩn để quản trị viên điền thử nhanh ở Bước 1.
 */
export function createSampleOwnerOnboardingDraft(): OwnerOnboardingDraft {
  return {
    slug: "mat-anh-sang",
    displayName: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    clinicName: "Công ty TNHH Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    ownerName: "BS. CKII Nguyễn Minh Quang",
    planCode: "growth",
    specialty: "Chuyên khoa Mắt",
    contactEmail: "lienhe@thucphamthuytrang.site",
    phoneNumber: "1900 8668",
    addressLine: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    defaultDomainName: "mat-anh-sang.clinicos.vn",
    moduleCodes: modulesForPlan("growth"),
    logoFileName: "",
    selectedTemplateId: "eye-center",
    customDomainName: "thucphamthuytrang.site"
  };
}

export function buildTenantCreateRequest(draft: OwnerOnboardingDraft): TenantCreateRequest {
  return {
    slug: draft.slug.trim(),
    displayName: draft.displayName.trim(),
    clinicName: draft.clinicName.trim(),
    planCode: draft.planCode,
    specialty: draft.specialty.trim(),
    contactEmail: draft.contactEmail.trim(),
    phoneNumber: draft.phoneNumber.trim(),
    addressLine: draft.addressLine.trim(),
    defaultDomainName: draft.defaultDomainName.trim(),
    moduleCodes: [...draft.moduleCodes]
  };
}

export function syncDomainFromSlug(slug: string) {
  const cleaned = slug.trim().toLowerCase();
  return cleaned ? `${cleaned}.clinicos.vn` : "";
}
