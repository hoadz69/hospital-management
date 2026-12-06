<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import { useRouter } from "vue-router";
import { ArrowRight, RefreshCw } from "lucide-vue-next";
import type { DashboardOverviewResponse } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  dashboardQuickActions,
  getDashboardQuickActionRoute,
  type DashboardKpi,
  type DashboardQuickAction
} from "../components/dashboardOverviewModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

const router = useRouter();
const loading = ref(true);
const errorMessage = ref("");
const realtimeRefreshNote = ref("");
const overview = ref<DashboardOverviewResponse | null>(null);

let unsubscribeKpiRefreshed: (() => void) | null = null;
let unsubscribeAppointmentUpdated: (() => void) | null = null;

function formatRevenueShort(vnd: number): string {
  if (vnd >= 1_000_000) {
    return `${(vnd / 1_000_000).toFixed(1).replace(/\.0$/, "").replace(".", ",")} tr ₫`;
  }
  if (vnd >= 1_000) {
    return `${new Intl.NumberFormat("vi-VN").format(Math.round(vnd))} ₫`;
  }
  return `${vnd} ₫`;
}

const kpiCards = computed<DashboardKpi[]>(() => {
  const kpis = overview.value?.kpis;
  if (!kpis) {
    return [];
  }

  const doctorPercent =
    kpis.totalDoctors > 0 ? Math.round((kpis.activeDoctors / kpis.totalDoctors) * 100) : 0;

  return [
    {
      label: "Lịch hẹn hôm nay",
      value: String(kpis.todayAppointments),
      meta: overview.value?.date ? `Ngày ${overview.value.date}` : "Hôm nay",
      tone: "primary"
    },
    {
      label: "Chờ xác nhận",
      value: String(kpis.pendingAppointments),
      meta: "Cần lễ tân duyệt",
      tone: "warning"
    },
    {
      label: "Doanh thu hôm nay",
      value: formatRevenueShort(kpis.revenueTodayVnd),
      meta: `${new Intl.NumberFormat("vi-VN").format(kpis.revenueTodayVnd)} ₫`,
      tone: "success"
    },
    {
      label: "Tỷ lệ vắng mặt",
      value: `${kpis.noShowRatePercent.toFixed(1).replace(/\.0$/, "").replace(".", ",")}%`,
      meta: "Mục tiêu < 5%",
      tone: "danger"
    },
    {
      label: "Bệnh nhân mới",
      value: String(kpis.newPatientsThisWeek),
      meta: "Trong tuần này",
      tone: "accent"
    },
    {
      label: "Bác sĩ đang trực",
      value: `${kpis.activeDoctors}/${kpis.totalDoctors}`,
      meta: `${doctorPercent}% đang làm việc`,
      tone: "specialty"
    }
  ];
});

const timelineSlots = computed(() => overview.value?.timelineSlots ?? []);
const recentPatients = computed(() => overview.value?.recentPatients ?? []);

async function loadOverview(silent = false) {
  if (!silent) {
    loading.value = true;
  }
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.getDashboardOverview();
    overview.value = result.items;
  } catch (error) {
    if (!silent) {
      errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu tổng quan vận hành.";
    }
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadOverview();

  unsubscribeKpiRefreshed = clinicRealtimeService.subscribe("dashboard.kpi_refreshed", () => {
    realtimeRefreshNote.value = `Đã cập nhật chỉ số tự động lúc ${new Date().toLocaleTimeString("vi-VN")}.`;
    void loadOverview(true);
  });

  unsubscribeAppointmentUpdated = clinicRealtimeService.subscribe("appointment.updated", () => {
    realtimeRefreshNote.value = `Lịch hẹn vừa có thay đổi; đã đồng bộ lại danh sách lúc ${new Date().toLocaleTimeString("vi-VN")}.`;
    void loadOverview(true);
  });
});

onUnmounted(() => {
  unsubscribeKpiRefreshed?.();
  unsubscribeKpiRefreshed = null;
  unsubscribeAppointmentUpdated?.();
  unsubscribeAppointmentUpdated = null;
});

async function openQuickAction(action: DashboardQuickAction) {
  await router.push(getDashboardQuickActionRoute(action));
}

