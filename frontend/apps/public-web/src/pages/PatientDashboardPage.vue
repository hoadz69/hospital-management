<script setup lang="ts">
import type {
  Patient,
  PatientAppointmentHistory,
  PatientLabResult,
  PatientMessageThread
} from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  ArrowRight,
  Calendar,
  CalendarClock,
  CalendarPlus,
  FlaskConical,
  HeartPulse,
  MessageSquareHeart,
  Pill,
  RefreshCw,
  ShieldCheck,
  Stethoscope,
  UserRound
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PatientPortalTopbar from "../components/PatientPortalTopbar.vue";
import { createPatientMobileRefreshDraft } from "../components/patientMobileNavModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  authLoginRoutePath,
  bookingRoutePath,
  doctorsRoutePath,
  patientAppointmentsRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type PortalState = "loading" | "ready" | "error";

const portalState = ref<PortalState>("loading");
const isRefreshing = ref(false);
const loadError = ref("");
const dashboardStatus = ref("");

const livePatient = ref<Patient | null>(null);
const liveAppointments = ref<PatientAppointmentHistory[]>([]);
const liveLabResults = ref<PatientLabResult[]>([]);
const liveMessages = ref<PatientMessageThread[]>([]);
const clinicBrandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");
const router = useRouter();

const activeSession = computed(() => readPatientSession());

const displayName = computed(
  () => livePatient.value?.fullName?.trim() || activeSession.value?.fullName?.trim() || "Khách hàng"
);

const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const upcomingAppointment = computed(() => {
  const nextAppt = liveAppointments.value.find((item) => item.statusGroup === "upcoming");
  if (!nextAppt) {
    return null;
  }
  return {
    id: nextAppt.id,
    date: formatViDate(nextAppt.appointmentDate),
    time: nextAppt.startTime.slice(0, 5),
    service: nextAppt.serviceName,
    doctor: nextAppt.doctorName,
    status: nextAppt.status
  };
});

const quickActions = computed(() => [
  {
    id: "booking",
    label: "Đặt lịch khám mới",
    countText: "Nhanh trong 60 giây",
    helper: "Chọn chuyên khoa, bác sĩ và khung giờ trống",
    target: bookingRoutePath,
    icon: CalendarPlus,
    accent: "teal"
  },
  {
    id: "appointments",
    label: "Lịch hẹn của tôi",
    countText: `${liveAppointments.value.length} lịch hẹn`,
    helper: "Theo dõi, đổi giờ hoặc xem chi tiết buổi khám",
    target: patientAppointmentsRoutePath,
    icon: Calendar,
    accent: "sky"
  },
  {
    id: "labs",
    label: "Kết quả xét nghiệm",
    countText: `${liveLabResults.value.length} kết quả`,
    helper: "Tra cứu chỉ số cận lâm sàng và nhận xét bác sĩ",
    target: patientLabResultsRoutePath,
    icon: FlaskConical,
    accent: "emerald"
  },
  {
    id: "messages",
    label: "Tin nhắn bác sĩ",
    countText: `${liveMessages.value.length} hội thoại`,
    helper: "Gửi câu hỏi tư vấn trước và sau khi thăm khám",
    target: patientMessagesRoutePath,
    icon: MessageSquareHeart,
    accent: "violet"
  }
]);

const historyRows = computed(() =>
  liveAppointments.value.slice(0, 4).map((item) => ({
    id: item.id,
    date: formatViDate(item.appointmentDate),
    time: item.startTime.slice(0, 5),
    service: item.serviceName,
    doctor: item.doctorName,
    result: item.notes?.trim() || "Hồ sơ khám bệnh",
    status: item.status,
    statusGroup: item.statusGroup
  }))
);

