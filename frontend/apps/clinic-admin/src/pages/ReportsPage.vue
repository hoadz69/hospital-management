<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { CheckCircle2, Download, FileSpreadsheet } from "lucide-vue-next";
import { AppButton, StatePanel } from "@clinic-saas/ui";
import type { ReportExportResponse } from "@clinic-saas/shared-types";
import {
  buildMonthlyTrendData,
  buildReportsAnalyticsCsv,
  buildReportsAnalyticsExportFileName,
  buildReportsAnalyticsMetrics,
  buildServiceShareData,
  formatReportRangeLabel,
  formatReportScopeLabel,
  reportsAnalyticsRanges,
  reportsAnalyticsTabs,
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

const activeDonutId = ref<string | null>(null);
const activeTrendIndex = ref<number | null>(null);

const metrics = computed(() => buildReportsAnalyticsMetrics(selectedRange.value, activeTab.value));
const serviceShareItems = computed(() => buildServiceShareData(selectedRange.value, activeTab.value));
const monthlyTrendItems = computed(() => buildMonthlyTrendData(selectedRange.value, activeTab.value));

const donutCardTitle = computed(() => {
  const titles: Record<ReportsAnalyticsTabValue, string> = {
    overview: "Tỷ trọng lịch hẹn theo dịch vụ",
    appointments: "Tỷ trọng lịch hẹn theo kênh đặt khám",
    services: "Tỷ trọng sử dụng theo nhóm dịch vụ",
    doctors: "Phân bổ lượt khám theo bác sĩ",
    revenue: "Cơ cấu doanh thu theo mảng dịch vụ",
    customers: "Cơ cấu bệnh nhân theo nhóm tuổi"
  };
  return titles[activeTab.value];
});

const donutUnitLabel = computed(() => (activeTab.value === "revenue" ? "tr ₫" : "lượt"));

// Donut SVG calculation (r = 74, C = 2 * PI * 74)
const DONUT_RADIUS = 74;
const DONUT_CIRCUMFERENCE = 2 * Math.PI * DONUT_RADIUS;

const serviceShareTotal = computed(() =>
  serviceShareItems.value.reduce((sum, item) => sum + item.count, 0)
);

const donutSegments = computed(() => {
  const total = serviceShareTotal.value || 1;
  let cumulative = 0;

  return serviceShareItems.value.map((item) => {
    const ratio = item.count / total;
    const segmentLength = ratio * DONUT_CIRCUMFERENCE;
    const gap = Math.min(3, segmentLength * 0.12);
    const dashArray = `${Math.max(1, segmentLength - gap)} ${DONUT_CIRCUMFERENCE}`;
    const dashOffset = -cumulative;
    cumulative += segmentLength;

    return {
      ...item,
      dashArray,
      dashOffset
    };
  });
});

const activeDonutSegment = computed(() => {
  if (!activeDonutId.value) {
    return null;
  }
  return serviceShareItems.value.find((item) => item.id === activeDonutId.value) ?? null;
});

// Area + Line + Bar Chart geometry (viewBox="0 0 600 240")
const TREND_W = 600;
const TREND_H = 240;
const TREND_PAD_LEFT = 48;
const TREND_PAD_RIGHT = 18;
const TREND_PAD_TOP = 20;
const TREND_PAD_BOTTOM = 34;
const TREND_PLOT_W = TREND_W - TREND_PAD_LEFT - TREND_PAD_RIGHT;
const TREND_PLOT_H = TREND_H - TREND_PAD_TOP - TREND_PAD_BOTTOM;
const TREND_BOTTOM_Y = TREND_PAD_TOP + TREND_PLOT_H;

function niceTrendCeiling(maxRaw: number): number {
  if (maxRaw <= 0) {
    return 1000;
  }
  const target = maxRaw * 1.1;
  const rawStep = target / 4;
  const magnitude = Math.pow(10, Math.floor(Math.log10(rawStep)));
  const normalized = rawStep / magnitude;
  const candidates = [1, 1.5, 2, 2.5, 3, 3.5, 4, 5, 6, 8, 10];
  const stepFactor = candidates.find((c) => normalized <= c) ?? 10;
  return Math.round(stepFactor * magnitude * 4);
}

const trendChart = computed(() => {
  const rows = monthlyTrendItems.value;
  const maxRaw = Math.max(...rows.map((r) => r.visits), 100);
  const maxY = niceTrendCeiling(maxRaw);

  const yTicks = [0, 1, 2, 3, 4].map((step) => {
    const ratio = step / 4;
    const value = Math.round(maxY * ratio);
    const y = TREND_BOTTOM_Y - ratio * TREND_PLOT_H;
    return { value, y };
  });

  const stepX = TREND_PLOT_W / Math.max(rows.length, 1);
  const barWidth = Math.max(14, stepX * 0.48);

  const points = rows.map((row, index) => {
    const x = TREND_PAD_LEFT + stepX * index + stepX / 2;
    const barH = Math.max(6, (row.visits / maxY) * TREND_PLOT_H);
    const y = TREND_BOTTOM_Y - barH;
    return {
      ...row,
      index,
      x,
      y,
      barX: x - barWidth / 2,
      barW: barWidth,
      barH
    };
  });

  const linePath = points
    .map((pt, idx) => `${idx === 0 ? "M" : "L"} ${pt.x.toFixed(1)} ${pt.y.toFixed(1)}`)
    .join(" ");

  const areaPath =
    points.length > 0
      ? `${linePath} L ${points[points.length - 1].x.toFixed(1)} ${TREND_BOTTOM_Y} L ${points[0].x.toFixed(1)} ${TREND_BOTTOM_Y} Z`
      : "";

  return { yTicks, points, linePath, areaPath };
});

const activeTrendPoint = computed(() => {
  if (activeTrendIndex.value === null) {
    return null;
  }
  return trendChart.value.points[activeTrendIndex.value] ?? null;
});

const activeTrendTooltip = computed(() => {
  const pt = activeTrendPoint.value;
  if (!pt) {
    return null;
  }
  const width = 186;
  const height = 52;
  const x = Math.min(Math.max(pt.x - width / 2, TREND_PAD_LEFT + 2), TREND_W - TREND_PAD_RIGHT - width);
  const preferredY = pt.y - height - 12;
  const y = preferredY < 6 ? Math.min(TREND_BOTTOM_Y - height - 6, pt.y + 14) : preferredY;
  return {
    x,
    y,
    width,
    height,
    title: pt.fullLabel,
    visitsText: `${formatInteger(pt.visits)} lượt khám`,
    revenueText: `Ước tính: ${formatInteger(pt.revenueMillions)} tr ₫`
  };
});

function formatInteger(val: number): string {
  return new Intl.NumberFormat("vi-VN").format(Math.round(val));
}

function formatRequestedByLabel(value: string | null | undefined): string {
  if (!value) {
    return "Quản trị viên phòng khám";
  }
  const normalized = value.trim().toLowerCase();
  if (normalized === "clinic-admin" || normalized === "system" || normalized.startsWith("system.")) {
    return "Quản trị viên phòng khám";
  }
  return value;
}

function formatDateTimeVi(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  const hh = String(date.getHours()).padStart(2, "0");
  const min = String(date.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
}

onMounted(() => {
  void loadReportExportAuditRows();
});

function metricClass(tone: ReportsMetricTone) {
  return `metric-card metric-card--${tone}`;
}

async function loadReportExportAuditRows() {
  try {
    const response = await clinicOperationsClient.listReportExportRequests(5);
    if (response.items.length > 0) {
      reportExportAuditRows.value = response.items;
    }
    if (selectedReportExportAudit.value && !reportExportAuditRows.value.some((row) => row.id === selectedReportExportAudit.value?.id)) {
      selectedReportExportAudit.value = null;
    }
  } catch {
    // Giữ trạng thái lịch sự nếu máy chủ nhật ký tạm bận
  }
}

function selectReportsTab(tab: ReportsAnalyticsTabValue) {
  activeTab.value = tab;
  activeDonutId.value = null;
  activeTrendIndex.value = null;
}

function selectReportsRange(rangeValue: ReportsAnalyticsRange["value"]) {
  selectedRange.value = rangeValue;
  activeDonutId.value = null;
  activeTrendIndex.value = null;
}

async function recordExportAction() {
  const range = reportsAnalyticsRanges.find((item) => item.value === selectedRange.value);
  const tab = reportsAnalyticsTabs.find((item) => item.value === activeTab.value);
  const fileName = buildReportsAnalyticsExportFileName(activeTab.value, selectedRange.value);
  const currentMetrics = metrics.value;
  const csv = buildReportsAnalyticsCsv({
    tabLabel: tab?.label ?? "Tổng quan",
    rangeLabel: range?.label ?? "Tháng này",
    metrics: currentMetrics
  });

  // Luôn tải file CSV có UTF-8 BOM ngay lập tức để Excel hiển thị đúng dấu tiếng Việt
  const blob = new Blob(["\uFEFF", csv], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.click();
  URL.revokeObjectURL(url);

  const localRecord: ReportExportResponse = {
    id: `export-${Date.now()}`,
    tenantId: "local",
    reportKey: activeTab.value,
    rangeKey: selectedRange.value,
    format: "csv",
    fileName,
    metricCount: currentMetrics.length,
    status: "completed",
    requestedBy: "Quản trị viên phòng khám",
    auditReason: `clinic-admin.reports.export.${activeTab.value}.${selectedRange.value}`,
    createdAtUtc: new Date().toISOString(),
    source: "local"
  };

  try {
    const auditResult = await clinicOperationsClient.registerReportExportRequest({
      reportKey: activeTab.value,
      rangeKey: selectedRange.value,
      format: "csv",
      fileName,
      metricCount: currentMetrics.length,
      requestedBy: "clinic-admin",
      auditReason: `clinic-admin.reports.export.${activeTab.value}.${selectedRange.value}`
    });

    const record = auditResult.source === "api" ? auditResult.items : localRecord;
    reportExportAuditRows.value = [
      record,
      ...reportExportAuditRows.value.filter((item) => item.id !== record.id)
    ].slice(0, 5);
  } catch {
    reportExportAuditRows.value = [localRecord, ...reportExportAuditRows.value].slice(0, 5);
  }

  exportActionStatus.value = `Đã xuất tệp báo cáo ${fileName} (UTF-8 chuẩn Excel) thành công.`;
}

async function viewReportExportAuditDetail(row: ReportExportResponse) {
  if (selectedReportExportAudit.value?.id === row.id) {
    selectedReportExportAudit.value = null;
    return;
  }

  if (row.id.startsWith("export-")) {
    selectedReportExportAudit.value = row;
    return;
  }

  loadingReportExportAuditId.value = row.id;
  try {
    const response = await clinicOperationsClient.getReportExportRequest(row.id);
    selectedReportExportAudit.value = response.items;
  } catch {
    selectedReportExportAudit.value = row;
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
      <div class="tabs-scroll-shell">
        <div class="tabs" role="tablist" aria-label="Nhóm báo cáo thống kê">
          <button
            v-for="tab in reportsAnalyticsTabs"
            :key="tab.value"
            type="button"
            role="tab"
            :aria-selected="activeTab === tab.value"
            :class="{ active: activeTab === tab.value }"
            @click="selectReportsTab(tab.value)"
          >
            {{ tab.label }}
          </button>
        </div>
      </div>

      <div class="reports-toolbar">
        <div class="range-tabs" role="tablist" aria-label="Khoảng thời gian thống kê">
          <button
            v-for="range in reportsAnalyticsRanges"
            :key="range.value"
            type="button"
            role="tab"
            :aria-selected="selectedRange === range.value"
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
        <CheckCircle2 :size="16" aria-hidden="true" />
        <span>{{ exportActionStatus }}</span>
      </p>

      <section class="metrics-grid" aria-label="Chỉ số báo cáo">
        <article v-for="metric in metrics" :key="metric.label" :class="metricClass(metric.tone)">
          <p>{{ metric.label }}</p>
          <strong>{{ metric.value }}</strong>
          <span>{{ metric.meta }}</span>
        </article>
      </section>

      <section class="charts-grid" aria-label="Biểu đồ phân tích">
        <!-- BIỂU ĐỒ 1: DONUT CHART SVG + CHÚ GIẢI CHI TIẾT -->
        <article class="chart-card">
          <div class="chart-card-head">
            <div>
              <h2>{{ donutCardTitle }}</h2>
              <p>Chạm hoặc di chuột vào lát cắt để xem chi tiết từng nhóm</p>
            </div>
          </div>

          <div class="donut-layout" @mouseleave="activeDonutId = null">
            <div class="donut-svg-box">
              <svg
                viewBox="0 0 220 220"
                class="donut-svg"
                role="img"
                :aria-label="donutCardTitle"
              >
                <circle
                  cx="110"
                  cy="110"
                  :r="DONUT_RADIUS"
                  fill="none"
                  stroke="#F1F5F9"
                  stroke-width="26"
                />
                <circle
                  v-for="seg in donutSegments"
                  :key="seg.id"
                  cx="110"
                  cy="110"
                  :r="DONUT_RADIUS"
                  fill="none"
                  :stroke="seg.color"
                  :stroke-width="activeDonutId === seg.id ? 31 : 26"
                  :stroke-dasharray="seg.dashArray"
                  :stroke-dashoffset="seg.dashOffset"
                  :opacity="activeDonutId && activeDonutId !== seg.id ? 0.4 : 1"
                  transform="rotate(-90 110 110)"
                  class="donut-segment"
                  tabindex="0"
                  :aria-label="`${seg.label}: ${formatInteger(seg.count)} (${seg.percentage}%)`"
                  @mouseenter="activeDonutId = seg.id"
                  @focus="activeDonutId = seg.id"
                  @click="activeDonutId = activeDonutId === seg.id ? null : seg.id"
                />
              </svg>

              <div class="donut-center">
                <strong class="tabular-num">
                  {{ activeDonutSegment ? formatInteger(activeDonutSegment.count) : formatInteger(serviceShareTotal) }}
                </strong>
                <span>
                  {{
                    activeDonutSegment
                      ? `${activeDonutSegment.percentage}% · ${donutUnitLabel}`
                      : `Tổng ${donutUnitLabel}`
                  }}
                </span>
              </div>
            </div>

            <ul class="donut-legend">
              <li
                v-for="seg in serviceShareItems"
                :key="seg.id"
                class="donut-legend-item"
                :class="{ 'donut-legend-item--active': activeDonutId === seg.id }"
                @mouseenter="activeDonutId = seg.id"
                @click="activeDonutId = activeDonutId === seg.id ? null : seg.id"
              >
                <div class="legend-top">
                  <span class="legend-name">
                    <i class="legend-dot" :style="{ backgroundColor: seg.color }" aria-hidden="true"></i>
                    <span>{{ seg.label }}</span>
                  </span>
                  <span class="legend-numbers tabular-num">
                    <strong>{{ formatInteger(seg.count) }}</strong>
                    <small>{{ seg.percentage }}%</small>
                  </span>
                </div>
                <div class="legend-bar-track" aria-hidden="true">
                  <span
                    class="legend-bar-fill"
                    :style="{ width: `${Math.min(100, seg.percentage)}%`, backgroundColor: seg.color }"
                  />
                </div>
              </li>
            </ul>
          </div>
        </article>

        <!-- BIỂU ĐỒ 2: AREA + LINE + BAR CHART SVG 12 THÁNG -->
        <article class="chart-card">
          <div class="chart-card-head">
            <div>
              <h2>Xu hướng lượt khám 12 tháng gần nhất</h2>
              <p>Tương quan lượt khám thực tế và doanh thu ước tính theo từng tháng</p>
            </div>
          </div>

          <div class="trend-scroll-wrap" @mouseleave="activeTrendIndex = null">
            <div class="trend-svg-frame">
              <svg
                viewBox="0 0 600 240"
                class="trend-svg"
                role="img"
                aria-label="Biểu đồ xu hướng lượt khám 12 tháng gần nhất"
              >
                <defs>
                  <linearGradient id="reportsAreaGradient" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stop-color="#0D9488" stop-opacity="0.26" />
                    <stop offset="100%" stop-color="#0D9488" stop-opacity="0.01" />
                  </linearGradient>
                </defs>

                <!-- 4 đường lưới ngang + trục Y -->
                <g v-for="tick in trendChart.yTicks" :key="tick.value">
                  <line
                    :x1="TREND_PAD_LEFT"
                    :x2="TREND_W - TREND_PAD_RIGHT"
                    :y1="tick.y"
                    :y2="tick.y"
                    stroke="#E2E8F0"
                    stroke-width="1"
                    :stroke-dasharray="tick.value === 0 ? 'none' : '3 3'"
                  />
                  <text
                    :x="TREND_PAD_LEFT - 8"
                    :y="tick.y + 4"
                    text-anchor="end"
                    class="trend-axis-label"
                  >
                    {{ formatInteger(tick.value) }}
                  </text>
                </g>

                <!-- Cột nền mờ Medical Teal -->
                <rect
                  v-for="pt in trendChart.points"
                  :key="`bar-${pt.month}`"
                  :x="pt.barX"
                  :y="pt.y"
                  :width="pt.barW"
                  :height="pt.barH"
                  rx="4"
                  :fill="activeTrendIndex === pt.index ? 'rgba(13, 148, 136, 0.28)' : 'rgba(13, 148, 136, 0.11)'"
                />

                <!-- Vùng gradient dưới đường -->
                <path v-if="trendChart.areaPath" :d="trendChart.areaPath" fill="url(#reportsAreaGradient)" />

                <!-- Đường line Medical Teal -->
                <path
                  v-if="trendChart.linePath"
                  :d="trendChart.linePath"
                  fill="none"
                  stroke="#0D9488"
                  stroke-width="2.5"
                  stroke-linejoin="round"
                  stroke-linecap="round"
                />

                <!-- Các điểm nút & cột tương tác -->
                <g
                  v-for="pt in trendChart.points"
                  :key="pt.month"
                  class="trend-point-group"
                  tabindex="0"
                  :aria-label="`${pt.fullLabel}: ${formatInteger(pt.visits)} lượt khám`"
                  @mouseenter="activeTrendIndex = pt.index"
                  @focus="activeTrendIndex = pt.index"
                  @click="activeTrendIndex = activeTrendIndex === pt.index ? null : pt.index"
                >
                  <rect
                    :x="pt.barX - 4"
                    :y="TREND_PAD_TOP"
                    :width="pt.barW + 8"
                    :height="TREND_PLOT_H"
                    fill="transparent"
                  />
                  <circle
                    :cx="pt.x"
                    :cy="pt.y"
                    :r="activeTrendIndex === pt.index ? 5.5 : 3.8"
                    fill="#FFFFFF"
                    stroke="#0D9488"
                    :stroke-width="activeTrendIndex === pt.index ? 3 : 2"
                  />
                  <text
                    :x="pt.x"
                    :y="TREND_H - 12"
                    text-anchor="middle"
                    class="trend-axis-label"
                    :class="{ 'trend-axis-label--active': activeTrendIndex === pt.index }"
                  >
                    {{ pt.month }}
                  </text>
                </g>

                <!-- Tooltip tương tác -->
                <g v-if="activeTrendTooltip" pointer-events="none">
                  <rect
                    :x="activeTrendTooltip.x"
                    :y="activeTrendTooltip.y"
                    :width="activeTrendTooltip.width"
                    :height="activeTrendTooltip.height"
                    rx="8"
                    fill="#0F172A"
                    fill-opacity="0.95"
                  />
                  <text
                    :x="activeTrendTooltip.x + 12"
                    :y="activeTrendTooltip.y + 17"
                    class="trend-tip-title"
                  >
                    {{ activeTrendTooltip.title }}
                  </text>
                  <text
                    :x="activeTrendTooltip.x + 12"
                    :y="activeTrendTooltip.y + 33"
                    class="trend-tip-value"
                  >
                    {{ activeTrendTooltip.visitsText }}
                  </text>
                  <text
                    :x="activeTrendTooltip.x + 12"
                    :y="activeTrendTooltip.y + 46"
                    class="trend-tip-sub"
                  >
                    {{ activeTrendTooltip.revenueText }}
                  </text>
                </g>
              </svg>
            </div>
          </div>
        </article>
      </section>

      <!-- NHẬT KÝ XUẤT BÁO CÁO -->
      <section class="reports-export-audit-card" aria-labelledby="reports-export-audit-title">
        <div class="reports-export-audit-heading">
          <div>
            <p>Nhật ký xuất báo cáo</p>
            <h2 id="reports-export-audit-title">Lịch sử xuất tệp gần nhất</h2>
          </div>
          <span class="audit-count-pill">{{ reportExportAuditRows.length }} lượt xuất</span>
        </div>

        <div v-if="reportExportAuditRows.length === 0" class="export-empty-state">
          <span class="export-empty-icon" aria-hidden="true">
            <FileSpreadsheet :size="22" />
          </span>
          <div>
            <strong>Chưa có lượt xuất báo cáo nào gần đây</strong>
            <p>Bấm nút "Xuất tệp CSV" ở thanh công cụ phía trên để tải dữ liệu phân tích chuẩn tiếng Việt trên Excel.</p>
          </div>
        </div>

        <ul v-else>
          <li v-for="row in reportExportAuditRows" :key="row.id">
            <div class="export-row-main">
              <strong class="export-filename">{{ row.fileName }}</strong>
              <span>
                {{ formatReportScopeLabel(row.reportKey) }} / {{ formatReportRangeLabel(row.rangeKey) }}
                · {{ formatDateTimeVi(row.createdAtUtc) }}
              </span>
            </div>
            <button
              type="button"
              class="reports-export-detail-button"
              :disabled="loadingReportExportAuditId === row.id"
              @click="viewReportExportAuditDetail(row)"
            >
              {{
                loadingReportExportAuditId === row.id
                  ? "Đang tải..."
                  : selectedReportExportAudit?.id === row.id
                    ? "Thu gọn"
                    : "Xem chi tiết"
              }}
            </button>
            <dl v-if="selectedReportExportAudit?.id === row.id" class="reports-export-audit-detail">
              <div>
                <dt>Tên tệp</dt>
                <dd>{{ selectedReportExportAudit.fileName }}</dd>
              </div>
              <div>
                <dt>Phân mục / Kỳ</dt>
                <dd>
                  {{ formatReportScopeLabel(selectedReportExportAudit.reportKey) }} /
                  {{ formatReportRangeLabel(selectedReportExportAudit.rangeKey) }}
                </dd>
              </div>
              <div>
                <dt>Số chỉ số</dt>
                <dd class="tabular-num">{{ selectedReportExportAudit.metricCount }}</dd>
              </div>
              <div>
                <dt>Người thực hiện</dt>
                <dd>{{ formatRequestedByLabel(selectedReportExportAudit.requestedBy) }}</dd>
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
  min-width: 0;
  max-width: 100%;
  display: grid;
  gap: 16px;
}

.tabs-scroll-shell {
  min-width: 0;
  max-width: 100%;
  overflow-x: auto;
  scrollbar-width: thin;
}

.tabs,
.range-tabs {
  min-width: 0;
  display: inline-flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 4px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.03);
}

.tabs button,
.range-tabs button {
  min-height: 36px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  color: #475569;
  background: transparent;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.tabs button:hover:not(.active),
.range-tabs button:hover:not(.active) {
  background: #F8FAFC;
  color: #0F172A;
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
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.reports-action-status {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #99F6E4;
  border-radius: 12px;
  padding: 11px 14px;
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
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.metric-card:hover {
  border-color: #CBD5E1;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.06);
}

.metric-card p,
.metric-card strong,
.metric-card span,
.chart-card h2,
.chart-card-head p {
  margin: 0;
}

.metric-card p {
  color: #475569;
  font-size: 12.5px;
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

.metric-card--primary {
  --metric-color: #0D9488;
}

.metric-card--success {
  --metric-color: #059669;
}

.metric-card--warning {
  --metric-color: #D97706;
}

.metric-card--secondary {
  --metric-color: #0284C7;
}

.charts-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.chart-card {
  display: grid;
  gap: 16px;
  padding: 20px;
  align-content: start;
}

.chart-card-head h2 {
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
  line-height: 22px;
}

.chart-card-head p {
  margin-top: 3px;
  color: #64748B;
  font-size: 12.5px;
}

/* Donut Chart */
.donut-layout {
  display: grid;
  grid-template-columns: 200px minmax(0, 1fr);
  align-items: center;
  gap: 20px;
}

.donut-svg-box {
  position: relative;
  width: 200px;
  height: 200px;
  margin: 0 auto;
}

.donut-svg {
  display: block;
  width: 100%;
  height: 100%;
}

.donut-segment {
  cursor: pointer;
  outline: none;
  transition: stroke-width 160ms ease, opacity 160ms ease;
}

.donut-center {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  pointer-events: none;
  padding: 20px;
}

.donut-center strong {
  color: #0F172A;
  font-size: 24px;
  font-weight: 800;
  line-height: 28px;
}

.donut-center span {
  margin-top: 2px;
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.donut-legend {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 10px;
  min-width: 0;
}

.donut-legend-item {
  display: grid;
  gap: 5px;
  border-radius: 10px;
  padding: 6px 8px;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.donut-legend-item:hover,
.donut-legend-item--active {
  background: #F0FDFA;
}

.legend-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.legend-name {
  min-width: 0;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #1E293B;
  font-size: 12.5px;
  font-weight: 600;
}

.legend-name span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.legend-dot {
  width: 10px;
  height: 10px;
  flex: 0 0 auto;
  border-radius: 999px;
}

.legend-numbers {
  flex: 0 0 auto;
  display: inline-flex;
  align-items: baseline;
  gap: 6px;
}

.legend-numbers strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.legend-numbers small {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.legend-bar-track {
  height: 5px;
  border-radius: 999px;
  background: #F1F5F9;
  overflow: hidden;
}

.legend-bar-fill {
  display: block;
  height: 100%;
  border-radius: 999px;
  transition: width 220ms ease;
}

/* Trend SVG */
.trend-scroll-wrap {
  width: 100%;
  max-width: 100%;
  overflow-x: auto;
}

.trend-svg-frame {
  min-width: 460px;
}

.trend-svg {
  display: block;
  width: 100%;
  height: auto;
}

.trend-axis-label {
  fill: #64748B;
  font-size: 12px;
  font-weight: 500;
  font-variant-numeric: tabular-nums;
}

.trend-axis-label--active {
  fill: #0F766E;
  font-weight: 700;
}

.trend-point-group {
  cursor: pointer;
  outline: none;
}

.trend-tip-title {
  fill: #94A3B8;
  font-size: 10.5px;
  font-weight: 600;
}

.trend-tip-value {
  fill: #FFFFFF;
  font-size: 12.5px;
  font-weight: 700;
}

.trend-tip-sub {
  fill: #5EEAD4;
  font-size: 11px;
  font-weight: 600;
}

/* Nhật ký xuất báo cáo */
.reports-export-audit-card {
  display: grid;
  gap: 14px;
  padding: 20px;
}

.reports-export-audit-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.reports-export-audit-heading p {
  margin: 0;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.reports-export-audit-heading h2 {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
}

.audit-count-pill {
  border-radius: 999px;
  padding: 3px 10px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.export-empty-state {
  display: flex;
  align-items: center;
  gap: 14px;
  border: 1px dashed #CBD5E1;
  border-radius: 12px;
  padding: 18px 16px;
  background: #F8FAFC;
}

.export-empty-icon {
  width: 44px;
  height: 44px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 12px;
  background: #F0FDFA;
  color: #0D9488;
}

.export-empty-state strong {
  display: block;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.export-empty-state p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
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
  border-radius: 12px;
  padding: 12px 14px;
  background: #F8FAFC;
}

.export-row-main {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.export-filename {
  color: #0F172A;
  font-family: "JetBrains Mono", ui-monospace, SFMono-Regular, monospace;
  font-size: 12.5px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.export-row-main span {
  color: #64748B;
  font-size: 12px;
}

.reports-export-detail-button {
  min-height: 34px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.reports-export-detail-button:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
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
  word-break: break-word;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

@media (max-width: 1180px) {
  .charts-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 960px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .reports-export-audit-detail {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .tabs-scroll-shell {
    scrollbar-width: none;
    -webkit-mask-image: linear-gradient(to right, #000 90%, transparent 100%);
    mask-image: linear-gradient(to right, #000 90%, transparent 100%);
  }

  .tabs-scroll-shell::-webkit-scrollbar {
    display: none;
  }

  .tabs {
    flex-wrap: nowrap;
    width: max-content;
    border: 0;
    border-radius: 0;
    padding: 2px 24px 2px 0;
    background: transparent;
    box-shadow: none;
    gap: 6px;
  }

  .tabs button {
    min-height: 40px;
    border: 1px solid #E2E8F0;
    border-radius: 999px;
    background: #FFFFFF;
    padding: 0 14px;
  }

  .tabs button.active {
    border-color: #0D9488;
    background: #0D9488;
    color: #FFFFFF;
  }

  .trend-scroll-wrap {
    overflow-x: hidden;
  }

  .trend-svg-frame {
    min-width: 0;
    width: 100%;
  }

  .reports-toolbar {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .range-tabs {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }

  .range-tabs button {
    padding: 0 6px;
    font-size: 12px;
    min-height: 40px;
  }

  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 10px;
  }

  .metric-card {
    padding: 14px;
  }

  .metric-card strong {
    font-size: 21px;
    line-height: 28px;
  }

  .donut-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .reports-export-audit-card li {
    grid-template-columns: minmax(0, 1fr);
  }

  .reports-export-detail-button {
    width: 100%;
    min-height: 40px;
  }

  .reports-export-audit-detail {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
