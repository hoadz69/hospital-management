<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type { CreatePatientRequest, Patient, PatientProfileAccessAudit, PatientStatus } from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildPatientDetail,
  filterPatientDirectoryRows,
  patientLastVisitOptions,
  patientTagOptions,
  toPatientDirectoryRows,
  type PatientDirectoryFilter,
  type PatientLastVisitFilter,
  type PatientTagTone
} from "../components/patientDirectoryModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const patients = ref<Patient[]>([]);
const selectedPatientId = ref<string | null>(null);
const activeDetailTab = ref("History");
const patientActionStatus = ref("");
const detailLoading = ref(false);
const detailSource = ref<ClinicOperationsSource>("mock");
const profileAccessAuditLoading = ref(false);
const profileAccessAuditSource = ref<ClinicOperationsSource>("mock");
const profileAccessAuditRows = ref<PatientProfileAccessAudit[]>([]);
const showCreatePatientForm = ref(false);
const creatingPatient = ref(false);
type PatientDirectoryActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const patientDirectoryActionDraft = ref<PatientDirectoryActionDraft | null>(null);
const filters = ref<PatientDirectoryFilter>({
  query: "",
  status: "active",
  lastVisit: "all",
  tag: "all"
});
const createPatientForm = ref<CreatePatientRequest>(buildEmptyCreatePatientForm());

const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));
const filteredPatients = computed(() => filterPatientDirectoryRows(patients.value, filters.value));
const directoryRows = computed(() => toPatientDirectoryRows(filteredPatients.value));
const selectedPatient = computed(() =>
  patients.value.find((patient) => patient.id === selectedPatientId.value) ?? filteredPatients.value[0] ?? null
);
const patientDetail = computed(() => (selectedPatient.value ? buildPatientDetail(selectedPatient.value) : null));

function selectPatient(patientId: string) {
  selectedPatientId.value = patientId;
  activeDetailTab.value = "History";
  detailSource.value = dataSource.value;
  profileAccessAuditRows.value = [];
  profileAccessAuditSource.value = dataSource.value;
  const patient = patients.value.find((item) => item.id === patientId);
  patientDirectoryActionDraft.value = {
    label: dataSource.value === "api" ? "API patient selection" : "Local patient selection",
    title: patient?.fullName ?? patientId,
    detail: "Da chon patient row trong directory local va reset detail tab ve History.",
    backendScope: dataSource.value === "api"
      ? "Patient detail se refresh tu Customer API; PII access audit va cross-module timeline van la scope sau."
      : "Patient detail read-model, PII access audit va cross-module timeline can runtime API/seed de dong bo."
  };
  patientActionStatus.value =
    `${patient?.fullName ?? patientId}: dang refresh detail qua Patient API khi kha dung.`;
  void loadPatientDetail(patientId);
}

function selectPatientDetailTab(tab: string) {
  activeDetailTab.value = tab;
  patientDirectoryActionDraft.value = {
    label: "Local patient detail tab",
    title: `${tab} tab draft`,
    detail: `${selectedPatient.value?.fullName ?? "Selected patient"}: tab intent da ghi nhan trong UI local.`,
    backendScope: "Patient history, billing, document, PII audit va permission-gated detail sections van la backend/API scope sau."
  };
  patientActionStatus.value =
    `${tab}: da ghi nhan tab local; detail section API/audit persistence van la backend slice sau.`;
}

function recordPatientFilterAction(filterLabel: string) {
  selectedPatientId.value = filteredPatients.value[0]?.id ?? null;
  activeDetailTab.value = "History";
  patientDirectoryActionDraft.value = {
    label: dataSource.value === "api" ? "API patient filter" : "Local patient filter",
    title: `${filterLabel} filter draft`,
    detail: `Query "${filters.value.query || "tat ca"}", status ${filters.value.status}, last visit ${filters.value.lastVisit}, tag ${filters.value.tag}.`,
    backendScope: "Customer API da nhan query/status filter; last-visit/tag, cursor pagination va audit-friendly query history van la backend scope sau."
  };
  patientActionStatus.value =
    "Da cap nhat filter cho Patient directory; query/status se goi Customer API khi runtime API san sang.";
  void loadPatients();
}

