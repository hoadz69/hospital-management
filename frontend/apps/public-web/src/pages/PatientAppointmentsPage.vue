<script setup lang="ts">
import type {
  PatientAppointmentHistory,
  RegisterPatientAppointmentRebookRequest
} from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  CalendarClock,
  CalendarPlus,
  RefreshCw,
  Star,
  Stethoscope,
  X
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PatientPortalTopbar from "../components/PatientPortalTopbar.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  createPatientAppointmentRatingDraft,
  findPatientAppointmentById,
  patientAppointmentActionLabels,
  patientAppointmentFilters,
  patientAppointmentRebookTarget,
  recordPatientAppointmentRating,
  type PatientAppointmentAction,
  type PatientAppointmentFilterId,
  type PatientAppointmentRatingDraft,
  type PatientAppointmentRow
} from "../components/patientAppointmentsModel";
import { createPatientMobileRefreshDraft } from "../components/patientMobileNavModel";
import {
  authLoginRoutePath,
  bookingRoutePath,
  doctorsRoutePath,
  patientDashboardRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const activeFilter = ref<PatientAppointmentFilterId>("all");
const isLoading = ref(true);
const isRefreshing = ref(false);
const loadError = ref("");
const appointmentStatus = ref("");
const selectedAppointment = ref<PatientAppointmentRow | null>(null);
const ratingDraft = ref<PatientAppointmentRatingDraft | null>(null);
const appointmentRows = ref<PatientAppointmentRow[]>([]);
const appointmentSource = ref<"api" | "none">("none");
const router = useRouter();

const activeSession = computed(() => readPatientSession());
const displayName = computed(() => activeSession.value?.fullName?.trim() || "Khách hàng");
const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const filterCounts = computed<Record<PatientAppointmentFilterId, number>>(() => {
  const rows = appointmentRows.value;
  return {
    all: rows.length,
    upcoming: rows.filter((row) => row.statusGroup === "upcoming").length,
    done: rows.filter((row) => row.statusGroup === "done").length,
    cancelled: rows.filter((row) => row.statusGroup === "cancelled").length
  };
});

const visibleAppointments = computed(() => {
  if (activeFilter.value === "all") {
    return appointmentRows.value;
  }
  return appointmentRows.value.filter((row) => row.statusGroup === activeFilter.value);
});

const emptyCopy = computed(() => {
  switch (activeFilter.value) {
    case "upcoming":
      return {
        title: "Không có lịch hẹn nào sắp tới",
        description:
          "Bạn hiện chưa có buổi khám nào đang chờ thực hiện. Hãy đặt lịch khám mới nếu cần thăm khám hoặc tái khám định kỳ."
      };
    case "done":
      return {
        title: "Chưa có buổi khám nào hoàn tất",
        description:
          "Lịch sử các buổi khám đã hoàn thành cùng phần đánh giá chất lượng dịch vụ sẽ được lưu tự động tại đây."
      };
    case "cancelled":
      return {
        title: "Không có lịch hẹn nào bị hủy",
        description:
          "Danh sách các lịch hẹn đã hủy của bạn (nếu có) sẽ được lưu trữ gọn gàng tại mục này để tiện đối chiếu."
      };
    case "all":
    default:
      return {
        title: "Bạn chưa có lịch hẹn khám nào",
        description:
          "Đặt lịch khám trực tuyến chỉ trong 60 giây — chọn đúng bác sĩ chuyên khoa, xem trước giá khám và nhận xác nhận tức thì."
      };
  }
});

onMounted(() => {
  void loadPatientAppointments(false);
});

async function loadPatientAppointments(isManualRefresh = false) {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentRows.value = [];
    appointmentSource.value = "none";
    isLoading.value = false;
    isRefreshing.value = false;
    return;
  }

  if (isManualRefresh) {
    isRefreshing.value = true;
  } else {
    isLoading.value = true;
  }
  loadError.value = "";

  try {
    const response = await context.client.listAppointments(50);
    const items = Array.isArray(response.items) ? response.items : [];
    appointmentRows.value = items.map(mapPatientAppointmentHistory);
    appointmentSource.value = "api";
    if (isManualRefresh) {
      appointmentStatus.value = createPatientMobileRefreshDraft().message;
    }
  } catch {
    appointmentRows.value = [];
    appointmentSource.value = "none";
    loadError.value =
      "Chưa thể tải danh sách lịch hẹn từ hệ thống phòng khám. Vui lòng thử tải lại sau ít giây.";
  } finally {
    isLoading.value = false;
    isRefreshing.value = false;
  }
}

