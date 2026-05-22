import { createRouter, createWebHistory, type RouteRecordRaw } from "vue-router";
import ClinicAdminLayout from "../layouts/ClinicAdminLayout.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import AppointmentsPage from "../pages/AppointmentsPage.vue";
import DoctorFormPage from "../pages/DoctorFormPage.vue";
import StaffPage from "../pages/StaffPage.vue";
import PatientsPage from "../pages/PatientsPage.vue";
import PatientProfileEditPage from "../pages/PatientProfileEditPage.vue";
import RecordsPage from "../pages/RecordsPage.vue";
import ReportsPage from "../pages/ReportsPage.vue";
import NotificationsPage from "../pages/NotificationsPage.vue";
import NotificationPreferencesPage from "../pages/NotificationPreferencesPage.vue";
import SystemSettingsPage from "../pages/SystemSettingsPage.vue";
import WebsiteSettingsPage from "../pages/WebsiteSettingsPage.vue";
import BillingPage from "../pages/BillingPage.vue";
import BrandLogoSettingsPage from "../pages/BrandLogoSettingsPage.vue";
import DomainSettingsPage from "../pages/DomainSettingsPage.vue";
import PublishHistoryPage from "../pages/PublishHistoryPage.vue";
import SliderEditorPage from "../pages/SliderEditorPage.vue";
import TemplateLibraryPage from "../pages/TemplateLibraryPage.vue";
import WebsiteBuilderMenuContentPage from "../pages/WebsiteBuilderMenuContentPage.vue";
import WebsiteBuilderShellPage from "../pages/WebsiteBuilderShellPage.vue";

export const billingRouteSegment = "billing" as const;
export const billingRoutePath = `/${billingRouteSegment}` as const;
export const recordsRoutePath = "/records" as const;
export const notificationsRoutePath = "/notifications" as const;
export const settingsRoutePath = "/settings" as const;
export const notificationPreferencesRoutePath = "/settings/notifications" as const;
export const patientEditRoutePath = "/patients/:patientId/edit" as const;
export const doctorCreateRoutePath = "/staff/new" as const;
export const doctorEditRoutePath = "/staff/:staffId/edit" as const;
export const websiteRootRoutePath = "/website" as const;
export const websiteBuilderShellRoutePath = "/website/builder" as const;
export const menuContentBuilderRoutePath = "/website/menu-content" as const;
export const publishHistoryRoutePath = "/website/publish-history" as const;
export const brandLogoRoutePath = "/website/brand-logo" as const;
export const sliderEditorRoutePath = "/website/sliders" as const;
export const templateLibraryRoutePath = "/website/templates" as const;
export const domainSettingsRoutePath = "/website/domains" as const;
export const websiteBuilderRoutePaths = {
  builder: websiteBuilderShellRoutePath,
  menuContent: menuContentBuilderRoutePath,
  publishHistory: publishHistoryRoutePath,
  brandLogo: brandLogoRoutePath,
  sliders: sliderEditorRoutePath,
  templates: templateLibraryRoutePath,
  domains: domainSettingsRoutePath
} as const;

declare module "vue-router" {
  interface RouteMeta {
    title?: string;
    subtitle?: string;
  }
}

