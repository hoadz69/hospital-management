<script setup lang="ts">
import type { PatientLabResult } from "@clinic-saas/shared-types";
import { ArrowLeft, Bell, Calendar, CheckCircle2, FileDown, HeartPulse, LogOut } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  createPatientLabNotificationDraft,
  createPatientLabResultDraft,
  createPatientLabResultPdfDraft,
  markPatientLabResultRead,
  patientLabResultRows,
  patientLabResultStatusLabels,
  patientLabResultsNotificationNote,
  type PatientLabResultRow
} from "../components/patientLabResultsModel";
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

const selectedLabId = ref<string>(patientLabResultRows[0]?.id ?? "");
const labStatus = ref("");
const labResults = ref<PatientLabResultRow[]>(createPatientLabResultDraft(patientLabResultRows));
const labSource = ref<"api" | "local">("local");
const router = useRouter();

const selectedLab = computed(
  () => labResults.value.find((result) => result.id === selectedLabId.value) ?? labResults.value[0]
);

onMounted(() => {
  void loadPatientLabResults();
});

async function loadPatientLabResults() {
  const context = getActivePatientPortalClient();
  if (!context) {
    labSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listLabResults(50);
    labResults.value = response.items.map(mapPatientLabResult);
    selectedLabId.value = labResults.value[0]?.id ?? "";
    labSource.value = "api";
  } catch {
    labResults.value = createPatientLabResultDraft(patientLabResultRows);
    selectedLabId.value = labResults.value[0]?.id ?? "";
    labSource.value = "local";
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
      // Fallback cập nhật trạng thái ngay trên giao diện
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

function enableLabNotification() {
  const draft = createPatientLabNotificationDraft(selectedLab.value, patientLabResultsNotificationNote);
  if (!draft) {
    return;
  }
  labStatus.value = `Đã bật thông báo qua ${draft.channels.join(" và ")} cho kết quả ${draft.resultName}.`;
}

function handleMobileRefresh(message: string) {
  labStatus.value = message;
  void loadPatientLabResults();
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
        <RouterLink :to="patientAppointmentsRoutePath">Lịch hẹn</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath" aria-current="page">Kết quả xét nghiệm</RouterLink>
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
        { label: 'Kết quả xét nghiệm' }
      ]"
    />

    <PatientMobileShell active-tab="labs" @pending="handleMobileRefresh" />

    <section class="lab-shell" aria-labelledby="patient-lab-title">
      <div class="lab-heading">
        <div>
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-lab-title">Kết quả xét nghiệm</h1>
          <span>{{ patientLabResultsNotificationNote }}</span>
        </div>
        <button type="button" class="outline-btn" @click="enableLabNotification">
          <Bell :size="16" :stroke-width="2" aria-hidden="true" />
          <span>Bật thông báo kết quả</span>
        </button>
      </div>

      <section class="lab-layout">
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

      <p v-if="labStatus" class="lab-status" role="status" aria-live="polite">{{ labStatus }}</p>
    </section>
  </main>
</template>

<style scoped>
.patient-lab-page {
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

.booking-link,
.pdf-action {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 40px;
  padding: 0 18px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.session-logout,
.outline-btn {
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

.outline-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.lab-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 32px 0 64px;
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

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.lab-heading h1 {
  margin: 0 0 6px;
  font-size: clamp(26px, 3.6vw, 36px);
  font-weight: 800;
}

.lab-heading span {
  color: #475569;
  font-size: 14.5px;
}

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
  font-size: 22px;
}

.detail-heading span {
  color: #64748B;
  font-size: 14px;
}

.detail-actions {
  display: flex;
  align-items: center;
  gap: 10px;
}

.result-values {
  display: grid;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  overflow: hidden;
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
  justify-self: start;
}

.lab-status {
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
  .lab-layout {
    grid-template-columns: 1fr;
  }
}
</style>