const labResultRows = computed(() =>
  liveLabResults.value.slice(0, 3).map((lab) => ({
    id: lab.id,
    name: lab.name,
    date: formatViDate(lab.resultDate),
    doctor: lab.orderingDoctor,
    status: lab.status,
    statusLabel:
      lab.status === "normal"
        ? "Bình thường"
        : lab.status === "abnormal"
          ? "Cần lưu ý"
          : "Đang chờ kết quả",
    target: patientLabResultsRoutePath
  }))
);

const latestMessageSummary = computed(() => {
  const firstThread = liveMessages.value[0];
  if (!firstThread) {
    return null;
  }
  return {
    id: firstThread.id,
    doctor: firstThread.doctorName,
    specialty: firstThread.specialty,
    preview: firstThread.lastMessage,
    time: firstThread.lastMessageAtUtc ? formatViTimestamp(firstThread.lastMessageAtUtc) : "Mới cập nhật",
    unreadCount: firstThread.unreadCount,
    target: patientMessagesRoutePath
  };
});

const profileSummary = computed(() => {
  const patient = livePatient.value;
  const session = activeSession.value;
  const allergyParts = [
    patient?.medicalBackground?.allergies?.drug,
    patient?.medicalBackground?.allergies?.food,
    patient?.medicalBackground?.allergies?.environmental
  ]
    .map((item) => item?.trim())
    .filter(Boolean);

  return {
    name: displayName.value,
    email: patient?.email?.trim() || session?.email?.trim() || "Chưa cập nhật",
    phone: patient?.phone?.trim() || "Chưa cập nhật",
    insurance: patient?.insurance?.provider?.trim()
      ? `${patient.insurance.provider.trim()}${patient.insurance.policyCode ? ` (${patient.insurance.policyCode})` : ""}`
      : "Chưa liên kết thẻ BHYT",
    allergyWarning:
      allergyParts.length > 0
        ? allergyParts.join(" · ")
        : "Chưa ghi nhận — Vui lòng báo bác sĩ khi khám"
  };
});

function formatViDate(value: string): string {
  if (!value) {
    return "";
  }
  const isoMatch = value.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (isoMatch) {
    return `${isoMatch[3]}/${isoMatch[2]}/${isoMatch[1]}`;
  }
  return value;
}

function formatViTimestamp(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  }).format(date);
}

onMounted(() => {
  void loadDashboardData(false);
  void publicWebsiteClient
    .getWebsiteSnapshot()
    .then((snapshot) => {
      clinicBrandName.value = resolveClinicBrandInfo(snapshot.data.settings).brandName;
    })
    .catch(() => {
      // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
    });
});

async function loadDashboardData(isManualRefresh = false) {
  const context = getActivePatientPortalClient();
  if (!context) {
    portalState.value = "ready";
    livePatient.value = null;
    liveAppointments.value = [];
    liveLabResults.value = [];
    liveMessages.value = [];
    return;
  }

  if (isManualRefresh) {
    isRefreshing.value = true;
  } else {
    portalState.value = "loading";
  }
  loadError.value = "";

  try {
    const dashboard = await context.client.getDashboard();
    livePatient.value = dashboard.patient ?? null;
    liveAppointments.value = Array.isArray(dashboard.appointments?.items) ? dashboard.appointments.items : [];
    liveLabResults.value = Array.isArray(dashboard.labResults?.items) ? dashboard.labResults.items : [];
    liveMessages.value = Array.isArray(dashboard.messages?.items) ? dashboard.messages.items : [];
    portalState.value = "ready";
    if (isManualRefresh) {
      dashboardStatus.value = createPatientMobileRefreshDraft().message;
    }
  } catch {
    loadError.value =
      "Hệ thống tạm thời chưa đồng bộ được hồ sơ của bạn. Vui lòng kiểm tra kết nối mạng và thử tải lại.";
    portalState.value = "error";
  } finally {
    isRefreshing.value = false;
  }
}

function refreshDashboard() {
  void loadDashboardData(true);
}

