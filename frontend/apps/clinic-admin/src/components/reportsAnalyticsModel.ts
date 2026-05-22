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
  { value: "overview", label: "Overview" },
  { value: "appointments", label: "Appointments" },
  { value: "services", label: "Services" },
  { value: "doctors", label: "Doctors" },
  { value: "revenue", label: "Revenue" },
  { value: "customers", label: "Customers" }
];

export const reportsAnalyticsRanges: ReportsAnalyticsRange[] = [
  { value: "week", label: "This week" },
  { value: "month", label: "This month" },
  { value: "quarter", label: "This quarter" },
  { value: "custom", label: "Custom..." }
];

export const reportsChartPlaceholders: ReportsChartPlaceholder[] = [
  {
    id: "appointments-by-service",
    title: "Appointments by service (pie)",
    label: "Appointments by service (pie)"
  },
  {
    id: "appointment-trend",
    title: "Appointment trend (line 12m)",
    label: "Appointment trend (line 12m)"
  }
];

export function buildReportsAnalyticsMetrics(): ReportsAnalyticsMetric[] {
  return [
    {
      label: "Total appointments",
      value: "1,248",
      meta: "+12% MoM",
      tone: "primary"
    },
    {
      label: "Revenue",
      value: "584M VND",
      meta: "+18% MoM",
      tone: "success"
    },
    {
      label: "No-show rate",
      value: "3.2%",
      meta: "-0.4% MoM",
      tone: "warning"
    },
    {
      label: "Patient satisfaction",
      value: "4.87/5",
      meta: "184 reviews",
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
