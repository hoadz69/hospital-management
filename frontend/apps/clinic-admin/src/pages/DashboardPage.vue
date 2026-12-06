<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, type Component } from "vue";
import { RouterLink, useRouter } from "vue-router";
import {
  ArrowRight,
  ArrowUpRight,
  BarChart3,
  Calendar,
  CalendarCheck,
  CalendarPlus,
  Clock,
  Images,
  LayoutTemplate,
  Phone,
  RefreshCw,
  Stethoscope,
  UserPlus,
  Users,
  UserX,
  Wallet
} from "lucide-vue-next";
import type {
  DashboardOverviewResponse,
  DashboardTimelineSlot as ApiDashboardTimelineSlot
} from "@clinic-saas/shared-types";
import { StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  dashboardQuickActions,
  getDashboardQuickActionRoute,
  type DashboardKpi,
  type DashboardQuickAction
} from "../components/dashboardOverviewModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

type DrillDownKpiCard = DashboardKpi & {
  to: string;
  icon: Component;
};

const router = useRouter();
const loading = ref(true);
const refreshing = ref(false);
const errorMessage = ref("");
const realtimeRefreshNote = ref("");
const overview = ref<DashboardOverviewResponse | null>(null);

let unsubscribeKpiRefreshed: (() => void) | null = null;
let unsubscribeAppointmentUpdated: (() => void) | null = null;

function getTodayLocalIsoDate(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function formatIsoDateVn(value?: string | null): string {
  if (!value) {
    return formatIsoDateVn(getTodayLocalIsoDate());
  }
  const isoMatch = /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim());
  if (isoMatch) {
    return `${isoMatch[3]}/${isoMatch[2]}/${isoMatch[1]}`;
  }
  if (/^\d{2}\/\d{2}\/\d{4}$/.test(value.trim())) {
    return value.trim();
  }
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  const day = String(parsed.getDate()).padStart(2, "0");
  const month = String(parsed.getMonth() + 1).padStart(2, "0");
  const year = parsed.getFullYear();
  return `${day}/${month}/${year}`;
}

function formatUpdatedAtVn(value?: string | null): string {
  if (!value) {
    return "";
  }
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return "";
  }
  const hours = String(parsed.getHours()).padStart(2, "0");
  const minutes = String(parsed.getMinutes()).padStart(2, "0");
  const day = String(parsed.getDate()).padStart(2, "0");
  const month = String(parsed.getMonth() + 1).padStart(2, "0");
  const year = parsed.getFullYear();
  return `${hours}:${minutes} · ${day}/${month}/${year}`;
}

function formatTimeHHmm(value?: string | null): string {
  if (!value) {
    return "";
  }
  const trimmed = value.trim();
  const match = /^(\d{2}:\d{2})/.exec(trimmed);
  return match ? match[1] : trimmed;
}

function formatPhoneVn(phone?: string | null): string {
  if (!phone) {
    return "";
  }
  const digits = phone.replace(/\D/g, "");
  if (digits.length === 10) {
    return `${digits.slice(0, 4)} ${digits.slice(4, 7)} ${digits.slice(7)}`;
  }
  if (digits.length === 11) {
    return `${digits.slice(0, 4)} ${digits.slice(4, 7)} ${digits.slice(7)}`;
  }
  return phone.trim();
}

function formatRevenueShort(vnd: number): string {
  if (vnd >= 1_000_000) {
    return `${(vnd / 1_000_000).toFixed(1).replace(/\.0$/, "").replace(".", ",")} tr ₫`;
  }
  if (vnd >= 1_000) {
    return `${new Intl.NumberFormat("vi-VN").format(Math.round(vnd))} ₫`;
  }
  return `${Math.round(vnd)} ₫`;
}

function formatRevenueMeta(vnd: number): string {
  if (vnd <= 0) {
    return "Chưa phát sinh thu hôm nay";
  }
  if (vnd >= 1_000_000) {
    return `${new Intl.NumberFormat("vi-VN").format(Math.round(vnd))} ₫`;
  }
  return "Đã ghi nhận trong ngày";
}

function getVietnameseGivenInitial(fullName: string): string {
  const parts = fullName.trim().split(/\s+/).filter(Boolean);
  const lastWord = parts[parts.length - 1] ?? fullName.trim();
  return (lastWord.charAt(0) || "B").toUpperCase();
}

