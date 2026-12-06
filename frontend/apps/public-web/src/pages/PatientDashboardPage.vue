<script setup lang="ts">
import type {
  Patient,
  PatientAppointmentHistory,
  PatientLabResult,
  PatientMessageThread
} from "@clinic-saas/shared-types";
import {
  ArrowLeft,
  ArrowRight,
  Calendar,
  CalendarClock,
  FlaskConical,
  HeartPulse,
  LogOut,
  MessageSquareHeart,
  Pill,
  UserRound
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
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
import {
  authLoginRoutePath,
  bookingRoutePath,
  homeRoutePath,
  patientDashboardRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const dashboardStatus = ref("");
const livePatient = ref<Patient | null>(null);
const liveAppointments = ref<PatientAppointmentHistory[]>([]);
const liveLabResults = ref<PatientLabResult[]>([]);
const liveMessages = ref<PatientMessageThread[]>([]);
const router = useRouter();

const activeSession = computed(() => readPatientSession());
const displayName = computed(
  () => livePatient.value?.fullName || activeSession.value?.fullName || patientDashboardProfile.name
);
const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const upcomingAppointment = computed(() => {
  const nextAppt =
    liveAppointments.value.find((item) => item.statusGroup === "upcoming") ?? liveAppointments.value[0];
  if (nextAppt) {
    return {
      date: nextAppt.appointmentDate,
      time: nextAppt.startTime.slice(0, 5),
      service: nextAppt.serviceName,
      doctor: nextAppt.doctorName,
      location: "Phòng khám Đa khoa An Tâm"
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
      status:
        lab.status === "normal"
          ? "Bình thường"
          : lab.status === "abnormal"
            ? "Cần lưu ý"
            : "Đang chờ kết quả",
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
      time: firstThread.lastMessageAtUtc
        ? new Date(firstThread.lastMessageAtUtc).toLocaleDateString("vi-VN")
        : "Mới cập nhật",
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
  allergyWarning:
    livePatient.value?.medicalBackground?.allergies?.drug || patientDashboardProfile.allergyWarning,
  target: patientDashboardProfile.target
}));

onMounted(() => {
  void loadDashboardData();
});

async function loadDashboardData() {
  const context = getActivePatientPortalClient();
  if (!context) {
    return;
  }

  try {
    const dashboard = await context.client.getDashboard();
    livePatient.value = dashboard.patient ?? null;
    liveAppointments.value = Array.isArray(dashboard.appointments?.items) ? dashboard.appointments.items : [];
    liveLabResults.value = Array.isArray(dashboard.labResults?.items) ? dashboard.labResults.items : [];
    liveMessages.value = Array.isArray(dashboard.messages?.items) ? dashboard.messages.items : [];
  } catch {
    // Giữ dữ liệu hiển thị an toàn khi không thể đồng bộ
  }
}

function handleMobileRefresh(message: string) {
  dashboardStatus.value = message;
  void loadDashboardData();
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
  <main class="patient-dashboard-page">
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
        <RouterLink :to="patientDashboardRoutePath" aria-current="page">Tổng quan</RouterLink>
        <RouterLink v-for="item in patientDashboardNavItems" :key="item.id" :to="item.target">
          {{ item.label }}
        </RouterLink>
      </nav>

      <div class="patient-session-actions">
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">
          <LogOut :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Đăng xuất</span>
        </button>
        <RouterLink class="patient-avatar" :to="profileSummary.target" title="Hồ sơ cá nhân">
          {{ displayInitials }}
        </RouterLink>
      </div>
    </header>

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Về Website Phòng khám"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Sổ khám bệnh điện tử' }
      ]"
    />

    <PatientMobileShell active-tab="home" @pending="handleMobileRefresh" />

    <section class="dashboard-shell" aria-labelledby="patient-dashboard-title">
      <div class="dashboard-hero">
        <div>
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-dashboard-title">Xin chào, {{ displayName }}</h1>
          <span>Theo dõi lịch hẹn, kết quả xét nghiệm, đơn thuốc và trao đổi trực tiếp với bác sĩ tại một nơi duy nhất.</span>
        </div>
        <RouterLink :to="bookingRoutePath" class="hero-book-btn">
          <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
          <span>Đặt lịch khám mới</span>
        </RouterLink>
      </div>

      <section class="upcoming-panel" aria-labelledby="upcoming-title">
        <div class="upcoming-info">
          <span class="upcoming-badge">
            <CalendarClock :size="15" :stroke-width="2" aria-hidden="true" />
            Lịch hẹn sắp tới
          </span>
          <h2 id="upcoming-title">{{ upcomingAppointment.service }}</h2>
          <p>{{ upcomingAppointment.doctor }} · {{ upcomingAppointment.location }}</p>
        </div>
        <div class="appointment-time">
          <strong>{{ upcomingAppointment.time }}</strong>
          <span>{{ upcomingAppointment.date }}</span>
        </div>
      </section>

      <section class="quick-actions" aria-label="Tiện ích nhanh">
        <RouterLink
          v-for="action in patientDashboardQuickActions"
          :key="action.id"
          class="quick-action"
          :to="action.target"
        >
          <strong>{{ action.label }}</strong>
          <span>{{ action.helper }}</span>
        </RouterLink>
      </section>

      <section class="dashboard-grid">
        <article class="panel panel-wide" aria-labelledby="history-title">
          <div class="panel-heading">
            <div>
              <p>Hồ sơ khám bệnh</p>
              <h2 id="history-title">Lịch sử khám gần đây</h2>
            </div>
            <RouterLink :to="patientDashboardHistoryTarget" class="panel-link">
              <span>Xem tất cả</span>
              <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>

          <div class="history-list">
            <div v-for="row in historyRows" :key="`${row.date}-${row.service}`" class="history-row">
              <span class="row-date">{{ row.date }}</span>
              <strong>{{ row.service }}</strong>
              <span>{{ row.doctor }}</span>
              <span>{{ row.result }}</span>
              <mark>{{ row.status }}</mark>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="labs-title">
          <div class="panel-heading">
            <div class="heading-icon-row">
              <FlaskConical :size="18" :stroke-width="2" aria-hidden="true" />
              <div>
                <p>Cận lâm sàng</p>
                <h2 id="labs-title">Kết quả xét nghiệm</h2>
              </div>
            </div>
          </div>

          <div class="lab-list">
            <div v-for="lab in labResultRows" :key="lab.name" class="lab-row">
              <div>
                <strong>{{ lab.name }}</strong>
                <span>{{ lab.date }} · {{ lab.doctor }}</span>
              </div>
              <RouterLink :to="lab.target" class="status-link">
                {{ lab.status }}
              </RouterLink>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="prescription-title">
          <div class="panel-heading">
            <div class="heading-icon-row">
              <Pill :size="18" :stroke-width="2" aria-hidden="true" />
              <div>
                <p>Đơn hiện tại</p>
                <h2 id="prescription-title">Đơn thuốc đang dùng</h2>
              </div>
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
            <div class="heading-icon-row">
              <MessageSquareHeart :size="18" :stroke-width="2" aria-hidden="true" />
              <div>
                <p>Trao đổi sau khám</p>
                <h2 id="message-title">Tin nhắn bác sĩ</h2>
              </div>
            </div>
            <RouterLink :to="latestMessageSummary.target" class="panel-link">Mở hội thoại</RouterLink>
          </div>
          <div class="stacked-copy">
            <strong>{{ latestMessageSummary.doctor }}</strong>
            <span>{{ latestMessageSummary.preview }}</span>
            <small>{{ latestMessageSummary.time }}</small>
          </div>
        </article>

        <article id="profile-panel" class="panel" aria-labelledby="profile-title">
          <div class="panel-heading">
            <div class="heading-icon-row">
              <UserRound :size="18" :stroke-width="2" aria-hidden="true" />
              <div>
                <p>Thông tin cá nhân</p>
                <h2 id="profile-title">{{ profileSummary.name }}</h2>
              </div>
            </div>
          </div>
          <dl class="profile-list">
            <div>
              <dt>Số điện thoại</dt>
              <dd>{{ profileSummary.maskedPhone }}</dd>
            </div>
            <div>
              <dt>Bảo hiểm y tế</dt>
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
    </section>
  </main>
</template>

<style scoped>
.patient-dashboard-page {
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
  backdrop-filter: blur(10px);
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

.website-back-pill:hover {
  border-color: #0D9488;
  color: #0F766E;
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

.patient-avatar {
  display: inline-grid;
  place-items: center;
  width: 40px;
  height: 40px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 14px;
  font-weight: 800;
  text-decoration: none;
}

.dashboard-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 32px 0 64px;
  display: grid;
  gap: 24px;
}

.dashboard-hero {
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

.dashboard-hero h1 {
  margin: 0 0 6px;
  font-size: clamp(26px, 3.6vw, 36px);
  font-weight: 800;
}

.dashboard-hero span {
  color: #475569;
  font-size: 15px;
}

.hero-book-btn {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.upcoming-panel {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 24px 28px;
  border-radius: 20px;
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 100%);
  color: #FFFFFF;
}

.upcoming-badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 4px 10px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.18);
  font-size: 12px;
  font-weight: 700;
  margin-bottom: 6px;
}

.upcoming-info h2 {
  margin: 0 0 4px;
  font-size: 22px;
}

.upcoming-info p {
  margin: 0;
  color: #CCFBF1;
  font-size: 14.5px;
}

.appointment-time {
  text-align: right;
}

.appointment-time strong {
  display: block;
  font-size: 32px;
  font-variant-numeric: tabular-nums;
}

.appointment-time span {
  color: #CCFBF1;
  font-size: 14px;
}

.quick-actions {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.quick-action {
  display: grid;
  gap: 6px;
  padding: 20px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  color: #0F172A;
  text-decoration: none;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.quick-action:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

.quick-action strong {
  font-size: 15.5px;
  color: #0F766E;
}

.quick-action span {
  font-size: 13px;
  color: #475569;
  line-height: 1.5;
}

.dashboard-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 20px;
}

.panel {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 24px;
  display: grid;
  gap: 16px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.panel-wide {
  grid-column: 1 / -1;
}

.panel-heading {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.heading-icon-row {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  color: #0D9488;
}

.panel-heading p {
  margin: 0;
  color: #64748B;
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.panel-heading h2 {
  margin: 2px 0 0;
  font-size: 18px;
  color: #0F172A;
}

.panel-link,
.status-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 6px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.history-list,
.lab-list,
.stacked-copy,
.profile-list {
  display: grid;
  gap: 12px;
  margin: 0;
}

.history-row {
  display: grid;
  grid-template-columns: 110px minmax(150px, 1.2fr) minmax(140px, 1fr) minmax(120px, 1fr) auto;
  align-items: center;
  gap: 12px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
  font-size: 14px;
}

.history-row mark {
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  padding: 4px 10px;
  font-size: 12px;
  font-weight: 700;
}

.lab-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
}

.lab-row strong,
.stacked-copy strong {
  display: block;
  font-size: 15px;
}

.lab-row span,
.stacked-copy span,
.stacked-copy small {
  color: #475569;
  font-size: 13.5px;
}

.profile-list div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
  font-size: 14px;
}

.profile-list dt {
  color: #64748B;
}

.profile-list dd {
  margin: 0;
  font-weight: 700;
}

.dashboard-status {
  margin: 0;
  padding: 12px 16px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 14px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .quick-actions,
  .dashboard-grid {
    grid-template-columns: 1fr;
  }

  .history-row {
    grid-template-columns: 1fr;
  }
}
</style>
