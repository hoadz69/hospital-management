<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import { useRouter } from "vue-router";
import type { DashboardOverviewResponse } from "@clinic-saas/shared-types";
import { StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  dashboardQuickActions,
  getDashboardQuickActionRoute,
  type DashboardKpi,
  type DashboardQuickAction
} from "../components/dashboardOverviewModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

const router = useRouter();
const loading = ref(true);
const errorMessage = ref("");
const quickActionStatus = ref("");
const realtimeRefreshNote = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const overview = ref<DashboardOverviewResponse | null>(null);

let unsubscribeKpiRefreshed: (() => void) | null = null;
let unsubscribeAppointmentUpdated: (() => void) | null = null;

const sourceLabel = computed(() =>
  dataSource.value === "api" ? "Nguồn: PostgreSQL Live" : "Dữ liệu mẫu offline"
);
const sourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

function formatRevenueShort(vnd: number): string {
  if (vnd >= 1_000_000) {
    return `${(vnd / 1_000_000).toFixed(1).replace(/\.0$/, "")}M`;
  }
  if (vnd >= 1_000) {
    return `${Math.round(vnd / 1_000)}K`;
  }
  return `${vnd}đ`;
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
      label: "Today appt",
      value: String(kpis.todayAppointments),
      meta: overview.value?.date ? `Ngày ${overview.value.date}` : "Hôm nay",
      tone: "primary"
    },
    {
      label: "Pending approval",
      value: String(kpis.pendingAppointments),
      meta: "Cần xác nhận / chờ",
      tone: "warning"
    },
    {
      label: "Revenue today",
      value: formatRevenueShort(kpis.revenueTodayVnd),
      meta: `${new Intl.NumberFormat("vi-VN").format(kpis.revenueTodayVnd)}đ`,
      tone: "success"
    },
    {
      label: "No-show rate",
      value: `${kpis.noShowRatePercent.toFixed(1).replace(/\.0$/, "")}%`,
      meta: "Mục tiêu <5%",
      tone: "danger"
    },
    {
      label: "New patient",
      value: String(kpis.newPatientsThisWeek),
      meta: "Tuần này",
      tone: "accent"
    },
    {
      label: "Online doctors",
      value: `${kpis.activeDoctors}/${kpis.totalDoctors}`,
      meta: `${doctorPercent}% hoạt động`,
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
    dataSource.value = result.source;
  } catch (error) {
    if (!silent) {
      errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu dashboard.";
    }
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadOverview();

  unsubscribeKpiRefreshed = clinicRealtimeService.subscribe("dashboard.kpi_refreshed", () => {
    realtimeRefreshNote.value = `Đã cập nhật KPI tự động theo sự kiện realtime lúc ${new Date().toLocaleTimeString("vi-VN")}.`;
    void loadOverview(true);
  });

  unsubscribeAppointmentUpdated = clinicRealtimeService.subscribe("appointment.updated", () => {
    realtimeRefreshNote.value = `Lịch hẹn vừa thay đổi; đã đồng bộ lại KPI và timeline lúc ${new Date().toLocaleTimeString("vi-VN")}.`;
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
  const targetRoute = getDashboardQuickActionRoute(action);
  quickActionStatus.value = `Đang chuyển tới ${action.label}...`;
  await router.push(targetRoute);
}
</script>

<template>
  <section class="dashboard-overview-page">
    <header class="dashboard-status-bar">
      <div class="dashboard-status-meta">
        <strong>Tổng quan vận hành phòng khám</strong>
        <span v-if="overview?.generatedAtUtc">
          Cập nhật: {{ new Date(overview.generatedAtUtc).toLocaleString("vi-VN") }}
        </span>
      </div>
      <div class="dashboard-status-actions">
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
        <button type="button" class="refresh-button" @click="loadOverview()">Làm mới</button>
      </div>
    </header>

    <p v-if="realtimeRefreshNote" class="realtime-refresh-note" role="status" aria-live="polite">
      {{ realtimeRefreshNote }}
    </p>

    <StatePanel
      v-if="loading"
      title="Đang tải dashboard"
      description="Dashboard đang đồng bộ KPI, timeline hôm nay và bệnh nhân mới trong tenant hiện tại."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được dashboard"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="kpi-grid" aria-label="Dashboard KPI">
        <article v-for="kpi in kpiCards" :key="kpi.label" class="kpi-card" :class="`kpi-card--${kpi.tone}`">
          <p>{{ kpi.label }}</p>
          <strong>{{ kpi.value }}</strong>
          <span>{{ kpi.meta }}</span>
        </article>
      </section>

      <section class="dashboard-main-grid">
        <article class="timeline-card" aria-labelledby="today-appointments-title">
          <h2 id="today-appointments-title">Lịch hẹn hôm nay ({{ timelineSlots.length }})</h2>
          <div v-if="timelineSlots.length > 0" class="timeline-list">
            <div v-for="slot in timelineSlots" :key="slot.appointmentId || slot.time" class="timeline-row">
              <time>{{ slot.time }}</time>
              <div class="timeline-block" :class="`timeline-block--${slot.tone}`">
                <span>{{ slot.summary || `${slot.doctorName} · ${slot.patientName} · ${slot.serviceName} (${slot.status})` }}</span>
              </div>
            </div>
          </div>
          <p v-else class="empty-block-text">Chưa có lịch hẹn nào trong ngày hôm nay.</p>
        </article>

        <article class="recent-patients-card" aria-labelledby="recent-patients-title">
          <h2 id="recent-patients-title">Bệnh nhân mới gần đây ({{ recentPatients.length }})</h2>
          <div v-if="recentPatients.length > 0" class="patient-list">
            <div v-for="patient in recentPatients" :key="patient.patientId || patient.fullName" class="patient-row">
              <span class="patient-avatar" aria-hidden="true">{{ patient.fullName.slice(0, 1).toUpperCase() }}</span>
              <div>
                <strong>{{ patient.fullName }}</strong>
                <span>Đăng ký · {{ patient.registeredDate }}<template v-if="patient.phone"> · {{ patient.phone }}</template></span>
              </div>
            </div>
          </div>
          <p v-else class="empty-block-text">Chưa có bệnh nhân mới đăng ký trong tenant này.</p>
        </article>
      </section>

      <section class="quick-actions-card" aria-labelledby="quick-actions-title">
        <h2 id="quick-actions-title">Quick actions shortcut</h2>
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
        <p v-if="quickActionStatus" class="quick-action-status" role="status" aria-live="polite">
          {{ quickActionStatus }}
        </p>
      </section>
    </template>
  </section>
</template>

<style scoped>
.dashboard-overview-page {
  display: grid;
  gap: 16px;
}

.dashboard-status-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 12px 16px;
  background: var(--color-surface-elevated);
}

.dashboard-status-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 10px;
}

