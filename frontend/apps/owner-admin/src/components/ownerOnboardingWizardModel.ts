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
  { id: "clinic", label: "Thông tin PK", shortLabel: "Thông tin" },
  { id: "plan", label: "Chọn gói", shortLabel: "Gói" },
  { id: "template", label: "Cấu hình", shortLabel: "Mẫu" },
  { id: "domain", label: "Domain", shortLabel: "Domain" },
  { id: "review", label: "Hoàn tất", shortLabel: "Xong" }
];

export const ownerOnboardingPlans: OwnerOnboardingPlanCard[] = [
  {
    code: "starter",
    label: "Starter",
    price: "$199/mo",
    helper: "Website giới thiệu và domain mặc định",
    modules: ["website"]
  },
  {
    code: "growth",
    label: "Growth",
    price: "$499/mo",
    helper: "Booking, catalog và vận hành phòng khám",
    modules: ["website", "booking", "catalog"]
  },
  {
    code: "premium",
    label: "Premium",
    price: "$899/mo",
    helper: "Thanh toán, báo cáo và automation",
    modules: ["website", "booking", "catalog", "payments", "reports", "notifications"]
  }
];

export const ownerOnboardingTemplates: OwnerOnboardingTemplate[] = [
  {
    id: "modern-dental",
    name: "Modern Dental",
    specialty: "Dental",
    palette: "Clean blue",
    sections: "Hero, doctors, booking, reviews"
  },
  {
    id: "skin-lab",
    name: "Skin Lab",
    specialty: "Dermatology",
    palette: "Soft rose",
    sections: "Services, before-after, pricing"
  },
  {
    id: "eye-center",
    name: "Eye Center",
    specialty: "Ophthalmology",
    palette: "Clinical teal",
    sections: "Specialties, diagnostics, team"
  },
  {
    id: "pediatric-care",
    name: "Pediatric Care",
    specialty: "Pediatrics",
    palette: "Bright care",
    sections: "Family booking, milestones, FAQ"
  },
  {
    id: "ent-clinic",
    name: "ENT Clinic",
    specialty: "ENT",
    palette: "Neutral green",
    sections: "Symptoms, procedures, insurance"
  },
  {
    id: "multi-specialty",
    name: "Multi-specialty",
    specialty: "General clinic",
    palette: "Platform slate",
    sections: "Departments, doctors, package care"
  }
];

export function modulesForPlan(planCode: TenantPlanCode): TenantModuleCode[] {
  return ownerOnboardingPlans.find((plan) => plan.code === planCode)?.modules ?? ["website"];
}

export function createOwnerOnboardingDraft(): OwnerOnboardingDraft {
  return {
    slug: "sunrise-clinic",
    displayName: "Sunrise Clinic",
    clinicName: "Sunrise Clinic Center",
    ownerName: "Nguyen Minh Anh",
    planCode: "growth",
    specialty: "General clinic",
    contactEmail: "owner@sunrise-clinic.example",
    phoneNumber: "+84 28 0000 2233",
    addressLine: "24 Le Loi, District 1",
    defaultDomainName: "sunrise-clinic.clinicos.vn",
    moduleCodes: modulesForPlan("growth"),
    logoFileName: "",
    selectedTemplateId: "multi-specialty",
    customDomainName: ""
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
  return `${slug.trim().toLowerCase() || "clinic"}.clinicos.vn`;
}
