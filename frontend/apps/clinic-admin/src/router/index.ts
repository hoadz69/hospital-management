import { createRouter, createWebHistory } from "vue-router";
import ClinicAdminLayout from "../layouts/ClinicAdminLayout.vue";
import DashboardPage from "../pages/DashboardPage.vue";
import WebsiteSettingsPage from "../pages/WebsiteSettingsPage.vue";

declare module "vue-router" {
  interface RouteMeta {
    title?: string;
    subtitle?: string;
  }
}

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
      children: [
        {
          path: "dashboard",
          component: DashboardPage,
          meta: {
            title: "Tổng quan vận hành",
            subtitle: "Theo dõi lịch hẹn, hàng đợi và trạng thái phòng khám trong tenant hiện tại."
          }
        },
        {
          path: "website",
          component: WebsiteSettingsPage,
          meta: {
            title: "Website phòng khám",
            subtitle: "Cấu hình nhận diện, trang chủ và trạng thái xuất bản cho website tenant."
          }
        }
      ]
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/dashboard"
    }
  ]
});