.dashboard-status-meta strong {
  color: var(--color-text-primary);
  font-size: 13px;
}

.dashboard-status-meta span {
  color: var(--color-text-muted);
  font-size: 11px;
}

.dashboard-status-actions {
  display: flex;
  align-items: center;
  gap: 8px;
}

.refresh-button {
  min-height: 28px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
}

.realtime-refresh-note {
  margin: 0;
  border: 1px solid color-mix(in srgb, var(--color-status-success) 32%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 8px 12px;
  background: color-mix(in srgb, var(--color-status-success) 8%, var(--color-surface-elevated));
  color: var(--color-status-success);
  font-size: 12px;
  font-weight: 700;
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
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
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
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
}

.kpi-card strong {
  color: var(--kpi-color, var(--color-brand-primary));
  font-size: 28px;
  line-height: 36px;
}

.kpi-card span {
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 15px;
}

.kpi-card--primary {
  --kpi-color: var(--color-brand-primary);
}

.kpi-card--warning {
  --kpi-color: var(--color-status-warning);
}

.kpi-card--success {
  --kpi-color: var(--color-status-success);
}

.kpi-card--danger {
  --kpi-color: var(--color-status-danger);
}

.kpi-card--accent {
  --kpi-color: var(--color-brand-accent);
}

.kpi-card--specialty {
  --kpi-color: var(--color-status-specialty);
}

.dashboard-main-grid {
  display: grid;
  grid-template-columns: minmax(420px, 1fr) minmax(320px, 1fr);
  gap: 16px;
}

.timeline-card,
.recent-patients-card,
.quick-actions-card {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 18px;
}

.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.empty-block-text {
  margin: 0;
  color: var(--color-text-muted);
  font-size: 12px;
}

.timeline-list {
  display: grid;
  gap: 4px;
}

.timeline-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 44px minmax(0, 1fr);
  gap: 12px;
  align-items: start;
}

.timeline-row time {
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 700;
  line-height: 14px;
}

.timeline-block {
  min-height: 40px;
  min-width: 0;
  display: flex;
  align-items: center;
  border: 1px dashed var(--color-border-strong);
  border-radius: 4px;
  padding: 8px;
  background: var(--color-surface-muted);
  overflow: hidden;
}

.timeline-block span {
  min-width: 0;
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 15px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.timeline-block--checkedIn {
  background: color-mix(in srgb, var(--color-brand-accent) 12%, var(--color-surface-elevated));
}

.timeline-block--noShow {
  background: color-mix(in srgb, var(--color-brand-secondary) 26%, var(--color-surface-elevated));
}

.timeline-block--pending {
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
}

.timeline-block--confirmed {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.patient-list {
  display: grid;
  gap: 8px;
}

.patient-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 0;
}

.patient-avatar {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: var(--color-brand-secondary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
}

.patient-row div {
  min-width: 0;
  display: grid;
  gap: 1px;
}

.patient-row strong {
  color: var(--color-text-primary);
  font-size: 11px;
  line-height: 15px;
}

.patient-row span {
  color: var(--color-text-muted);
  font-size: 10px;
  line-height: 14px;
}

.quick-actions-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.quick-actions-grid button {
  min-height: 36px;
  min-width: 0;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 0 14px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 700;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  cursor: pointer;
}

.quick-actions-grid button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 2px;
}

.quick-action-status {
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
    grid-template-columns: minmax(0, 1fr);
  }

  .timeline-card,
  .recent-patients-card,
  .quick-actions-card {
    border-radius: 10px;
    padding: 14px;
  }

  .timeline-row {
    grid-template-columns: 36px minmax(0, 1fr);
    gap: 8px;
  }
}
</style>
