import type {
  OwnerModuleCatalogRow,
  OwnerPlanCatalogItem,
  OwnerTenantPlanAssignment,
  TenantPlanCode
} from "@clinic-saas/shared-types";

export const planCatalog: OwnerPlanCatalogItem[] = [
  {
    code: "starter",
    name: "Gói Khởi đầu",
    price: 49,
    description: "Cho phòng khám nhỏ, tối đa 2 bác sĩ",
    tenantCount: 84,
    tone: "info"
  },
  {
    code: "growth",
    name: "Gói Tăng trưởng",
    price: 129,
    description: "Phổ biến nhất cho phòng khám 3–10 bác sĩ",
    tenantCount: 132,
    tone: "neutral",
    popular: true
  },
  {
    code: "premium",
    name: "Gói Chuyên nghiệp",
    price: 299,
    description: "Phòng khám lớn, đa chi nhánh và vận hành nâng cao",
    tenantCount: 32,
    tone: "warning"
  }
];

export const moduleCatalog: OwnerModuleCatalogRow[] = [
  { id: "public-website", name: "Website phòng khám", category: "Website", starter: "Tối đa 3 trang", growth: "Không giới hạn", premium: "Không giới hạn" },
  { id: "booking-online", name: "Đặt lịch trực tuyến", category: "Đặt lịch", starter: "100 lượt/tháng", growth: "1.000 lượt/tháng", premium: "Không giới hạn" },
  { id: "doctor-schedule", name: "Lịch làm việc bác sĩ", category: "Vận hành", starter: true, growth: true, premium: true },
  { id: "patient-records", name: "Hồ sơ bệnh nhân", category: "Bệnh nhân", starter: false, growth: true, premium: true },
  { id: "apso-eprescribe", name: "Bệnh án điện tử & Kê đơn", category: "Hồ sơ y tế", starter: false, growth: false, premium: true },
  { id: "custom-domain", name: "Tên miền riêng", category: "Tên miền", starter: false, growth: true, premium: true },
  { id: "ssl-auto-renew", name: "Tự động gia hạn SSL", category: "Tên miền", starter: true, growth: true, premium: true },
  { id: "telehealth", name: "Tư vấn từ xa", category: "Chăm sóc", starter: false, growth: "Tối đa 50 lượt/tháng", premium: "Không giới hạn" },
  { id: "reports-analytics", name: "Báo cáo & thống kê", category: "Phân tích", starter: "Cơ bản", growth: "Nâng cao", premium: "Nâng cao & xuất tệp" },
  { id: "multi-branch", name: "Quản lý đa chi nhánh", category: "Vận hành", starter: false, growth: false, premium: true },
  { id: "api-access", name: "Kết nối tích hợp mở rộng", category: "Nền tảng", starter: false, growth: false, premium: true },
  { id: "priority-support", name: "Hỗ trợ ưu tiên", category: "Hỗ trợ", starter: false, growth: "Qua email", premium: "Hỗ trợ trực tiếp 24/7" }
];

export const tenantPlanAssignments: OwnerTenantPlanAssignment[] = [
  {
    id: "tenant-aurora-dental",
    slug: "nha-khoa-anh-duong",
    currentPlan: "premium",
    currentPlanName: "Gói Chuyên nghiệp",
    currentMrr: 299,
    nextRenewal: "01/06/2026",
    selected: true,
    targetPlan: "premium"
  },
  {
    id: "tenant-river-eye",
    slug: "mat-sai-gon",
    currentPlan: "growth",
    currentPlanName: "Gói Tăng trưởng",
    currentMrr: 129,
    nextRenewal: "08/06/2026",
    selected: true,
    targetPlan: "premium"
  },
  {
    id: "tenant-an-binh-pediatric",
    slug: "nhi-khoa-an-binh",
    currentPlan: "premium",
    currentPlanName: "Gói Chuyên nghiệp",
    currentMrr: 299,
    nextRenewal: "03/06/2026",
    selected: true,
    targetPlan: "premium"
  },
  {
    id: "tenant-minh-tam-skin",
    slug: "da-lieu-minh-tam",
    currentPlan: "starter",
    currentPlanName: "Gói Khởi đầu",
    currentMrr: 49,
    nextRenewal: "05/06/2026",
    selected: false,
    targetPlan: "growth"
  },
  {
    id: "tenant-phuc-lam-ent",
    slug: "tai-mui-hong-phuc-lam",
    currentPlan: "growth",
    currentPlanName: "Gói Tăng trưởng",
    currentMrr: 129,
    nextRenewal: "28/05/2026",
    selected: false,
    targetPlan: "growth"
  },
  {
    id: "tenant-an-khang-obgyn",
    slug: "san-phu-khoa-an-khang",
    currentPlan: "premium",
    currentPlanName: "Gói Chuyên nghiệp",
    currentMrr: 299,
    nextRenewal: "26/05/2026",
    selected: false,
    targetPlan: "growth"
  }
];

export function getPlanPrice(planCode: TenantPlanCode) {
  return planCatalog.find((plan) => plan.code === planCode)?.price ?? 0;
}
