<script setup lang="ts">
import { onMounted, ref } from "vue";
import { AppButton, StatePanel } from "@clinic-saas/ui";
import type { ReportExportResponse } from "@clinic-saas/shared-types";
import {
  buildReportsAnalyticsCsv,
  buildReportsAnalyticsExportFileName,
  buildReportsAnalyticsMetrics,
  reportsAnalyticsRanges,
  reportsAnalyticsTabs,
  reportsChartPlaceholders,
  type ReportsAnalyticsRange,
  type ReportsAnalyticsTabValue,
  type ReportsMetricTone
} from "../components/reportsAnalyticsModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";

type ReportsActionDraft = {
  sourceLabel: string;
  title: string;
  detail: string;
  backendScope: string;
};

const loading = ref(false);
const errorMessage = ref("");
const activeTab = ref<ReportsAnalyticsTabValue>("overview");
const selectedRange = ref<ReportsAnalyticsRange["value"]>("month");
const exportActionStatus = ref("");
const reportsActionDraft = ref<ReportsActionDraft | null>(null);
const reportExportAuditRows = ref<ReportExportResponse[]>([]);
const reportExportAuditSource = ref<"api" | "mock" | "local">("local");
const selectedReportExportAudit = ref<ReportExportResponse | null>(null);
const loadingReportExportAuditId = ref<string | null>(null);
const metrics = buildReportsAnalyticsMetrics();

onMounted(() => {
  void loadReportExportAuditRows();
});

function metricClass(tone: ReportsMetricTone) {
  return `metric-card metric-card--${tone}`;
}

function recordReportsAction(title: string, detail: string, sourceLabel = "Local reports draft") {
  reportsActionDraft.value = {
    sourceLabel,
    title,
    detail,
    backendScope: sourceLabel.includes("API")
      ? "Report export audit da duoc ghi provider-free; aggregation/query/export provider van la backend slice sau."
      : "Reporting query, aggregation, persisted export va audit trail van la backend/API slice sau."
  };
  exportActionStatus.value = `${title}: ${detail}`;
}

async function loadReportExportAuditRows() {
  try {
    const response = await clinicOperationsClient.listReportExportRequests(5);
    reportExportAuditRows.value = response.items;
    reportExportAuditSource.value = response.source;
    if (selectedReportExportAudit.value && !response.items.some((row) => row.id === selectedReportExportAudit.value?.id)) {
      selectedReportExportAudit.value = null;
    }
  } catch {
    reportExportAuditRows.value = [];
    reportExportAuditSource.value = "local";
    selectedReportExportAudit.value = null;
  }
}

function selectReportsTab(tab: ReportsAnalyticsTabValue) {
  activeTab.value = tab;
  const selected = reportsAnalyticsTabs.find((item) => item.value === tab);
  recordReportsAction(
    "Reports tab draft",
    `${selected?.label ?? "Reports"}: chuyen tab trong snapshot local; reporting query API theo tab chua duoc goi.`
  );
}

function selectReportsRange(rangeValue: ReportsAnalyticsRange["value"]) {
  selectedRange.value = rangeValue;
  const selected = reportsAnalyticsRanges.find((item) => item.value === rangeValue);
  recordReportsAction(
    "Reports range draft",
    `${selected?.label ?? "Range hien tai"}: chuyen range trong snapshot local; reporting aggregation API chua duoc goi.`
  );
}

