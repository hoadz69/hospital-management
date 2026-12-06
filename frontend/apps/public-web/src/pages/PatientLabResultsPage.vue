<script setup lang="ts">
import type { PatientLabResult } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  Bell,
  BellRing,
  CalendarPlus,
  CheckCircle2,
  ClipboardCheck,
  FileDown,
  FlaskConical,
  RefreshCw,
  TestTube2
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PatientPortalTopbar from "../components/PatientPortalTopbar.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  createPatientLabNotificationDraft,
  createPatientLabResultPdfDraft,
  markPatientLabResultRead,
  patientLabResultStatusLabels,
  patientLabResultsNotificationNote,
  type PatientLabResultRow
} from "../components/patientLabResultsModel";
import { createPatientMobileRefreshDraft } from "../components/patientMobileNavModel";
import {
  authLoginRoutePath,
  bookingRoutePath,
  patientDashboardRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const LAB_NOTIFY_STORAGE_KEY = "clinic-saas.public-web.lab-notifications-enabled";

const isLoading = ref(true);
const isRefreshing = ref(false);
const loadError = ref("");
const selectedLabId = ref<string>("");
const labStatus = ref("");
const labResults = ref<PatientLabResultRow[]>([]);
const labSource = ref<"api" | "none">("none");
const notificationsEnabled = ref(readStoredNotificationPref());
const router = useRouter();

const activeSession = computed(() => readPatientSession());
const displayName = computed(() => activeSession.value?.fullName?.trim() || "Khách hàng");
const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const selectedLab = computed(
  () => labResults.value.find((result) => result.id === selectedLabId.value) ?? labResults.value[0]
);

const labProcessSteps = [
  {
    step: "Bước 1",
    icon: TestTube2,
    title: "Lấy mẫu tại phòng khám",
    description:
      "Điều dưỡng tiếp nhận chỉ định từ bác sĩ, tiến hành lấy mẫu xét nghiệm và gắn mã định danh bảo mật vào hồ sơ của bạn."
  },
  {
    step: "Bước 2",
    icon: ClipboardCheck,
    title: "Đối chiếu & Bác sĩ duyệt (2–24 giờ)",
    description:
      "Phòng xét nghiệm phân tích chuẩn xác từng chỉ số, sau đó bác sĩ chuyên khoa kiểm duyệt và ghi nhận xét lâm sàng."
  },
  {
    step: "Bước 3",
    icon: BellRing,
    title: "Nhận thông báo & Tải phiếu PDF",
    description:
      "Ngay khi có kết quả, hệ thống báo tự động qua Sổ khám bệnh & SMS để bạn tra cứu chỉ số và tải phiếu PDF dễ dàng."
  }
] as const;

function readStoredNotificationPref(): boolean {
  if (typeof window === "undefined") {
    return false;
  }
  try {
    return window.localStorage.getItem(LAB_NOTIFY_STORAGE_KEY) === "true";
  } catch {
    return false;
  }
}

function saveStoredNotificationPref(enabled: boolean) {
  if (typeof window === "undefined") {
    return;
  }
  try {
    window.localStorage.setItem(LAB_NOTIFY_STORAGE_KEY, String(enabled));
  } catch {
    // Bỏ qua nếu trình duyệt chặn storage
  }
}

onMounted(() => {
  void loadPatientLabResults(false);
});

async function loadPatientLabResults(isManualRefresh = false) {
  const context = getActivePatientPortalClient();
  if (!context) {
    labResults.value = [];
    selectedLabId.value = "";
    labSource.value = "none";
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
    const response = await context.client.listLabResults(50);
    const items = Array.isArray(response.items) ? response.items : [];
    labResults.value = items.map(mapPatientLabResult);
    selectedLabId.value = labResults.value[0]?.id ?? "";
    labSource.value = "api";
    if (isManualRefresh) {
      labStatus.value = createPatientMobileRefreshDraft().message;
    }
  } catch {
    labResults.value = [];
    selectedLabId.value = "";
    labSource.value = "none";
    loadError.value =
      "Chưa thể đồng bộ kết quả xét nghiệm từ phòng khám. Vui lòng thử tải lại sau ít giây.";
  } finally {
    isLoading.value = false;
    isRefreshing.value = false;
  }
}

function mapPatientLabResult(item: PatientLabResult): PatientLabResultRow {
  return {
    id: item.id,
    name: item.name,
    date: formatLabResultDate(item.resultDate),
    orderingDoctor: item.orderingDoctor,
    status: item.status,
    unread: item.unread,
    values: item.values.map((value) => ({ ...value })),
    notes: item.notes
  };
}

function formatLabResultDate(value: string) {
  const [year, month, day] = value.split("-");
  return year && month && day ? `${day}/${month}/${year}` : value;
}

async function selectLab(resultId: string) {
  selectedLabId.value = resultId;
  labStatus.value = "";
  const context = getActivePatientPortalClient();
  if (labSource.value === "api" && context) {
    try {
      const detail = mapPatientLabResult(await context.client.getLabResult(resultId));
      labResults.value = labResults.value.map((item) => (item.id === detail.id ? detail : item));
    } catch {
      // Giữ dòng đã tải
    }
  }
}

async function markSelectedLabRead() {
  const currentLab = selectedLab.value;
  if (!currentLab) {
    return;
  }

  const context = getActivePatientPortalClient();
  if (labSource.value === "api" && context) {
    try {
      const updated = await context.client.markLabResultRead(
        currentLab.id,
        "Bệnh nhân đã xem kết quả xét nghiệm trên Sổ khám bệnh"
      );
      const updatedRow = mapPatientLabResult(updated);
      labResults.value = labResults.value.map((result) => (result.id === updatedRow.id ? updatedRow : result));
      labStatus.value = `Đã đánh dấu đã xem kết quả ${updatedRow.name}.`;
      return;
    } catch {
      // Cập nhật trạng thái trên giao diện
    }
  }

  labResults.value = markPatientLabResultRead(labResults.value, currentLab.id);
  labStatus.value = `Đã đánh dấu đã xem kết quả ${currentLab.name}.`;
}

function downloadLabSummary() {
  const draft = createPatientLabResultPdfDraft(selectedLab.value);
  if (!draft) {
    return;
  }
  labStatus.value = `Đã chuẩn bị phiếu kết quả ${draft.fileName} (${draft.values.length} chỉ số).`;
}

function toggleLabNotification() {
  const nextEnabled = !notificationsEnabled.value;
  notificationsEnabled.value = nextEnabled;
  saveStoredNotificationPref(nextEnabled);

  if (!nextEnabled) {
    labStatus.value = "Đã tạm tắt thông báo tự động khi có kết quả xét nghiệm mới.";
    return;
  }

  const draft = createPatientLabNotificationDraft(selectedLab.value, patientLabResultsNotificationNote);
  if (draft) {
    labStatus.value = `Đã bật thông báo qua ${draft.channels.join(" và ")} cho kết quả ${draft.resultName} và các xét nghiệm sắp tới.`;
  } else {
    labStatus.value =
      "Đã bật nhắc tự động qua SMS và Sổ khám bệnh. Bạn sẽ nhận được thông báo ngay khi phòng xét nghiệm trả kết quả.";
  }
}

function refreshLabResults() {
  void loadPatientLabResults(true);
}

function handleMobileRefresh(message: string) {
  labStatus.value = message;
  void loadPatientLabResults(true);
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
  <main class="patient-lab-page">
    <PatientPortalTopbar
      active-section="labs"
      mobile-title="Kết quả xét nghiệm"
      :display-name="displayName"
      :display-initials="displayInitials"
      :is-refreshing="isRefreshing"
      @refresh="refreshLabResults"
      @logout="logoutFromPatientPortal"
    />

    <div class="desktop-breadcrumb-wrap">
      <PublicPageBreadcrumb
        :back-to="patientDashboardRoutePath"
        back-label="Quay lại Tổng quan Sổ khám bệnh"
        :items="[
          { label: 'Sổ khám bệnh', to: patientDashboardRoutePath },
          { label: 'Kết quả xét nghiệm' }
        ]"
      />
    </div>

    <section class="lab-shell" aria-labelledby="patient-lab-title">
      <div class="lab-heading">
        <div class="heading-copy">
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-lab-title">Kết quả xét nghiệm</h1>
          <p class="heading-subtitle">{{ patientLabResultsNotificationNote }}.</p>
        </div>

        <button
          type="button"
          class="notify-toggle-btn"
          :class="{ 'is-enabled': notificationsEnabled }"
          :aria-pressed="notificationsEnabled"
          @click="toggleLabNotification"
        >
          <BellRing v-if="notificationsEnabled" :size="16" :stroke-width="2" aria-hidden="true" />
          <Bell v-else :size="16" :stroke-width="2" aria-hidden="true" />
          <span>{{ notificationsEnabled ? "Đang bật thông báo kết quả" : "Bật thông báo kết quả" }}</span>
        </button>
      </div>

      <!-- Loading Skeleton 2 cột -->
      <div v-if="isLoading" class="lab-skeleton-grid" aria-busy="true" aria-label="Đang tải kết quả xét nghiệm">
        <div class="skeleton-box skeleton-sidebar"></div>
        <div class="skeleton-box skeleton-detail"></div>
      </div>

      <!-- Error State -->
      <StatePanel
        v-else-if="loadError"
        tone="warning"
        title="Không thể tải kết quả xét nghiệm"
        :description="loadError"
      >
        <template #action>
          <button type="button" class="retry-btn" @click="loadPatientLabResults(false)">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </template>
      </StatePanel>

      <!-- Chỉ render lab-layout khi có dữ liệu xét nghiệm thật -->
      <section v-else-if="labResults.length > 0" class="lab-layout">
        <aside class="lab-list" aria-label="Danh sách kết quả xét nghiệm">
          <button
            v-for="result in labResults"
            :key="result.id"
            type="button"
            class="lab-list-row"
            :class="{ active: selectedLab?.id === result.id }"
            @click="selectLab(result.id)"
          >
            <span class="lab-row-title">
              <strong>{{ result.name }}</strong>
              <mark v-if="result.unread">MỚI</mark>
            </span>
            <span class="lab-meta">{{ result.date }} · {{ result.orderingDoctor }}</span>
            <em :class="`status-${result.status}`">{{ patientLabResultStatusLabels[result.status] }}</em>
          </button>
        </aside>

        <article v-if="selectedLab" class="lab-detail" aria-label="Chi tiết kết quả xét nghiệm">
          <div class="detail-heading">
            <div>
              <p class="eyebrow">CHI TIẾT CHỈ SỐ</p>
              <h2>{{ selectedLab.name }}</h2>
              <span>{{ selectedLab.date }} · {{ selectedLab.orderingDoctor }}</span>
            </div>
            <div class="detail-actions">
              <em :class="`status-${selectedLab.status}`">{{ patientLabResultStatusLabels[selectedLab.status] }}</em>
              <button
                type="button"
                class="outline-btn"
                :disabled="!selectedLab.unread"
                @click="markSelectedLabRead"
              >
                <CheckCircle2 :size="15" :stroke-width="2" aria-hidden="true" />
                <span>Đánh dấu đã xem</span>
              </button>
            </div>
          </div>

          <div class="result-values-wrap">
            <div class="result-values">
              <div class="result-value-head">
                <span>Chỉ số xét nghiệm</span>
                <span>Kết quả</span>
                <span>Ngưỡng tham chiếu</span>
              </div>
              <div v-for="value in selectedLab.values" :key="`${selectedLab.id}-${value.label}`" class="result-value-row">
                <strong>{{ value.label }}</strong>
                <span class="val-num">{{ value.value }}</span>
                <small>{{ value.reference }}</small>
              </div>
            </div>
          </div>

          <section class="doctor-notes" aria-label="Nhận xét của bác sĩ">
            <h3>Nhận xét của bác sĩ</h3>
            <p>{{ selectedLab.notes }}</p>
          </section>

          <button class="pdf-action" type="button" @click="downloadLabSummary">
            <FileDown :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Tải phiếu kết quả PDF</span>
          </button>
        </article>
      </section>

      <!-- Empty State ấm áp + Hướng dẫn 3 bước khi chưa có kết quả -->
      <div v-else class="lab-empty-stack" aria-live="polite">
        <section class="lab-empty-hero">
          <div class="halo-outer" aria-hidden="true">
            <span class="halo-inner">
              <FlaskConical :size="28" :stroke-width="1.9" />
            </span>
          </div>

          <h2>Chưa có kết quả xét nghiệm nào</h2>
          <p>
            Khi bạn thực hiện xét nghiệm máu, sinh hóa hoặc chẩn đoán hình ảnh tại phòng khám, toàn bộ chỉ số và nhận xét chuyên môn của bác sĩ sẽ được cập nhật an toàn tại đây.
          </p>

          <div class="empty-actions">
            <RouterLink :to="bookingRoutePath" class="empty-primary-btn">
              <CalendarPlus :size="17" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám & Xét nghiệm</span>
            </RouterLink>
            <button
              type="button"
              class="empty-secondary-btn"
              :class="{ 'is-enabled': notificationsEnabled }"
              @click="toggleLabNotification"
            >
              <BellRing v-if="notificationsEnabled" :size="16" :stroke-width="2" aria-hidden="true" />
              <Bell v-else :size="16" :stroke-width="2" aria-hidden="true" />
              <span>{{ notificationsEnabled ? "Đã bật nhắc khi có kết quả" : "Bật nhắc khi có kết quả" }}</span>
            </button>
          </div>
        </section>

        <section class="process-guide" aria-labelledby="lab-guide-title">
          <div class="guide-header">
            <p class="eyebrow">QUY TRÌNH TRẢ KẾT QUẢ ĐIỆN TỬ</p>
            <h2 id="lab-guide-title">Kết quả xét nghiệm được cập nhật như thế nào?</h2>
          </div>

          <div class="process-steps-grid">
            <article v-for="item in labProcessSteps" :key="item.step" class="process-step-card">
              <div class="step-top">
                <span class="step-icon" aria-hidden="true">
                  <component :is="item.icon" :size="20" :stroke-width="2" />
                </span>
                <span class="step-badge">{{ item.step }}</span>
              </div>
              <h3>{{ item.title }}</h3>
              <p>{{ item.description }}</p>
            </article>
          </div>
        </section>
      </div>

      <p v-if="labStatus" class="lab-status" role="status" aria-live="polite">
        <CheckCircle2 :size="16" :stroke-width="2.2" aria-hidden="true" />
        <span>{{ labStatus }}</span>
      </p>
    </section>

    <PatientMobileShell active-tab="labs" @pending="handleMobileRefresh" />
  </main>
</template>

<style scoped>
.patient-lab-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.lab-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 28px 0 64px;
  display: grid;
  gap: 22px;
}

