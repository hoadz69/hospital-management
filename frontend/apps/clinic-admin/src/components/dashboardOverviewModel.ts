export type DashboardKpiTone = "primary" | "warning" | "success" | "danger" | "accent" | "specialty";

export type DashboardKpi = {
  label: string;
  value: string;
  meta: string;
  tone: DashboardKpiTone;
};

export type DashboardTimelineTone = "confirmed" | "checkedIn" | "pending" | "noShow";

export type DashboardTimelineSlot = {
  time: string;
  summary: string;
  tone: DashboardTimelineTone;
};

export type RecentPatientRow = {
  name: string;
  registeredDate: string;
};

export type DashboardQuickAction = {
  label: string;
  to: string;
};

export const dashboardKpis: DashboardKpi[] = [
  { label: "Lịch hẹn hôm nay", value: "47", meta: "+8 so với hôm qua", tone: "primary" },
  { label: "Chờ xác nhận", value: "12", meta: "Cần lễ tân duyệt", tone: "warning" },
  { label: "Doanh thu hôm nay", value: "32,4 tr ₫", meta: "+18% so với tuần trước", tone: "success" },
  { label: "Tỷ lệ vắng mặt", value: "3,2%", meta: "Đạt mục tiêu (< 5%)", tone: "success" },
  { label: "Bệnh nhân mới", value: "8", meta: "Trong tuần này", tone: "accent" },
  { label: "Bác sĩ đang trực", value: "14/18", meta: "78% đang làm việc", tone: "specialty" }
];

export const dashboardTimelineSlots: DashboardTimelineSlot[] = [
  { time: "08:00", summary: "BS. Linh · Khám tim mạch · Đã xác nhận", tone: "confirmed" },
  { time: "09:00", summary: "BS. Hà · Nhi khoa · Đã tiếp nhận", tone: "checkedIn" },
  { time: "10:00", summary: "BS. Mai · Da liễu · Chờ xác nhận", tone: "pending" },
  { time: "11:00", summary: "BS. Linh · Khám tim mạch · Vắng mặt", tone: "noShow" },
  { time: "12:00", summary: "BS. Mai · Da liễu · Chờ xác nhận", tone: "pending" },
  { time: "13:00", summary: "BS. Hà · Nhi khoa · Đã tiếp nhận", tone: "checkedIn" },
  { time: "14:00", summary: "BS. Linh · Khám tim mạch · Đã xác nhận", tone: "confirmed" },
  { time: "15:00", summary: "BS. Hà · Nhi khoa · Đã tiếp nhận", tone: "checkedIn" }
];

export const recentPatientRows: RecentPatientRow[] = [
  { name: "Nguyễn Minh Anh", registeredDate: "11/05/2026" },
  { name: "Trần Quốc Bảo", registeredDate: "12/05/2026" },
  { name: "Lê Hoàng Yến", registeredDate: "13/05/2026" },
  { name: "Phạm Văn Đức", registeredDate: "14/05/2026" },
  { name: "Võ Thị Hoa", registeredDate: "15/05/2026" },
  { name: "Đặng Minh Quân", registeredDate: "16/05/2026" }
];

export const dashboardQuickActions: DashboardQuickAction[] = [
  { label: "Tạo lịch hẹn mới", to: "/appointments?create=1" },
  { label: "Hồ sơ bệnh nhân", to: "/patients" },
  { label: "Thêm bác sĩ", to: "/staff/new" },
  { label: "Báo cáo doanh thu", to: "/reports" },
  { label: "Cập nhật Slider", to: "/website/sliders" },
  { label: "Kho giao diện mẫu", to: "/website/templates" }
];

export function getDashboardQuickActionRoute(action: DashboardQuickAction): string {
  return action.to;
}