async function recordExportAction() {
  const range = reportsAnalyticsRanges.find((item) => item.value === selectedRange.value);
  const tab = reportsAnalyticsTabs.find((item) => item.value === activeTab.value);
  const fileName = buildReportsAnalyticsExportFileName(activeTab.value, selectedRange.value);
  const csv = buildReportsAnalyticsCsv({
    tabLabel: tab?.label ?? "Reports",
    rangeLabel: range?.label ?? "current range",
    metrics
  });
  const auditResult = await clinicOperationsClient.registerReportExportRequest({
    reportKey: activeTab.value,
    rangeKey: selectedRange.value,
    format: "csv",
    fileName,
    metricCount: metrics.length,
    requestedBy: "clinic-admin",
    auditReason: `clinic-admin.reports.export.${activeTab.value}.${selectedRange.value}`
  });
  const blob = new Blob([csv], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.click();
  URL.revokeObjectURL(url);

  if (auditResult.source === "api") {
    reportExportAuditRows.value = [
      auditResult.items,
      ...reportExportAuditRows.value.filter((item) => item.id !== auditResult.items.id)
    ].slice(0, 5);
    reportExportAuditSource.value = "api";
    await loadReportExportAuditRows();
    recordReportsAction(
      "Reports CSV export audited",
      `Da ghi audit ${auditResult.items.id} cho ${fileName}; CSV van duoc tao tu snapshot KPI hien tai.`,
      "API-backed reports export audit"
    );
    return;
  }

  recordReportsAction(
    "Reports CSV export fallback",
    `Da tao ${fileName} tu snapshot KPI hien tai; report export audit dang o local fallback.`
  );
}

async function viewReportExportAuditDetail(row: ReportExportResponse) {
  loadingReportExportAuditId.value = row.id;
  exportActionStatus.value = `${row.fileName}: dang tai chi tiet report export audit.`;

  try {
    const response = await clinicOperationsClient.getReportExportRequest(row.id);
    selectedReportExportAudit.value = response.items;
    reportExportAuditSource.value = response.source;
    exportActionStatus.value =
      response.source === "api"
        ? `${response.items.fileName}: da tai chi tiet audit tu Report Service.`
        : `${row.fileName}: chi tiet audit dang dung local fallback.`;
  } catch {
    exportActionStatus.value = `${row.fileName}: khong tai duoc chi tiet report export audit.`;
  } finally {
    loadingReportExportAuditId.value = null;
  }
}
</script>

<template>
  <section class="reports-analytics-page">
    <StatePanel
      v-if="loading"
      title="Dang tai bao cao"
      description="Reports se hien thi KPI, tab analytics va bieu do theo Figma V3."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Khong tai duoc reports"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <div class="tabs" role="tablist" aria-label="Reports analytics views">
        <button
          v-for="tab in reportsAnalyticsTabs"
          :key="tab.value"
          type="button"
          :class="{ active: activeTab === tab.value }"
          @click="selectReportsTab(tab.value)"
        >
          {{ tab.label }}
        </button>
      </div>

      <div class="reports-toolbar">
        <div class="range-tabs" role="tablist" aria-label="Reports date range">
          <button
            v-for="range in reportsAnalyticsRanges"
            :key="range.value"
            type="button"
            :class="{ active: selectedRange === range.value }"
            @click="selectReportsRange(range.value)"
          >
            {{ range.label }}
          </button>
        </div>
        <AppButton label="Export CSV" variant="secondary" @click="recordExportAction" />
      </div>

      <p v-if="exportActionStatus" class="reports-action-status" role="status" aria-live="polite">
        {{ exportActionStatus }}
      </p>
      <section v-if="reportsActionDraft" class="reports-action-draft-card" aria-labelledby="reports-action-draft-title">
        <p>{{ reportsActionDraft.sourceLabel }}</p>
        <h2 id="reports-action-draft-title">{{ reportsActionDraft.title }}</h2>
        <span>{{ reportsActionDraft.detail }}</span>
        <small>{{ reportsActionDraft.backendScope }}</small>
      </section>

      <section v-if="reportExportAuditRows.length > 0" class="reports-export-audit-card" aria-labelledby="reports-export-audit-title">
        <div class="reports-export-audit-heading">
          <p>{{ reportExportAuditSource === "api" ? "API export audit" : "Local export audit" }}</p>
          <h2 id="reports-export-audit-title">Export audit gần nhất</h2>
        </div>
        <ul>
          <li v-for="row in reportExportAuditRows" :key="row.id">
            <div>
              <strong>{{ row.fileName }}</strong>
              <span>{{ row.status }} · {{ row.reportKey }} / {{ row.rangeKey }} · {{ row.createdAtUtc }}</span>
            </div>
            <button
              type="button"
              class="reports-export-detail-button"
              :disabled="loadingReportExportAuditId === row.id"
              @click="viewReportExportAuditDetail(row)"
            >
              {{ loadingReportExportAuditId === row.id ? "Đang tải" : "Xem chi tiết" }}
            </button>
            <dl v-if="selectedReportExportAudit?.id === row.id" class="reports-export-audit-detail">
              <div>
                <dt>File</dt>
                <dd>{{ selectedReportExportAudit.fileName }}</dd>
              </div>
              <div>
                <dt>Report</dt>
                <dd>{{ selectedReportExportAudit.reportKey }} / {{ selectedReportExportAudit.rangeKey }}</dd>
              </div>
              <div>
                <dt>Metric</dt>
                <dd>{{ selectedReportExportAudit.metricCount }}</dd>
              </div>
              <div>
                <dt>Status</dt>
                <dd>{{ selectedReportExportAudit.status }}</dd>
              </div>
              <div>
                <dt>Actor</dt>
                <dd>{{ selectedReportExportAudit.requestedBy ?? "unknown" }}</dd>
              </div>
              <div>
                <dt>Reason</dt>
                <dd>{{ selectedReportExportAudit.auditReason }}</dd>
              </div>
              <div>
                <dt>Time</dt>
                <dd>{{ selectedReportExportAudit.createdAtUtc }}</dd>
              </div>
              <div>
                <dt>Source</dt>
                <dd>{{ selectedReportExportAudit.source }}</dd>
              </div>
            </dl>
          </li>
        </ul>
      </section>

      <section class="metrics-grid" aria-label="Reports KPI">
        <article v-for="metric in metrics" :key="metric.label" :class="metricClass(metric.tone)">
          <p>{{ metric.label }}</p>
          <strong>{{ metric.value }}</strong>
          <span>{{ metric.meta }}</span>
        </article>
      </section>

      <section class="charts-grid" aria-label="Reports charts">
        <article v-for="chart in reportsChartPlaceholders" :key="chart.id" class="chart-card">
          <h2>{{ chart.title }}</h2>
          <div class="chart-placeholder" role="img" :aria-label="chart.label">
            <span>{{ chart.label }}</span>
          </div>
        </article>
      </section>
    </template>
  </section>
</template>

<style scoped>
.reports-analytics-page {
  display: grid;
  gap: var(--space-4);
}

.tabs,
.range-tabs {
  min-width: 0;
  display: flex;
  width: max-content;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.tabs {
  max-width: 100%;
  overflow-x: auto;
}

.tabs button,
.range-tabs button {
  border: 0;
  border-radius: 6px;
  padding: 6px 14px;
  color: var(--color-text-secondary);
  background: transparent;
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.tabs button.active {
  color: var(--color-on-brand);
  background: var(--color-brand-primary);
}

.range-tabs button.active {
  color: var(--color-on-brand);
  background: var(--color-text-primary);
}

.reports-toolbar {
  min-width: 0;
  display: flex;
  min-height: 64px;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.reports-toolbar :deep(.app-button) {
  min-height: 34px;
  padding: 0 14px;
  border-color: var(--color-border-strong);
  background: var(--color-surface-muted);
  border-radius: 8px;
  font-size: 12px;
}

.reports-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.reports-action-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 28%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 7%, var(--color-surface-elevated));
}

.reports-action-draft-card p,
.reports-action-draft-card h2,
.reports-action-draft-card span,
.reports-action-draft-card small {
  margin: 0;
}

.reports-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  letter-spacing: 0;
  line-height: 15px;
  text-transform: uppercase;
}

.reports-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.reports-action-draft-card span,
.reports-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.reports-export-audit-card {
  display: grid;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 14px 16px;
  background: var(--color-surface-elevated);
}

.reports-export-audit-heading {
  display: grid;
  gap: 2px;
}

.reports-export-audit-card p,
.reports-export-audit-card h2,
.reports-export-audit-card ul,
.reports-export-audit-detail,
.reports-export-audit-detail dd {
  margin: 0;
}

.reports-export-audit-card p,
.reports-export-audit-card span,
.reports-export-audit-detail dt,
.reports-export-audit-detail dd {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.reports-export-audit-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.reports-export-audit-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 900;
  line-height: 20px;
}

.reports-export-audit-card ul {
  display: grid;
  gap: 8px;
  padding: 0;
  list-style: none;
}

.reports-export-audit-card li {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: 10px;
}

.reports-export-audit-card li > div {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.reports-export-audit-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
}

.reports-export-detail-button {
  min-height: 30px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 900;
  cursor: pointer;
}

.reports-export-detail-button:disabled {
  cursor: wait;
  opacity: 0.62;
}

.reports-export-audit-detail {
  grid-column: 1 / -1;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
}

.reports-export-audit-detail dt {
  color: var(--color-text-muted);
  font-size: 10px;
  font-weight: 900;
  line-height: 14px;
  text-transform: uppercase;
}

.reports-export-audit-detail dd {
  min-width: 0;
  overflow-wrap: anywhere;
}

.metrics-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.metric-card,
.chart-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.metric-card {
  display: grid;
  gap: 4px;
  padding: 18px 20px;
}

.metric-card p,
.metric-card strong,
.metric-card span,
.chart-card h2 {
  margin: 0;
}

.metric-card p {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0.04em;
}

.metric-card strong {
  color: var(--metric-color, var(--color-brand-primary));
  font-size: 28px;
  font-weight: 900;
  line-height: 36px;
}

.metric-card span {
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 15px;
}

.metric-card--primary {
  --metric-color: var(--color-brand-primary);
}

.metric-card--success {
  --metric-color: var(--color-status-success);
}

.metric-card--warning {
  --metric-color: var(--color-status-warning);
}

.metric-card--secondary {
  --metric-color: var(--color-brand-secondary);
}

.charts-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.chart-card {
  display: grid;
  gap: var(--space-3);
  padding: 18px 20px;
}

.chart-card h2 {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 800;
  line-height: 18px;
}

.chart-placeholder {
  min-height: 280px;
  display: grid;
  place-items: center;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-surface-muted) 78%, var(--color-surface-elevated));
}

.chart-placeholder span {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 600;
  text-align: center;
}

@media (max-width: 1080px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .charts-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .reports-toolbar {
    min-height: auto;
    align-items: stretch;
    flex-direction: column;
  }

  .tabs,
  .range-tabs {
    min-width: 0;
    max-width: 100%;
    width: 100%;
    overflow-x: auto;
  }

  .tabs button,
  .range-tabs button {
    flex: 1 0 auto;
  }

  .metrics-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .reports-export-audit-card li,
  .reports-export-audit-detail {
    grid-template-columns: minmax(0, 1fr);
  }

  .metric-card,
  .chart-card {
    border-radius: 10px;
  }

  .chart-placeholder {
    min-height: 220px;
  }
}
</style>