function mapPatientAppointmentHistory(item: PatientAppointmentHistory): PatientAppointmentRow {
  return {
    id: item.id,
    date: formatAppointmentDate(item.appointmentDate),
    time: `${formatAppointmentTime(item.startTime)} - ${formatAppointmentTime(item.endTime)}`,
    doctorName: item.doctorName,
    doctorInitials: item.doctorInitials || buildInitials(item.doctorName),
    service: item.serviceName,
    status: item.status,
    statusGroup: item.statusGroup,
    actions: item.actions.length > 0 ? item.actions : ["detail"]
  };
}

function formatAppointmentDate(value: string) {
  const [year, month, day] = value.split("-");
  return year && month && day ? `${day}/${month}/${year}` : value;
}

function formatAppointmentTime(value: string) {
  return value.slice(0, 5);
}

function buildInitials(value: string) {
  return (
    value
      .split(/\s+/)
      .filter(Boolean)
      .slice(-2)
      .map((part) => part[0]?.toUpperCase() ?? "")
      .join("") || "BS"
  );
}

function selectFilter(filterId: PatientAppointmentFilterId) {
  activeFilter.value = filterId;
  appointmentStatus.value = "";
}

function selectAppointmentDetail(appointmentId: string) {
  const appointment = findPatientAppointmentById(appointmentRows.value, appointmentId);
  selectedAppointment.value = appointment;
  ratingDraft.value = null;
}

function selectAppointmentRating(appointmentId: string) {
  ratingDraft.value = createPatientAppointmentRatingDraft(appointmentRows.value, appointmentId);
  selectedAppointment.value = null;
}

async function submitAppointmentRating(score: number) {
  if (!ratingDraft.value) {
    return;
  }

  ratingDraft.value = recordPatientAppointmentRating(ratingDraft.value, score);
  appointmentStatus.value = `Cảm ơn bạn đã đánh giá ${ratingDraft.value.score}/5 sao cho buổi khám ${ratingDraft.value.service}.`;

  const context = getActivePatientPortalClient();
  if (appointmentSource.value === "api" && context) {
    try {
      await context.client.registerAppointmentAction(ratingDraft.value.appointmentId, {
        actionType: "rating",
        ratingScore: ratingDraft.value.score,
        detail: `${ratingDraft.value.service} - ${ratingDraft.value.doctorName}`,
        auditReason: "Đánh giá buổi khám từ Sổ khám bệnh"
      });
    } catch {
      // Giữ trạng thái đã ghi nhận cho người dùng
    }
  }
}

async function requestAppointmentReschedule(appointment: PatientAppointmentRow) {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentStatus.value = `Vui lòng đăng nhập Sổ khám bệnh để gửi yêu cầu đổi lịch cho ${appointment.service}.`;
    return;
  }

  try {
    await context.client.rescheduleAppointment(appointment.id, {
      ...buildRebookRequest(appointment),
      auditReason: "Bệnh nhân yêu cầu đổi lịch từ Sổ khám bệnh"
    });
    appointmentStatus.value = `Đã gửi yêu cầu đổi lịch cho ${appointment.service}. Bộ phận lễ tân sẽ xác nhận khung giờ mới sớm nhất.`;
  } catch {
    appointmentStatus.value = `Chưa thể gửi yêu cầu đổi lịch ngay lúc này. Bạn có thể gọi hotline phòng khám để được hỗ trợ ngay.`;
  }
}