const avatarPalette = [
  { bg: "#CCFBF1", text: "#0F766E" },
  { bg: "#E0F2FE", text: "#0369A1" },
  { bg: "#EDE9FE", text: "#6D28D9" },
  { bg: "#FEF3C7", text: "#B45309" },
  { bg: "#FCE7F3", text: "#BE185D" },
  { bg: "#DCFCE7", text: "#15803D" }
];

function getAvatarColors(fullName: string, index: number) {
  let hash = index;
  for (let i = 0; i < fullName.length; i += 1) {
    hash = (hash * 31 + fullName.charCodeAt(i)) % avatarPalette.length;
  }
  return avatarPalette[Math.abs(hash) % avatarPalette.length];
}

const todayIso = computed(() => getTodayLocalIsoDate());
const effectiveDateIso = computed(() => overview.value?.date || todayIso.value);
const overviewDateVn = computed(() => formatIsoDateVn(effectiveDateIso.value));
const todayBadgeLabel = computed(() =>
  effectiveDateIso.value === todayIso.value
    ? `Hôm nay, ${overviewDateVn.value}`
    : `Ngày hoạt động, ${overviewDateVn.value}`
);
const lastUpdatedLabel = computed(() => formatUpdatedAtVn(overview.value?.generatedAtUtc));

const kpiCards = computed<DrillDownKpiCard[]>(() => {
  const kpis = overview.value?.kpis;
  if (!kpis) {
    return [];
  }

  const doctorPercent =
    kpis.totalDoctors > 0 ? Math.round((kpis.activeDoctors / kpis.totalDoctors) * 100) : 0;
  const hasPending = kpis.pendingAppointments > 0;
  const isNoShowHigh = kpis.noShowRatePercent > 5;

  return [
    {
      label: "Lịch hẹn hôm nay",
      value: String(kpis.todayAppointments),
      meta: `Ngày ${overviewDateVn.value}`,
      tone: "primary",
      to: `/appointments?date=${effectiveDateIso.value}`,
      icon: CalendarCheck
    },
    {
      label: "Chờ xác nhận",
      value: String(kpis.pendingAppointments),
      meta: hasPending ? "Cần lễ tân duyệt" : "Đã xử lý hết",
      tone: hasPending ? "warning" : "success",
      to: "/appointments?status=waiting",
      icon: Clock
    },
    {
      label: "Doanh thu hôm nay",
      value: formatRevenueShort(kpis.revenueTodayVnd),
      meta: formatRevenueMeta(kpis.revenueTodayVnd),
      tone: "success",
      to: "/billing",
      icon: Wallet
    },
    {
      label: "Tỷ lệ vắng mặt",
      value: `${kpis.noShowRatePercent.toFixed(1).replace(/\.0$/, "").replace(".", ",")}%`,
      meta: isNoShowHigh ? "Vượt mục tiêu (< 5%)" : "Đạt mục tiêu (< 5%)",
      tone: isNoShowHigh ? "danger" : "success",
      to: "/reports",
      icon: UserX
    },
    {
      label: "Bệnh nhân mới",
      value: String(kpis.newPatientsThisWeek),
      meta: "Trong tuần này",
      tone: "accent",
      to: "/patients",
      icon: UserPlus
    },
    {
      label: "Bác sĩ đang trực",
      value: `${kpis.activeDoctors}/${kpis.totalDoctors}`,
      meta: `${doctorPercent}% đang làm việc`,
      tone: "specialty",
      to: "/staff",
      icon: Stethoscope
    }
  ];
});

const timelineSlots = computed(() => overview.value?.timelineSlots ?? []);
const recentPatients = computed(() => overview.value?.recentPatients ?? []);

const timelineStatusLabelMap: Record<string, string> = {
  waiting: "Chờ xác nhận",
  pending: "Chờ xác nhận",
  confirmed: "Đã xác nhận",
  checked_in: "Đã tiếp nhận",
  checkedin: "Đã tiếp nhận",
  in_progress: "Đang khám",
  completed: "Hoàn thành",
  no_show: "Vắng mặt",
  noshow: "Vắng mặt",
  cancelled: "Đã hủy"
};

function getSlotStatusLabel(slot: ApiDashboardTimelineSlot): string {
  const statusKey = (slot.status || "").trim().toLowerCase();
  if (statusKey && timelineStatusLabelMap[statusKey]) {
    return timelineStatusLabelMap[statusKey];
  }
  switch (slot.tone) {
    case "confirmed":
      return "Đã xác nhận";
    case "checkedIn":
      return "Đã tiếp nhận";
    case "pending":
      return "Chờ xác nhận";
    case "noShow":
      return "Vắng mặt";
    default:
      return "Đang xử lý";
  }
}

