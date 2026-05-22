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
  { label: "Today appt", value: "47", meta: "+8 vs yesterday", tone: "primary" },
  { label: "Pending approval", value: "12", meta: "Can xac nhan", tone: "warning" },
  { label: "Revenue today", value: "32.4M", meta: "+18% WoW", tone: "success" },
  { label: "No-show rate", value: "3.2%", meta: "Muc tieu <5%", tone: "danger" },
  { label: "New patient", value: "8", meta: "Tuan nay", tone: "accent" },
  { label: "Online doctors", value: "14/18", meta: "78% online", tone: "specialty" }
];

export const dashboardTimelineSlots: DashboardTimelineSlot[] = [
  { time: "8:00", summary: "BS Linh · Kham tim · 14:30 confirmed", tone: "confirmed" },
  { time: "9:00", summary: "BS Ha · Nhi · checked-in", tone: "checkedIn" },
  { time: "10:00", summary: "BS Mai · Da lieu · pending", tone: "confirmed" },
  { time: "11:00", summary: "BS Linh · Kham tim · 14:30 confirmed", tone: "noShow" },
  { time: "12:00", summary: "BS Mai · Da lieu · pending", tone: "confirmed" },
  { time: "13:00", summary: "BS Ha · Nhi · checked-in", tone: "checkedIn" },
  { time: "14:00", summary: "BS Linh · Kham tim · 14:30 confirmed", tone: "confirmed" },
  { time: "15:00", summary: "BS Ha · Nhi · checked-in", tone: "checkedIn" },
  { time: "16:00", summary: "BS Mai · Da lieu · pending", tone: "confirmed" },
  { time: "17:00", summary: "BS Linh · Kham tim · 14:30 confirmed", tone: "noShow" },
  { time: "18:00", summary: "BS Mai · Da lieu · pending", tone: "confirmed" },
  { time: "19:00", summary: "BS Ha · Nhi · checked-in", tone: "checkedIn" }
];

export const recentPatientRows: RecentPatientRow[] = [
  { name: "Benh nhan 1", registeredDate: "11/05/2026" },
  { name: "Benh nhan 2", registeredDate: "12/05/2026" },
  { name: "Benh nhan 3", registeredDate: "13/05/2026" },
  { name: "Benh nhan 4", registeredDate: "14/05/2026" },
  { name: "Benh nhan 5", registeredDate: "15/05/2026" },
  { name: "Benh nhan 6", registeredDate: "16/05/2026" }
];

export const dashboardQuickActions: DashboardQuickAction[] = [
  { label: "+ Lich hen moi", to: "/appointments" },
  { label: "Dang ky BN", to: "/patients" },
  { label: "+ Bac si", to: "/staff/new" },
  { label: "Bao cao doanh thu", to: "/reports" },
  { label: "Cap nhat slider", to: "/website/sliders" },
  { label: "Templates", to: "/website/templates" }
];

export function getDashboardQuickActionRoute(action: DashboardQuickAction): string {
  return action.to;
}
