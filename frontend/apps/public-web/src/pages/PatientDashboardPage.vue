<script setup lang="ts">
import type {
  Patient,
  PatientAppointmentHistory,
  PatientLabResult,
  PatientMessageThread,
  PatientPortalActionAudit,
  RegisterPatientPortalActionRequest
} from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import {
  patientDashboardHistoryRows,
  patientDashboardHistoryTarget,
  patientDashboardLabResults,
  patientDashboardNavItems,
  patientDashboardProfile,
  patientDashboardQuickActions,
  patientDashboardSections,
  patientDashboardUpcomingAppointment
} from "../components/patientDashboardModel";
import { buildPatientLogoutRedirect } from "../router";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

type PatientDashboardActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const dashboardStatus = ref("");
const dashboardSource = ref<"api" | "local">("local");
const dashboardActionDraft = ref<PatientDashboardActionDraft | null>(null);
const recentPortalActions = ref<PatientPortalActionAudit[]>([]);
const recentPortalActionSource = ref<"api" | "local">("local");
const livePatient = ref<Patient | null>(null);
const liveAppointments = ref<PatientAppointmentHistory[]>([]);
const liveLabResults = ref<PatientLabResult[]>([]);
const liveMessages = ref<PatientMessageThread[]>([]);
const router = useRouter();

const activeSession = computed(() => readPatientSession());
const displayName = computed(() => livePatient.value?.fullName || activeSession.value?.fullName || patientDashboardProfile.name);
const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const upcomingAppointment = computed(() => {
  const nextAppt = liveAppointments.value.find((item) => item.statusGroup === "upcoming") ?? liveAppointments.value[0];
  if (nextAppt) {
    return {
      date: nextAppt.appointmentDate,
      time: nextAppt.startTime.slice(0, 5),
      service: nextAppt.serviceName,
      doctor: nextAppt.doctorName,
      location: "Phòng khám"
    };
  }
  return patientDashboardUpcomingAppointment;
});

const historyRows = computed(() => {
  if (liveAppointments.value.length > 0) {
    return liveAppointments.value.slice(0, 4).map((item) => ({
      date: item.appointmentDate,
      service: item.serviceName,
      doctor: item.doctorName,
      result: item.notes || "Hồ sơ khám",
      status: item.status
    }));
  }
  return patientDashboardHistoryRows;
});

const labResultRows = computed(() => {
  if (liveLabResults.value.length > 0) {
    return liveLabResults.value.slice(0, 3).map((lab) => ({
      name: lab.name,
      date: lab.resultDate,
      doctor: lab.orderingDoctor,
      status: lab.status === "normal" ? "Bình thường" : lab.status === "abnormal" ? "Cần lưu ý" : "Chờ kết quả",
      target: "/patient/lab-results"
    }));
  }
  return patientDashboardLabResults;
});

const latestMessageSummary = computed(() => {
  const firstThread = liveMessages.value[0];
  if (firstThread) {
    return {
      doctor: firstThread.doctorName,
      preview: firstThread.lastMessage,
      time: firstThread.lastMessageAtUtc ? new Date(firstThread.lastMessageAtUtc).toLocaleDateString("vi-VN") : "Mới",
      target: "/patient/messages"
    };
  }
  return patientDashboardSections.message;
});

const profileSummary = computed(() => ({
  name: displayName.value,
  maskedPhone: livePatient.value?.phone || patientDashboardProfile.maskedPhone,
  insurance: livePatient.value?.insurance?.provider
    ? `${livePatient.value.insurance.provider} (${livePatient.value.insurance.policyCode || "Đã liên kết"})`
    : patientDashboardProfile.insurance,
  allergyWarning: livePatient.value?.medicalBackground?.allergies?.drug
    || patientDashboardProfile.allergyWarning,
  target: patientDashboardProfile.target
}));

onMounted(() => {
  void loadDashboardData();
  void loadRecentPortalActions();
});

