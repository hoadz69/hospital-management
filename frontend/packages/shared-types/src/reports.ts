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