const timelineStatusLabelMap: Record<string, string> = {
  waiting: "Chờ xác nhận",
  pending: "Chờ xác nhận",
  confirmed: "Đã xác nhận",
  checked_in: "Đã tiếp nhận",
  in_progress: "Đang khám",
  completed: "Hoàn thành",
  no_show: "Vắng mặt",
  cancelled: "Đã hủy"
};

function formatTimelineSummary(slot: { summary?: string; doctorName?: string; patientName?: string; serviceName?: string }): string {
  const raw = slot.summary || `${slot.doctorName ?? ""} · ${slot.patientName ?? ""} · ${slot.serviceName ?? ""}`;
  return raw.replace(/\(([a-z_]+)\)/gi, (full, code: string) => {
    const localized = timelineStatusLabelMap[code.toLowerCase()];
    return localized ? `(${localized})` : full;
  });
}
</script>

<template>
  <section class="dashboard-overview-page">
    <header class="dashboard-status-bar">
      <div class="dashboard-status-meta">
        <strong>Tình hình hoạt động phòng khám hôm nay</strong>
        <span v-if="overview?.generatedAtUtc">
          Cập nhật lần cuối: {{ new Date(overview.generatedAtUtc).toLocaleString("vi-VN") }}
        </span>
      </div>
      <div class="dashboard-status-actions">
        <button type="button" class="refresh-button" @click="loadOverview()">
          <RefreshCw :size="14" aria-hidden="true" />
          <span>Làm mới dữ liệu</span>
        </button>
      </div>
    </header>

    <p v-if="realtimeRefreshNote" class="realtime-refresh-note" role="status" aria-live="polite">
      {{ realtimeRefreshNote }}
    </p>

    <StatePanel
      v-if="loading"
      title="Đang tải tổng quan vận hành..."
      description="Đang đồng bộ chỉ số hoạt động, lịch hẹn trong ngày và bệnh nhân mới."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được dữ liệu tổng quan"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="kpi-grid" aria-label="Chỉ số vận hành phòng khám">
        <article v-for="kpi in kpiCards" :key="kpi.label" class="kpi-card" :class="`kpi-card--${kpi.tone}`">
          <p>{{ kpi.label }}</p>
          <strong>{{ kpi.value }}</strong>
          <span>{{ kpi.meta }}</span>
        </article>
      </section>

      <section class="dashboard-main-grid">
        <article class="timeline-card" aria-labelledby="today-appointments-title">
          <div class="card-head">
            <h2 id="today-appointments-title">Lịch hẹn hôm nay ({{ timelineSlots.length }})</h2>
            <RouterLink class="card-link" to="/appointments">
              <span>Xem lịch đầy đủ</span>
              <ArrowRight :size="14" aria-hidden="true" />
            </RouterLink>
          </div>
          <div v-if="timelineSlots.length > 0" class="timeline-list">
            <div v-for="slot in timelineSlots" :key="slot.appointmentId || slot.time" class="timeline-row">
              <time>{{ slot.time }}</time>
              <div class="timeline-block" :class="`timeline-block--${slot.tone}`">
                <span>{{ formatTimelineSummary(slot) }}</span>
              </div>
            </div>
          </div>
          <p v-else class="empty-block-text">Chưa có lịch hẹn nào trong ngày hôm nay.</p>
        </article>

        <article class="recent-patients-card" aria-labelledby="recent-patients-title">
          <div class="card-head">
            <h2 id="recent-patients-title">Bệnh nhân mới gần đây ({{ recentPatients.length }})</h2>
            <RouterLink class="card-link" to="/patients">
              <span>Danh sách hồ sơ</span>
              <ArrowRight :size="14" aria-hidden="true" />
            </RouterLink>
          </div>
          <div v-if="recentPatients.length > 0" class="patient-list">
            <div v-for="patient in recentPatients" :key="patient.patientId || patient.fullName" class="patient-row">
              <span class="patient-avatar" aria-hidden="true">{{ patient.fullName.slice(0, 1).toUpperCase() }}</span>
              <div>
                <strong>{{ patient.fullName }}</strong>
                <span>Đăng ký · {{ patient.registeredDate }}<template v-if="patient.phone"> · {{ patient.phone }}</template></span>
              </div>
            </div>
          </div>
          <p v-else class="empty-block-text">Chưa có bệnh nhân mới đăng ký gần đây.</p>
        </article>
      </section>

      <section class="quick-actions-card" aria-labelledby="quick-actions-title">
        <h2 id="quick-actions-title">Thao tác nhanh</h2>
        <div class="quick-actions-grid">
          <button
            v-for="action in dashboardQuickActions"
            :key="action.label"
            type="button"
            @click="openQuickAction(action)"
          >
            {{ action.label }}
          </button>
        </div>
      </section>
    </template>
  </section>