export const clinicAdminChildRoutes = [
  {
    path: "dashboard",
    component: DashboardPage,
    meta: {
      title: "Dashboard Overview",
      subtitle: "Theo doi KPI, timeline lich hen va shortcut van hanh theo Figma V3."
    }
  },
  {
    path: "services",
    component: ServicesPage,
    meta: {
      title: "Services & Pricing Editor",
      subtitle: "Dong bo danh muc dich vu, gia va live preview public site theo Figma V3."
    }
  },
  {
    path: "staff/new",
    component: DoctorFormPage,
    meta: {
      title: "Create Doctor",
      subtitle: "Tao ho so bac si qua Catalog staff API va luu schedule/dich vu sau khi tao."
    }
  },
  {
    path: "staff/:staffId/edit",
    component: DoctorFormPage,
    meta: {
      title: "Edit Doctor",
      subtitle: "Cap nhat ho so, status, weekly schedule va assigned services qua Catalog staff APIs."
    }
  },
  {
    path: "staff",
    component: StaffPage,
    meta: {
      title: "Doctors List",
      subtitle: "Quan ly doctor card grid va schedule grid theo Figma V3."
    }
  },
  {
    path: "appointments",
    component: AppointmentsPage,
    meta: {
      title: "Appointments Calendar",
      subtitle: "Theo doi lich hen theo week calendar, filter va detail drawer theo Figma V3."
    }
  },
  {
    path: "patients",
    component: PatientsPage,
    meta: {
      title: "Patients List",
      subtitle: "API-backed patient list, PII guard va detail tabs theo Figma V3."
    }
  },
  {
    path: "patients/:patientId/edit",
    component: PatientProfileEditPage,
    meta: {
      title: "Patient Full Profile Edit",
      subtitle: "Ho so day du voi PII/encryption/audit handoff theo missing-frame V3."
    }
  },
  {
    path: "records",
    component: RecordsPage,
    meta: {
      title: "Records APSO — BN Trần Thị B",
      subtitle: "Ho so kham APSO scan-first voi Assessment va Plan uu tien theo Figma V3."
    }
  },
  {
    path: "website",
    redirect: brandLogoRoutePath,
    meta: {
      title: "Website phong kham",
      subtitle: "Cau hinh nhan dien, trang chu va trang thai xuat ban cho website tenant."
    }
  },
  {
    path: "website/menu-content",
    component: WebsiteBuilderMenuContentPage,
    meta: {
      title: "Menu/Content Builder",
      subtitle: "Quan ly pages, navigation tree va visibility states theo Figma V3."
    }
  },
  {
    path: "website/publish-history",
    component: PublishHistoryPage,
    meta: {
      title: "Publish History",
      subtitle: "Theo doi version snapshot, diff va rollback handoff theo Figma V3."
    }
  },
  {
    path: "website/brand-logo",
    component: BrandLogoSettingsPage,
    meta: {
      title: "Brand & Logo Settings",
      subtitle: "Cau hinh nhan dien thuong hieu va preview trang chu theo Figma V3."
    }
  },
  {
    path: "website/sliders",
    component: SliderEditorPage,
    meta: {
      title: "Slider Editor",
      subtitle: "Quan ly hero slider trang chu theo Figma V3."
    }
  },
  {
    path: "website/templates",
    component: TemplateLibraryPage,
    meta: {
      title: "Template Library",
      subtitle: "Chon mau giao dien website phong kham theo Figma V3."
    }
  },
  {
    path: "website/domains",
    component: DomainSettingsPage,
    meta: {
      title: "Domain Settings",
      subtitle: "Quan ly subdomain, custom domain va trang thai DNS theo Figma V3."
    }
  },
  {
    path: "website/settings-legacy",
    component: WebsiteSettingsPage,
    meta: {
      title: "Website phong kham",
      subtitle: "Man hinh Website CMS tong hop cu, giu lai lam reference tam thoi."
    }
  },
  {
    path: billingRouteSegment,
    component: BillingPage,
    meta: {
      title: "Payments & Invoices",
      subtitle: "Theo doi invoices, revenue chart va export/refund flow handoff theo Figma V3."
    }
  },
  {
    path: "reports",
    component: ReportsPage,
    meta: {
      title: "Reports Analytics",
      subtitle: "Theo doi KPI, tab analytics va export CSV theo Figma V3."
    }
  },
  {
    path: "notifications",
    component: NotificationsPage,
    meta: {
      title: "Notifications",
      subtitle: "Inbox notifications voi filter unread/type va mark-read surface theo Figma V3."
    }
  },
  {
    path: "settings",
    component: SystemSettingsPage,
    meta: {
      title: "System Settings",
      subtitle: "Cau hinh clinic info, working hours va integration surface theo Figma V3."
    }
  },
  {
    path: "settings/notifications",
    component: NotificationPreferencesPage,
    meta: {
      title: "Cài đặt thông báo",
      subtitle: "Channel matrix, quiet hours va digest mode theo missing-frame V3."
    }
  }
] as const satisfies readonly RouteRecordRaw[];

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: websiteBuilderShellRoutePath,
      alias: "/builder",
      component: WebsiteBuilderShellPage,
      meta: {
        title: "Website Builder",
        subtitle: "Builder shell V3 theo Figma 83:2."
      }
    },
    {
      path: "/",
      redirect: "/dashboard"
    },
    {
      path: "/",
      component: ClinicAdminLayout,
      children: [...clinicAdminChildRoutes]
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/dashboard"
    }
  ]
});
