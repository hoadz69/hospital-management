export type ReportsAnalyticsTabValue = "overview" | "appointments" | "services" | "doctors" | "revenue" | "customers";

export type ReportsAnalyticsTab = {
  value: ReportsAnalyticsTabValue;
  label: string;
};

export type ReportsAnalyticsRange = {
  value: "week" | "month" | "quarter" | "custom";
  label: string;
};

export type ReportsMetricTone = "primary" | "success" | "warning" | "secondary";

export type ReportsAnalyticsMetric = {
  label: string;
  value: string;
  meta: string;
  tone: ReportsMetricTone;
};

export type ReportsAnalyticsCsvInput = {
  tabLabel: string;
  rangeLabel: string;
  metrics: readonly ReportsAnalyticsMetric[];
};

export type ReportsChartPlaceholder = {
  id: string;
  title: string;
  label: string;
};

export const reportsAnalyticsTabs: ReportsAnalyticsTab[] = [
  { value: "overview", label: "Tổng quan" },
  { value: "appointments", label: "Lịch hẹn" },
  { value: "services", label: "Dịch vụ" },
  { value: "doctors", label: "Bác sĩ" },
  { value: "revenue", label: "Doanh thu" },
  { value: "customers", label: "Bệnh nhân" }
];

export const reportsAnalyticsRanges: ReportsAnalyticsRange[] = [
  { value: "week", label: "Tuần này" },
  { value: "month", label: "Tháng này" },
  { value: "quarter", label: "Quý này" },
  { value: "custom", label: "Tùy chọn" }
];

export const reportsChartPlaceholders: ReportsChartPlaceholder[] = [
  {
    id: "appointments-by-service",
    title: "Tỷ trọng lịch hẹn theo dịch vụ",
    label: "Biểu đồ cơ cấu lịch hẹn theo nhóm dịch vụ khám"
  },
  {
    id: "appointment-trend",
    title: "Xu hướng lượt khám 12 tháng gần nhất",
    label: "Biểu đồ xu hướng lượt đặt hẹn theo tháng"
  }
];

export function buildReportsAnalyticsMetrics(): ReportsAnalyticsMetric[] {
  return [
    {
      label: "Tổng lịch hẹn",
      value: "1.248",
      meta: "+12% so với tháng trước",
      tone: "primary"
    },
    {
      label: "Doanh thu",
      value: "584 tr ₫",
      meta: "+18% so với tháng trước",
      tone: "success"
    },
    {
      label: "Tỷ lệ vắng mặt",
      value: "3,2%",
      meta: "-0,4% so với tháng trước",
      tone: "warning"
    },
    {
      label: "Mức độ hài lòng",
      value: "4,87/5",
      meta: "184 lượt đánh giá",
      tone: "secondary"
    }
  ];
}

function escapeCsvCell(value: string): string {
  const normalized = value.replace(/\r?\n/g, " ").trim();
  if (!/[",]/.test(normalized)) {
    return normalized;
  }

  return `"${normalized.replace(/"/g, '""')}"`;
}

export function buildReportsAnalyticsCsv(input: ReportsAnalyticsCsvInput): string {
  const rows = [
    ["Scope", input.tabLabel],
    ["Range", input.rangeLabel],
    [],
    ["Metric", "Value", "Meta", "Tone"],
    ...input.metrics.map((metric) => [metric.label, metric.value, metric.meta, metric.tone])
  ];

  return rows.map((row) => row.map(escapeCsvCell).join(",")).join("\n");
}

export function buildReportsAnalyticsExportFileName(
  tab: ReportsAnalyticsTabValue,
  range: ReportsAnalyticsRange["value"]
): string {
  return `clinic-reports-${tab}-${range}.csv`;
}