.lab-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.heading-copy {
  max-width: 660px;
}

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.lab-heading h1 {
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

.notify-toggle-btn,
.outline-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.notify-toggle-btn:hover,
.outline-btn:hover:not(:disabled) {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.notify-toggle-btn.is-enabled {
  border-color: #5EEAD4;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.outline-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

/* Skeleton */
.lab-skeleton-grid {
  display: grid;
  grid-template-columns: 340px minmax(0, 1fr);
  gap: 20px;
}

.skeleton-box {
  border-radius: 18px;
  background: linear-gradient(90deg, #E2E8F0 25%, #F1F5F9 50%, #E2E8F0 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.skeleton-sidebar {
  height: 280px;
}

.skeleton-detail {
  height: 360px;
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

/* Master-Detail when results exist */
.lab-layout {
  display: grid;
  grid-template-columns: 340px minmax(0, 1fr);
  gap: 20px;
  align-items: start;
}

.lab-list,
.lab-detail {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
  min-width: 0;
}

.lab-list {
  padding: 14px;
  display: grid;
  gap: 10px;
}

.lab-list-row {
  display: grid;
  gap: 6px;
  padding: 16px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.lab-list-row.active {
  border-color: #0D9488;
  background: #F0FDFA;
}

.lab-row-title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.lab-row-title mark {
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  padding: 2px 8px;
  font-size: 11px;
  font-weight: 700;
}

.lab-meta {
  font-size: 13px;
  color: #64748B;
}

.lab-list-row em,
.detail-actions em {
  width: fit-content;
  border-radius: 999px;
  padding: 4px 10px;
  font-style: normal;
  font-size: 12px;
  font-weight: 700;
}

.status-normal { background: #DCFCE7; color: #166534; }
.status-abnormal { background: #FEE2E2; color: #B91C1C; }
.status-pending { background: #FEF3C7; color: #B45309; }

.lab-detail {
  padding: 26px;
  display: grid;
  gap: 20px;
}

.detail-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
}

.detail-heading h2 {
  margin: 0 0 4px;
  font-size: 21px;
}

.detail-heading span {
  color: #64748B;
  font-size: 14px;
}

.detail-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.result-values-wrap {
  overflow-x: auto;
  min-width: 0;
}

.result-values {
  display: grid;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  overflow: hidden;
  min-width: 440px;
}

.result-value-head,
.result-value-row {
  display: grid;
  grid-template-columns: 1.2fr 1fr 1fr;
  gap: 12px;
  padding: 12px 16px;
  align-items: center;
}

.result-value-head {
  background: #F8FAFC;
  font-size: 12px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
}

.result-value-row {
  border-top: 1px solid #E2E8F0;
  font-size: 14px;
}

.val-num {
  font-weight: 700;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.result-value-row small {
  color: #64748B;
  font-size: 13px;
}

.doctor-notes {
  padding: 18px;
  border-radius: 14px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
}

.doctor-notes h3 {
  margin: 0 0 6px;
  font-size: 15.5px;
  color: #0F766E;
}

.doctor-notes p {
  margin: 0;
  font-size: 14.5px;
  line-height: 1.6;
  color: #334155;
}

.pdf-action {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  justify-self: start;
  min-height: 44px;
  padding: 0 20px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
}

/* Warm Empty Hero + 3-Step Guide */
.lab-empty-stack {
  display: grid;
  gap: 22px;
}

.lab-empty-hero {
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1.5px solid #99F6E4;
  border-radius: 22px;
  padding: clamp(28px, 5vw, 44px) 24px;
  display: grid;
  justify-items: center;
  text-align: center;
  gap: 12px;
  box-shadow: 0 10px 26px rgba(13, 148, 136, 0.08);
}

.halo-outer {
  display: inline-grid;
  place-items: center;
  width: 84px;
  height: 84px;
  border-radius: 999px;
  background: rgba(204, 251, 241, 0.72);
  border: 1px solid #99F6E4;
  margin-bottom: 4px;
}

.halo-inner {
  display: inline-grid;
  place-items: center;
  width: 58px;
  height: 58px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.25);
}

.lab-empty-hero h2 {
  margin: 0;
  font-size: 22px;
  font-weight: 800;
  color: #0F172A;
}

.lab-empty-hero p {
  margin: 0;
  max-width: 560px;
  color: #334155;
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
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.24);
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
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  transition: background-color 150ms ease, color 150ms ease;
}

.empty-secondary-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

.empty-secondary-btn.is-enabled {
  background: #CCFBF1;
  border-color: #0D9488;
  color: #0F766E;
}

/* 3-Step Guide */
.process-guide {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 24px 26px;
  display: grid;
  gap: 18px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.guide-header h2 {
  margin: 0;
  font-size: 19px;
  font-weight: 800;
  color: #0F172A;
}

.process-steps-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.process-step-card {
  padding: 18px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  display: grid;
  align-content: start;
  gap: 10px;
}

.step-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.step-icon {
  display: inline-grid;
  place-items: center;
  width: 40px;
  height: 40px;
  border-radius: 12px;
  background: #CCFBF1;
  color: #0F766E;
}

.step-badge {
  padding: 3px 10px;
  border-radius: 999px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.process-step-card h3 {
  margin: 0;
  font-size: 15.5px;
  font-weight: 700;
  color: #0F172A;
}

.process-step-card p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #475569;
}

.lab-status {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 13px 16px;
  border-radius: 12px;
  background: #ECFDF5;
  border: 1px solid #A7F3D0;
  color: #047857;
  font-size: 13.5px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .lab-layout,
  .lab-skeleton-grid,
  .process-steps-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 768px) {
  .desktop-breadcrumb-wrap {
    display: none;
  }

  .lab-shell {
    width: calc(100% - 24px);
    padding: 18px 0 calc(88px + env(safe-area-inset-bottom, 0px));
    gap: 16px;
  }

  .notify-toggle-btn {
    width: 100%;
    min-height: 44px;
  }

  .empty-actions {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr;
  }

  .process-guide {
    padding: 20px 18px;
  }

  .lab-detail {
    padding: 18px;
  }
}
</style>