function handleMobileRefresh(message: string) {
  dashboardStatus.value = message;
  void loadDashboardData(true);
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
    <PatientPortalTopbar
      active-section="dashboard"
      mobile-title="Sổ khám bệnh"
      :display-name="displayName"
      :display-initials="displayInitials"
      :is-refreshing="isRefreshing"
      @refresh="refreshDashboard"
      @logout="logoutFromPatientPortal"
    />

    <section class="dashboard-shell" aria-labelledby="patient-dashboard-title">
      <!-- Hero Greeting -->
      <div class="dashboard-hero">
        <div class="hero-copy">
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-dashboard-title">Xin chào, {{ displayName }}</h1>
          <p class="hero-subtitle">
            Theo dõi lịch hẹn, kết quả xét nghiệm, đơn thuốc và trao đổi trực tiếp với bác sĩ tại một nơi an toàn.
          </p>
        </div>

        <RouterLink :to="bookingRoutePath" class="hero-book-btn">
          <CalendarPlus :size="17" :stroke-width="2" aria-hidden="true" />
          <span>Đặt lịch khám mới</span>
        </RouterLink>
      </div>

      <!-- Loading State -->
      <div v-if="portalState === 'loading'" class="skeleton-stack" aria-busy="true" aria-label="Đang tải Sổ khám bệnh">
        <div class="skeleton-card skeleton-hero"></div>
        <div class="skeleton-quick-grid">
          <div v-for="idx in 4" :key="idx" class="skeleton-card skeleton-quick"></div>
        </div>
        <div class="skeleton-panel-grid">
          <div class="skeleton-card skeleton-panel-wide"></div>
          <div class="skeleton-card skeleton-panel"></div>
          <div class="skeleton-card skeleton-panel"></div>
        </div>
      </div>

      <!-- Error State -->
      <StatePanel
        v-else-if="portalState === 'error'"
        tone="warning"
        title="Chưa thể đồng bộ Sổ khám bệnh"
        :description="loadError"
      >
        <template #action>
          <button type="button" class="retry-btn" @click="loadDashboardData(false)">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </template>
      </StatePanel>

      <!-- Ready State (100% dữ liệu thật) -->
      <template v-else>
        <!-- Lịch hẹn sắp tới (khi có dữ liệu thật) -->
        <section v-if="upcomingAppointment" class="upcoming-panel" aria-labelledby="upcoming-title">
          <div class="upcoming-info">
            <span class="upcoming-badge">
              <CalendarClock :size="15" :stroke-width="2" aria-hidden="true" />
              <span>Lịch hẹn sắp tới · {{ upcomingAppointment.status }}</span>
            </span>
            <h2 id="upcoming-title">{{ upcomingAppointment.service }}</h2>
            <p>{{ upcomingAppointment.doctor }} · {{ clinicBrandName }}</p>
          </div>
          <div class="upcoming-right">
            <div class="appointment-time">
              <strong>{{ upcomingAppointment.time }}</strong>
              <span>{{ upcomingAppointment.date }}</span>
            </div>
            <RouterLink :to="patientAppointmentsRoutePath" class="upcoming-detail-btn">
              <span>Chi tiết lịch hẹn</span>
              <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>
        </section>

        <!-- Welcome Onboarding Card (khi bệnh nhân mới có 0 lịch hẹn sắp tới) -->
        <section v-else class="welcome-onboarding-card" aria-labelledby="onboarding-title">
          <div class="onboarding-visual" aria-hidden="true">
            <span class="halo-outer">
              <span class="halo-inner">
                <HeartPulse :size="28" :stroke-width="1.9" />
              </span>
            </span>
          </div>

          <div class="onboarding-body">
            <span class="onboarding-pill">Sẵn sàng đồng hành cùng sức khỏe của bạn</span>
            <h2 id="onboarding-title">Bạn chưa có lịch hẹn khám nào sắp tới</h2>
            <p>
              Hồ sơ Sổ khám bệnh điện tử của bạn đã sẵn sàng. Đặt lịch khám trực tuyến chỉ trong 60 giây — chọn đúng bác sĩ chuyên khoa và khung giờ thuận tiện.
            </p>
            <div class="onboarding-actions">
              <RouterLink :to="bookingRoutePath" class="onboarding-primary-btn">
                <CalendarPlus :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Đặt lịch khám đầu tiên</span>
              </RouterLink>
              <RouterLink :to="doctorsRoutePath" class="onboarding-secondary-btn">
                <Stethoscope :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Xem danh sách bác sĩ</span>
              </RouterLink>
            </div>
          </div>
        </section>

        <!-- 4 Quick Actions: 4 cột Desktop / lưới 2x2 Mobile -->
        <section class="quick-actions" aria-label="Tiện ích nhanh">
          <RouterLink
            v-for="action in quickActions"
            :key="action.id"
            class="quick-action"
            :to="action.target"
          >
            <div class="quick-action-top">
              <span class="quick-icon" :class="`accent-${action.accent}`" aria-hidden="true">
                <component :is="action.icon" :size="19" :stroke-width="2" />
              </span>
              <span class="quick-count">{{ action.countText }}</span>
            </div>
            <strong>{{ action.label }}</strong>
            <span class="quick-helper">{{ action.helper }}</span>
          </RouterLink>
        </section>

        <!-- Nội dung chi tiết Sổ khám bệnh -->
        <section class="dashboard-grid">
          <!-- Lịch sử khám gần đây -->
          <article class="panel panel-wide" aria-labelledby="history-title">
            <div class="panel-heading">
              <div class="heading-icon-row">
                <span class="panel-icon-badge" aria-hidden="true">
                  <Calendar :size="17" :stroke-width="2" />
                </span>
                <div>
                  <p>Hồ sơ khám bệnh</p>
                  <h2 id="history-title">Lịch sử khám gần đây</h2>
                </div>
              </div>
              <RouterLink :to="patientAppointmentsRoutePath" class="panel-link">
                <span>Xem tất cả</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>

            <div v-if="historyRows.length > 0" class="history-list">
              <div v-for="row in historyRows" :key="row.id" class="history-row">
                <div class="row-datetime">
                  <span class="row-date">{{ row.date }}</span>
                  <small>{{ row.time }}</small>
                </div>
                <strong class="row-service">{{ row.service }}</strong>
                <span class="row-doctor">{{ row.doctor }}</span>
                <span class="row-note">{{ row.result }}</span>
                <mark :class="`status-${row.statusGroup}`">{{ row.status }}</mark>
              </div>
            </div>

            <div v-else class="panel-empty">
              <p class="panel-empty-title">Chưa có lịch sử khám bệnh</p>
              <p class="panel-empty-desc">
                Sau mỗi buổi khám tại phòng khám, thông tin dịch vụ, bác sĩ phụ trách và ghi chú chuyên môn sẽ được lưu tự động tại đây.
              </p>
              <RouterLink :to="bookingRoutePath" class="panel-empty-link">
                <span>Đặt lịch khám mới</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>
          </article>

          <!-- Kết quả xét nghiệm -->
          <article class="panel" aria-labelledby="labs-title">
            <div class="panel-heading">
              <div class="heading-icon-row">
                <span class="panel-icon-badge" aria-hidden="true">
                  <FlaskConical :size="17" :stroke-width="2" />
                </span>
                <div>
                  <p>Cận lâm sàng</p>
                  <h2 id="labs-title">Kết quả xét nghiệm</h2>
                </div>
              </div>
              <RouterLink :to="patientLabResultsRoutePath" class="panel-link">
                <span>Chi tiết</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>

            <div v-if="labResultRows.length > 0" class="lab-list">
              <div v-for="lab in labResultRows" :key="lab.id" class="lab-row">
                <div class="lab-row-copy">
                  <strong>{{ lab.name }}</strong>
                  <span>{{ lab.date }} · {{ lab.doctor }}</span>
                </div>
                <RouterLink :to="lab.target" class="status-pill" :class="`lab-${lab.status}`">
                  {{ lab.statusLabel }}
                </RouterLink>
              </div>
            </div>

            <div v-else class="panel-empty">
              <p class="panel-empty-title">Chưa có kết quả xét nghiệm</p>
              <p class="panel-empty-desc">
                Phiếu chỉ số cận lâm sàng và nhận xét của bác sĩ sẽ hiển thị tự động ngay khi phòng xét nghiệm hoàn tất duyệt.
              </p>
              <RouterLink :to="patientLabResultsRoutePath" class="panel-empty-link">
                <span>Xem quy trình nhận kết quả</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>
          </article>

          <!-- Đơn thuốc đang dùng -->
          <article class="panel" aria-labelledby="prescription-title">
            <div class="panel-heading">
              <div class="heading-icon-row">
                <span class="panel-icon-badge" aria-hidden="true">
                  <Pill :size="17" :stroke-width="2" />
                </span>
                <div>
                  <p>Đơn hiện tại</p>
                  <h2 id="prescription-title">Đơn thuốc đang dùng</h2>
                </div>
              </div>
            </div>

            <div class="panel-empty">
              <p class="panel-empty-title">Chưa có đơn thuốc nào đang áp dụng</p>
              <p class="panel-empty-desc">
                Đơn thuốc điện tử, hướng dẫn liều dùng theo bữa và lịch tái khám do bác sĩ kê sẽ được cập nhật tại đây sau buổi khám.
              </p>
            </div>
          </article>

          <!-- Tin nhắn bác sĩ -->
          <article class="panel" aria-labelledby="message-title">
            <div class="panel-heading">
              <div class="heading-icon-row">
                <span class="panel-icon-badge" aria-hidden="true">
                  <MessageSquareHeart :size="17" :stroke-width="2" />
                </span>
                <div>
                  <p>Trao đổi y khoa</p>
                  <h2 id="message-title">Tin nhắn bác sĩ</h2>
                </div>
              </div>
              <RouterLink :to="patientMessagesRoutePath" class="panel-link">
                <span>Mở hộp thư</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>

            <div v-if="latestMessageSummary" class="message-preview-card">
              <div class="message-preview-head">
                <strong>{{ latestMessageSummary.doctor }}</strong>
                <mark v-if="latestMessageSummary.unreadCount > 0">
                  {{ latestMessageSummary.unreadCount }} mới
                </mark>
              </div>
              <span class="message-preview-spec">{{ latestMessageSummary.specialty }}</span>
              <p class="message-preview-body">{{ latestMessageSummary.preview }}</p>
              <small>{{ latestMessageSummary.time }}</small>
            </div>

            <div v-else class="panel-empty">
              <p class="panel-empty-title">Chưa có hội thoại với bác sĩ</p>
              <p class="panel-empty-desc">
                Cần tư vấn chọn chuyên khoa, chuẩn bị trước khi xét nghiệm hoặc hỏi thêm sau khi khám? Gửi câu hỏi cho đội ngũ y khoa ngay.
              </p>
              <RouterLink :to="patientMessagesRoutePath" class="panel-empty-link">
                <span>Gửi câu hỏi tư vấn</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>
          </article>

          <!-- Thông tin cá nhân -->
          <article id="profile-panel" class="panel" aria-labelledby="profile-title">
            <div class="panel-heading">
              <div class="heading-icon-row">
                <span class="panel-icon-badge" aria-hidden="true">
                  <UserRound :size="17" :stroke-width="2" />
                </span>
                <div>
                  <p>Thông tin cá nhân</p>
                  <h2 id="profile-title">{{ profileSummary.name }}</h2>
                </div>
              </div>
              <span class="verified-chip">
                <ShieldCheck :size="13" :stroke-width="2.2" aria-hidden="true" />
                <span>Bảo mật</span>
              </span>
            </div>

            <dl class="profile-list">
              <div>
                <dt>Email tài khoản</dt>
                <dd>{{ profileSummary.email }}</dd>
              </div>
              <div>
                <dt>Số điện thoại</dt>
                <dd :class="{ 'is-muted': profileSummary.phone === 'Chưa cập nhật' }">
                  {{ profileSummary.phone }}
                </dd>
              </div>
              <div>
                <dt>Bảo hiểm y tế</dt>
                <dd :class="{ 'is-muted': profileSummary.insurance === 'Chưa liên kết thẻ BHYT' }">
                  {{ profileSummary.insurance }}
                </dd>
              </div>
              <div>
                <dt>Cảnh báo dị ứng</dt>
                <dd :class="{ 'is-muted': profileSummary.allergyWarning.startsWith('Chưa ghi nhận') }">
                  {{ profileSummary.allergyWarning }}
                </dd>
              </div>
            </dl>
          </article>
        </section>
      </template>

      <p v-if="dashboardStatus" class="dashboard-status" role="status" aria-live="polite">
        {{ dashboardStatus }}
      </p>
    </section>

    <PatientMobileShell active-tab="home" @pending="handleMobileRefresh" />
  </main>
</template>

<style scoped>
.patient-dashboard-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.dashboard-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 28px 0 64px;
  display: grid;
  gap: 24px;
}

