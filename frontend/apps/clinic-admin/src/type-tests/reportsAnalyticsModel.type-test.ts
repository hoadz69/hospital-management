import {
  buildReportsAnalyticsCsv,
  buildReportsAnalyticsExportFileName,
  buildReportsAnalyticsMetrics
} from "../components/reportsAnalyticsModel";

const csv = buildReportsAnalyticsCsv({
  tabLabel: "Revenue",
  rangeLabel: "This month",
  metrics: buildReportsAnalyticsMetrics()
});

csv satisfies string;
buildReportsAnalyticsExportFileName("revenue", "month") satisfies string;