function getSlotStatusPillTone(
  slot: ApiDashboardTimelineSlot
): "info" | "success" | "warning" | "danger" | "neutral" {
  const statusKey = (slot.status || "").trim().toLowerCase();
  if (statusKey === "cancelled") {
    return "neutral";
  }
  if (statusKey === "no_show" || slot.tone === "noShow") {
    return "danger";
  }
  if (statusKey === "waiting" || statusKey === "pending" || slot.tone === "pending") {
    return "warning";
  }
  if (statusKey === "in_progress" || statusKey === "checked_in" || slot.tone === "checkedIn") {
    return "info";
  }
  return "success";
}

function getSlotSubtitle(slot: ApiDashboardTimelineSlot): string {
  const parts = [slot.serviceName?.trim(), slot.doctorName?.trim()].filter(Boolean);
  if (parts.length > 0) {
    return parts.join(" · ");
  }
  return slot.summary || "Lịch khám tại phòng khám";
}

function getQuickActionIcon(action: DashboardQuickAction): Component {
  const routePath = getDashboardQuickActionRoute(action);
  if (routePath.startsWith("/appointments")) {
    return CalendarPlus;
  }
  if (routePath.startsWith("/patients")) {
    return Users;
  }
  if (routePath.startsWith("/staff")) {
    return UserPlus;
  }
  if (routePath.startsWith("/reports")) {
    return BarChart3;
  }
  if (routePath.startsWith("/website/sliders")) {
    return Images;
  }
  return LayoutTemplate;
}

async function loadOverview(silent = false) {
  if (!silent) {
    loading.value = overview.value === null;
    refreshing.value = true;
  }
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.getDashboardOverview();
    overview.value = result.items;
  } catch (error) {
    if (!silent) {
      errorMessage.value =
        error instanceof Error ? error.message : "Không tải được dữ liệu tổng quan vận hành.";
    }
  } finally {
    loading.value = false;
    refreshing.value = false;
  }
}

