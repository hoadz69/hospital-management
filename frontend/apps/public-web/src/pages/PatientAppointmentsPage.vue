<script setup lang="ts">
import type {
  PatientAppointmentActionAudit,
  PatientAppointmentHistory,
  RegisterPatientAppointmentRebookRequest
} from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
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
  bookingRoutePath,
  buildPatientLogoutRedirect,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

type PatientAppointmentActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const activeFilter = ref<PatientAppointmentFilterId>("all");
const appointmentStatus = ref("");
const appointmentActionDraft = ref<PatientAppointmentActionDraft | null>(null);
const selectedAppointment = ref<PatientAppointmentRow | null>(null);
const ratingDraft = ref<PatientAppointmentRatingDraft | null>(null);
const appointmentRows = ref<PatientAppointmentRow[]>(patientAppointmentRows.map((row) => ({ ...row, actions: [...row.actions] })));
const appointmentSource = ref<"api" | "local">("local");
const appointmentActionHistory = ref<PatientAppointmentActionAudit[]>([]);
const appointmentActionHistorySource = ref<"api" | "local">("local");
const router = useRouter();

const visibleAppointments = computed(() => {
  if (activeFilter.value === "all") {
    return appointmentRows.value;
  }

  return appointmentRows.value.filter((row) => row.statusGroup === activeFilter.value);
});

const appointmentSourceLabel = computed(() => appointmentSource.value === "api" ? "API" : "local");

onMounted(() => {
  void loadPatientAppointments();
  void loadPatientAppointmentActions();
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
    appointmentStatus.value = "Đã tải lịch hẹn từ Patient Portal API.";
  } catch {
    appointmentSource.value = "local";
    appointmentRows.value = patientAppointmentRows.map((row) => ({ ...row, actions: [...row.actions] }));
    appointmentStatus.value = "Chưa tải được lịch hẹn từ Patient Portal API; đang dùng snapshot local.";
  }
}

async function loadPatientAppointmentActions() {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentActionHistory.value = [];
    appointmentActionHistorySource.value = "local";
    return;
  }

  try {
    const items = await context.client.listAppointmentActions(4);
    appointmentActionHistory.value = items;
    appointmentActionHistorySource.value = "api";
  } catch {
    appointmentActionHistory.value = [];
    appointmentActionHistorySource.value = "local";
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
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2)
    .map((part) => part[0]?.toUpperCase() ?? "")
    .join("");
}

function selectFilter(filterId: PatientAppointmentFilterId) {
  activeFilter.value = filterId;
  appointmentActionDraft.value = {
    label: appointmentSource.value === "api" ? "API appointment filter" : "Local appointment filter",
    title: patientAppointmentFilters.find((filter) => filter.id === filterId)?.label ?? filterId,
    detail: `${visibleAppointments.value.length} lich hen dang hien thi tu ${appointmentSourceLabel.value}.`,
    backendScope: appointmentSource.value === "api"
      ? "Filter dang chay tren read-model da tai; server-side cursor/pagination van la slice sau."
      : "Booking patient-history API can VITE_PATIENT_PORTAL_PATIENT_ID de chay real mode."
  };
  appointmentStatus.value = "";
}

function showPendingStatus(action: PatientAppointmentAction, service: string) {
  appointmentActionDraft.value = {
    label: "Patient appointment action",
    title: `${patientAppointmentActionLabels[action]} - ${service}`,
    detail: "Đã ghi nhận thao tác trong Patient Portal.",
    backendScope: "Đồng bộ qua Patient Portal API."
  };
  appointmentStatus.value = `${patientAppointmentActionLabels[action]} - ${service}`;
}

function selectAppointmentDetail(appointmentId: string) {
  const appointment = findPatientAppointmentById(appointmentRows.value, appointmentId);
  selectedAppointment.value = appointment;
  ratingDraft.value = null;
  appointmentActionDraft.value = appointment
    ? {
        label: appointmentSource.value === "api" ? "API appointment detail" : "Local appointment detail",
        title: appointment.service,
        detail: `${appointment.date} ${appointment.time} · ${appointment.doctorName}.`,
        backendScope: appointmentSource.value === "api"
          ? "Chi tiet lay tu Booking patient-history read-model; rating/rebook persistence van la slice sau."
          : "Booking-service patient detail API can patient id runtime de thay snapshot local."
      }
    : null;
  appointmentStatus.value = appointment
    ? `Dang xem chi tiet ${appointmentSourceLabel.value} cho ${appointment.service}.`
    : "Khong tim thay lich hen trong danh sach hien tai.";
}