</template>

<style scoped>
.dashboard-overview-page {
  display: grid;
  gap: 18px;
}

.dashboard-status-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.dashboard-status-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 10px;
}

.dashboard-status-meta strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
}

.dashboard-status-meta span {
  color: #64748B;
  font-size: 12px;
}

.refresh-button {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.refresh-button:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.realtime-refresh-note {
  margin: 0;
  border: 1px solid #A7F3D0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #ECFDF5;
  color: #047857;
  font-size: 12.5px;
  font-weight: 600;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.kpi-card,
.timeline-card,
.recent-patients-card,
.quick-actions-card {
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.kpi-card {
  min-width: 0;
  display: grid;
  gap: 4px;
  padding: 16px;
}

.kpi-card p,
.kpi-card strong,
.kpi-card span,
.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2,
.patient-row strong,
.patient-row span {
  margin: 0;
}

.kpi-card p {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.kpi-card strong {
  color: var(--kpi-color, #0D9488);
  font-size: 24px;
  font-weight: 800;
  line-height: 32px;
  font-variant-numeric: tabular-nums;
}

.kpi-card span {
  color: #64748B;
  font-size: 11.5px;
  line-height: 16px;
}

.kpi-card--primary { --kpi-color: #0D9488; }
.kpi-card--warning { --kpi-color: #D97706; }
.kpi-card--success { --kpi-color: #059669; }
.kpi-card--danger { --kpi-color: #DC2626; }
.kpi-card--accent { --kpi-color: #0284C7; }
.kpi-card--specialty { --kpi-color: #7C3AED; }

.dashboard-main-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.3fr) minmax(0, 1fr);
  gap: 16px;
}

.timeline-card,
.recent-patients-card,
.quick-actions-card {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 14px;
  padding: 20px;
}

.card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2 {
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
}

.card-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #0D9488;
  font-size: 12.5px;
  font-weight: 600;
}

.empty-block-text {
  margin: 0;
  color: #64748B;
  font-size: 13px;
}

.timeline-list {
  display: grid;
  gap: 8px;
}

.timeline-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 48px minmax(0, 1fr);
  gap: 10px;
  align-items: center;
}

.timeline-row time {
  color: #475569;
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.timeline-block {
  min-height: 40px;
  min-width: 0;
  display: flex;
  align-items: center;
  border: 1px solid #E2E8F0;
  border-left: 3px solid #0D9488;
  border-radius: 9px;
  padding: 8px 12px;
  background: #F8FAFC;
  overflow: hidden;
}

.timeline-block span {
  min-width: 0;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 500;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.timeline-block--checkedIn {
  background: #F0FDFA;
  border-left-color: #0D9488;
}

.timeline-block--noShow {
  background: #FEF2F2;
  border-left-color: #DC2626;
}

.timeline-block--pending {
  background: #FFFBEB;
  border-left-color: #D97706;
}

.timeline-block--confirmed {
  background: #ECFDF5;
  border-left-color: #059669;
}

.patient-list {
  display: grid;
  gap: 10px;
}

.patient-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 8px 10px;
  border-radius: 10px;
  background: #F8FAFC;
}

.patient-avatar {
  width: 34px;
  height: 34px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 13px;
  font-weight: 800;
}

.patient-row div {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.patient-row strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.patient-row span {
  color: #64748B;
  font-size: 12px;
}

.quick-actions-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 10px;
}

.quick-actions-grid button {
  min-height: 40px;
  min-width: 0;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #F8FAFC;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.quick-actions-grid button:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

@media (max-width: 1280px) {
  .kpi-grid,
  .quick-actions-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 900px) {
  .dashboard-main-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .kpi-grid,
  .quick-actions-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