onMounted(() => {
  void loadOverview();

  unsubscribeKpiRefreshed = clinicRealtimeService.subscribe("dashboard.kpi_refreshed", () => {
    const now = new Date();
    const hhmm = `${String(now.getHours()).padStart(2, "0")}:${String(now.getMinutes()).padStart(2, "0")}`;
    realtimeRefreshNote.value = `Đã cập nhật chỉ số tự động lúc ${hhmm}.`;
    void loadOverview(true);
  });

  unsubscribeAppointmentUpdated = clinicRealtimeService.subscribe("appointment.updated", () => {
    const now = new Date();
    const hhmm = `${String(now.getHours()).padStart(2, "0")}:${String(now.getMinutes()).padStart(2, "0")}`;
    realtimeRefreshNote.value = `Lịch hẹn vừa có thay đổi; đã đồng bộ lại danh sách lúc ${hhmm}.`;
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
</script>

<template>
  <section class="dashboard-overview-page">
    <header class="dashboard-status-bar">
      <div class="dashboard-status-meta">
        <span class="today-badge">
          <Calendar :size="14" :stroke-width="2" aria-hidden="true" />
          <span>{{ todayBadgeLabel }}</span>
        </span>
        <div class="dashboard-status-copy">
          <strong>Tình hình hoạt động phòng khám</strong>
          <span v-if="lastUpdatedLabel" class="updated-timestamp">
            Cập nhật lúc {{ lastUpdatedLabel }}
          </span>
        </div>
      </div>

      <div class="dashboard-status-actions">
        <button
          type="button"
          class="refresh-button"
          :disabled="refreshing || loading"
          @click="loadOverview()"
        >
          <RefreshCw
            :size="14"
            :stroke-width="2"
            :class="{ 'is-spinning': refreshing || loading }"
            aria-hidden="true"
          />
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
      description="Đang đồng bộ chỉ số hoạt động, lịch hẹn trong ngày và danh sách bệnh nhân mới."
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
        <RouterLink
          v-for="kpi in kpiCards"
          :key="kpi.label"
          :to="kpi.to"
          class="kpi-card"
          :class="`kpi-card--${kpi.tone}`"
        >
          <div class="kpi-card__top">
            <span class="kpi-icon-badge" aria-hidden="true">
              <component :is="kpi.icon" :size="16" :stroke-width="2" />
            </span>
            <ArrowUpRight class="kpi-card__arrow" :size="15" :stroke-width="2" aria-hidden="true" />
          </div>
          <p class="kpi-card__label">{{ kpi.label }}</p>
          <strong class="kpi-card__value">{{ kpi.value }}</strong>
          <span class="kpi-card__meta">{{ kpi.meta }}</span>
        </RouterLink>
      </section>

      <section class="dashboard-main-grid">
        <article class="timeline-card" aria-labelledby="today-appointments-title">
          <div class="card-head">
            <div class="card-head__title">
              <h2 id="today-appointments-title">Lịch hẹn hôm nay</h2>
              <span class="count-badge">{{ timelineSlots.length }}</span>
            </div>
            <RouterLink class="card-link" to="/appointments">
              <span>Xem lịch đầy đủ</span>
              <ArrowRight :size="14" aria-hidden="true" />
            </RouterLink>
          </div>

          <div v-if="timelineSlots.length > 0" class="timeline-list">
            <RouterLink
              v-for="slot in timelineSlots"
              :key="slot.appointmentId || `${slot.time}-${slot.patientName}`"
              class="timeline-row"
              :class="`timeline-row--${slot.tone}`"
              :to="{
                path: '/appointments',
                query: {
                  date: overview?.date || todayIso,
                  ...(slot.appointmentId ? { appointmentId: slot.appointmentId } : {})
                }
              }"
            >
              <div class="timeline-time-col">
                <time class="timeline-start">{{ formatTimeHHmm(slot.time) }}</time>
                <span v-if="slot.endTime" class="timeline-end">{{ formatTimeHHmm(slot.endTime) }}</span>
              </div>

              <span class="timeline-accent-bar" aria-hidden="true"></span>

              <div class="timeline-info-col">
                <strong class="timeline-patient">{{ slot.patientName || "Bệnh nhân" }}</strong>
                <span class="timeline-meta">{{ getSlotSubtitle(slot) }}</span>
              </div>

              <div class="timeline-status-col">
                <StatusPill :label="getSlotStatusLabel(slot)" :tone="getSlotStatusPillTone(slot)" />
              </div>
            </RouterLink>
          </div>

          <div v-else class="empty-block">
            <p class="empty-block-text">Chưa có lịch hẹn nào trong ngày hôm nay.</p>
            <RouterLink class="empty-inline-cta" to="/appointments?create=1">
              <CalendarPlus :size="14" aria-hidden="true" />
              <span>Tạo lịch hẹn đầu tiên</span>
            </RouterLink>
          </div>
        </article>

        <article class="recent-patients-card" aria-labelledby="recent-patients-title">
          <div class="card-head">
            <div class="card-head__title">
              <h2 id="recent-patients-title">Bệnh nhân mới gần đây</h2>
              <span class="count-badge">{{ recentPatients.length }}</span>
            </div>
            <RouterLink class="card-link" to="/patients">
              <span>Danh sách hồ sơ</span>
              <ArrowRight :size="14" aria-hidden="true" />
            </RouterLink>
          </div>

          <div v-if="recentPatients.length > 0" class="patient-list">
            <RouterLink
              v-for="(patient, index) in recentPatients"
              :key="patient.patientId || patient.fullName"
              to="/patients"
              class="patient-row"
            >
              <span
                class="patient-avatar"
                :style="{
                  backgroundColor: getAvatarColors(patient.fullName, index).bg,
                  color: getAvatarColors(patient.fullName, index).text
                }"
                aria-hidden="true"
              >
                {{ getVietnameseGivenInitial(patient.fullName) }}
              </span>
              <div class="patient-copy">
                <strong>{{ patient.fullName }}</strong>
                <div class="patient-meta">
                  <span>Đăng ký {{ formatIsoDateVn(patient.registeredDate) }}</span>
                  <span v-if="patient.phone" class="patient-phone">
                    <Phone :size="11" :stroke-width="2" aria-hidden="true" />
                    <span>{{ formatPhoneVn(patient.phone) }}</span>
                  </span>
                </div>
              </div>
            </RouterLink>
          </div>

          <p v-else class="empty-block-text">Chưa có bệnh nhân mới đăng ký gần đây.</p>
        </article>
      </section>

      <section class="quick-actions-card" aria-labelledby="quick-actions-title">
        <div class="card-head">
          <h2 id="quick-actions-title">Thao tác nhanh</h2>
        </div>
        <div class="quick-actions-grid">
          <button
            v-for="(action, index) in dashboardQuickActions"
            :key="action.label"
            type="button"
            class="quick-action-btn"
            :class="{ 'quick-action-btn--primary': index === 0 }"
            @click="openQuickAction(action)"
          >
            <span class="quick-action-icon" aria-hidden="true">
              <component :is="getQuickActionIcon(action)" :size="16" :stroke-width="2" />
            </span>
            <span class="quick-action-label">{{ action.label }}</span>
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
  gap: 12px 16px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 14px;
  padding: 13px 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.dashboard-status-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  min-width: 0;
}

.today-badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 30px;
  padding: 0 12px;
  border-radius: 999px;
  border: 1px solid #CCFBF1;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.dashboard-status-copy {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 6px 12px;
}