/* Hero */
.dashboard-hero {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.hero-copy {
  max-width: 680px;
}

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.dashboard-hero h1 {
  margin: 0 0 6px;
  font-size: clamp(24px, 3.2vw, 34px);
  line-height: 1.25;
  font-weight: 800;
  color: #0F172A;
}

.hero-subtitle {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
}

.hero-book-btn {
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
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.26);
  transition: transform 150ms ease, box-shadow 150ms ease, filter 150ms ease;
}

.hero-book-btn,
.hero-book-btn span,
.hero-book-btn svg {
  color: #FFFFFF;
}

.hero-book-btn:hover {
  transform: translateY(-1px);
  filter: brightness(0.96);
  box-shadow: 0 10px 22px rgba(13, 148, 136, 0.32);
}

/* Skeleton */
.skeleton-stack {
  display: grid;
  gap: 20px;
}

.skeleton-card {
  border-radius: 18px;
  background: linear-gradient(90deg, #E2E8F0 25%, #F1F5F9 50%, #E2E8F0 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.skeleton-hero {
  height: 164px;
}

.skeleton-quick-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.skeleton-quick {
  height: 118px;
}

.skeleton-panel-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 20px;
}

.skeleton-panel-wide {
  grid-column: 1 / -1;
  height: 180px;
}

