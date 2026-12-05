import { createRouter, createWebHistory } from "vue-router";
import OwnerAdminLayout from "../layouts/OwnerAdminLayout.vue";
import ClinicDetailPage from "../pages/ClinicDetailPage.vue";
import ClinicsPage from "../pages/ClinicsPage.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import OwnerAuditLogsPage from "../pages/OwnerAuditLogsPage.vue";
import OwnerBillingOverviewPage from "../pages/OwnerBillingOverviewPage.vue";
import OwnerDomainsPage from "../pages/OwnerDomainsPage.vue";
import OwnerMonitoringPage from "../pages/OwnerMonitoringPage.vue";
import OwnerOnboardingWizardPage from "../pages/OwnerOnboardingWizardPage.vue";
import OwnerPlatformSettingsPage from "../pages/OwnerPlatformSettingsPage.vue";
import OwnerTemplatesPage from "../pages/OwnerTemplatesPage.vue";
import PlanModuleCatalogPage from "../pages/PlanModuleCatalogPage.vue";
import PlatformPanoramaPage from "../pages/PlatformPanoramaPage.vue";
import TenantBillingDetailPage from "../pages/TenantBillingDetailPage.vue";

// Khai báo meta chứa title/subtitle hiển thị ở topbar và cờ điều khiển hiển thị nút tạo tenant.
// Việc tập trung tại router giúp Layout không phải hardcode mapping route -> tiêu đề.
declare module "vue-router" {
  interface RouteMeta {
    title?: string;
    subtitle?: string;
    showCreateAction?: boolean;
    showSearch?: boolean;
  }
}

export const ownerOverviewRoutePath = "/overview";
export const ownerDomainsRoutePath = "/domains";
export const ownerTemplatesRoutePath = "/templates";
export const ownerBillingOverviewRoutePath = "/billing";
export const ownerMonitoringRoutePath = "/monitoring";
export const ownerAuditLogsRoutePath = "/audit-logs";
export const ownerPlatformSettingsRoutePath = "/settings";
export const ownerTenantBillingRoutePath = "/clinics/:tenantId/billing";
export const ownerTenantOnboardingRoutePath = "/owner/tenants/onboard";

export const ownerPlatformRoutePaths = {
  overview: ownerOverviewRoutePath,
  domains: ownerDomainsRoutePath,
  templates: ownerTemplatesRoutePath,
  billing: ownerBillingOverviewRoutePath,
  monitoring: ownerMonitoringRoutePath,
  auditLogs: ownerAuditLogsRoutePath,
  settings: ownerPlatformSettingsRoutePath,
  tenantBilling: ownerTenantBillingRoutePath,
  tenantOnboarding: ownerTenantOnboardingRoutePath
} as const;

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: ownerTenantOnboardingRoutePath,
      component: OwnerOnboardingWizardPage,
      meta: {
        title: "Owner onboarding wizard",
        subtitle: "Thiết lập tenant mới bằng wizard full-screen."
      }
    },
    {
      path: "/",
      redirect: "/dashboard"
    },
    {
      path: "/",
      component: OwnerAdminLayout,
      children: [
        {
          path: "overview",
          component: PlatformPanoramaPage,
          meta: {
            title: "Toàn cảnh dự án",
            subtitle: "Dashboard Preview trực quan kiến trúc Clinic SaaS, 13 microservices và điều hướng nhanh Owner Admin.",
            showCreateAction: false
          }
        },
        {
          path: "dashboard",
          component: DashboardPage,
          meta: {
            title: "Tổng quan",
            subtitle: "Theo dõi sức khoẻ vận hành nền tảng và toàn bộ phòng khám."
          }
        },
        {
          path: "clinics",
          component: ClinicsPage,
          meta: {
            title: "Quản lý phòng khám",
            subtitle: "Danh sách phòng khám đang vận hành, trạng thái và tên miền mặc định."
          }
        },
        {
          path: "clinics/create",
          redirect: ownerTenantOnboardingRoutePath
        },
        {
          path: "plans",
          component: PlanModuleCatalogPage,
          meta: {
            title: "Gói & module",
            subtitle: "Plan catalog, module entitlement và đổi gói tenant qua BE A.2 contract, có mock fallback.",
            showCreateAction: false
          }
        },
        {
          path: "domains",
          component: OwnerDomainsPage,
          meta: {
            title: "Tên miền & SSL",
            subtitle: "Quản lý bản ghi CNAME/TXT, hàng đợi DNS retry và tiến trình cấp chứng chỉ SSL.",
            showCreateAction: false
          }
        },
        {
          path: "templates",
          component: OwnerTemplatesPage,
          meta: {
            title: "Mẫu giao diện",
            subtitle: "Thư viện 6 mẫu giao diện chuyên khoa chuẩn V3 và chế độ áp dụng Full/Style/Content.",
            showCreateAction: false
          }
        },
        {
          path: "billing",
          component: OwnerBillingOverviewPage,
          meta: {
            title: "Thanh toán nền tảng",
            subtitle: "Tổng hợp MRR theo gói Starter/Growth/Premium/Enterprise và hóa đơn phòng khám.",
            showCreateAction: false
          }
        },
        {
          path: "monitoring",
          component: OwnerMonitoringPage,
          meta: {
            title: "Báo cáo & Giám sát",
            subtitle: "Theo dõi sức khỏe 13 Microservices .NET 9, hạ tầng dữ liệu và cam kết SLA 99.95%.",
            showCreateAction: false
          }
        },
        {
          path: "audit-logs",
          component: OwnerAuditLogsPage,
          meta: {
            title: "Nhật ký bảo mật",
            subtitle: "Kiểm toán sự kiện cross-tenant, truy cập PII và kiểm tra payload JSON đã làm sạch.",
            showCreateAction: false
          }
        },
        {
          path: "settings",
          component: OwnerPlatformSettingsPage,
          meta: {
            title: "Cài đặt nền tảng",
            subtitle: "Cấu hình subdomain mặc định, lưu trữ audit 90 ngày/6 năm và chế độ provider-free an toàn.",
            showCreateAction: false
          }
        },
        {
          path: "clinics/:tenantId",
          component: ClinicDetailPage,
          props: true,
          meta: {
            title: "Chi tiết phòng khám",
            subtitle: "Hồ sơ chi tiết của phòng khám đang được quản trị viên theo dõi."
          }
        },
        {
          path: "clinics/:tenantId/billing",
          component: TenantBillingDetailPage,
          props: true,
          meta: {
            title: "Tenant billing detail",
            subtitle: "Invoices, payment history, plan changes và usage theo tenant.",
            showCreateAction: false
          }
        }
      ]
    }
  ]
});