.dashboard-status-copy strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
}

.updated-timestamp {
  color: #64748B;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.refresh-button {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid var(--color-input-border, #CBD5E1);
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.refresh-button:hover:not(:disabled) {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.refresh-button:disabled {
  opacity: 0.6;
  cursor: wait;
}

.is-spinning {
  animation: dashboard-spin 850ms linear infinite;
}

@keyframes dashboard-spin {
  to {
    transform: rotate(360deg);
  }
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
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.kpi-card {
  min-width: 0;
  display: grid;
  gap: 6px;
  padding: 15px 16px;
  color: inherit;
  text-decoration: none;
  transition: transform 150ms ease, border-color 150ms ease, box-shadow 150ms ease;
}

.kpi-card:hover {
  transform: translateY(-2px);
  border-color: var(--kpi-border-hover, #99F6E4);
  box-shadow: 0 8px 20px -8px rgba(15, 23, 42, 0.12);
}

.kpi-card:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.24));
}

.kpi-card__top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-bottom: 2px;
}

.kpi-icon-badge {
  width: 32px;
  height: 32px;
  display: grid;
  place-items: center;
  border-radius: 9px;
  background: var(--kpi-badge-bg, #F0FDFA);
  color: var(--kpi-color, #0D9488);
}

.kpi-card__arrow {
  color: #94A3B8;
  transition: transform 150ms ease, color 150ms ease;
}

.kpi-card:hover .kpi-card__arrow {
  color: var(--kpi-color, #0D9488);
  transform: translate(2px, -2px);
}

.kpi-card__label,
.kpi-card__value,
.kpi-card__meta,
.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2,
.patient-copy strong {
  margin: 0;
}

.kpi-card__label {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  line-height: 17px;
}

.kpi-card__value {
  color: #0F172A;
  font-size: 24px;
  font-weight: 800;
  line-height: 30px;
  letter-spacing: -0.02em;
  font-variant-numeric: tabular-nums;
}

.kpi-card__meta {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 500;
  line-height: 16px;
}

.kpi-card--primary {
  --kpi-color: #0D9488;
  --kpi-badge-bg: #F0FDFA;
  --kpi-border-hover: #99F6E4;
}
.kpi-card--warning {
  --kpi-color: #D97706;
  --kpi-badge-bg: #FFFBEB;
  --kpi-border-hover: #FDE68A;
}
.kpi-card--success {
  --kpi-color: #059669;
  --kpi-badge-bg: #ECFDF5;
  --kpi-border-hover: #A7F3D0;
}
.kpi-card--danger {
  --kpi-color: #DC2626;
  --kpi-badge-bg: #FEF2F2;
  --kpi-border-hover: #FECACA;
}
.kpi-card--accent {
  --kpi-color: #0284C7;
  --kpi-badge-bg: #F0F9FF;
  --kpi-border-hover: #BAE6FD;
}
.kpi-card--specialty {
  --kpi-color: #7C3AED;
  --kpi-badge-bg: #F5F3FF;
  --kpi-border-hover: #DDD6FE;
}

.dashboard-main-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.35fr) minmax(0, 1fr);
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

.card-head__title {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2 {
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
  line-height: 22px;
}

.count-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 24px;
  height: 22px;
  padding: 0 7px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.card-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #0D9488;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
}

.card-link:hover {
  color: #0F766E;
  text-decoration: underline;
}

.empty-block {
  display: grid;
  gap: 10px;
  justify-items: start;
  padding: 18px;
  border-radius: 12px;
  border: 1px dashed #CBD5E1;
  background: #F8FAFC;
}

.empty-block-text {
  margin: 0;
  color: #64748B;
  font-size: 13px;
}

.empty-inline-cta {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 34px;
  padding: 0 12px;
  border-radius: 9px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 12.5px;
  font-weight: 600;
}

.empty-inline-cta:hover {
  background: #0F766E;
}

.timeline-list {
  display: grid;
  gap: 8px;
}

.timeline-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  background: #FFFFFF;
  color: inherit;
  text-decoration: none;
  transition: border-color 140ms ease, background-color 140ms ease, box-shadow 140ms ease;
}

.timeline-row:hover {
  border-color: #99F6E4;
  background: #F8FAFC;
  box-shadow: 0 4px 12px -6px rgba(15, 23, 42, 0.1);
}

.timeline-time-col {
  width: 58px;
  flex: 0 0 58px;
  display: grid;
  gap: 2px;
  text-align: left;
  font-variant-numeric: tabular-nums;
}

.timeline-start {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
  line-height: 17px;
}

.timeline-end {
  color: #94A3B8;
  font-size: 11px;
  font-weight: 500;
  line-height: 14px;
}

.timeline-accent-bar {
  width: 3px;
  align-self: stretch;
  min-height: 32px;
  flex: 0 0 3px;
  border-radius: 999px;
  background: var(--slot-accent, #0D9488);
}

.timeline-row--confirmed { --slot-accent: #059669; }
.timeline-row--checkedIn { --slot-accent: #0284C7; }
.timeline-row--pending { --slot-accent: #D97706; }
.timeline-row--noShow { --slot-accent: #DC2626; }

.timeline-info-col {
  flex: 1 1 auto;
  min-width: 0;
  display: grid;
  gap: 2px;
}

.timeline-patient {
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  line-height: 19px;
  overflow-wrap: anywhere;
}

.timeline-meta {
  color: #475569;
  font-size: 12px;
  font-weight: 500;
  line-height: 17px;
  overflow-wrap: anywhere;
}

.timeline-status-col {
  flex: 0 0 auto;
}

.patient-list {
  display: grid;
  gap: 8px;
}

.patient-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border: 1px solid #F1F5F9;
  border-radius: 12px;
  background: #F8FAFC;
  color: inherit;
  text-decoration: none;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.patient-row:hover {
  border-color: #CBD5E1;
  background: #FFFFFF;
}

.patient-avatar {
  width: 36px;
  height: 36px;
  flex: 0 0 36px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  font-size: 13.5px;
  font-weight: 700;
}

.patient-copy {
  min-width: 0;
  flex: 1 1 auto;
  display: grid;
  gap: 3px;
}

.patient-copy strong {
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  line-height: 19px;
}

.patient-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px 10px;
  color: #64748B;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.patient-phone {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #475569;
  font-weight: 500;
}

.quick-actions-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 10px;
}

.quick-action-btn {
  min-height: 44px;
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 9px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 8px 12px;
  background: #F8FAFC;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  text-align: left;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease, transform 140ms ease;
}

.quick-action-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  transform: translateY(-1px);
}

.quick-action-btn:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.24));
}