async function loadDashboardData() {
  const context = getActivePatientPortalClient();
  if (!context) {
    dashboardSource.value = "local";
    return;
  }

  try {
    const dashboard = await context.client.getDashboard();
    livePatient.value = dashboard.patient ?? null;
    liveAppointments.value = Array.isArray(dashboard.appointments?.items) ? dashboard.appointments.items : [];
    liveLabResults.value = Array.isArray(dashboard.labResults?.items) ? dashboard.labResults.items : [];
    liveMessages.value = Array.isArray(dashboard.messages?.items) ? dashboard.messages.items : [];
    dashboardSource.value = "api";
  } catch {
    dashboardSource.value = "local";
  }
}

function recordMobilePending(message: string) {
  dashboardActionDraft.value = {
    label: "Mobile refresh",
    title: "Cổng bệnh nhân",
    detail: message,
    backendScope: "Đồng bộ dữ liệu từ Patient Portal API."
  };
  dashboardStatus.value = message;
  void loadDashboardData();
  void syncDashboardActionAudit({
    actionType: "mobile-refresh",
    surface: "patient-dashboard",
    targetId: "patient-mobile-shell",
    targetLabel: "Patient portal mobile",
    detail: message,
    auditReason: "Patient portal dashboard mobile action audit"
  }, "Làm mới Cổng bệnh nhân");
}

function recordDashboardNavigation(label: string, target: string) {
  dashboardStatus.value = `Đang chuyển tới ${label}.`;
  void syncDashboardActionAudit({
    actionType: "navigation",
    surface: "patient-dashboard",
    targetId: target,
    targetLabel: label,
    detail: `Patient dashboard navigation to ${target}.`,
    auditReason: "Patient portal dashboard navigation audit"
  }, label);
}

function recordDashboardBookingIntent(source: string) {
  dashboardStatus.value = `${source}: chuyển tới màn hình đặt lịch.`;
  void syncDashboardActionAudit({
    actionType: "booking-intent",
    surface: "patient-dashboard",
    targetId: "/booking",
    targetLabel: source,
    detail: `${upcomingAppointment.value.service} - ${upcomingAppointment.value.doctor}.`,
    auditReason: "Patient portal dashboard booking intent audit"
  }, source);
}

async function syncDashboardActionAudit(request: RegisterPatientPortalActionRequest, label: string) {
  const context = getActivePatientPortalClient();
  if (!context) {
    return;
  }

  try {
    const action = await context.client.registerPortalAction(request);
    recentPortalActions.value = [action, ...recentPortalActions.value.filter((item) => item.id !== action.id)].slice(0, 4);
    recentPortalActionSource.value = "api";
    dashboardStatus.value = `${label}: đã đồng bộ hoạt động qua Patient Portal API.`;
  } catch {
    // Keep non-blocking
  }
}

async function loadRecentPortalActions() {
  const context = getActivePatientPortalClient();
  if (!context) {
    recentPortalActions.value = [];
    recentPortalActionSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listPortalActions(4);
    recentPortalActions.value = response.items;
    recentPortalActionSource.value = "api";
  } catch {
    recentPortalActions.value = [];
    recentPortalActionSource.value = "local";
  }
}

function logoutFromPatientPortal() {
  const session = readPatientSession();
  logoutPatientSession();
  void router.push(buildPatientLogoutRedirect(session?.tenantId));
}
</script>

