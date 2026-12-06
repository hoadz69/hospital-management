import type { Component } from "vue";
import {
  LayoutDashboard,
  Globe,
  ListTree,
  Palette,
  Images,
  LayoutTemplate,
  Link2,
  History,
  Settings2,
  CalendarDays,
  Users,
  FileHeart,
  Stethoscope,
  UserRoundCheck,
  CreditCard,
  BarChart3,
  Bell,
  Settings
} from "lucide-vue-next";
import { websiteBuilderRoutePaths } from "../router/paths";

/**
 * Mục điều hướng dùng chung cho thanh bên Clinic Admin và ngăn kéo Menu trong Thiết kế Website.
 */
export type ClinicNavItem = {
  icon: Component;
  label: string;
  to: string;
  enabled: boolean;
};

/**
 * Nhóm điều hướng phân tách rõ Tổng quan, Vận hành phòng khám và Website phòng khám.
 */
export type ClinicNavGroup = {
  id: string;
  title?: string;
  items: ClinicNavItem[];
};

/**
 * Đường dẫn Website công khai dùng cho nút mở xem thực tế.
 */
export const publicWebsitePreviewUrl = import.meta.env.VITE_PUBLIC_WEB_URL ?? "http://localhost:5173/";

/**
 * Danh sách nhóm điều hướng tiếng Việt có dấu chuẩn cho phân hệ Quản trị Phòng khám.
 * Ưu tiên đưa nhóm Vận hành phòng khám lên ngay sau Tổng quan để bác sĩ/lễ tân thao tác nhanh.
 */
export const clinicAdminNavGroups: ClinicNavGroup[] = [
  {
    id: "overview",
    items: [
      { icon: LayoutDashboard, label: "Tổng quan vận hành", to: "/dashboard", enabled: true }
    ]
  },
  {
    id: "operations",
    title: "Vận hành phòng khám",
    items: [
      { icon: CalendarDays, label: "Lịch hẹn khám", to: "/appointments", enabled: true },
      { icon: Users, label: "Hồ sơ Bệnh nhân", to: "/patients", enabled: true },
      { icon: FileHeart, label: "Bệnh án điện tử (EMR)", to: "/records", enabled: true },
      { icon: Stethoscope, label: "Dịch vụ & Bảng giá", to: "/services", enabled: true },
      { icon: UserRoundCheck, label: "Đội ngũ Bác sĩ", to: "/staff", enabled: true },
      { icon: CreditCard, label: "Thu ngân & Hóa đơn", to: "/billing", enabled: true },
      { icon: BarChart3, label: "Báo cáo thống kê", to: "/reports", enabled: true },
      { icon: Bell, label: "Thông báo", to: "/notifications", enabled: true },
      { icon: Settings, label: "Cài đặt hệ thống", to: "/settings", enabled: true }
    ]
  },
  {
    id: "website",
    title: "Website phòng khám",
    items: [
      { icon: Globe, label: "Thiết kế Website", to: websiteBuilderRoutePaths.builder, enabled: true },
      { icon: ListTree, label: "Menu & Nội dung", to: websiteBuilderRoutePaths.menuContent, enabled: true },
      { icon: Palette, label: "Thương hiệu & Logo", to: websiteBuilderRoutePaths.brandLogo, enabled: true },
      { icon: Images, label: "Biểu ngữ đầu trang", to: websiteBuilderRoutePaths.sliders, enabled: true },
      { icon: LayoutTemplate, label: "Kho giao diện mẫu", to: websiteBuilderRoutePaths.templates, enabled: true },
      { icon: Link2, label: "Tên miền", to: websiteBuilderRoutePaths.domains, enabled: true },
      { icon: History, label: "Lịch sử xuất bản", to: websiteBuilderRoutePaths.publishHistory, enabled: true },
      { icon: Settings2, label: "Cài đặt Website", to: "/website/settings-legacy", enabled: true }
    ]
  }
];