function selectAppointmentRating(appointmentId: string) {
  const draft = createPatientAppointmentRatingDraft(appointmentRows.value, appointmentId);
  ratingDraft.value = draft;
  selectedAppointment.value = null;
  appointmentActionDraft.value = draft
    ? {
        label: "Local appointment rating",
        title: draft.service,
        detail: `${draft.doctorName} · default ${draft.score}/5.`,
        backendScope: "Booking-service rating persistence, moderation va audit trail van la slice sau."
      }
    : null;
  appointmentStatus.value = draft
    ? `Dang ghi danh gia cho ${draft.service}; rating API se duoc dung khi co runtime env.`
    : "Khong tim thay lich hen trong snapshot local.";
}

async function submitAppointmentRating(score: number) {
  if (!ratingDraft.value) {
    return;
  }

  ratingDraft.value = recordPatientAppointmentRating(ratingDraft.value, score);
  appointmentActionDraft.value = {
    label: appointmentSource.value === "api" ? "API rating submitted" : "Local rating submitted",
    title: ratingDraft.value.service,
    detail: `${ratingDraft.value.doctorName} · ${ratingDraft.value.score}/5.`,
    backendScope: appointmentSource.value === "api"
      ? "Rating intent duoc gui toi Booking appointment action API khi runtime env san sang."
      : "Booking appointment action API can patient id runtime de dong bo rating intent."
  };
  appointmentStatus.value =
    `Da ghi danh gia ${ratingDraft.value.score}/5 trong UI; dang thu dong bo Booking action API neu co env.`;
  await syncPatientAppointmentAction(ratingDraft.value.appointmentId, {
    actionType: "rating",
    ratingScore: ratingDraft.value.score,
    detail: `${ratingDraft.value.service} - ${ratingDraft.value.doctorName}`,
    auditReason: "Patient portal appointment rating"
  }, ratingDraft.value.service);
}

function recordMobilePending(message: string) {
  appointmentActionDraft.value = {
    label: "Local mobile refresh",
    title: "Patient appointments mobile",
    detail: message,
    backendScope: "Booking patient-history API, service worker va offline cache van la backend/provider slice sau."
  };
  appointmentStatus.value = message;
}

function recordAppointmentRebookIntent(appointment: PatientAppointmentRow) {
  appointmentActionDraft.value = {
    label: appointmentSource.value === "api" ? "API rebook request" : "Local rebook intent",
    title: appointment.service,
    detail: `${appointment.date} ${appointment.time} · ${appointment.doctorName}.`,
    backendScope: appointmentSource.value === "api"
      ? "Rebook request duoc gui toi Booking rebook-request API; tao lich moi va provider lock van la slice sau."
      : "Booking rebook-request API can patient id runtime de dong bo rebook intent."
  };
  appointmentStatus.value = `${appointment.service}: da ghi nhan rebook intent local va se dong bo rebook API neu co env.`;
  void syncPatientAppointmentAction(appointment.id, {
    actionType: "rebook",
    ratingScore: null,
    detail: `${appointment.service} - ${appointment.doctorName}`,
    auditReason: "Patient portal appointment rebook action"
  }, appointment.service);
  void syncPatientAppointmentRebookRequest(appointment);
}

async function syncPatientAppointmentAction(
  appointmentId: string,
  request: {
    actionType: "rating" | "rebook";
    ratingScore: number | null;
    detail: string;
    auditReason: string;
  },
  label: string
) {
  const context = getActivePatientPortalClient();
  if (appointmentSource.value !== "api" || !context) {
    return;
  }

  try {
    const action = await context.client.registerAppointmentAction(appointmentId, request);
    appointmentActionHistory.value = [action, ...appointmentActionHistory.value.filter((item) => item.id !== action.id)].slice(0, 4);
    appointmentActionHistorySource.value = "api";
    appointmentStatus.value = `${label}: đã đồng bộ thao tác qua Patient Portal API.`;
  } catch {
    appointmentStatus.value = `${label}: chưa đồng bộ được API, đã giữ thao tác cục bộ.`;
  }
}

async function syncPatientAppointmentRebookRequest(appointment: PatientAppointmentRow) {
  const context = getActivePatientPortalClient();
  if (appointmentSource.value !== "api" || !context) {
    return;
  }

  try {
    await context.client.rebookAppointment(appointment.id, buildPatientAppointmentRebookRequest(appointment));
    appointmentStatus.value = `${appointment.service}: đã gửi yêu cầu đặt lại lịch qua Patient Portal API.`;
  } catch {
    appointmentStatus.value = `${appointment.service}: chưa gửi được yêu cầu đặt lại lịch qua API.`;
  }
}