<template>
  <main class="patient-dashboard-page">
    <header class="patient-topbar">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <nav class="patient-nav" aria-label="Patient portal">
        <RouterLink
          v-for="item in patientDashboardNavItems"
          :key="item.id"
          :to="item.target"
          @click="recordDashboardNavigation(item.label, item.target)"
        >
          {{ item.label }}
        </RouterLink>
      </nav>

      <div class="patient-session-actions">
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">Đăng xuất</button>
        <RouterLink
          class="patient-avatar"
          :to="profileSummary.target"
          @click="recordDashboardNavigation('Hồ sơ cá nhân', profileSummary.target)"
        >
          {{ displayInitials }}
        </RouterLink>
      </div>
    </header>

    <PatientMobileShell active-tab="home" @pending="recordMobilePending" />

    <section class="dashboard-shell" aria-labelledby="patient-dashboard-title">
      <div class="dashboard-hero">
        <div>
          <p>Patient Portal · {{ dashboardSource === "api" ? "Đã kết nối" : "Offline preview" }}</p>
          <h1 id="patient-dashboard-title">Xin chào, {{ displayName }}</h1>
          <span>Quản lý lịch hẹn, kết quả xét nghiệm và trao đổi với bác sĩ trong một nơi.</span>
        </div>
        <RouterLink to="/booking" @click="recordDashboardBookingIntent('Dashboard hero booking')">Đặt lịch</RouterLink>
      </div>

      <section class="upcoming-panel" aria-labelledby="upcoming-title">
        <div>
          <p>Lịch hẹn sắp tới</p>
          <h2 id="upcoming-title">{{ upcomingAppointment.service }}</h2>
          <span>{{ upcomingAppointment.doctor }} · {{ upcomingAppointment.location }}</span>
        </div>
        <div class="appointment-time">
          <strong>{{ upcomingAppointment.time }}</strong>
          <span>{{ upcomingAppointment.date }}</span>
        </div>
      </section>

      <section class="quick-actions" aria-label="Tác vụ nhanh">
        <RouterLink
          v-for="action in patientDashboardQuickActions"
          :key="action.id"
          class="quick-action"
          :to="action.target"
          @click="action.id === 'booking'
            ? recordDashboardBookingIntent(action.label)
            : recordDashboardNavigation(action.label, action.target)"
        >
          <strong>{{ action.label }}</strong>
          <span>{{ action.helper }}</span>
        </RouterLink>
      </section>

      <section class="dashboard-grid">
        <article class="panel panel-wide" aria-labelledby="history-title">
          <div class="panel-heading">
            <div>
              <p>Hồ sơ khám</p>
              <h2 id="history-title">Lịch sử khám</h2>
            </div>
            <RouterLink
              :to="patientDashboardHistoryTarget"
              @click="recordDashboardNavigation('Lịch sử khám', patientDashboardHistoryTarget)"
            >
              Xem tất cả
            </RouterLink>
          </div>

          <div class="history-list">
            <div v-for="row in historyRows" :key="`${row.date}-${row.service}`" class="history-row">
              <span>{{ row.date }}</span>
              <strong>{{ row.service }}</strong>
              <span>{{ row.doctor }}</span>
              <span>{{ row.result }}</span>
              <mark>{{ row.status }}</mark>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="labs-title">
          <div class="panel-heading">
            <div>
              <p>Kết quả mới</p>
              <h2 id="labs-title">Kết quả XN</h2>
            </div>
          </div>

          <div class="lab-list">
            <div v-for="lab in labResultRows" :key="lab.name" class="lab-row">
              <div>
                <strong>{{ lab.name }}</strong>
                <span>{{ lab.date }} · {{ lab.doctor }}</span>
              </div>
              <RouterLink :to="lab.target" @click="recordDashboardNavigation(lab.name, lab.target)">
                {{ lab.status }}
              </RouterLink>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="prescription-title">
          <div class="panel-heading">
            <div>
              <p>Đơn hiện tại</p>
              <h2 id="prescription-title">Đơn thuốc</h2>
            </div>
          </div>
          <div class="stacked-copy">
            <strong>{{ patientDashboardSections.prescription.medication }}</strong>
            <span>{{ patientDashboardSections.prescription.dosage }}</span>
            <small>{{ patientDashboardSections.prescription.refillDate }}</small>
          </div>
        </article>

        <article class="panel" aria-labelledby="message-title">
          <div class="panel-heading">
            <div>
              <p>Tin nhắn mới</p>
              <h2 id="message-title">Tin nhắn</h2>
            </div>
            <RouterLink
              :to="latestMessageSummary.target"
              @click="recordDashboardNavigation('Tin nhắn mới', latestMessageSummary.target)"
            >
              Mở
            </RouterLink>
          </div>
          <div class="stacked-copy">
            <strong>{{ latestMessageSummary.doctor }}</strong>
            <span>{{ latestMessageSummary.preview }}</span>
            <small>{{ latestMessageSummary.time }}</small>
          </div>
        </article>

        <article id="profile-panel" class="panel" aria-labelledby="profile-title">
          <div class="panel-heading">
            <div>
              <p>Hồ sơ cá nhân</p>
              <h2 id="profile-title">{{ profileSummary.name }}</h2>
            </div>
          </div>
          <dl class="profile-list">
            <div>
              <dt>Số điện thoại</dt>
              <dd>{{ profileSummary.maskedPhone }}</dd>
            </div>
            <div>
              <dt>Bảo hiểm</dt>
              <dd>{{ profileSummary.insurance }}</dd>
            </div>
            <div>
              <dt>Cảnh báo dị ứng</dt>
              <dd>{{ profileSummary.allergyWarning }}</dd>
            </div>
          </dl>
        </article>
      </section>

      <p v-if="dashboardStatus" class="dashboard-status" role="status" aria-live="polite">{{ dashboardStatus }}</p>

      <section v-if="dashboardActionDraft" class="dashboard-action-draft-card" aria-labelledby="dashboard-action-draft-title">
        <p>{{ dashboardActionDraft.label }}</p>
        <h2 id="dashboard-action-draft-title">{{ dashboardActionDraft.title }}</h2>
        <span>{{ dashboardActionDraft.detail }}</span>
        <small>{{ dashboardActionDraft.backendScope }}</small>
      </section>

      <section v-if="recentPortalActions.length > 0" class="portal-action-history-card" aria-labelledby="portal-action-history-title">
        <div>
          <p>{{ recentPortalActionSource === "api" ? "API audit history" : "Local audit history" }}</p>
          <h2 id="portal-action-history-title">Hoat dong gan day</h2>
        </div>
        <ul>
          <li v-for="action in recentPortalActions" :key="action.id">
            <strong>{{ action.targetLabel }}</strong>
            <span>{{ action.actionType }} · {{ action.surface }} · {{ action.createdAtUtc }}</span>
          </li>
        </ul>
      </section>
    </section>
  </main>