function buildEmptyCreatePatientForm(): CreatePatientRequest {
  return {
    fullName: "",
    gender: "other",
    dateOfBirth: "",
    phone: "",
    email: "",
    address: ""
  };
}

function openCreatePatientForm() {
  showCreatePatientForm.value = true;
  patientActionStatus.value = "";
}

function cancelCreatePatient() {
  showCreatePatientForm.value = false;
  createPatientForm.value = buildEmptyCreatePatientForm();
  patientActionStatus.value = "";
}

async function createPatient() {
  creatingPatient.value = true;
  patientActionStatus.value = "";
  try {
    const created = await clinicOperationsClient.createPatient({
      ...createPatientForm.value,
      fullName: createPatientForm.value.fullName.trim(),
      phone: createPatientForm.value.phone.trim(),
      email: createPatientForm.value.email.trim(),
      address: createPatientForm.value.address.trim()
    });
    patients.value = [created, ...patients.value.filter((patient) => patient.id !== created.id)];
    selectedPatientId.value = created.id;
    activeDetailTab.value = "History";
    showCreatePatientForm.value = false;
    createPatientForm.value = buildEmptyCreatePatientForm();
    patientActionStatus.value = "Da tao benh nhan moi qua Patient API.";
  } catch (error) {
    patientActionStatus.value = error instanceof Error ? error.message : "Khong tao duoc benh nhan moi.";
  } finally {
    creatingPatient.value = false;
  }
}

async function loadPatients() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listPatients({
      query: filters.value.query,
      status: filters.value.status,
      lastVisit: filters.value.lastVisit
    });
    patients.value = result.items;
    dataSource.value = result.source;
    detailSource.value = result.source;
    selectedPatientId.value = filteredPatients.value[0]?.id ?? result.items[0]?.id ?? null;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach benh nhan.";
  } finally {
    loading.value = false;
  }
}

async function loadPatientDetail(patientId: string) {
  detailLoading.value = true;

  try {
    const result = await clinicOperationsClient.getPatient(patientId);
    if (selectedPatientId.value !== patientId) {
      return;
    }

    patients.value = patients.value.map((item) => (item.id === patientId ? result.items : item));
    detailSource.value = result.source;
    patientDirectoryActionDraft.value = {
      label: result.source === "api" ? "API patient detail" : "Mock patient detail",
      title: result.items.fullName,
      detail: `Detail pane da refresh tu ${result.source === "api" ? "Customer API" : "mock fallback"}.`,
      backendScope: result.source === "api"
        ? "Patient detail read path dang dung Customer API; PII audit va section-level permission van la scope sau."
        : "Patient detail read path can runtime API va seeded patient de thoat mock fallback."
    };
    patientActionStatus.value = result.source === "api"
      ? `${result.items.fullName}: da tai detail tu Patient API.`
      : `${result.items.fullName}: dang dung mock fallback cho detail.`;
    await recordPatientProfileAccess(result.items);
  } catch (error) {
    if (selectedPatientId.value === patientId) {
      patientActionStatus.value = error instanceof Error ? error.message : "Khong tai duoc chi tiet benh nhan.";
    }
  } finally {
    if (selectedPatientId.value === patientId) {
      detailLoading.value = false;
    }
  }
}

async function recordPatientProfileAccess(patient: Patient) {
  try {
    const audit = await clinicOperationsClient.registerPatientProfileAccess(patient.id, {
      section: activeDetailTab.value || "profile-summary",
      detail: `${patient.fullName}: detail pane opened from Clinic Admin Patients directory.`,
      auditReason: "clinic-admin.patient.profile_access"
    });

    if (selectedPatientId.value !== patient.id) {
      return;
    }

    patientActionStatus.value = audit.source === "api"
      ? `${patient.fullName}: detail API-backed va PII access audit da ghi.`
      : `${patient.fullName}: detail dang dung fallback; PII access audit chua ghi runtime.`;
    await loadPatientProfileAccessAudits(patient.id);
  } catch (error) {
    if (selectedPatientId.value === patient.id) {
      patientActionStatus.value = error instanceof Error ? error.message : "Khong ghi duoc audit doc ho so.";
    }
  }
}