.quick-action-icon {
  width: 28px;
  height: 28px;
  flex: 0 0 28px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  color: #0D9488;
}

.quick-action-label {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.quick-action-btn--primary {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.quick-action-btn--primary .quick-action-icon {
  border-color: transparent;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
}

.quick-action-btn--primary:hover {
  border-color: #0D9488;
  background: #CCFBF1;
  color: #115E59;
}

@media (max-width: 1320px) {
  .kpi-grid,
  .quick-actions-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 960px) {
  .dashboard-main-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .quick-actions-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .dashboard-status-bar {
    padding: 12px 14px;
  }

  .refresh-button {
    min-height: 44px;
    width: 100%;
    justify-content: center;
  }

  .dashboard-status-actions {
    width: 100%;
  }

  .timeline-card,
  .recent-patients-card,
  .quick-actions-card {
    padding: 16px;
  }

  .timeline-row {
    flex-wrap: wrap;
    align-items: flex-start;
    gap: 8px 10px;
  }

  .timeline-time-col {
    width: 52px;
    flex: 0 0 52px;
  }

  .timeline-status-col {
    width: 100%;
    padding-left: 65px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .kpi-card,
  .kpi-card__arrow,
  .quick-action-btn {
    transition: none;
  }

  .is-spinning {
    animation: none;
  }
}
</style>