async function requestAppointmentReschedule(appointment: PatientAppointmentRow) {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentStatus.value = `${appointment.service}: cần đăng nhập Patient Portal để đổi lịch.`;
    return;
  }

  try {
    await context.client.rescheduleAppointment(appointment.id, {
      ...buildPatientAppointmentRebookRequest(appointment),
      auditReason: "Patient portal appointment reschedule request"
    });
    appointmentStatus.value = `${appointment.service}: đã gửi yêu cầu đổi lịch qua Patient Portal API.`;
  } catch {
    appointmentStatus.value = `${appointment.service}: chưa gửi được yêu cầu đổi lịch qua API.`;
  }
}

async function requestAppointmentCancel(appointment: PatientAppointmentRow) {
  const context = getActivePatientPortalClient();
  if (!context) {
    appointmentStatus.value = `${appointment.service}: cần đăng nhập Patient Portal để hủy lịch.`;
    return;
  }

  try {
    await context.client.cancelAppointment(appointment.id, {
      detail: `Bệnh nhân yêu cầu hủy lịch ${appointment.service} (${appointment.date} ${appointment.time})`,
      auditReason: "Patient requested appointment cancellation from portal"
    });
    appointmentRows.value = appointmentRows.value.map((row) =>
      row.id === appointment.id
        ? { ...row, status: "Đã yêu cầu hủy", statusGroup: "cancelled" }
        : row
    );
    appointmentStatus.value = `${appointment.service}: đã gửi yêu cầu hủy lịch qua Patient Portal API.`;
  } catch {
    appointmentStatus.value = `${appointment.service}: chưa gửi được yêu cầu hủy lịch qua API.`;
  }
}

function buildPatientAppointmentRebookRequest(appointment: PatientAppointmentRow): RegisterPatientAppointmentRebookRequest {
  const [preferredStartTime, preferredEndTime] = appointment.time
    .split("-")
    .map((part) => normalizeAppointmentTime(part.trim()));

  return {
    requestedDate: normalizeAppointmentDate(appointment.date),
    preferredStartTime,
    preferredEndTime,
    preferredDoctorName: appointment.doctorName,
    preferredServiceName: appointment.service,
    note: `${appointment.date} ${appointment.time} - ${appointment.doctorName}`,
    auditReason: "Patient portal appointment rebook request"
  };
}

function normalizeAppointmentDate(value: string) {
  const parts = value.split("/");
  if (parts.length === 3) {
    const [day, month, year] = parts;
    return year && month && day ? `${year}-${month.padStart(2, "0")}-${day.padStart(2, "0")}` : null;
  }

  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? value : null;
}

function normalizeAppointmentTime(value: string) {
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
    return;
  }

  showPendingStatus(action, appointment.service);
}

function logoutFromPatientPortal() {
  const session = readPatientSession();
  logoutPatientSession();
  void router.push(buildPatientLogoutRedirect(session?.tenantId));
}
</script>