</template>

<style scoped>
.patient-dashboard-page {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.patient-topbar,
.dashboard-shell,
.dashboard-hero,
.upcoming-panel,
.quick-actions,
.dashboard-grid,
.panel,
.panel-heading,
.history-list,
.lab-list,
.stacked-copy,
.profile-list {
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
.dashboard-hero a,
.quick-action,
.panel-heading a,
.lab-row a {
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
.session-logout,
.patient-avatar,
.panel-heading a,
.panel-heading button,
.lab-row a,
.lab-row button,
.quick-action {
  font: inherit;
  cursor: pointer;
}

.patient-nav a,
.patient-nav button {
  display: inline-flex;
  min-height: 40px;
  align-items: center;
  justify-content: center;
  border: 0;
  border-radius: var(--radius-pill);
  background: transparent;
  color: var(--color-text-secondary);
  padding: 0 var(--space-3);
  font-weight: 850;
  text-decoration: none;
  white-space: nowrap;
}

.patient-avatar {
  display: inline-flex;
  width: 44px;
  height: 44px;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-weight: 950;
  text-decoration: none;
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.session-logout {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  padding: 0 var(--space-3);
  font-weight: 850;
  white-space: nowrap;
}

.dashboard-shell {
  width: min(1180px, calc(100% - 40px));
  margin: 0 auto;
  gap: var(--space-6);
  padding: clamp(28px, 5vw, 56px) 0;
}

.dashboard-hero {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: var(--space-5);
}

.dashboard-hero p,
.dashboard-hero h1,
.dashboard-hero span,
.upcoming-panel p,
.upcoming-panel h2,
.upcoming-panel span,
.panel-heading p,
.panel-heading h2,
.stacked-copy strong,
.stacked-copy span,
.stacked-copy small,
.dashboard-status,
.profile-list,
.profile-list dd {
  margin: 0;
}

.dashboard-hero p,
.upcoming-panel p,
.panel-heading p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.dashboard-hero h1 {
  margin: var(--space-2) 0;
  font-size: clamp(32px, 5vw, 48px);
  line-height: 1.05;
}

.dashboard-hero span,
.upcoming-panel span,
.stacked-copy span,
.stacked-copy small,
.profile-list dt,
.profile-list dd,
.history-row span,
.lab-row span,
.dashboard-status {
  color: var(--color-text-secondary);
}

.dashboard-hero a {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 48px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  padding: 0 var(--space-5);
  font-weight: 900;
}

.upcoming-panel,
.panel,
.quick-action {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
}

.upcoming-panel {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-5);
  padding: clamp(20px, 4vw, 32px);
}

.upcoming-panel h2,
.panel-heading h2 {
  font-size: 22px;
  line-height: 30px;
}

.appointment-time {
  display: grid;
  justify-items: end;
  gap: var(--space-1);
}

.appointment-time strong {
  color: var(--color-brand-primary);
  font-size: 32px;
  line-height: 36px;
}

.quick-actions {
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-4);
}

.quick-action {
  min-height: 112px;
  gap: var(--space-2);
  color: var(--color-text-primary);
  padding: var(--space-5);
}

.quick-action strong {
  font-size: 18px;
}

.quick-action span {
  color: var(--color-text-secondary);
  line-height: 22px;
}

.dashboard-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-5);
}

