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

import {
  billingRouteSegment,
  brandLogoRoutePath,
  websiteBuilderShellRoutePath
} from "./paths";

export {
  billingRouteSegment,
  billingRoutePath,
  recordsRoutePath,
  notificationsRoutePath,
  settingsRoutePath,
  notificationPreferencesRoutePath,
  patientEditRoutePath,
  doctorCreateRoutePath,
  doctorEditRoutePath,
  websiteRootRoutePath,
  websiteBuilderShellRoutePath,
  menuContentBuilderRoutePath,
  publishHistoryRoutePath,
  brandLogoRoutePath,
  sliderEditorRoutePath,
  templateLibraryRoutePath,
  domainSettingsRoutePath,
  websiteBuilderRoutePaths
} from "./paths";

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
      title: "Tổng quan vận hành",
      subtitle: "Theo dõi chỉ số KPI, lịch hẹn trong ngày và lối tắt thao tác nhanh."
    }
  },
  {
    path: "services",
    component: ServicesPage,
    meta: {
      title: "Quản lý Dịch vụ & Bảng giá",
      subtitle: "Đồng bộ danh mục dịch vụ khám, bảng giá niêm yết và xem trước trên Website công khai."
    }
  },
  {
    path: "staff/new",
    component: DoctorFormPage,
    meta: {
      title: "Thêm bác sĩ mới",
      subtitle: "Tạo hồ sơ bác sĩ, phân công dịch vụ khám và cấu hình lịch làm việc hàng tuần."
    }
  },
  {
    path: "staff/:staffId/edit",
    component: DoctorFormPage,
    meta: {
      title: "Chỉnh sửa hồ sơ bác sĩ",
      subtitle: "Cập nhật thông tin chuyên môn, trạng thái làm việc, lịch tuần và dịch vụ phụ trách."
    }
  },
  {
    path: "staff",
    component: StaffPage,
    meta: {
      title: "Đội ngũ Bác sĩ",
      subtitle: "Quản lý danh sách bác sĩ chuyên khoa và lịch làm việc theo tuần."
    }
  },
  {
    path: "appointments",
    component: AppointmentsPage,
    meta: {
      title: "Lịch hẹn khám",
      subtitle: "Theo dõi lịch hẹn theo ngày/tuần/tháng, bộ lọc chuyên khoa và xử lý trạng thái."
    }
  },
  {
    path: "patients",
    component: PatientsPage,
    meta: {
      title: "Hồ sơ Bệnh nhân",
      subtitle: "Tra cứu hồ sơ bệnh nhân, lịch sử khám bệnh và nhật ký bảo mật thông tin cá nhân."
    }
  },
  {
    path: "patients/:patientId/edit",
    component: PatientProfileEditPage,
    meta: {
      title: "Chỉnh sửa hồ sơ bệnh nhân",
      subtitle: "Cập nhật thông tin hành chính, bảo hiểm, liên hệ khẩn cấp, tiền sử và dị ứng."
    }
  },
  {
    path: "records",
    component: RecordsPage,
    meta: {
      title: "Bệnh án điện tử (EMR)",
      subtitle: "Ghi nhận hồ sơ khám bệnh chuẩn APSO, kê đơn thuốc điện tử và ký xác nhận."
    }
  },
  {
    path: "website",
    redirect: brandLogoRoutePath,
    meta: {
      title: "Website phòng khám",
      subtitle: "Cấu hình nhận diện thương hiệu, trang chủ và trạng thái xuất bản website."
    }
  },
  {
    path: "website/menu-content",
    component: WebsiteBuilderMenuContentPage,
    meta: {
      title: "Menu & Nội dung Website",
      subtitle: "Sắp xếp thứ tự trang, cây menu điều hướng 2 tầng và nội dung mở đầu từng trang."
    }
  },
  {
    path: "website/publish-history",
    component: PublishHistoryPage,
    meta: {
      title: "Lịch sử xuất bản Website",
      subtitle: "Theo dõi các phiên bản đã xuất bản, so sánh thay đổi và khôi phục phiên bản."
    }
  },
  {
    path: "website/brand-logo",
    alias: ["website/brand"],
    component: BrandLogoSettingsPage,
    meta: {
      title: "Thương hiệu & Logo",
      subtitle: "Cấu hình logo, bảng màu thương hiệu, phông chữ và xem trước trang chủ."
    }
  },
  {
    path: "website/sliders",
    component: SliderEditorPage,
    meta: {
      title: "Biểu ngữ đầu trang",
      subtitle: "Quản lý biểu ngữ trình chiếu và thông điệp nổi bật ở đầu trang chủ."
    }
  },
  {
    path: "website/templates",
    component: TemplateLibraryPage,
    meta: {
      title: "Kho giao diện mẫu",
      subtitle: "Lựa chọn và áp dụng mẫu giao diện phù hợp cho chuyên khoa phòng khám."
    }
  },
  {
    path: "website/domains",
    alias: ["website/domain"],
    component: DomainSettingsPage,
    meta: {
      title: "Cài đặt Tên miền",
      subtitle: "Quản lý tên miền phụ mặc định, tên miền riêng, cấu hình DNS và chứng chỉ SSL."
    }
  },
  {
    path: "website/settings-legacy",
    component: WebsiteSettingsPage,
    meta: {
      title: "Cài đặt Website",
      subtitle: "Tổng quan cấu hình thương hiệu, tên miền, slider và khối nội dung trang chủ."
    }
  },
  {
    path: billingRouteSegment,
    component: BillingPage,
    meta: {
      title: "Thu ngân & Hóa đơn",
      subtitle: "Quản lý hóa đơn khám bệnh, thu tiền, hoàn tiền và biểu đồ doanh thu."
    }
  },
  {
    path: "reports",
    component: ReportsPage,
    meta: {
      title: "Báo cáo thống kê",
      subtitle: "Phân tích hiệu quả vận hành, chỉ số KPI phòng khám và xuất tệp CSV."
    }
  },
  {
    path: "notifications",
    component: NotificationsPage,
    meta: {
      title: "Thông báo",
      subtitle: "Hộp thư thông báo lịch hẹn, thanh toán và cảnh báo vận hành phòng khám."
    }
  },
  {
    path: "settings",
    component: SystemSettingsPage,
    meta: {
      title: "Cài đặt hệ thống",
      subtitle: "Cấu hình thông tin phòng khám, giờ làm việc, tích hợp kênh gửi và bảo mật."
    }
  },
  {
    path: "settings/notifications",
    component: NotificationPreferencesPage,
    meta: {
      title: "Cài đặt thông báo",
      subtitle: "Cấu hình kênh nhận thông báo, khung giờ yên lặng và chế độ tổng hợp tin."
    }
  }
] as const satisfies readonly RouteRecordRaw[];

export const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: websiteBuilderShellRoutePath,
      alias: "/builder",
      component: WebsiteBuilderShellPage,
      meta: {
        title: "Thiết kế Website",
        subtitle: "Trình dựng giao diện trực quan cho website phòng khám."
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