<template>
  <main class="patient-appointments-page">
    <header class="patient-topbar">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <nav class="patient-nav" aria-label="Patient portal">
        <RouterLink :to="patientDashboardRoutePath">Tong quan</RouterLink>
        <RouterLink to="/patient/appointments" aria-current="page">Lich hen</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath">Ket qua XN</RouterLink>
        <RouterLink :to="patientDashboardPrescriptionTarget">Don thuoc</RouterLink>
        <RouterLink :to="patientMessagesRoutePath">Tin nhan</RouterLink>
      </nav>

      <div class="patient-session-actions">
        <RouterLink :to="bookingRoutePath" class="booking-link">Dat lich</RouterLink>
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">Dang xuat</button>
      </div>
    </header>

    <PatientMobileShell active-tab="appointments" @pending="recordMobilePending" />

    <section class="appointments-shell" aria-labelledby="patient-appointments-title">
      <div class="appointments-heading">
        <div>
          <p>Patient Portal</p>
          <h1 id="patient-appointments-title">Lich hen cua ban</h1>
          <span>Theo doi lich sap toi va lich su kham gan day trong mot noi.</span>
        </div>
        <div class="appointment-count" aria-label="Tong lich hen">
          <strong>{{ visibleAppointments.length }}</strong>
          <span>lich hen</span>
        </div>
      </div>

      <div class="filter-bar" aria-label="Loc lich hen">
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

      <section v-if="visibleAppointments.length" class="appointment-list" aria-label="Danh sach lich hen">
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
              @click="recordAppointmentRebookIntent(appointment)"
            >
              {{ patientAppointmentActionLabels[action] }}
            </RouterLink>
            <button
              v-for="action in appointment.actions.filter((item) => item !== 'rebook')"
              :key="`${appointment.id}-${action}`"
              type="button"
              @click="handleAppointmentAction(action, appointment)"
            >
              {{ patientAppointmentActionLabels[action] }}
            </button>
            <button
              v-if="appointment.statusGroup === 'upcoming'"
              type="button"
              @click="requestAppointmentReschedule(appointment)"
            >
              Đổi lịch
            </button>
            <button
              v-if="appointment.statusGroup === 'upcoming'"
              type="button"
              @click="requestAppointmentCancel(appointment)"
            >
              Hủy lịch
            </button>
          </div>
        </article>
      </section>

      <aside v-if="selectedAppointment" class="appointment-detail-panel" aria-label="Chi tiet lich hen">
        <div>
          <p>Chi tiet {{ appointmentSourceLabel }}</p>
          <h2>{{ selectedAppointment.service }}</h2>
          <span>{{ selectedAppointment.doctorName }}</span>
        </div>
        <dl>
          <div>
            <dt>Ngay gio</dt>
            <dd>{{ selectedAppointment.date }} - {{ selectedAppointment.time }}</dd>
          </div>
          <div>
            <dt>Trang thai</dt>
            <dd>{{ selectedAppointment.status }}</dd>
          </div>
          <div>
            <dt>Pham vi</dt>
            <dd>
              {{
                appointmentSource === "api"
                  ? "Booking patient-history read-model; rating va rebook persistence la slice sau."
                  : "Snapshot patient portal; can patient id runtime de dung API."
              }}
            </dd>
          </div>
        </dl>
      </aside>

      <aside v-else-if="ratingDraft" class="appointment-detail-panel rating-panel" aria-label="Danh gia lich hen local">
        <div>
          <p>Danh gia local</p>
          <h2>{{ ratingDraft.service }}</h2>
          <span>{{ ratingDraft.doctorName }}</span>
        </div>
        <div class="rating-controls" role="group" aria-label="Chon diem danh gia">
          <button
            v-for="score in [1, 2, 3, 4, 5]"
            :key="score"
            type="button"
            :class="{ active: ratingDraft.score === score }"
            :aria-pressed="ratingDraft.score === score"
            @click="submitAppointmentRating(score)"
          >
            {{ score }}
          </button>
          <p>
            {{
              ratingDraft.submitted
                ? `Da ghi local ${ratingDraft.score}/5; backend persistence la slice sau.`
                : "Chon diem de ghi danh gia trong UI hien tai."
            }}
          </p>
        </div>
      </aside>

      <section v-else class="empty-state" aria-live="polite">
        <strong>Chua co lich hen nao</strong>
        <span>Bo loc nay hien chua co lich hen phu hop.</span>
        <RouterLink :to="bookingRoutePath">Dat lich moi</RouterLink>
      </section>

      <p v-if="appointmentStatus" class="appointments-status" role="status" aria-live="polite">
        {{ appointmentStatus }}
      </p>

      <section v-if="appointmentActionDraft" class="appointment-action-draft-card" aria-labelledby="appointment-action-draft-title">
        <p>{{ appointmentActionDraft.label }}</p>
        <h2 id="appointment-action-draft-title">{{ appointmentActionDraft.title }}</h2>
        <span>{{ appointmentActionDraft.detail }}</span>
        <small>{{ appointmentActionDraft.backendScope }}</small>
      </section>

      <section v-if="appointmentActionHistory.length > 0" class="appointment-action-history-card" aria-labelledby="appointment-action-history-title">
        <div>
          <p>{{ appointmentActionHistorySource === "api" ? "API action history" : "Local action history" }}</p>
          <h2 id="appointment-action-history-title">Tac vu gan day</h2>
        </div>
        <ul>
          <li v-for="action in appointmentActionHistory" :key="action.id">
            <strong>{{ action.actionType }}</strong>
            <span>{{ action.detail }} · {{ action.createdAtUtc }}</span>
          </li>
        </ul>
      </section>
    </section>
  </main>
</template>