.skeleton-panel {
  height: 196px;
}

@keyframes shimmer {
  0% {
    background-position: 200% 0;
  }
  100% {
    background-position: -200% 0;
  }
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

/* Upcoming Appointment Banner */
.upcoming-panel {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
  padding: 24px 28px;
  border-radius: 20px;
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 100%);
  color: #FFFFFF;
  box-shadow: 0 12px 28px rgba(13, 148, 136, 0.2);
}

.upcoming-badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.18);
  color: #FFFFFF;
  font-size: 12px;
  font-weight: 700;
  margin-bottom: 8px;
}

.upcoming-info h2 {
  margin: 0 0 4px;
  font-size: 22px;
  line-height: 1.3;
  color: #FFFFFF;
}

.upcoming-info p {
  margin: 0;
  color: #CCFBF1;
  font-size: 14.5px;
}

.upcoming-right {
  display: flex;
  align-items: center;
  gap: 20px;
}

.appointment-time {
  text-align: right;
}

.appointment-time strong {
  display: block;
  font-size: 32px;
  line-height: 1.1;
  font-variant-numeric: tabular-nums;
  color: #FFFFFF;
}

.appointment-time span {
  color: #CCFBF1;
  font-size: 14px;
  font-variant-numeric: tabular-nums;
}

