export type ReportExportFormat = "csv";

export type ReportExportRequest = {
  reportKey: string;
  rangeKey: string;
  format: ReportExportFormat;
  fileName: string;
  metricCount: number;
  requestedBy?: string;
  auditReason: string;
};

export type ReportExportResponse = {
  id: string;
  tenantId: string;
  reportKey: string;
  rangeKey: string;
  format: ReportExportFormat;
  fileName: string;
  metricCount: number;
  status: string;
  requestedBy?: string | null;
  auditReason: string;
  createdAtUtc: string;
  source: string;
};

export type ReportExportListResponse = {
  items: ReportExportResponse[];
  total: number;
};

export type DashboardTimelineTone = "confirmed" | "checkedIn" | "pending" | "noShow";

export type DashboardKpiSummary = {
  todayAppointments: number;
  pendingAppointments: number;
  revenueTodayVnd: number;
  noShowRatePercent: number;
  newPatientsThisWeek: number;
  activeDoctors: number;
  totalDoctors: number;
};

export type DashboardTimelineSlot = {
  appointmentId: string;
  time: string;
  endTime: string | null;
  patientName: string;
  doctorName: string;
  serviceName: string;
  status: string;
  tone: DashboardTimelineTone;
  summary: string;
};

export type DashboardRecentPatient = {
  patientId: string;
  fullName: string;
  phone: string | null;
  registeredDate: string;
  createdAtUtc: string;
};

export type DashboardOverviewResponse = {
  tenantId: string;
  date: string;
  kpis: DashboardKpiSummary;
  timelineSlots: DashboardTimelineSlot[];
  recentPatients: DashboardRecentPatient[];
  source: string;
  generatedAtUtc: string;
};
