<script setup lang="ts">
import { onMounted, ref } from "vue";
import { Download } from "lucide-vue-next";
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

const loading = ref(false);
const errorMessage = ref("");
const activeTab = ref<ReportsAnalyticsTabValue>("overview");
const selectedRange = ref<ReportsAnalyticsRange["value"]>("month");
const exportActionStatus = ref("");
const reportExportAuditRows = ref<ReportExportResponse[]>([]);
const selectedReportExportAudit = ref<ReportExportResponse | null>(null);
const loadingReportExportAuditId = ref<string | null>(null);
const metrics = buildReportsAnalyticsMetrics();

onMounted(() => {
  void loadReportExportAuditRows();
});

function metricClass(tone: ReportsMetricTone) {
  return `metric-card metric-card--${tone}`;
}

async function loadReportExportAuditRows() {
  try {
    const response = await clinicOperationsClient.listReportExportRequests(5);
    reportExportAuditRows.value = response.items;
    if (selectedReportExportAudit.value && !response.items.some((row) => row.id === selectedReportExportAudit.value?.id)) {
      selectedReportExportAudit.value = null;
    }
  } catch {
    reportExportAuditRows.value = [];
    selectedReportExportAudit.value = null;
  }
}

function selectReportsTab(tab: ReportsAnalyticsTabValue) {
  activeTab.value = tab;
}

function selectReportsRange(rangeValue: ReportsAnalyticsRange["value"]) {
  selectedRange.value = rangeValue;
}