<style scoped>
.patient-appointments-page {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.patient-topbar,
.appointments-shell,
.appointments-heading,
.filter-bar,
.appointment-list,
.appointment-card,
.appointment-date,
.appointment-main,
.appointment-actions,
.rating-controls,
.empty-state {
  display: grid;
}

.patient-topbar {
  position: sticky;
  top: 0;
  z-index: 10;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-5);
  border-bottom: 1px solid var(--color-border-subtle);
  background: color-mix(in srgb, var(--color-surface-elevated) 94%, transparent);
  padding: var(--space-4) clamp(20px, 5vw, 56px);
}

.brand-mark,
.patient-nav a,
.booking-link,
.appointment-actions a,
.empty-state a {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: var(--space-3);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
}

.brand-mark span {
  width: 36px;
  height: 36px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
}

.patient-nav {
  display: flex;
  min-width: 0;
  justify-content: center;
  gap: var(--space-2);
  overflow-x: auto;
}

.patient-nav a,
.patient-nav button,
.booking-link,
.session-logout,
.filter-bar button,
.appointment-actions a,
.appointment-actions button,
.empty-state a {
  box-sizing: border-box;
  min-height: 40px;
  border-radius: var(--radius-pill);
  font: inherit;
  font-weight: 850;
  white-space: nowrap;
}

.patient-nav a,
.patient-nav button {
  border: 0;
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  padding: 0 var(--space-3);
}

.patient-nav a {
  display: inline-flex;
  align-items: center;
}

.patient-nav a[aria-current="page"] {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.booking-link,
.empty-state a {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  padding: 0 var(--space-4);
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.session-logout {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  cursor: pointer;
  padding: 0 var(--space-3);
}

.appointments-shell {
  width: min(1120px, calc(100% - 40px));
  margin: 0 auto;
  gap: var(--space-5);
  padding: clamp(28px, 5vw, 56px) 0;
}

.appointments-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: var(--space-5);
}

.appointments-heading p,
.appointments-heading h1,
.appointments-heading span,
.appointment-count strong,
.appointment-count span,
.appointment-date strong,
.appointment-date span,
.appointment-main h2,
.appointment-main span,
.appointments-status,
.empty-state strong,
.empty-state span {
  margin: 0;
}

.appointments-heading p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.appointments-heading h1 {
  margin: var(--space-2) 0;
  font-size: clamp(32px, 5vw, 48px);
  line-height: 1.05;
}

.appointments-heading span,
.appointment-date span,
.appointment-main span,
.appointments-status,
.empty-state span {
  color: var(--color-text-secondary);
}

.appointment-count,
.filter-bar,
.appointment-card,
.empty-state,
.appointments-status {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
}

.appointment-count {
  display: grid;
  min-width: 132px;
  justify-items: center;
  gap: var(--space-1);
  border-radius: var(--radius-card);
  padding: var(--space-4);
}

.appointment-count strong {
  color: var(--color-brand-primary);
  font-size: 32px;
  line-height: 36px;
}

.filter-bar {
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-2);
  border-radius: var(--radius-card);
  padding: var(--space-2);
}

.filter-bar button,
.appointment-actions a,
.appointment-actions button,
.rating-controls button {
  border: 1px solid transparent;
  cursor: pointer;
  padding: 0 var(--space-3);
}

.filter-bar button,
.rating-controls button {
  background: transparent;
  color: var(--color-text-secondary);
}

.filter-bar button.active,
.rating-controls button.active {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.appointment-list {
  gap: var(--space-4);
}

.appointment-card {
  grid-template-columns: 120px 52px minmax(0, 1fr) auto minmax(220px, auto);
  align-items: center;
  gap: var(--space-4);
  border-radius: var(--radius-card);
  box-shadow: var(--shadow-elevation-2);
  padding: clamp(16px, 3vw, 22px);
}

.appointment-detail-panel {
  display: grid;
  grid-template-columns: minmax(0, 0.75fr) minmax(0, 1.25fr);
  gap: var(--space-5);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
  padding: clamp(18px, 3vw, 24px);
}

.appointment-detail-panel p,
.appointment-detail-panel h2,
.appointment-detail-panel span,
.appointment-detail-panel dl,
.appointment-detail-panel dd {
  margin: 0;
}

.appointment-detail-panel p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.appointment-detail-panel h2 {
  margin: var(--space-2) 0;
  font-size: 24px;
  line-height: 30px;
}

.appointment-detail-panel span,
.appointment-detail-panel dt {
  color: var(--color-text-secondary);
}

.appointment-detail-panel dl {
  display: grid;
  gap: var(--space-3);
}

.appointment-detail-panel dl div {
  display: grid;
  gap: var(--space-1);
}

.appointment-detail-panel dt {
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.appointment-detail-panel dd {
  font-weight: 800;
}

.rating-panel {
  align-items: start;
}

.rating-controls {
  grid-template-columns: repeat(5, 44px);
  gap: var(--space-2);
  align-content: start;
}

.rating-controls button {
  min-height: 44px;
  border-radius: var(--radius-pill);
  font: inherit;
  font-weight: 950;
}

.rating-controls p {
  grid-column: 1 / -1;
  margin: var(--space-2) 0 0;
  color: var(--color-text-secondary);
}

.appointment-date {
  gap: var(--space-1);
}

.appointment-date strong {
  font-size: 18px;
}

.doctor-avatar {
  display: grid;
  width: 52px;
  height: 52px;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-muted));
  color: var(--color-brand-primary);
  font-weight: 950;
}