.upcoming-detail-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

/* Warm Welcome Onboarding Card */
.welcome-onboarding-card {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: 24px;
  padding: 26px 28px;
  border-radius: 20px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1.5px solid #99F6E4;
  box-shadow: 0 10px 26px rgba(13, 148, 136, 0.08);
}

.halo-outer {
  display: inline-grid;
  place-items: center;
  width: 78px;
  height: 78px;
  border-radius: 999px;
  background: rgba(204, 251, 241, 0.65);
  border: 1px solid #99F6E4;
}

.halo-inner {
  display: inline-grid;
  place-items: center;
  width: 56px;
  height: 56px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.25);
}

.onboarding-body {
  display: grid;
  gap: 8px;
}

.onboarding-pill {
  width: fit-content;
  padding: 4px 11px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.onboarding-body h2 {
  margin: 0;
  font-size: 21px;
  line-height: 1.35;
  font-weight: 800;
  color: #0F172A;
}

.onboarding-body p {
  margin: 0;
  max-width: 680px;
  color: #334155;
  font-size: 14.5px;
  line-height: 1.6;
}

.onboarding-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  margin-top: 6px;
}

.onboarding-primary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 44px;
  padding: 0 20px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.onboarding-primary-btn,
.onboarding-primary-btn span,
.onboarding-primary-btn svg {
  color: #FFFFFF;
}

