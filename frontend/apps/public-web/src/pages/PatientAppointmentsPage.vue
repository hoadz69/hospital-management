<script setup lang="ts">
import type {
  PatientAppointmentHistory,
  RegisterPatientAppointmentRebookRequest
} from "@clinic-saas/shared-types";
import { ArrowLeft, Calendar, HeartPulse, LogOut, Star } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  createPatientAppointmentRatingDraft,
  findPatientAppointmentById,
  patientAppointmentActionLabels,
  patientAppointmentFilters,
  patientAppointmentRebookTarget,
  patientAppointmentRows,
  recordPatientAppointmentRating,
  type PatientAppointmentAction,
  type PatientAppointmentFilterId,
  type PatientAppointmentRatingDraft,
  type PatientAppointmentRow
} from "../components/patientAppointmentsModel";
import { patientDashboardPrescriptionTarget } from "../components/patientDashboardModel";
import {
  authLoginRoutePath,
  bookingRoutePath,
  homeRoutePath,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const activeFilter = ref<PatientAppointmentFilterId>("all");
const appointmentStatus = ref("");
const selectedAppointment = ref<PatientAppointmentRow | null>(null);
const ratingDraft = ref<PatientAppointmentRatingDraft | null>(null);
const appointmentRows = ref<PatientAppointmentRow[]>(
  patientAppointmentRows.map((row) => ({ ...row, actions: [...row.actions] }))
);
const appointmentSource = ref<"api" | "local">("local");
const router = useRouter();

const visibleAppointments = computed(() => {
  if (activeFilter.value === "all") {
    return appointmentRows.value;
  }
  return appointmentRows.value.filter((row) => row.statusGroup === activeFilter.value);
});

onMounted(() => {
  void loadPatientAppointments();
});

async function loadPatientAppointments() {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listAppointments(50);
    appointmentRows.value = response.items.map(mapPatientAppointmentHistory);
    appointmentSource.value = "api";
  } catch {
    appointmentSource.value = "local";
    appointmentRows.value = patientAppointmentRows.map((row) => ({ ...row, actions: [...row.actions] }));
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

function handleMobileRefresh(message: string) {
  appointmentStatus.value = message;
  void loadPatientAppointments();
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
    <header class="patient-topbar">
      <div class="topbar-left">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về website phòng khám">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>Sổ khám bệnh</strong>
        </RouterLink>
        <RouterLink :to="homeRoutePath" class="website-back-pill">
          <ArrowLeft :size="14" :stroke-width="2" aria-hidden="true" />
          <span>Về Website Phòng khám</span>
        </RouterLink>
      </div>

      <nav class="patient-nav" aria-label="Điều hướng Sổ khám bệnh">
        <RouterLink :to="patientDashboardRoutePath">Tổng quan</RouterLink>
        <RouterLink :to="patientAppointmentsRoutePath" aria-current="page">Lịch hẹn</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath">Kết quả xét nghiệm</RouterLink>
        <RouterLink :to="patientDashboardPrescriptionTarget">Đơn thuốc</RouterLink>
        <RouterLink :to="patientMessagesRoutePath">Tin nhắn bác sĩ</RouterLink>
      </nav>

      <div class="patient-session-actions">
        <RouterLink :to="bookingRoutePath" class="booking-link">
          <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Đặt lịch mới</span>
        </RouterLink>
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">
          <LogOut :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Đăng xuất</span>
        </button>
      </div>
    </header>

    <PublicPageBreadcrumb
      :back-to="patientDashboardRoutePath"
      back-label="Quay lại Tổng quan Sổ khám bệnh"
      :items="[
        { label: 'Sổ khám bệnh', to: patientDashboardRoutePath },
        { label: 'Lịch hẹn của tôi' }
      ]"
    />

    <PatientMobileShell active-tab="appointments" @pending="handleMobileRefresh" />

    <section class="appointments-shell" aria-labelledby="patient-appointments-title">
      <div class="appointments-heading">
        <div>
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-appointments-title">Lịch hẹn của bạn</h1>
          <span>Theo dõi lịch khám sắp tới, đổi giờ, hủy lịch hoặc đặt lại lịch khám nhanh chóng.</span>
        </div>
        <div class="appointment-count" aria-label="Tổng số lịch hẹn">
          <strong>{{ visibleAppointments.length }}</strong>
          <span>lịch hẹn</span>
        </div>
      </div>

      <div class="filter-bar" aria-label="Lọc lịch hẹn theo trạng thái">
        <button
          v-for="filter in patientAppointmentFilters"
          :key="filter.id"
          type="button"
          :class="{ active: activeFilter === filter.id }"
          :aria-pressed="activeFilter === filter.id"
          @click="selectFilter(filter.id)"
        >
          {{ filter.label }}
        </button>
      </div>

      <section v-if="visibleAppointments.length" class="appointment-list" aria-label="Danh sách lịch hẹn">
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

      <section v-else class="empty-state" aria-live="polite">
        <strong>Chưa có lịch hẹn nào</strong>
        <span>Bộ lọc hiện tại chưa có lịch hẹn phù hợp.</span>
        <RouterLink :to="bookingRoutePath" class="booking-link">Đặt lịch khám mới</RouterLink>
      </section>

      <aside v-if="selectedAppointment" class="detail-panel" aria-label="Chi tiết lịch hẹn">
        <div>
          <p class="eyebrow">CHI TIẾT LỊCH HẸN</p>
          <h2>{{ selectedAppointment.service }}</h2>
          <span>{{ selectedAppointment.doctorName }}</span>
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

      <aside v-else-if="ratingDraft" class="detail-panel" aria-label="Đánh giá buổi khám">
        <div>
          <p class="eyebrow">ĐÁNH GIÁ CHẤT LƯỢNG KHÁM</p>
          <h2>{{ ratingDraft.service }}</h2>
          <span>{{ ratingDraft.doctorName }}</span>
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
  </main>
</template>

<style scoped>
.patient-appointments-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.patient-topbar {
  position: sticky;
  top: 0;
  z-index: 30;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  border-bottom: 1px solid #E2E8F0;
  background: rgba(255, 255, 255, 0.96);
  padding: 14px clamp(16px, 4vw, 48px);
}

.topbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  font-size: 16.5px;
  font-weight: 800;
  text-decoration: none;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.website-back-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  text-decoration: none;
}

.patient-nav {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
}

.patient-nav a {
  padding: 8px 12px;
  border-radius: 999px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.patient-nav a[aria-current="page"],
.patient-nav a:hover {
  background: #F0FDFA;
  color: #0F766E;
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: 10px;
}

.booking-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 16px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.session-logout {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.appointments-shell {
  width: min(1140px, calc(100% - 32px));
  margin: 0 auto;
  padding: 32px 0 64px;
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

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.appointments-heading h1 {
  margin: 0 0 6px;
  font-size: clamp(26px, 3.6vw, 36px);
  font-weight: 800;
}

.appointments-heading span {
  color: #475569;
  font-size: 15px;
}

.appointment-count {
  min-width: 112px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 14px 18px;
  text-align: center;
}

.appointment-count strong {
  display: block;
  font-size: 28px;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.appointment-count span {
  font-size: 13px;
  color: #64748B;
}

.filter-bar {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 8px;
  padding: 6px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
}

.filter-bar button {
  min-height: 40px;
  border: 0;
  border-radius: 12px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.filter-bar button.active {
  background: #0D9488;
  color: #FFFFFF;
}

.appointment-list {
  display: grid;
  gap: 14px;
}

.appointment-card {
  display: grid;
  grid-template-columns: 120px 48px minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 16px;
  padding: 20px 22px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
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
  min-height: 36px;
  padding: 0 12px;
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

.detail-panel,
.empty-state {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 24px;
  display: grid;
  gap: 14px;
}

.detail-panel h2 {
  margin: 0 0 4px;
  font-size: 20px;
}

.detail-panel dl {
  margin: 0;
  display: grid;
  gap: 8px;
}

.detail-panel dl div {
  display: flex;
  justify-content: space-between;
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
  min-height: 40px;
  padding: 0 14px;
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
  font-size: 14px;
  font-weight: 600;
}

.empty-state {
  text-align: center;
  justify-items: center;
}

@media (max-width: 960px) {
  .appointment-card {
    grid-template-columns: 1fr;
  }

  .filter-bar {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