async function requestAppointmentCancel(appointment: PatientAppointmentRow) {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentStatus.value = `Vui lòng đăng nhập Sổ khám bệnh để hủy lịch ${appointment.service}.`;
    return;
  }

  try {
    await context.client.cancelAppointment(appointment.id, {
      detail: `Bệnh nhân yêu cầu hủy lịch ${appointment.service} (${appointment.date} ${appointment.time})`,
      auditReason: "Bệnh nhân yêu cầu hủy lịch từ Sổ khám bệnh"
    });
    appointmentRows.value = appointmentRows.value.map((row) =>
      row.id === appointment.id ? { ...row, status: "Đã yêu cầu hủy", statusGroup: "cancelled" } : row
    );
    appointmentStatus.value = `Đã ghi nhận yêu cầu hủy lịch hẹn ${appointment.service}.`;
  } catch {
    appointmentStatus.value = `Chưa thể hủy lịch trực tuyến lúc này. Vui lòng gọi hotline phòng khám để được hỗ trợ.`;
  }
}

function buildRebookRequest(appointment: PatientAppointmentRow): RegisterPatientAppointmentRebookRequest {
  const [preferredStartTime, preferredEndTime] = appointment.time
    .split("-")
    .map((part) => normalizeTime(part.trim()));

  return {
    requestedDate: normalizeDate(appointment.date),
    preferredStartTime,
    preferredEndTime,
    preferredDoctorName: appointment.doctorName,
    preferredServiceName: appointment.service,
    note: `${appointment.date} ${appointment.time} - ${appointment.doctorName}`,
    auditReason: "Đặt lại lịch từ Sổ khám bệnh"
  };
}

function normalizeDate(value: string) {
  const parts = value.split("/");
  if (parts.length === 3) {
    const [day, month, year] = parts;
    return year && month && day ? `${year}-${month.padStart(2, "0")}-${day.padStart(2, "0")}` : null;
  }
  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? value : null;
}

function normalizeTime(value: string) {
  const time = value.trim();
  return /^\d{2}:\d{2}$/.test(time) ? time : null;
}

function handleAppointmentAction(action: PatientAppointmentAction, appointment: PatientAppointmentRow) {
  if (action === "detail") {
    selectAppointmentDetail(appointment.id);
    return;
  }
  if (action === "rate") {
    selectAppointmentRating(appointment.id);
  }
}

function refreshAppointments() {
  void loadPatientAppointments(true);
}

function handleMobileRefresh(message: string) {
  appointmentStatus.value = message;
  void loadPatientAppointments(true);
}

function logoutFromPatientPortal() {
  const session = readPatientSession();
  logoutPatientSession();
  void router.push({
    path: authLoginRoutePath,
    query: session?.tenantId ? { tab: "patient", tenantId: session.tenantId } : { tab: "patient" }
  });
}
</script>