.onboarding-secondary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 44px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  transition: background-color 150ms ease, color 150ms ease;
}

.onboarding-secondary-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

/* Quick Actions */
.quick-actions {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.quick-action {
  display: grid;
  align-content: start;
  gap: 8px;
  padding: 18px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  color: #0F172A;
  text-decoration: none;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
  transition: transform 150ms ease, border-color 150ms ease, box-shadow 150ms ease, background-color 150ms ease;
}

.quick-action:hover {
  transform: translateY(-2px);
  border-color: #5EEAD4;
  background: #F0FDFA;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.1);
}

.quick-action-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.quick-icon {
  display: inline-grid;
  place-items: center;
  width: 38px;
  height: 38px;
  border-radius: 11px;
  flex-shrink: 0;
}

.quick-icon.accent-teal { background: #CCFBF1; color: #0F766E; }
.quick-icon.accent-sky { background: #E0F2FE; color: #0369A1; }
.quick-icon.accent-emerald { background: #D1FAE5; color: #047857; }
.quick-icon.accent-violet { background: #EDE9FE; color: #6D28D9; }

.quick-count {
  font-size: 12px;
  font-weight: 700;
  color: #0F766E;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  border-radius: 999px;
  padding: 3px 9px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.quick-action strong {
  font-size: 15px;
  font-weight: 700;
  color: #0F172A;
}

.quick-helper {
  font-size: 12.5px;
  color: #64748B;
  line-height: 1.45;
}

/* Panels */
.dashboard-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 20px;
}

.panel {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px 24px;
  display: grid;
  align-content: start;
  gap: 16px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
  min-width: 0;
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
  align-items: center;
  gap: 11px;
}

.panel-icon-badge {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  flex-shrink: 0;
}

.panel-heading p {
  margin: 0;
  color: #64748B;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.panel-heading h2 {
  margin: 2px 0 0;
  font-size: 17.5px;
  font-weight: 700;
  color: #0F172A;
}

.panel-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 6px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  flex-shrink: 0;
}

.panel-link:hover {
  background: #CCFBF1;
}

.verified-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #ECFDF5;
  color: #047857;
  font-size: 12px;
  font-weight: 700;
}

/* Panel Empty State */
.panel-empty {
  padding: 18px 20px;
  border-radius: 14px;
  border: 1px dashed #CBD5E1;
  background: #F8FAFC;
  display: grid;
  gap: 6px;
}

.panel-empty-title {
  margin: 0;
  font-size: 14.5px;
  font-weight: 700;
  color: #1E293B;
}

.panel-empty-desc {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #64748B;
}

.panel-empty-link {
  margin-top: 6px;
  width: fit-content;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.panel-empty-link:hover {
  text-decoration: underline;
}

/* History Rows */
.history-list,
.lab-list,
.profile-list {
  display: grid;
  gap: 10px;
  margin: 0;
}

.history-row {
  display: grid;
  grid-template-columns: 112px minmax(150px, 1.2fr) minmax(140px, 1fr) minmax(120px, 1fr) auto;
  align-items: center;
  gap: 12px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
  font-size: 14px;
}

.row-datetime {
  display: grid;
  gap: 2px;
  font-variant-numeric: tabular-nums;
}

.row-date {
  font-weight: 700;
  color: #0F172A;
}

.row-datetime small {
  color: #64748B;
  font-size: 12px;
}

.row-service {
  color: #0F172A;
}

.row-doctor,
.row-note {
  color: #475569;
  font-size: 13.5px;
}

.history-row mark {
  border-radius: 999px;
  padding: 4px 10px;
  font-size: 12px;
  font-weight: 700;
  width: fit-content;
}

.status-upcoming { background: #CCFBF1; color: #0F766E; }
.status-done { background: #DCFCE7; color: #166534; }
.status-cancelled { background: #FEE2E2; color: #B91C1C; }

/* Labs */
.lab-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
}

.lab-row-copy strong {
  display: block;
  font-size: 14.5px;
  color: #0F172A;
}

.lab-row-copy span {
  font-size: 13px;
  color: #64748B;
}

.status-pill {
  padding: 5px 11px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.lab-normal { background: #DCFCE7; color: #166534; }
.lab-abnormal { background: #FEE2E2; color: #B91C1C; }
.lab-pending { background: #FEF3C7; color: #B45309; }

/* Message preview */
.message-preview-card {
  display: grid;
  gap: 6px;
  padding: 16px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.message-preview-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.message-preview-head strong {
  font-size: 15px;
  color: #0F172A;
}

.message-preview-head mark {
  padding: 2px 8px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11.5px;
  font-weight: 700;
}

.message-preview-spec {
  font-size: 12.5px;
  font-weight: 600;
  color: #0F766E;
}

.message-preview-body {
  margin: 2px 0 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #334155;
}

.message-preview-card small {
  color: #64748B;
  font-size: 12px;
}

/* Profile */
.profile-list div {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
  font-size: 13.5px;
}

.profile-list dt {
  color: #64748B;
  flex-shrink: 0;
}

.profile-list dd {
  margin: 0;
  font-weight: 600;
  color: #0F172A;
  text-align: right;
  overflow-wrap: anywhere;
}

.profile-list dd.is-muted {
  color: #64748B;
  font-weight: 500;
}

.dashboard-status {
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
  .quick-actions,
  .skeleton-quick-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .dashboard-grid,
  .skeleton-panel-grid {
    grid-template-columns: 1fr;
  }

  .history-row {
    grid-template-columns: 1fr;
    gap: 6px;
  }

  .welcome-onboarding-card {
    grid-template-columns: 1fr;
    gap: 16px;
  }
}

@media (max-width: 768px) {
  .dashboard-shell {
    width: calc(100% - 24px);
    padding: 18px 0 calc(88px + env(safe-area-inset-bottom, 0px));
    gap: 18px;
  }

  .hero-book-btn {
    width: 100%;
    min-height: 46px;
  }

  .quick-actions {
    gap: 10px;
  }

  .quick-action {
    padding: 14px;
    gap: 6px;
  }

  .quick-action-top {
    flex-direction: column;
    align-items: flex-start;
    gap: 8px;
  }

  .quick-helper {
    display: none;
  }

  .welcome-onboarding-card {
    padding: 20px 18px;
  }

  .onboarding-actions {
    display: grid;
    grid-template-columns: 1fr;
  }

  .panel {
    padding: 18px;
  }

  .profile-list div {
    flex-direction: column;
    gap: 3px;
  }

  .profile-list dd {
    text-align: left;
  }
}
</style>
