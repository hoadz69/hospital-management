import { createRouter, createWebHistory } from "vue-router";
import OwnerAdminLayout from "../layouts/OwnerAdminLayout.vue";
import ClinicDetailPage from "../pages/ClinicDetailPage.vue";
import ClinicsPage from "../pages/ClinicsPage.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import OwnerAuditLogsPage from "../pages/OwnerAuditLogsPage.vue";
import OwnerBillingOverviewPage from "../pages/OwnerBillingOverviewPage.vue";
import OwnerDomainsPage from "../pages/OwnerDomainsPage.vue";
import OwnerMonitoringPage from "../pages/OwnerMonitoringPage.vue";
import OwnerNotFoundPage from "../pages/OwnerNotFoundPage.vue";
import OwnerOnboardingWizardPage from "../pages/OwnerOnboardingWizardPage.vue";
import OwnerPlatformSettingsPage from "../pages/OwnerPlatformSettingsPage.vue";
import OwnerTemplatesPage from "../pages/OwnerTemplatesPage.vue";
import PlanModuleCatalogPage from "../pages/PlanModuleCatalogPage.vue";
import PlatformPanoramaPage from "../pages/PlatformPanoramaPage.vue";
import TenantBillingDetailPage from "../pages/TenantBillingDetailPage.vue";

// Khai báo meta chứa tiêu đề, mô tả cho thanh trên cùng và cờ điều khiển nút tạo phòng khám.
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
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: ownerTenantOnboardingRoutePath,
      component: OwnerOnboardingWizardPage,
      meta: {
        title: "Tạo phòng khám mới",
        subtitle: "Thiết lập phòng khám mới theo quy trình 5 bước."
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
            subtitle: "Tổng quan 3 phân hệ sản phẩm, Trung tâm Điều khiển hệ thống và lối tắt quản trị nền tảng.",
            showCreateAction: false
          }
        },
        {
          path: "dashboard",
          component: DashboardPage,
          meta: {
            title: "Tổng quan vận hành",
            subtitle: "Theo dõi sức khỏe nền tảng, doanh thu định kỳ và toàn bộ phòng khám."
          }
        },
        {
          path: "clinics",
          component: ClinicsPage,
          meta: {
            title: "Quản lý phòng khám",
            subtitle: "Danh sách phòng khám đang vận hành, gói dịch vụ và trạng thái tên miền."
          }
        },
        {
          path: "clinics/create",
          redirect: ownerTenantOnboardingRoutePath
        },
        {
          path: "clinics/new",
          redirect: ownerTenantOnboardingRoutePath
        },
        {
          path: "plans",
          component: PlanModuleCatalogPage,
          meta: {
            title: "Gói dịch vụ & Tính năng",
            subtitle: "Quản lý danh mục gói cước, quyền bật tính năng và chuyển đổi gói cho phòng khám.",
            showCreateAction: false
          }
        },
        {
          path: "domains",
          component: OwnerDomainsPage,
          meta: {
            title: "Tên miền & Chứng chỉ SSL",
            subtitle: "Quản lý bản ghi CNAME/TXT, hàng đợi xác minh DNS và tiến trình cấp chứng chỉ SSL.",
            showCreateAction: false
          }
        },
        {
          path: "templates",
          component: OwnerTemplatesPage,
          meta: {
            title: "Kho giao diện mẫu",
            subtitle: "Thư viện 6 mẫu giao diện chuyên khoa y tế và tùy chọn áp dụng linh hoạt.",
            showCreateAction: false
          }
        },
        {
          path: "billing",
          component: OwnerBillingOverviewPage,
          meta: {
            title: "Thanh toán & Doanh thu",
            subtitle: "Tổng hợp doanh thu định kỳ theo gói dịch vụ và trạng thái hóa đơn từng phòng khám.",
            showCreateAction: false
          }
        },
        {
          path: "monitoring",
          component: OwnerMonitoringPage,
          meta: {
            title: "Báo cáo & Giám sát hệ thống",
            subtitle: "Theo dõi sức khỏe nền tảng, hiệu năng vận hành và độ ổn định SLA.",
            showCreateAction: false
          }
        },
        {
          path: "audit-logs",
          component: OwnerAuditLogsPage,
          meta: {
            title: "Nhật ký bảo mật",
            subtitle: "Kiểm toán thao tác quản trị đa phòng khám, truy cập dữ liệu nhạy cảm và dữ liệu đã ẩn danh.",
            showCreateAction: false
          }
        },
        {
          path: "settings",
          component: OwnerPlatformSettingsPage,
          meta: {
            title: "Cài đặt nền tảng",
            subtitle: "Cấu hình tên miền phụ mặc định, chính sách lưu trữ nhật ký và các kết nối hệ thống.",
            showCreateAction: false
          }
        },
        {
          path: "clinics/:tenantId",
          component: ClinicDetailPage,
          props: true,
          meta: {
            title: "Chi tiết phòng khám",
            subtitle: "Hồ sơ vận hành, tên miền, gói dịch vụ và nhật ký của phòng khám."
          }
        },
        {
          path: "clinics/:tenantId/billing",
          component: TenantBillingDetailPage,
          props: true,
          meta: {
            title: "Chi tiết thanh toán phòng khám",
            subtitle: "Hóa đơn, lịch sử thanh toán, thay đổi gói dịch vụ và mức sử dụng tài nguyên.",
            showCreateAction: false
          }
        },
        {
          path: ":pathMatch(.*)*",
          component: OwnerNotFoundPage,
          meta: {
            title: "Không tìm thấy trang",
            subtitle: "Đường dẫn không tồn tại trong phân hệ Quản trị Nền tảng.",
            showCreateAction: false
          }
        }
      ]
    }
  ]
});
