import { createRouter, createWebHistory, type RouteRecordRaw } from "vue-router";
import ClinicAdminLayout from "../layouts/ClinicAdminLayout.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import AppointmentsPage from "../pages/AppointmentsPage.vue";
import StaffPage from "../pages/StaffPage.vue";
import PatientsPage from "../pages/PatientsPage.vue";
import ReportsPage from "../pages/ReportsPage.vue";
import WebsiteSettingsPage from "../pages/WebsiteSettingsPage.vue";
import BillingPage from "../pages/BillingPage.vue";

export const billingRouteSegment = "billing" as const;
export const billingRoutePath = `/${billingRouteSegment}` as const;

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
      title: "Tong quan van hanh",
      subtitle: "Theo doi lich hen, hang doi va trang thai phong kham trong tenant hien tai."
    }
  },
  {
    path: "services",
    component: ServicesPage,
    meta: {
      title: "Dich vu phong kham",
      subtitle: "Quan ly danh muc dich vu, gia va thoi luong kham trong tenant."
    }
  },
  {
    path: "staff",
    component: StaffPage,
    meta: {
      title: "Nhan su",
      subtitle: "Quan ly bac si, dieu duong va nhan vien phong kham."
    }
  },
  {
    path: "appointments",
    component: AppointmentsPage,
    meta: {
      title: "Lich hen",
      subtitle: "Quan ly lich hen kham benh trong ngay va theo doi trang thai."
    }
  },
  {
    path: "patients",
    component: PatientsPage,
    meta: {
      title: "Benh nhan",
      subtitle: "Quan ly ho so benh nhan, lich su kham va ghi chu y khoa."
    }
  },
  {
    path: "website",
    component: WebsiteSettingsPage,
    meta: {
      title: "Website phong kham",
      subtitle: "Cau hinh nhan dien, trang chu va trang thai xuat ban cho website tenant."
    }
  },
  {
    path: billingRouteSegment,
    component: BillingPage,
    meta: {
      title: "Thanh toan",
      subtitle: "Theo doi hoa don, cong no va doi soat thu ngan trong tenant hien tai."
    }
  },
  {
    path: "reports",
    component: ReportsPage,
    meta: {
      title: "Bao cao",
      subtitle: "Thong ke doanh thu, luot kham va hieu suat nhan su phong kham."
    }
  }
] as const satisfies readonly RouteRecordRaw[];

export const router = createRouter({
  history: createWebHistory(),
  routes: [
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