<template>
  <main class="patient-appointments-page">
    <PatientPortalTopbar
      active-section="appointments"
      mobile-title="Lịch hẹn của tôi"
      :display-name="displayName"
      :display-initials="displayInitials"
      :is-refreshing="isRefreshing"
      @refresh="refreshAppointments"
      @logout="logoutFromPatientPortal"
    />

    <div class="desktop-breadcrumb-wrap">
      <PublicPageBreadcrumb
        :back-to="patientDashboardRoutePath"
        back-label="Quay lại Tổng quan Sổ khám bệnh"
        :items="[
          { label: 'Sổ khám bệnh', to: patientDashboardRoutePath },
          { label: 'Lịch hẹn của tôi' }
        ]"
      />
    </div>

    <section class="appointments-shell" aria-labelledby="patient-appointments-title">
      <div class="appointments-heading">
        <div class="heading-copy">
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-appointments-title">Lịch hẹn của bạn</h1>
          <p class="heading-subtitle">
            Theo dõi lịch khám sắp tới, đổi giờ, hủy lịch hoặc đặt lại lịch khám nhanh chóng.
          </p>
        </div>

        <div class="appointment-count" aria-label="Tổng số lịch hẹn đang hiển thị">
          <strong>{{ visibleAppointments.length }}</strong>
          <span>lịch hẹn</span>
        </div>
      </div>

      <!-- Filter Bar với số đếm thực từng tab -->
      <div class="filter-bar" role="tablist" aria-label="Lọc lịch hẹn theo trạng thái">
        <button
          v-for="filter in patientAppointmentFilters"
          :key="filter.id"
          type="button"
          role="tab"
          class="filter-tab"
          :class="{ active: activeFilter === filter.id }"
          :aria-selected="activeFilter === filter.id"
          @click="selectFilter(filter.id)"
        >
          <span>{{ filter.label }}</span>
          <span class="filter-count">{{ filterCounts[filter.id] }}</span>
        </button>
      </div>

      <!-- Loading Skeleton -->
      <div v-if="isLoading" class="skeleton-list" aria-busy="true" aria-label="Đang tải danh sách lịch hẹn">
        <div v-for="idx in 3" :key="idx" class="skeleton-row"></div>
      </div>

      <!-- Error State -->
      <StatePanel
        v-else-if="loadError"
        tone="warning"
        title="Không thể tải danh sách lịch hẹn"
        :description="loadError"
      >
        <template #action>
          <button type="button" class="retry-btn" @click="loadPatientAppointments(false)">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </template>
      </StatePanel>

      <!-- Danh sách lịch hẹn -->
      <section v-else-if="visibleAppointments.length > 0" class="appointment-list" aria-label="Danh sách lịch hẹn">
        <article v-for="appointment in visibleAppointments" :key="appointment.id" class="appointment-card">
          <div class="appointment-date">
            <strong>{{ appointment.date }}</strong>
            <span>{{ appointment.time }}</span>
          </div>

          <div class="doctor-avatar" aria-hidden="true">{{ appointment.doctorInitials }}</div>

          <div class="appointment-main">
            <h2>{{ appointment.service }}</h2>
            <span>{{ appointment.doctorName }}</span>
          </div>

          <mark :class="`status-${appointment.statusGroup}`">{{ appointment.status }}</mark>

          <div class="appointment-actions">
            <RouterLink
              v-for="action in appointment.actions.filter((item) => item === 'rebook')"
              :key="`${appointment.id}-${action}`"
              :to="patientAppointmentRebookTarget"
              class="action-btn primary"
            >
              {{ patientAppointmentActionLabels[action] }}
            </RouterLink>
            <button
              v-for="action in appointment.actions.filter((item) => item !== 'rebook')"
              :key="`${appointment.id}-${action}`"
              type="button"
              class="action-btn"
              @click="handleAppointmentAction(action, appointment)"
            >
              {{ patientAppointmentActionLabels[action] }}
            </button>
            <button
              v-if="appointment.statusGroup === 'upcoming'"
              type="button"
              class="action-btn"
              @click="requestAppointmentReschedule(appointment)"
            >
              Đổi lịch
            </button>
            <button
              v-if="appointment.statusGroup === 'upcoming'"
              type="button"
              class="action-btn danger"
              @click="requestAppointmentCancel(appointment)"
            >
              Hủy lịch
            </button>
          </div>
        </article>
      </section>

      <!-- Empty State chuẩn One Medical -->
      <section v-else class="empty-hero-card" aria-live="polite">
        <div class="empty-halo-outer" aria-hidden="true">
          <span class="empty-halo-inner">
            <CalendarClock :size="28" :stroke-width="1.9" />
          </span>
        </div>

        <h2>{{ emptyCopy.title }}</h2>
        <p>{{ emptyCopy.description }}</p>

        <div class="empty-actions">
          <RouterLink :to="bookingRoutePath" class="empty-primary-btn">
            <CalendarPlus :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám mới</span>
          </RouterLink>
          <RouterLink :to="doctorsRoutePath" class="empty-secondary-btn">
            <Stethoscope :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Xem đội ngũ bác sĩ</span>
          </RouterLink>
        </div>
      </section>

      <!-- Chi tiết lịch hẹn -->
      <aside v-if="selectedAppointment" class="detail-panel" aria-label="Chi tiết lịch hẹn">
        <div class="detail-header">
          <div>
            <p class="eyebrow">CHI TIẾT LỊCH HẸN</p>
            <h2>{{ selectedAppointment.service }}</h2>
            <span class="detail-sub">{{ selectedAppointment.doctorName }}</span>
          </div>
          <button
            type="button"
            class="close-panel-btn"
            aria-label="Đóng chi tiết lịch hẹn"
            @click="selectedAppointment = null"
          >
            <X :size="17" :stroke-width="2" aria-hidden="true" />
          </button>
        </div>
        <dl>
          <div>
            <dt>Ngày & giờ khám</dt>
            <dd>{{ selectedAppointment.date }} · {{ selectedAppointment.time }}</dd>
          </div>
          <div>
            <dt>Trạng thái</dt>
            <dd>{{ selectedAppointment.status }}</dd>
          </div>
        </dl>
      </aside>

      <!-- Đánh giá buổi khám -->
      <aside v-else-if="ratingDraft" class="detail-panel" aria-label="Đánh giá buổi khám">
        <div class="detail-header">
          <div>
            <p class="eyebrow">ĐÁNH GIÁ CHẤT LƯỢNG KHÁM</p>
            <h2>{{ ratingDraft.service }}</h2>
            <span class="detail-sub">{{ ratingDraft.doctorName }}</span>
          </div>
          <button
            type="button"
            class="close-panel-btn"
            aria-label="Đóng khung đánh giá"
            @click="ratingDraft = null"
          >
            <X :size="17" :stroke-width="2" aria-hidden="true" />
          </button>
        </div>
        <div class="rating-controls" role="group" aria-label="Chọn số sao đánh giá">
          <button
            v-for="score in [1, 2, 3, 4, 5]"
            :key="score"
            type="button"
            :class="{ active: ratingDraft.score === score }"
            :aria-pressed="ratingDraft.score === score"
            @click="submitAppointmentRating(score)"
          >
            <Star :size="15" :stroke-width="2" fill="currentColor" aria-hidden="true" />
            <span>{{ score }}</span>
          </button>
        </div>
      </aside>

      <p v-if="appointmentStatus" class="appointments-status" role="status" aria-live="polite">
        {{ appointmentStatus }}
      </p>
    </section>

    <PatientMobileShell active-tab="appointments" @pending="handleMobileRefresh" />
  </main>