async function loadPatientProfileAccessAudits(patientId: string) {
  profileAccessAuditLoading.value = true;

  try {
    const result = await clinicOperationsClient.listPatientProfileAccesses(patientId, 5);
    if (selectedPatientId.value !== patientId) {
      return;
    }

    profileAccessAuditRows.value = result.items;
    profileAccessAuditSource.value = result.source;
  } catch {
    if (selectedPatientId.value === patientId) {
      profileAccessAuditRows.value = [];
      profileAccessAuditSource.value = "mock";
    }
  } finally {
    if (selectedPatientId.value === patientId) {
      profileAccessAuditLoading.value = false;
    }
  }
}

function formatProfileAccessTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value || "-";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit"
  }).format(date);
}

onMounted(loadPatients);
</script>

<template>
  <section class="patients-directory-page">
    <StatePanel
      v-if="loading"
      title="Dang tai danh sach benh nhan"
      description="Dang goi Customer Gateway de tai Patient list theo tenant hien tai."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Khong tai duoc danh sach benh nhan"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="patient-filters" aria-label="Search and filter patients">
        <div class="search-field">
          <span aria-hidden="true">⌕</span>
          <input
            v-model="filters.query"
            type="search"
            placeholder="Tim ten / SDT / ma BN..."
            aria-label="Tim kiem benh nhan"
            @input="recordPatientFilterAction('Search')"
          />
        </div>

        <select
          v-model="filters.status"
          class="filter-select"
          aria-label="Loc theo trang thai"
          @change="recordPatientFilterAction('Status')"
        >
          <option value="all">Status: Tat ca</option>
          <option value="active">Status: Active</option>
          <option value="inactive">Status: Archived</option>
        </select>

        <select
          v-model="filters.lastVisit"
          class="filter-select"
          aria-label="Loc theo lan kham gan nhat"
          @change="recordPatientFilterAction('Last visit')"
        >
          <option v-for="option in patientLastVisitOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.tag"
          class="filter-select"
          aria-label="Loc theo tag"
          @change="recordPatientFilterAction('Tag')"
        >
          <option v-for="option in patientTagOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <AppButton label="+ Benh nhan moi" @click="openCreatePatientForm" />
        <StatusPill :label="dataSourceLabel" tone="info" />
      </section>

      <form
        v-if="showCreatePatientForm"
        class="create-patient-panel"
        aria-label="Tao benh nhan moi"
        @submit.prevent="createPatient"
      >
        <label>
          <span>Ho ten</span>
          <input v-model="createPatientForm.fullName" type="text" autocomplete="name" required />
        </label>
        <label>
          <span>Gioi tinh</span>
          <select v-model="createPatientForm.gender" required>
            <option value="female">Nu</option>
            <option value="male">Nam</option>
            <option value="other">Khac</option>
          </select>
        </label>
        <label>
          <span>Ngay sinh</span>
          <input v-model="createPatientForm.dateOfBirth" type="date" required />
        </label>
        <label>
          <span>So dien thoai</span>
          <input v-model="createPatientForm.phone" type="tel" autocomplete="tel" required />
        </label>
        <label>
          <span>Email</span>
          <input v-model="createPatientForm.email" type="email" autocomplete="email" />
        </label>
        <label class="create-patient-address">
          <span>Dia chi</span>
          <input v-model="createPatientForm.address" type="text" autocomplete="street-address" />
        </label>
        <div class="create-patient-actions">
          <AppButton label="Huy" variant="secondary" :disabled="creatingPatient" @click="cancelCreatePatient" />
          <AppButton label="Tao benh nhan" type="submit" :loading="creatingPatient" />
        </div>
      </form>

      <p v-if="patientActionStatus" class="patient-action-status" role="status" aria-live="polite">
        {{ patientActionStatus }}
      </p>

      <section
        v-if="patientDirectoryActionDraft"
        class="patient-directory-draft-card"
        aria-labelledby="patient-directory-draft-title"
      >
        <p>{{ patientDirectoryActionDraft.label }}</p>
        <h2 id="patient-directory-draft-title">{{ patientDirectoryActionDraft.title }}</h2>
        <span>{{ patientDirectoryActionDraft.detail }}</span>
        <small>{{ patientDirectoryActionDraft.backendScope }}</small>
      </section>

      <section class="patients-main-grid">
        <article class="patient-table-card" aria-labelledby="patients-table-title">
          <div class="table-heading">
            <div>
              <h2 id="patients-table-title">API-backed patient list</h2>
              <p>ListPatients -> /api/tenants/{tenantId}/patients/</p>
            </div>
            <span>{{ directoryRows.length }} rows</span>
          </div>

          <EmptyState
            v-if="directoryRows.length === 0"
            label="Chua co benh nhan phu hop"
            helper="Khong co benh nhan sau filter; CTA tao benh nhan moi."
          />

          <div v-else class="table-scroll">
            <div class="patient-table" role="table" aria-label="Danh sach benh nhan">
              <div class="patient-table-row patient-table-row--head" role="row">
                <span role="columnheader">Name</span>
                <span role="columnheader">Phone</span>
                <span role="columnheader">Email</span>
                <span role="columnheader">Last visit</span>
                <span role="columnheader">Total appt</span>
                <span role="columnheader">Tag</span>
                <span role="columnheader"></span>
              </div>

              <button
                v-for="row in directoryRows"
                :key="row.id"
                class="patient-table-row"
                :class="{ 'patient-table-row--active': selectedPatientId === row.id }"
                type="button"
                role="row"
                @click="selectPatient(row.id)"
              >
                <span class="patient-name-cell" role="cell">
                  <span class="avatar" aria-hidden="true">{{ row.name.charAt(0) }}</span>
                  <strong>{{ row.name }}</strong>
                </span>
                <span role="cell">{{ row.phone }}</span>
                <span role="cell">{{ row.email }}</span>
                <span role="cell">{{ row.lastVisit }}</span>
                <strong role="cell">{{ row.totalVisits }}</strong>
                <span role="cell">
                  <span class="tag-pill" :class="`tag-pill--${row.tag.tone}`">{{ row.tag.label }}</span>
                </span>
                <span class="row-actions" role="cell">
                  <span>View</span>
                  <span>...</span>
                </span>
              </button>
            </div>
          </div>
        </article>

        <aside v-if="patientDetail" class="patient-detail-card" aria-labelledby="patient-detail-title">
          <div class="detail-heading">
            <div class="avatar avatar-large" aria-hidden="true">{{ patientDetail.title.charAt(0) }}</div>
            <div>
              <h2 id="patient-detail-title">{{ patientDetail.title }}</h2>
              <p>{{ patientDetail.summary }}</p>
              <span class="detail-source-status">
                {{ detailLoading ? "Dang refresh detail..." : detailSource === "api" ? "Detail API-backed" : "Detail mock fallback" }}
              </span>
            </div>
            <RouterLink v-if="selectedPatient" class="detail-edit-link" :to="`/patients/${selectedPatient.id}/edit`">
              Edit profile
            </RouterLink>
          </div>

          <div class="detail-tags">
            <span v-for="tag in patientDetail.tags" :key="tag.label" class="tag-pill" :class="`tag-pill--${tag.tone}`">
              {{ tag.label }}
            </span>
          </div>

          <div class="pii-box">
            <div v-for="row in patientDetail.piiRows" :key="row.label">
              <span>{{ row.label }}</span>
              <strong>{{ row.value }}</strong>
            </div>
          </div>

          <div class="detail-tabs" role="tablist" aria-label="Patient detail tabs">
            <button
              v-for="tab in patientDetail.tabs"
              :key="tab"
              class="detail-tab"
              :class="{ 'detail-tab--active': activeDetailTab === tab }"
              type="button"
              role="tab"
              :aria-selected="activeDetailTab === tab"
              @click="selectPatientDetailTab(tab)"
            >
              {{ tab }}
            </button>
          </div>

          <section class="history-panel" aria-label="Timeline appointment">
            <h3>Timeline appointment ({{ selectedPatient?.totalVisits ?? 0 }} lan kham)</h3>
            <article
              v-for="item in patientDetail.timeline"
              :key="`${item.date}-${item.title}`"
              class="history-row"
              :class="{ 'history-row--pending': item.status === 'Pending' }"
            >
              <div>
                <strong>{{ item.date }}</strong>
                <span>{{ item.status }}</span>
              </div>
              <div>
                <strong>{{ item.title }}</strong>
                <p>{{ item.summary }}</p>
              </div>
            </article>
          </section>

          <section class="audit-box" aria-label="PII guard">
            <div class="audit-box-heading">
              <strong>PII access audit</strong>
              <span>{{ profileAccessAuditSource === "api" ? "API-backed" : "Mock fallback" }}</span>
            </div>
            <p v-if="profileAccessAuditLoading">Dang tai audit doc ho so...</p>
            <p v-else-if="profileAccessAuditRows.length === 0">
              Chua co audit runtime cho ho so nay; full PII van can quyen xem ho so.
            </p>
            <div v-else class="profile-access-list">
              <article v-for="row in profileAccessAuditRows" :key="row.id" class="profile-access-row">
                <strong>{{ row.section }}</strong>
                <span>{{ row.auditReason }}</span>
                <small>{{ formatProfileAccessTime(row.createdAtUtc) }}</small>
              </article>
            </div>
          </section>
        </aside>
      </section>
    </template>
  </section>
