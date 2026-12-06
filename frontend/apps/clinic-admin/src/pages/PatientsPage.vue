<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { Plus, Search } from "lucide-vue-next";
import type { CreatePatientRequest, Patient, PatientProfileAccessAudit } from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel } from "@clinic-saas/ui";
import {
  buildPatientDetail,
  filterPatientDirectoryRows,
  patientLastVisitOptions,
  patientProfileTabLabels,
  patientTagOptions,
  toPatientDirectoryRows,
  type PatientDirectoryFilter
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
const filters = ref<PatientDirectoryFilter>({
  query: "",
  status: "active",
  lastVisit: "all",
  tag: "all"
});
const createPatientForm = ref<CreatePatientRequest>(buildEmptyCreatePatientForm());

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
  patientActionStatus.value = "";
  void loadPatientDetail(patientId);
}

function selectPatientDetailTab(tab: string) {
  activeDetailTab.value = tab;
}

function recordPatientFilterAction(_filterLabel: string) {
  selectedPatientId.value = filteredPatients.value[0]?.id ?? null;
  activeDetailTab.value = "History";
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
    patientActionStatus.value = "Đã tạo hồ sơ bệnh nhân mới thành công.";
  } catch (error) {
    patientActionStatus.value = error instanceof Error ? error.message : "Không thể tạo hồ sơ bệnh nhân mới.";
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
    errorMessage.value = error instanceof Error ? error.message : "Không tải được danh sách bệnh nhân.";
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
    await recordPatientProfileAccess(result.items);
  } catch (error) {
    if (selectedPatientId.value === patientId) {
      patientActionStatus.value = error instanceof Error ? error.message : "Không tải được chi tiết bệnh nhân.";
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

    await loadPatientProfileAccessAudits(patient.id);
  } catch {
    // Bỏ qua lỗi ghi nhật ký nếu chưa kết nối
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
      title="Đang tải danh sách bệnh nhân..."
      description="Đang đồng bộ hồ sơ bệnh nhân của phòng khám."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được danh sách bệnh nhân"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="patient-filters" aria-label="Tìm kiếm và lọc bệnh nhân">
        <div class="search-field">
          <Search :size="15" aria-hidden="true" />
          <input
            v-model="filters.query"
            type="search"
            placeholder="Tìm họ tên, số điện thoại hoặc mã bệnh nhân..."
            aria-label="Tìm kiếm bệnh nhân"
            @input="recordPatientFilterAction('Tìm kiếm')"
          />
        </div>

        <select
          v-model="filters.status"
          class="filter-select"
          aria-label="Lọc theo trạng thái"
          @change="recordPatientFilterAction('Trạng thái')"
        >
          <option value="all">Trạng thái: Tất cả</option>
          <option value="active">Đang theo dõi</option>
          <option value="inactive">Đã lưu trữ</option>
        </select>

        <select
          v-model="filters.lastVisit"
          class="filter-select"
          aria-label="Lọc theo lần khám gần nhất"
          @change="recordPatientFilterAction('Lần khám')"
        >
          <option v-for="option in patientLastVisitOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.tag"
          class="filter-select"
          aria-label="Lọc theo phân loại"
          @change="recordPatientFilterAction('Phân loại')"
        >
          <option v-for="option in patientTagOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <AppButton label="Bệnh nhân mới" @click="openCreatePatientForm">
          <template #icon>
            <Plus :size="15" />
          </template>
        </AppButton>
      </section>

      <form
        v-if="showCreatePatientForm"
        class="create-patient-panel"
        aria-label="Tạo hồ sơ bệnh nhân mới"
        @submit.prevent="createPatient"
      >
        <label>
          <span>Họ và tên *</span>
          <input v-model="createPatientForm.fullName" type="text" autocomplete="name" required />
        </label>
        <label>
          <span>Giới tính</span>
          <select v-model="createPatientForm.gender" required>
            <option value="female">Nữ</option>
            <option value="male">Nam</option>
            <option value="other">Khác</option>
          </select>
        </label>
        <label>
          <span>Ngày sinh *</span>
          <input v-model="createPatientForm.dateOfBirth" type="date" required />
        </label>
        <label>
          <span>Số điện thoại *</span>
          <input v-model="createPatientForm.phone" type="tel" autocomplete="tel" required />
        </label>
        <label>
          <span>Email</span>
          <input v-model="createPatientForm.email" type="email" autocomplete="email" />
        </label>
        <label class="create-patient-address">
          <span>Địa chỉ</span>
          <input v-model="createPatientForm.address" type="text" autocomplete="street-address" />
        </label>
        <div class="create-patient-actions">
          <AppButton label="Hủy" variant="secondary" :disabled="creatingPatient" @click="cancelCreatePatient" />
          <AppButton label="Tạo hồ sơ" type="submit" :loading="creatingPatient" />
        </div>
      </form>

      <p v-if="patientActionStatus" class="patient-action-status" role="status" aria-live="polite">
        {{ patientActionStatus }}
      </p>

      <section class="patients-main-grid">
        <article class="patient-table-card" aria-labelledby="patients-table-title">
          <div class="table-heading">
            <div>
              <h2 id="patients-table-title">Danh sách bệnh nhân</h2>
              <p>Nhấn vào từng dòng để xem nhanh lịch sử khám và chỉnh sửa hồ sơ chi tiết.</p>
            </div>
            <span>{{ directoryRows.length }} hồ sơ</span>
          </div>

          <EmptyState
            v-if="directoryRows.length === 0"
            label="Không có bệnh nhân phù hợp"
            helper="Thay đổi điều kiện tìm kiếm hoặc bấm 'Bệnh nhân mới' để tiếp nhận hồ sơ mới."
          />

          <div v-else class="table-scroll">
            <div class="patient-table" role="table" aria-label="Danh sách bệnh nhân">
              <div class="patient-table-row patient-table-row--head" role="row">
                <span role="columnheader">Họ và tên</span>
                <span role="columnheader">Số điện thoại</span>
                <span role="columnheader">Email</span>
                <span role="columnheader">Lần khám cuối</span>
                <span role="columnheader">Số lượt khám</span>
                <span role="columnheader">Phân loại</span>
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
                  <span>Xem</span>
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
              <span v-if="detailLoading" class="detail-source-status">Đang cập nhật hồ sơ...</span>
            </div>
            <RouterLink v-if="selectedPatient" class="detail-edit-link" :to="`/patients/${selectedPatient.id}/edit`">
              Chỉnh sửa hồ sơ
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

          <div class="detail-tabs" role="tablist" aria-label="Phân mục hồ sơ chi tiết">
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
              {{ patientProfileTabLabels[tab] }}
            </button>
          </div>

          <section class="history-panel" aria-label="Lịch sử khám bệnh">
            <h3>Lịch sử khám bệnh ({{ selectedPatient?.totalVisits ?? 0 }} lần khám)</h3>
            <article
              v-for="item in patientDetail.timeline"
              :key="`${item.date}-${item.title}`"
              class="history-row"
              :class="{ 'history-row--pending': item.status === 'Pending' }"
            >
              <div>
                <strong>{{ item.date }}</strong>
                <span>{{ item.status === "Done" ? "Hoàn tất" : "Chờ khám" }}</span>
              </div>
              <div>
                <strong>{{ item.title }}</strong>
                <p>{{ item.summary }}</p>
              </div>
            </article>
          </section>

          <section class="audit-box" aria-label="Nhật ký truy cập thông tin cá nhân">
            <div class="audit-box-heading">
              <strong>Nhật ký truy cập hồ sơ</strong>
            </div>
            <p v-if="profileAccessAuditLoading">Đang tải nhật ký truy cập...</p>
            <p v-else-if="profileAccessAuditRows.length === 0">
              Chưa có lượt truy cập nào được ghi nhận gần đây cho hồ sơ này.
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