.panel {
  gap: var(--space-4);
  padding: clamp(18px, 3vw, 24px);
}

.panel-wide {
  grid-column: 1 / -1;
}

.panel-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: var(--space-4);
}

.panel-heading a,
.panel-heading button,
.lab-row a,
.lab-row button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  padding: 0 var(--space-3);
  font-weight: 850;
}

.history-list,
.lab-list,
.stacked-copy,
.profile-list {
  gap: var(--space-3);
}

.history-row {
  display: grid;
  grid-template-columns: 120px minmax(160px, 1fr) minmax(140px, 1fr) minmax(120px, 1fr) auto;
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.history-row strong,
.lab-row strong,
.stacked-copy strong {
  color: var(--color-text-primary);
}

.history-row mark {
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  padding: var(--space-1) var(--space-3);
  font-weight: 900;
}

.lab-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.lab-row div {
  display: grid;
  gap: var(--space-1);
}

.profile-list div {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.dashboard-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
}

.dashboard-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.portal-action-history-card {
  display: grid;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-4);
  background: var(--color-surface-elevated);
}

.dashboard-action-draft-card p,
.dashboard-action-draft-card h2,
.dashboard-action-draft-card span,
.dashboard-action-draft-card small,
.portal-action-history-card p,
.portal-action-history-card h2,
.portal-action-history-card ul {
  margin: 0;
}

.dashboard-action-draft-card p,
.portal-action-history-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.dashboard-action-draft-card h2,
.portal-action-history-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.dashboard-action-draft-card span,
.dashboard-action-draft-card small,
.portal-action-history-card span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.portal-action-history-card ul {
  display: grid;
  gap: var(--space-2);
  padding: 0;
  list-style: none;
}

.portal-action-history-card li {
  display: grid;
  gap: 2px;
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-2);
}

.portal-action-history-card li:first-child {
  border-top: 0;
  padding-top: 0;
}

.portal-action-history-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
}

.patient-nav a:hover,
.patient-nav button:hover,
.quick-action:hover,
.session-logout:hover,
.patient-avatar:hover,
.panel-heading a:hover,
.panel-heading button:hover,
.lab-row a:hover,
.lab-row button:hover {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.brand-mark:focus-visible,
.dashboard-hero a:focus-visible,
.quick-action:focus-visible,
.patient-nav a:focus-visible,
.patient-nav button:focus-visible,
.session-logout:focus-visible,
.patient-avatar:focus-visible,
.panel-heading a:focus-visible,
.panel-heading button:focus-visible,
.lab-row a:focus-visible,
.lab-row button:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 900px) {
  .patient-topbar,
  .dashboard-hero,
  .upcoming-panel,
  .dashboard-grid {
    grid-template-columns: 1fr;
  }

  .patient-topbar {
    justify-items: start;
  }

  .patient-nav {
    width: 100%;
    justify-content: flex-start;
  }

  .patient-session-actions {
    width: 100%;
    justify-content: space-between;
  }

  .appointment-time {
    justify-items: start;
  }

  .quick-actions {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .history-row {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 560px) {
  .dashboard-shell {
    width: min(100% - 28px, 1180px);
  }

  .patient-topbar {
    padding: var(--space-3) 14px;
  }

  .quick-actions {
    grid-template-columns: 1fr;
  }

  .panel-heading,
  .lab-row,
  .profile-list div {
    align-items: start;
    grid-template-columns: 1fr;
  }

  .lab-row,
  .profile-list div {
    flex-direction: column;
  }
}
</style>