</template>

<style scoped>
.patients-directory-page {
  display: grid;
  gap: 16px;
}

.patient-filters,
.create-patient-panel,
.patient-directory-draft-card,
.patient-table-card,
.patient-detail-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.patient-filters {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 16px;
}

.search-field {
  min-width: 240px;
  flex: 1 1 auto;
  display: flex;
  align-items: center;
  gap: 8px;
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
}

.search-field span {
  color: var(--color-text-muted);
  font-size: 13px;
}

.search-field input {
  width: 100%;
  min-height: 34px;
  border: 0;
  padding: 0;
  background: transparent;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.search-field input:focus {
  outline: 0;
}

.filter-select {
  min-height: 34px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.patient-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.patient-directory-draft-card {
  display: grid;
  gap: 6px;
  border-style: dashed;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.patient-directory-draft-card p,
.patient-directory-draft-card h2,
.patient-directory-draft-card span,
.patient-directory-draft-card small {
  margin: 0;
}

.patient-directory-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.patient-directory-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.patient-directory-draft-card span,
.patient-directory-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.filter-select:focus,
.create-patient-panel input:focus,
.create-patient-panel select:focus,
.detail-tab:focus-visible,
.patient-table-row:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 2px;
}

.create-patient-panel {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
  padding: 16px;
}

.create-patient-panel label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.create-patient-panel span {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.create-patient-panel input,
.create-patient-panel select {
  min-width: 0;
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.create-patient-address {
  grid-column: span 2;
}

.create-patient-actions {
  grid-column: span 2;
  display: flex;
  align-items: end;
  justify-content: flex-end;
  gap: 8px;
}

.patients-main-grid {
  display: grid;
  grid-template-columns: minmax(620px, 1fr) minmax(320px, 380px);
  gap: 16px;
}

.patient-table-card,
.patient-detail-card {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 14px;
  padding: 16px;
}

.table-heading {
  display: flex;
  justify-content: space-between;
  gap: 16px;
}

.table-heading h2,
.patient-detail-card h2,
.history-panel h3,
.history-row p {
  margin: 0;
}

.table-heading h2,
.patient-detail-card h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  line-height: 24px;
}

.table-heading p,
.table-heading span,
.detail-heading p,
.history-row p,
.audit-box p {
  margin: 4px 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.table-scroll {
  overflow-x: auto;
}

.patient-table {
  min-width: 760px;
  display: grid;
}

.patient-table-row {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(170px, 1.7fr) minmax(110px, 1fr) minmax(150px, 1.2fr) minmax(100px, 0.9fr) minmax(80px, 0.8fr) minmax(90px, 0.8fr) minmax(90px, auto);
  align-items: center;
  gap: 12px;
  border: 0;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 12px 0;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  text-align: left;
}

.patient-table-row:not(.patient-table-row--head) {
  cursor: pointer;
}

.patient-table-row:not(.patient-table-row--head):hover,
.patient-table-row--active {
  border-radius: 10px;
  padding-inline: 8px;
  background: var(--color-surface-muted);
}

.patient-table-row--head {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0.04em;
}

.patient-name-cell {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 8px;
}

.patient-name-cell strong,
.patient-table-row > strong,
.history-row strong,
.pii-box strong {
  color: var(--color-text-primary);
}

.patient-table-row span,
.patient-table-row strong {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.avatar {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: var(--color-brand-secondary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 900;
}

.avatar-large {
  width: 56px;
  height: 56px;
  font-size: 22px;
}

.tag-pill {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 4px 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 800;
}

.tag-pill--vip {
  background: var(--color-status-warning);
  color: var(--color-on-brand);
}

.tag-pill--insurance {
  background: var(--color-brand-accent);
  color: var(--color-on-brand);
}

.tag-pill--chronic,
.tag-pill--senior,
.tag-pill--active {
  background: var(--color-status-success);
  color: var(--color-on-brand);
}

.tag-pill--pediatric {
  background: var(--color-surface-muted);
}

.row-actions {
  display: flex;
  gap: 6px;
  justify-content: flex-end;
}

.row-actions span {
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
  padding: 4px 8px;
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  font-size: 10px;
  font-weight: 800;
}

.detail-heading {
  display: flex;
  align-items: center;
  gap: 12px;
}

.detail-source-status {
  display: inline-block;
  margin-top: 4px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  line-height: 16px;
}

.detail-edit-link {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  border-radius: 8px;
  margin-left: auto;
  padding: 0 12px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 12px;
  font-weight: 900;
  text-decoration: none;
  white-space: nowrap;
}

.detail-tags,
.detail-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.pii-box,
.history-panel,
.audit-box {
  display: grid;
  gap: 10px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 12px;
  padding: 14px;
  background: var(--color-surface-muted);
}

.pii-box div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  color: var(--color-text-secondary);
  font-size: 12px;
}

.detail-tab {
  min-height: 36px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 700;
}

.detail-tab--active {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.history-panel h3,
.audit-box strong,
.profile-access-row strong {
  color: var(--color-text-primary);
  font-size: 13px;
}

.audit-box-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.audit-box-heading span,
.profile-access-row span,
.profile-access-row small {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  line-height: 16px;
}

.profile-access-list {
  display: grid;
  gap: 8px;
}

.profile-access-row {
  display: grid;
  gap: 3px;
  border-left: 3px solid var(--color-brand-primary);
  padding-left: 10px;
}

.history-row {
  display: grid;
  grid-template-columns: 110px minmax(0, 1fr);
  gap: 14px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 12px;
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.history-row--pending {
  border-color: var(--color-brand-secondary);
  background: color-mix(in srgb, var(--color-brand-secondary) 18%, var(--color-surface-elevated));
}

.history-row span {
  width: fit-content;
  display: inline-flex;
  margin-top: 4px;
  border-radius: 4px;
  padding: 2px 6px;
  background: var(--color-status-success);
  color: var(--color-on-brand);
  font-size: 9px;
  font-weight: 900;
}

.history-row--pending span {
  background: var(--color-status-warning);
}

@media (max-width: 1180px) {
  .patients-main-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 760px) {
  .patient-filters {
    align-items: stretch;
    flex-direction: column;
  }

  .search-field,
  .filter-select {
    width: 100%;
    box-sizing: border-box;
  }

  .create-patient-panel {
    grid-template-columns: minmax(0, 1fr);
  }

  .create-patient-address,
  .create-patient-actions {
    grid-column: auto;
  }

  .create-patient-actions {
    justify-content: stretch;
  }

  .patient-table-card,
  .patient-detail-card {
    border-radius: 10px;
    padding: 14px;
  }

  .history-row,
  .pii-box div {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
