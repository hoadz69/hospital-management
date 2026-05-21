import { createRouter, createWebHistory } from "vue-router";
import OwnerAdminLayout from "../layouts/OwnerAdminLayout.vue";
import ClinicDetailPage from "../pages/ClinicDetailPage.vue";
import ClinicsPage from "../pages/ClinicsPage.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import OwnerOnboardingWizardPage from "../pages/OwnerOnboardingWizardPage.vue";
import PlanModuleCatalogPage from "../pages/PlanModuleCatalogPage.vue";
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

export const ownerTenantBillingRoutePath = "/clinics/:tenantId/billing";
export const ownerTenantOnboardingRoutePath = "/owner/tenants/onboard";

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