.appointment-main {
  gap: var(--space-1);
}

.appointment-main h2 {
  font-size: 20px;
  line-height: 28px;
}

.appointment-card mark {
  border-radius: var(--radius-pill);
  padding: var(--space-2) var(--space-3);
  font-weight: 900;
}

.status-upcoming {
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.status-done {
  background: color-mix(in srgb, var(--color-brand-accent) 16%, var(--color-surface-elevated));
  color: var(--color-text-primary);
}

.status-cancelled {
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
}

.appointment-actions {
  grid-template-columns: repeat(3, auto);
  justify-content: end;
  gap: var(--space-2);
}

.appointment-actions a,
.appointment-actions button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
}

.appointment-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.appointment-action-history-card {
  display: grid;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-4);
  background: var(--color-surface-elevated);
}

.appointment-action-draft-card p,
.appointment-action-draft-card h2,
.appointment-action-draft-card span,
.appointment-action-draft-card small,
.appointment-action-history-card p,
.appointment-action-history-card h2,
.appointment-action-history-card ul {
  margin: 0;
}

.appointment-action-draft-card p,
.appointment-action-history-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.appointment-action-draft-card h2,
.appointment-action-history-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.appointment-action-draft-card span,
.appointment-action-draft-card small,
.appointment-action-history-card span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.appointment-action-history-card ul {
  display: grid;
  gap: var(--space-2);
  padding: 0;
  list-style: none;
}

.appointment-action-history-card li {
  display: grid;
  gap: 2px;
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-2);
}

.appointment-action-history-card li:first-child {
  border-top: 0;
  padding-top: 0;
}

.appointment-action-history-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
}

.empty-state {
  justify-items: center;
  gap: var(--space-3);
  border-radius: var(--radius-card);
  padding: clamp(28px, 6vw, 56px);
  text-align: center;
}

.empty-state strong {
  font-size: 24px;
}

.appointments-status {
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
}

.patient-nav a:hover,
.patient-nav button:hover,
.session-logout:hover,
.filter-bar button:hover,
.appointment-actions a:hover,
.appointment-actions button:hover,
.rating-controls button:hover {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.brand-mark:focus-visible,
.patient-nav a:focus-visible,
.patient-nav button:focus-visible,
.booking-link:focus-visible,
.session-logout:focus-visible,
.filter-bar button:focus-visible,
.appointment-actions a:focus-visible,
.appointment-actions button:focus-visible,
.rating-controls button:focus-visible,
.empty-state a:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 980px) {
  .patient-topbar,
  .appointments-heading,
  .appointment-card,
  .appointment-detail-panel,
  .rating-controls {
    grid-template-columns: 1fr;
  }

  .patient-topbar {
    justify-items: start;
  }

  .patient-nav {
    width: 100%;
    justify-content: flex-start;
  }

  .appointment-count {
    justify-items: start;
  }

  .appointment-actions {
    justify-content: start;
  }

  .patient-session-actions {
    width: 100%;
    justify-content: flex-start;
  }
}

@media (max-width: 620px) {
  .appointments-shell {
    width: min(100% - 28px, 1120px);
  }

  .patient-topbar {
    padding: var(--space-3) 14px;
  }

  .filter-bar,
  .appointment-actions {
    grid-template-columns: 1fr;
  }

  .filter-bar button,
  .appointment-actions a,
  .appointment-actions button,
  .rating-controls button,
  .booking-link,
  .session-logout,
  .empty-state a {
    width: 100%;
  }

  .patient-session-actions {
    flex-direction: column;
    align-items: stretch;
  }
}
</style>