async function recordExportAction() {
  const range = reportsAnalyticsRanges.find((item) => item.value === selectedRange.value);
  const tab = reportsAnalyticsTabs.find((item) => item.value === activeTab.value);
  const fileName = buildReportsAnalyticsExportFileName(activeTab.value, selectedRange.value);
  const csv = buildReportsAnalyticsCsv({
    tabLabel: tab?.label ?? "Báo cáo",
    rangeLabel: range?.label ?? "Kỳ hiện tại",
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
    await loadReportExportAuditRows();
  }
  exportActionStatus.value = `Đã xuất tệp báo cáo ${fileName} thành công.`;
}

async function viewReportExportAuditDetail(row: ReportExportResponse) {
  loadingReportExportAuditId.value = row.id;
  try {
    const response = await clinicOperationsClient.getReportExportRequest(row.id);
    selectedReportExportAudit.value = response.items;
  } catch {
    exportActionStatus.value = `Không tải được chi tiết lịch sử xuất tệp ${row.fileName}.`;
  } finally {
    loadingReportExportAuditId.value = null;
  }
}
</script>

<template>
  <section class="reports-analytics-page">
    <StatePanel
      v-if="loading"
      title="Đang tải báo cáo thống kê..."
      description="Đang tổng hợp chỉ số vận hành và biểu đồ phân tích."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được báo cáo thống kê"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <div class="tabs" role="tablist" aria-label="Nhóm báo cáo thống kê">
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
        <div class="range-tabs" role="tablist" aria-label="Khoảng thời gian thống kê">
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
        <AppButton label="Xuất tệp CSV" variant="secondary" @click="recordExportAction">
          <template #icon>
            <Download :size="15" />
          </template>
        </AppButton>
      </div>

      <p v-if="exportActionStatus" class="reports-action-status" role="status" aria-live="polite">
        {{ exportActionStatus }}
      </p>

      <section class="metrics-grid" aria-label="Chỉ số báo cáo">
        <article v-for="metric in metrics" :key="metric.label" :class="metricClass(metric.tone)">
          <p>{{ metric.label }}</p>
          <strong>{{ metric.value }}</strong>
          <span>{{ metric.meta }}</span>
        </article>
      </section>

      <section class="charts-grid" aria-label="Biểu đồ phân tích">
        <article v-for="chart in reportsChartPlaceholders" :key="chart.id" class="chart-card">
          <h2>{{ chart.title }}</h2>
          <div class="chart-placeholder" role="img" :aria-label="chart.label">
            <span>{{ chart.label }}</span>
          </div>
        </article>
      </section>

      <section v-if="reportExportAuditRows.length > 0" class="reports-export-audit-card" aria-labelledby="reports-export-audit-title">
        <div class="reports-export-audit-heading">
          <p>Nhật ký xuất báo cáo</p>
          <h2 id="reports-export-audit-title">Các lần xuất tệp gần nhất</h2>
        </div>
        <ul>
          <li v-for="row in reportExportAuditRows" :key="row.id">
            <div>
              <strong>{{ row.fileName }}</strong>
              <span>{{ row.reportKey }} / {{ row.rangeKey }} · {{ new Date(row.createdAtUtc).toLocaleString("vi-VN") }}</span>
            </div>
            <button
              type="button"
              class="reports-export-detail-button"
              :disabled="loadingReportExportAuditId === row.id"
              @click="viewReportExportAuditDetail(row)"
            >
              {{ loadingReportExportAuditId === row.id ? "Đang tải..." : "Xem chi tiết" }}
            </button>
            <dl v-if="selectedReportExportAudit?.id === row.id" class="reports-export-audit-detail">
              <div>
                <dt>Tên tệp</dt>
                <dd>{{ selectedReportExportAudit.fileName }}</dd>
              </div>
              <div>
                <dt>Phân mục</dt>
                <dd>{{ selectedReportExportAudit.reportKey }} / {{ selectedReportExportAudit.rangeKey }}</dd>
              </div>
              <div>
                <dt>Số chỉ số</dt>
                <dd>{{ selectedReportExportAudit.metricCount }}</dd>
              </div>
              <div>
                <dt>Người thực hiện</dt>
                <dd>{{ selectedReportExportAudit.requestedBy ?? "Quản trị viên" }}</dd>
              </div>
            </dl>
          </li>
        </ul>
      </section>
    </template>
  </section>
</template>

<style scoped>
.reports-analytics-page {
  display: grid;
  gap: 16px;
}

.tabs,
.range-tabs {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  width: fit-content;
  max-width: 100%;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 4px;
  background: #FFFFFF;
}

.tabs button,
.range-tabs button {
  border: 0;
  border-radius: 7px;
  padding: 7px 14px;
  color: #475569;
  background: transparent;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.tabs button.active {
  color: #FFFFFF;
  background: #0D9488;
  font-weight: 700;
}

.range-tabs button.active {
  color: #FFFFFF;
  background: #0F172A;
  font-weight: 700;
}

.reports-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.reports-action-status {
  margin: 0;
  border: 1px solid #99F6E4;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
}

.metric-card,
.chart-card,
.reports-export-audit-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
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
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.metric-card strong {
  color: var(--metric-color, #0D9488);
  font-size: 26px;
  font-weight: 800;
  line-height: 34px;
  font-variant-numeric: tabular-nums;
}

.metric-card span {
  color: #64748B;
  font-size: 12px;
}

.metric-card--primary { --metric-color: #0D9488; }
.metric-card--success { --metric-color: #059669; }
.metric-card--warning { --metric-color: #D97706; }
.metric-card--secondary { --metric-color: #0284C7; }

.charts-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.chart-card {
  display: grid;
  gap: 12px;
  padding: 20px;
}

.chart-card h2 {
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.chart-placeholder {
  min-height: 240px;
  display: grid;
  place-items: center;
  border: 1px dashed #CBD5E1;
  border-radius: 12px;
  background: #F8FAFC;
  padding: 16px;
}

.chart-placeholder span {
  color: #64748B;
  font-size: 13px;
  text-align: center;
}

.reports-export-audit-card {
  display: grid;
  gap: 12px;
  padding: 18px 20px;
}

.reports-export-audit-heading p {
  margin: 0;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
}

.reports-export-audit-heading h2 {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
}

.reports-export-audit-card ul {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 8px;
}

.reports-export-audit-card li {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 10px;
  align-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F8FAFC;
}

.reports-export-audit-card strong {
  display: block;
  color: #0F172A;
  font-size: 13px;
}

.reports-export-audit-card span {
  color: #64748B;
  font-size: 12px;
}

.reports-export-detail-button {
  min-height: 32px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.reports-export-audit-detail {
  grid-column: 1 / -1;
  margin: 0;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 10px;
  border-top: 1px solid #E2E8F0;
  padding-top: 10px;
}

.reports-export-audit-detail dt {
  color: #64748B;
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
}

.reports-export-audit-detail dd {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

@media (max-width: 1080px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .charts-grid,
  .reports-export-audit-detail {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .metrics-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
