<script setup lang="ts">
import { createClinicOperationsApiClient } from "@clinic-saas/api-client";
import type { PatientLabResult } from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import {
  createPatientLabNotificationDraft,
  createPatientLabResultPdfDraft,
  createPatientLabResultDraft,
  markPatientLabResultRead,
  type PatientLabNotificationDraft,
  type PatientLabResultPdfDraft,
  patientLabResultRows,
  patientLabResultStatusLabels,
  patientLabResultUnavailableStatus,
  patientLabResultsNotificationNote,
  type PatientLabResultRow
} from "../components/patientLabResultsModel";
import { patientDashboardPrescriptionTarget } from "../components/patientDashboardModel";
import {
  bookingRoutePath,
  buildClinicAdminLogoutRedirect,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router";
import { logoutClinicAdminSession, readClinicAdminSession } from "../services/clinicAdminSession";

type PatientLabActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const selectedLabId = ref<string>(patientLabResultRows[0]?.id ?? "");
const labStatus = ref("");
const labResults = ref<PatientLabResultRow[]>(createPatientLabResultDraft(patientLabResultRows));
const labPdfDraft = ref<PatientLabResultPdfDraft | null>(null);
const labNotificationDraft = ref<PatientLabNotificationDraft | null>(null);
const labActionDraft = ref<PatientLabActionDraft | null>(null);
const labSource = ref<"api" | "local">("local");
const router = useRouter();

const selectedLab = computed(
  () => labResults.value.find((result) => result.id === selectedLabId.value) ?? labResults.value[0]
);
const labSourceLabel = computed(() => labSource.value === "api" ? "API" : "local");

onMounted(() => {
  void loadPatientLabResults();
});

async function loadPatientLabResults() {
  const context = createPatientLabApiContext();
  if (!context) {
    labSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listPatientLabResults(context.patientId, 50);
    labResults.value = response.items.map(mapPatientLabResult);
    selectedLabId.value = labResults.value[0]?.id ?? "";
    labSource.value = "api";
    labStatus.value = "Da tai ket qua xet nghiem tu Patient lab-results API.";
  } catch {
    labResults.value = createPatientLabResultDraft(patientLabResultRows);
    selectedLabId.value = labResults.value[0]?.id ?? "";
    labSource.value = "local";
    labStatus.value = "Chua tai duoc Patient lab-results API; dang dung snapshot local.";
  }
}

function createPatientLabApiContext() {
  const session = readClinicAdminSession();
  const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "";
  const tenantId = session?.tenantId ?? import.meta.env.VITE_PUBLIC_TENANT_ID ?? import.meta.env.VITE_CLINIC_TENANT_ID ?? "";
  const patientId = import.meta.env.VITE_PATIENT_PORTAL_PATIENT_ID ?? "";

  if (!baseUrl || !tenantId || !patientId) {
    return null;
  }

  return {
    patientId,
    client: createClinicOperationsApiClient({
      baseUrl,
      tenantId,
      headers: () => ({
        "X-Clinic-Role": "clinic.admin",
        Authorization: session ? `${session.tokenType} ${session.accessToken}` : undefined
      })
    })
  };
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

function selectLab(resultId: string) {
  selectedLabId.value = resultId;
  labStatus.value = "";
  labPdfDraft.value = null;
  labNotificationDraft.value = null;
  const selected = labResults.value.find((result) => result.id === resultId);
  labActionDraft.value = selected
    ? {
        label: labSource.value === "api" ? "API lab result selection" : "Local lab result selection",
        title: selected.name,
        detail: `${selected.date} · ${selected.orderingDoctor}.`,
        backendScope: labSource.value === "api"
          ? "Chi tiet lay tu lab-results read-model; PDF/download provider va pagination van la slice sau."
          : "Patient lab-results API can patient id runtime de thay snapshot local."
      }
    : null;
}

function showPendingStatus(context: string) {
  labActionDraft.value = {
    label: "Local lab action",
    title: context,
    detail: "Lab result action duoc ghi nhan trong UI hien tai.",
    backendScope: "Patient-service lab result API, PDF provider va notification delivery van la backend/provider slice sau."
  };
  labStatus.value = `${context}: ${patientLabResultUnavailableStatus}`;
}

async function markSelectedLabRead() {
  const currentLab = selectedLab.value;
  if (!currentLab) {
    return;
  }

  const context = createPatientLabApiContext();
  if (labSource.value === "api" && context) {
    try {
      const updated = await context.client.markPatientLabResultRead(
        context.patientId,
        currentLab.id,
        "Patient portal marked lab result as read"
      );
      const updatedRow = mapPatientLabResult(updated);
      labResults.value = labResults.value.map((result) => result.id === updatedRow.id ? updatedRow : result);
      labActionDraft.value = {
        label: "API lab read receipt",
        title: updatedRow.name,
        detail: `${updatedRow.date} · synced qua lab-results read API.`,
        backendScope: "Read receipt da ghi qua Customer patient lab-results endpoint; PDF/download provider van la slice sau."
      };
      labStatus.value = `Da dong bo trang thai da doc qua API cho ${updatedRow.name}.`;
      return;
    } catch {
      labStatus.value = "Chua dong bo duoc read receipt qua API; dang cap nhat local fallback.";
    }
  }

  labResults.value = markPatientLabResultRead(labResults.value, currentLab.id);
  labActionDraft.value = {
    label: "Local lab read receipt",
    title: currentLab.name,
    detail: `${currentLab.date} · marked read trong draft UI.`,
    backendScope: "Patient lab-results API can runtime patient id/API env de ghi read receipt that."
  };
  labStatus.value =
    "Da danh dau ket qua hien tai la da doc trong UI fallback; API read receipt can runtime env de dong bo.";
}

function prepareSelectedLabPdf() {
  const draft = createPatientLabResultPdfDraft(selectedLab.value);
  if (!draft) {
    return;
  }

  labPdfDraft.value = draft;
  labActionDraft.value = {
    label: "Local lab PDF draft",
    title: draft.fileName,
    detail: `${draft.values.length} chi so · ${draft.orderingDoctor}.`,
    backendScope: "Patient-service PDF generation, file storage va download audit van la backend/provider slice sau."
  };
  labStatus.value = `Da tao PDF draft local ${draft.fileName}; patient-service PDF persistence van la backend slice sau.`;
}

function prepareSelectedLabNotification() {
  const draft = createPatientLabNotificationDraft(selectedLab.value, patientLabResultsNotificationNote);
  if (!draft) {
    return;
  }

  labNotificationDraft.value = draft;
  labActionDraft.value = {
    label: "Local lab notification draft",
    title: draft.resultName,
    detail: `${draft.channels.join(" + ")} · ${draft.date}.`,
    backendScope: "Notification delivery provider, subscription persistence va audit trail van la backend/provider slice sau."
  };
  labStatus.value = `Da bat thong bao local cho ${draft.resultName}; notification delivery van la backend slice sau.`;
}

function recordMobilePending(message: string) {
  labActionDraft.value = {
    label: "Local mobile refresh",
    title: "Patient lab results mobile",
    detail: message,
    backendScope: "Patient-service lab API, service worker va offline cache van la backend/provider slice sau."
  };
  labStatus.value = message;
}

function logoutFromPatientPortal() {
  const session = readClinicAdminSession();
  logoutClinicAdminSession();
  void router.push(buildClinicAdminLogoutRedirect(session?.tenantId));
}
</script>

<template>
  <main class="patient-lab-page">
    <header class="patient-topbar">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <nav class="patient-nav" aria-label="Patient portal">
        <RouterLink :to="patientDashboardRoutePath">Tong quan</RouterLink>
        <RouterLink :to="patientAppointmentsRoutePath">Lich hen</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath" aria-current="page">Ket qua XN</RouterLink>
        <RouterLink :to="patientDashboardPrescriptionTarget">Don thuoc</RouterLink>
        <RouterLink :to="patientMessagesRoutePath">Tin nhan</RouterLink>
      </nav>

      <div class="patient-session-actions">
        <RouterLink :to="bookingRoutePath" class="booking-link">Dat lich</RouterLink>
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">Dang xuat</button>
      </div>
    </header>

    <PatientMobileShell active-tab="labs" @pending="recordMobilePending" />

    <section class="lab-shell" aria-labelledby="patient-lab-title">
      <div class="lab-heading">
        <div>
          <p>Patient Portal</p>
          <h1 id="patient-lab-title">Ket qua xet nghiem</h1>
          <span>{{ patientLabResultsNotificationNote }} · Nguon {{ labSourceLabel }}</span>
        </div>
        <button type="button" @click="prepareSelectedLabNotification">Bat thong bao</button>
      </div>

      <section class="lab-layout">
        <aside class="lab-list" aria-label="Danh sach ket qua xet nghiem">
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
              <mark v-if="result.unread">MOI</mark>
            </span>
            <span>{{ result.date }} · {{ result.orderingDoctor }}</span>
            <em :class="`status-${result.status}`">{{ patientLabResultStatusLabels[result.status] }}</em>
          </button>
        </aside>

        <article v-if="selectedLab" class="lab-detail" aria-label="Chi tiet ket qua">
          <div class="detail-heading">
            <div>
              <p>Chi tiet</p>
              <h2>{{ selectedLab.name }}</h2>
              <span>{{ selectedLab.date }} · {{ selectedLab.orderingDoctor }}</span>
            </div>
            <div class="detail-actions">
              <em :class="`status-${selectedLab.status}`">{{ patientLabResultStatusLabels[selectedLab.status] }}</em>
              <button type="button" :disabled="!selectedLab.unread" @click="markSelectedLabRead">
                Danh dau da doc
              </button>
            </div>
          </div>

          <div class="result-values">
            <div v-for="value in selectedLab.values" :key="`${selectedLab.id}-${value.label}`" class="result-value-row">
              <strong>{{ value.label }}</strong>
              <span>{{ value.value }}</span>
              <small>{{ value.reference }}</small>
            </div>
          </div>

          <section class="doctor-notes" aria-label="Ghi chu bac si">
            <h3>Ghi chu bac si</h3>
            <p>{{ selectedLab.notes }}</p>
          </section>

          <section
            v-if="labNotificationDraft && labNotificationDraft.resultId === selectedLab.id"
            class="lab-draft-panel"
            aria-label="Thong bao ket qua local"
          >
            <p>Thong bao local</p>
            <strong>{{ labNotificationDraft.resultName }}</strong>
            <span>{{ labNotificationDraft.channels.join(" + ") }} · {{ labNotificationDraft.date }}</span>
          </section>

          <button class="pdf-action" type="button" @click="prepareSelectedLabPdf">
            Tai PDF
          </button>

          <section
            v-if="labPdfDraft && labPdfDraft.resultId === selectedLab.id"
            class="lab-draft-panel"
            aria-label="PDF draft local"
          >
            <p>PDF draft local</p>
            <strong>{{ labPdfDraft.fileName }}</strong>
            <span>{{ labPdfDraft.values.length }} chi so · {{ labPdfDraft.date }} · {{ labPdfDraft.orderingDoctor }}</span>
          </section>
        </article>
      </section>

      <p v-if="labStatus" class="lab-status" role="status" aria-live="polite">{{ labStatus }}</p>

      <section v-if="labActionDraft" class="lab-action-draft-card" aria-labelledby="lab-action-draft-title">
        <p>{{ labActionDraft.label }}</p>
        <h2 id="lab-action-draft-title">{{ labActionDraft.title }}</h2>
        <span>{{ labActionDraft.detail }}</span>
        <small>{{ labActionDraft.backendScope }}</small>
      </section>
    </section>
  </main>
</template>

<style scoped>
.patient-lab-page {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.patient-topbar,
.lab-shell,
.lab-heading,
.lab-layout,
.lab-list,
.lab-list-row,
.lab-detail,
.detail-heading,
.result-values,
.result-value-row,
.doctor-notes {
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
.booking-link {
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
.lab-heading button,
.detail-actions button,
.lab-list-row,
.pdf-action {
  box-sizing: border-box;
  min-height: 40px;
  border-radius: var(--radius-pill);
  font: inherit;
  font-weight: 850;
}

.patient-nav a,
.patient-nav button {
  border: 0;
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  padding: 0 var(--space-3);
  white-space: nowrap;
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
.pdf-action {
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

.lab-shell {
  width: min(1180px, calc(100% - 40px));
  margin: 0 auto;
  gap: var(--space-5);
  padding: clamp(28px, 5vw, 56px) 0;
}

.lab-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: var(--space-5);
}

.lab-heading p,
.lab-heading h1,
.lab-heading span,
.detail-heading p,
.detail-heading h2,
.detail-heading span,
.doctor-notes h3,
.doctor-notes p,
.lab-status {
  margin: 0;
}

.lab-heading p,
.detail-heading p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.lab-heading h1 {
  margin: var(--space-2) 0;
  font-size: clamp(32px, 5vw, 48px);
  line-height: 1.05;
}

.lab-heading span,
.detail-heading span,
.lab-list-row span,
.result-value-row small,
.doctor-notes p,
.lab-status {
  color: var(--color-text-secondary);
}

.lab-heading button,
.lab-list-row,
.detail-actions button,
.pdf-action {
  border: 1px solid var(--color-border-subtle);
  cursor: pointer;
}

.lab-heading button {
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  padding: 0 var(--space-4);
}

.detail-actions {
  display: flex;
  align-items: flex-start;
  gap: var(--space-2);
}

.detail-actions button {
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  cursor: pointer;
  padding: 0 var(--space-3);
}

.detail-actions button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.lab-layout {
  grid-template-columns: minmax(280px, 360px) minmax(0, 1fr);
  gap: var(--space-5);
  align-items: start;
}

.lab-list,
.lab-detail,
.lab-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
}

.lab-list {
  gap: var(--space-3);
  padding: var(--space-3);
}

.lab-list-row {
  justify-items: stretch;
  gap: var(--space-2);
  border-radius: var(--radius-card);
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  padding: var(--space-4);
  text-align: left;
}

.lab-list-row.active {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.lab-row-title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.lab-row-title mark {
  border-radius: var(--radius-pill);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  padding: var(--space-1) var(--space-2);
  font-size: 12px;
  font-weight: 950;
}

.lab-list-row em,
.detail-heading em {
  width: max-content;
  border-radius: var(--radius-pill);
  padding: var(--space-1) var(--space-3);
  font-style: normal;
  font-weight: 900;
}

.status-normal {
  background: color-mix(in srgb, var(--color-brand-accent) 16%, var(--color-surface-elevated));
  color: var(--color-text-primary);
}

.status-abnormal {
  background: color-mix(in srgb, var(--color-status-danger) 12%, var(--color-surface-elevated));
  color: var(--color-status-danger);
}

.status-pending {
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
}

.lab-detail {
  gap: var(--space-5);
  padding: clamp(18px, 3vw, 28px);
}

.detail-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  gap: var(--space-4);
  align-items: start;
}

.detail-heading h2 {
  margin: var(--space-2) 0;
  font-size: 28px;
  line-height: 34px;
}

.result-values {
  gap: var(--space-3);
}

.result-value-row {
  grid-template-columns: minmax(120px, 1fr) minmax(120px, 1fr) minmax(160px, 1fr);
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.doctor-notes {
  gap: var(--space-2);
  border-radius: var(--radius-card);
  background: var(--color-surface-muted);
  padding: var(--space-4);
}

.doctor-notes h3 {
  font-size: 18px;
}

.pdf-action {
  justify-self: start;
}

.lab-draft-panel {
  display: grid;
  gap: var(--space-1);
  width: min(100%, 420px);
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 22%, var(--color-border-subtle));
  border-radius: var(--radius-card);
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
  padding: var(--space-4);
}

.lab-draft-panel p,
.lab-draft-panel strong,
.lab-draft-panel span {
  margin: 0;
}

.lab-draft-panel p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.lab-draft-panel span {
  color: var(--color-text-secondary);
}

.lab-status {
  padding: var(--space-3) var(--space-4);
}

.lab-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.lab-action-draft-card p,
.lab-action-draft-card h2,
.lab-action-draft-card span,
.lab-action-draft-card small {
  margin: 0;
}

.lab-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.lab-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.lab-action-draft-card span,
.lab-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.patient-nav a:hover,
.patient-nav button:hover,
.session-logout:hover,
.lab-heading button:hover,
.lab-list-row:hover,
.detail-actions button:not(:disabled):hover,
.pdf-action:hover {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.brand-mark:focus-visible,
.patient-nav a:focus-visible,
.patient-nav button:focus-visible,
.booking-link:focus-visible,
.session-logout:focus-visible,
.lab-heading button:focus-visible,
.lab-list-row:focus-visible,
.detail-actions button:focus-visible,
.pdf-action:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 980px) {
  .patient-topbar,
  .lab-heading,
  .lab-layout,
  .detail-heading,
  .result-value-row {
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
    justify-content: flex-start;
  }
}

@media (max-width: 620px) {
  .lab-shell {
    width: min(100% - 28px, 1180px);
  }

  .patient-topbar {
    padding: var(--space-3) 14px;
  }

  .booking-link,
  .session-logout,
  .lab-heading button,
  .detail-actions button,
  .pdf-action {
    width: 100%;
  }

  .patient-session-actions {
    flex-direction: column;
    align-items: stretch;
  }
}
</style>