</template>

<style scoped>
.patient-appointments-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.appointments-shell {
  width: min(1140px, calc(100% - 32px));
  margin: 0 auto;
  padding: 28px 0 64px;
  display: grid;
  gap: 20px;
}

.appointments-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.heading-copy {
  max-width: 640px;
}

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.appointments-heading h1 {
  margin: 0 0 6px;
  font-size: clamp(24px, 3.2vw, 34px);
  line-height: 1.25;
  font-weight: 800;
}

.heading-subtitle {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
}

.appointment-count {
  min-width: 112px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 12px 18px;
  text-align: center;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.appointment-count strong {
  display: block;
  font-size: 26px;
  line-height: 1.15;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.appointment-count span {
  font-size: 12.5px;
  color: #64748B;
}

/* Filter Bar */
.filter-bar {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 8px;
  padding: 6px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 2px 10px rgba(15, 23, 42, 0.03);
}

.filter-tab {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 14px;
  border: 0;
  border-radius: 12px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.filter-tab:hover {
  background: #F8FAFC;
  color: #0F766E;
}

.filter-count {
  display: inline-grid;
  place-items: center;
  min-width: 22px;
  height: 22px;
  padding: 0 6px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.filter-tab.active {
  background: #0D9488;
  color: #FFFFFF;
}

.filter-tab.active .filter-count {
  background: rgba(255, 255, 255, 0.22);
  color: #FFFFFF;
}

/* Skeleton */
.skeleton-list {
  display: grid;
  gap: 14px;
}

.skeleton-row {
  height: 92px;
  border-radius: 18px;
  background: linear-gradient(90deg, #E2E8F0 25%, #F1F5F9 50%, #E2E8F0 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

.retry-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #0D9488;
  background: #0D9488;
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

/* List */
.appointment-list {
  display: grid;
  gap: 14px;
}

.appointment-card {
  display: grid;
  grid-template-columns: 124px 48px minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 16px;
  padding: 20px 22px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.appointment-date {
  font-variant-numeric: tabular-nums;
}

.appointment-date strong {
  display: block;
  font-size: 15px;
}

.appointment-date span {
  font-size: 13px;
  color: #64748B;
}

.doctor-avatar {
  width: 46px;
  height: 46px;
  border-radius: 14px;
  background: #CCFBF1;
  color: #0F766E;
  display: grid;
  place-items: center;
  font-weight: 800;
}

.appointment-main h2 {
  margin: 0 0 3px;
  font-size: 16.5px;
}

.appointment-main span {
  color: #475569;
  font-size: 13.5px;
}

.appointment-card mark {
  border-radius: 999px;
  padding: 5px 12px;
  font-size: 12px;
  font-weight: 700;
  width: fit-content;
}

.status-upcoming { background: #CCFBF1; color: #0F766E; }
.status-done { background: #DCFCE7; color: #166534; }
.status-cancelled { background: #FEE2E2; color: #B91C1C; }

.appointment-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.action-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.action-btn.primary {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.action-btn.danger {
  border-color: #FECACA;
  color: #DC2626;
}

/* Empty Hero Card */
.empty-hero-card {
  background: linear-gradient(180deg, #FFFFFF 0%, #F0FDFA 100%);
  border: 1.5px solid #CCFBF1;
  border-radius: 22px;
  padding: clamp(30px, 5vw, 48px) 24px;
  display: grid;
  justify-items: center;
  text-align: center;
  gap: 12px;
  box-shadow: 0 8px 24px rgba(13, 148, 136, 0.06);
}

.empty-halo-outer {
  display: inline-grid;
  place-items: center;
  width: 82px;
  height: 82px;
  border-radius: 999px;
  background: #CCFBF1;
  margin-bottom: 4px;
}

.empty-halo-inner {
  display: inline-grid;
  place-items: center;
  width: 58px;
  height: 58px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.25);
}

.empty-hero-card h2 {
  margin: 0;
  font-size: 21px;
  font-weight: 800;
  color: #0F172A;
}

.empty-hero-card p {
  margin: 0;
  max-width: 520px;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
}

.empty-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 12px;
  margin-top: 8px;
}

.empty-primary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.25);
}

.empty-primary-btn,
.empty-primary-btn span,
.empty-primary-btn svg {
  color: #FFFFFF;
}

.empty-secondary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  transition: background-color 150ms ease, color 150ms ease;
}

.empty-secondary-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

/* Detail & Rating Panel */
.detail-panel {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px 24px;
  display: grid;
  gap: 14px;
  box-shadow: 0 6px 18px rgba(15, 23, 42, 0.05);
}

.detail-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.detail-panel h2 {
  margin: 0 0 4px;
  font-size: 19px;
}

.detail-sub {
  color: #475569;
  font-size: 14px;
}

.close-panel-btn {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #475569;
  cursor: pointer;
  flex-shrink: 0;
}

.detail-panel dl {
  margin: 0;
  display: grid;
  gap: 8px;
}

.detail-panel dl div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
  font-size: 14px;
}

.detail-panel dt {
  color: #64748B;
}

.detail-panel dd {
  margin: 0;
  font-weight: 700;
}

.rating-controls {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.rating-controls button {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 42px;
  padding: 0 15px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.rating-controls button.active {
  border-color: #F59E0B;
  background: #FEF3C7;
  color: #B45309;
}

.appointments-status {
  margin: 0;
  padding: 12px 16px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .appointment-card {
    grid-template-columns: 1fr;
    gap: 12px;
  }
}

@media (max-width: 768px) {
  .desktop-breadcrumb-wrap {
    display: none;
  }

  .appointments-shell {
    width: calc(100% - 24px);
    padding: 18px 0 calc(88px + env(safe-area-inset-bottom, 0px));
    gap: 16px;
  }

  .appointment-count {
    display: flex;
    align-items: baseline;
    gap: 6px;
    min-width: auto;
    padding: 8px 14px;
  }

  .appointment-count strong {
    font-size: 20px;
  }

  .filter-bar {
    display: flex;
    overflow-x: auto;
    -webkit-overflow-scrolling: touch;
    scrollbar-width: none;
    gap: 6px;
    padding: 6px;
  }

  .filter-bar::-webkit-scrollbar {
    display: none;
  }

  .filter-tab {
    flex: 0 0 auto;
    min-height: 40px;
    padding: 0 13px;
  }

  .empty-actions {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr;
  }
}
</style>
