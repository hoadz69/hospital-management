<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type {
  Patient,
  UpdatePatientEmergencyContactRequest,
  UpdatePatientInsuranceRequest,
  UpdatePatientMedicalBackgroundRequest,
  UpdatePatientRequest
} from "@clinic-saas/shared-types";
import { StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildPatientProfileEditDraft,
  patientProfileEditTabs,
  type PatientProfileEditTab
} from "../components/patientProfileEditModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

const route = useRoute();
const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const patients = ref<Patient[]>([]);
const activeTab = ref<PatientProfileEditTab>("Thông tin");
const editStatus = ref("");
const saving = ref(false);
const coreForm = ref<UpdatePatientRequest | null>(null);
const insuranceForm = ref<UpdatePatientInsuranceRequest | null>(null);
const emergencyContactForm = ref<UpdatePatientEmergencyContactRequest | null>(null);
const medicalBackgroundForm = ref<UpdatePatientMedicalBackgroundRequest | null>(null);

const patientId = computed(() => String(route.params.patientId ?? ""));
const patient = computed(() => patients.value.find((item) => item.id === patientId.value) ?? null);
const draft = computed(() => (patient.value ? buildPatientProfileEditDraft(patient.value) : null));
const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));
const patientSensitiveAuditReason = "Clinic Admin cập nhật field PII bệnh nhân từ màn hình hồ sơ.";
type PatientProfileEditActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const profileEditActionDraft = ref<PatientProfileEditActionDraft | null>(null);

function buildCoreForm(patientRecord: Patient): UpdatePatientRequest {
  return {
    fullName: patientRecord.fullName,
    gender: patientRecord.gender,
    dateOfBirth: patientRecord.dateOfBirth.slice(0, 10),
    phone: patientRecord.phone,
    email: patientRecord.email,
    address: patientRecord.address,
    status: patientRecord.status
  };
}

function buildInsuranceForm(patientRecord: Patient): UpdatePatientInsuranceRequest {
  return {
    provider: patientRecord.insurance.provider,
    policyCode: patientRecord.insurance.policyCode,
    expiresAt: patientRecord.insurance.expiresAt ? patientRecord.insurance.expiresAt.slice(0, 10) : null,
    plan: patientRecord.insurance.plan,
    verifyStatus: patientRecord.insurance.verifyStatus,
    auditReason: patientSensitiveAuditReason
  };
}

function buildEmergencyContactForm(patientRecord: Patient): UpdatePatientEmergencyContactRequest {
  return {
    name: patientRecord.emergencyContact.name,
    relationship: patientRecord.emergencyContact.relationship,
    phone: patientRecord.emergencyContact.phone,
    auditReason: patientSensitiveAuditReason
  };
}

function buildMedicalBackgroundForm(patientRecord: Patient): UpdatePatientMedicalBackgroundRequest {
  return {
    history: { ...patientRecord.medicalBackground.history },
    allergies: { ...patientRecord.medicalBackground.allergies },
    auditReason: patientSensitiveAuditReason
  };
}

async function saveCoreProfile() {
  if (!patient.value || !coreForm.value) {
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatient(patient.value.id, coreForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editStatus.value =
      "Đã lưu thông tin cơ bản qua Customer patient update API.";
  } catch (error) {
    editStatus.value = error instanceof Error ? error.message : "Không lưu được hồ sơ bệnh nhân.";
  } finally {
    saving.value = false;
  }
}

async function saveInsuranceProfile() {
  if (!patient.value || !insuranceForm.value) {
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientInsurance(patient.value.id, insuranceForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editStatus.value =
      "Đã lưu bảo hiểm qua Customer patient insurance API với audit reason cho field PII.";
  } catch (error) {
    editStatus.value = error instanceof Error ? error.message : "Không lưu được thông tin bảo hiểm.";
  } finally {
    saving.value = false;
  }
}

async function saveEmergencyContactProfile() {
  if (!patient.value || !emergencyContactForm.value) {
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientEmergencyContact(patient.value.id, emergencyContactForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editStatus.value =
      "Đã lưu liên hệ khẩn qua Customer patient emergency contact API với audit reason cho field PII.";
  } catch (error) {
    editStatus.value = error instanceof Error ? error.message : "Không lưu được liên hệ khẩn.";
  } finally {
    saving.value = false;
  }
}

async function saveMedicalBackgroundProfile() {
  if (!patient.value || !medicalBackgroundForm.value) {
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientMedicalBackground(patient.value.id, medicalBackgroundForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editStatus.value =
      "Đã lưu tiền sử và dị ứng qua Customer patient medical-background API với audit reason cho field PII.";
  } catch (error) {
    editStatus.value = error instanceof Error ? error.message : "Không lưu được tiền sử và dị ứng.";
  } finally {
    saving.value = false;
  }
}

function saveActiveSection() {
  if (activeTab.value === "Bảo hiểm") {
    void saveInsuranceProfile();
    return;
  }

  if (activeTab.value === "Liên hệ khẩn") {
    void saveEmergencyContactProfile();
    return;
  }

  if (activeTab.value === "Tiền sử" || activeTab.value === "Dị ứng") {
    void saveMedicalBackgroundProfile();
    return;
  }

  void saveCoreProfile();
}

function selectProfileEditTab(tab: PatientProfileEditTab) {
  activeTab.value = tab;
  profileEditActionDraft.value = {
    title: `${tab} edit draft`,
    detail:
      tab === "Thông tin"
        ? "Dang chinh sua core patient profile qua Customer patient update API hien co."
        : `${tab}: form nhay sang field nhay cam/PII va se gui audit reason khi bam Luu.`,
    backendScope:
      tab === "Thông tin"
        ? "Patient profile history/versioning va audit read-model van la backend slice sau."
        : "PII audit viewer, attachment evidence, insurer verification va granular permission policy van la backend/provider slice sau."
  };
}

function recordCancelAction() {
  editStatus.value =
    "Hủy chỉnh sửa cục bộ và quay về danh sách bệnh nhân.";
}

async function loadPatients() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listPatients();
    patients.value = result.items;
    dataSource.value = result.source;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được hồ sơ bệnh nhân.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadPatients);

watch(
  patient,
  (patientRecord) => {
    coreForm.value = patientRecord ? buildCoreForm(patientRecord) : null;
    insuranceForm.value = patientRecord ? buildInsuranceForm(patientRecord) : null;
    emergencyContactForm.value = patientRecord ? buildEmergencyContactForm(patientRecord) : null;
    medicalBackgroundForm.value = patientRecord ? buildMedicalBackgroundForm(patientRecord) : null;
  },
  { immediate: true }
);
</script>

<template>
  <section class="patient-profile-edit-page" aria-labelledby="patient-profile-edit-title">
    <StatePanel
      v-if="loading"
      title="Đang tải hồ sơ bệnh nhân"
      description="Đang đọc danh sách bệnh nhân hiện có để dựng form chỉnh sửa."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được hồ sơ bệnh nhân"
      :description="errorMessage"
      tone="danger"
    />

    <StatePanel
      v-else-if="!draft"
      title="Không tìm thấy bệnh nhân"
      :description="`Không có patient id ${patientId} trong danh sách hiện tại.`"
      tone="danger"
    />

    <template v-else>
      <header class="profile-edit-header">
        <div class="profile-avatar" aria-hidden="true">{{ draft.avatarInitial }}</div>
        <div>
          <p>Patient profile edit</p>
          <h2 id="patient-profile-edit-title">{{ draft.info.fullName }}</h2>
          <div class="profile-tags">
            <StatusPill :label="draft.status" tone="info" />
            <StatusPill :label="dataSourceLabel" tone="info" />
            <span v-for="tag in draft.tags" :key="tag">{{ tag }}</span>
          </div>
        </div>
      </header>

      <section class="profile-edit-card" aria-label="Patient profile tabs form">
        <div class="edit-tabs" role="tablist" aria-label="Patient full profile edit tabs">
          <button
            v-for="tab in patientProfileEditTabs"
            :key="tab"
            type="button"
            role="tab"
            :aria-selected="activeTab === tab"
            class="edit-tab"
            :class="{ 'edit-tab--active': activeTab === tab }"
            @click="selectProfileEditTab(tab)"
          >
            {{ tab }}
          </button>
        </div>

        <div v-if="activeTab === 'Thông tin' && coreForm" class="field-grid">
          <label class="profile-field">
            <span>Họ tên</span>
            <input v-model="coreForm.fullName" autocomplete="name" />
          </label>
          <label class="profile-field">
            <span>Số điện thoại</span>
            <input v-model="coreForm.phone" autocomplete="tel" />
          </label>
          <label class="profile-field">
            <span>Email</span>
            <input v-model="coreForm.email" autocomplete="email" />
          </label>
          <label class="profile-field">
            <span>Ngày sinh</span>
            <input v-model="coreForm.dateOfBirth" type="date" />
          </label>
          <label class="profile-field">
            <span>Giới tính</span>
            <select v-model="coreForm.gender">
              <option value="female">Nữ</option>
              <option value="male">Nam</option>
              <option value="other">Khác</option>
            </select>
          </label>
          <label class="profile-field">
            <span>Trạng thái</span>
            <select v-model="coreForm.status">
              <option value="active">Active</option>
              <option value="inactive">Inactive</option>
            </select>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Địa chỉ</span>
            <input v-model="coreForm.address" autocomplete="street-address" />
          </label>
        </div>

        <div v-else-if="activeTab === 'Bảo hiểm' && insuranceForm" class="field-grid">
          <label class="profile-field">
            <span>Provider</span>
            <input v-model="insuranceForm.provider" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Policy code</span>
            <input v-model="insuranceForm.policyCode" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Expires at</span>
            <input
              :value="insuranceForm.expiresAt ?? ''"
              type="date"
              @input="insuranceForm.expiresAt = ($event.target as HTMLInputElement).value || null"
            />
          </label>
          <label class="profile-field">
            <span>Plan</span>
            <input v-model="insuranceForm.plan" autocomplete="off" />
          </label>
          <label class="profile-field profile-field--wide">
            <span>Verify status</span>
            <input v-model="insuranceForm.verifyStatus" autocomplete="off" />
          </label>
        </div>

        <div v-else-if="activeTab === 'Liên hệ khẩn' && emergencyContactForm" class="field-grid">
          <label class="profile-field">
            <span>Tên liên hệ</span>
            <input v-model="emergencyContactForm.name" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Mối quan hệ</span>
            <input v-model="emergencyContactForm.relationship" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Số điện thoại</span>
            <input v-model="emergencyContactForm.phone" autocomplete="tel" />
          </label>
        </div>

        <div v-else-if="activeTab === 'Tiền sử' && medicalBackgroundForm" class="field-grid">
          <label class="profile-field profile-field--wide">
            <span>Bệnh mạn tính</span>
            <textarea v-model="medicalBackgroundForm.history.chronic" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Phẫu thuật/thủ thuật</span>
            <textarea v-model="medicalBackgroundForm.history.surgeries" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Tiền sử gia đình</span>
            <textarea v-model="medicalBackgroundForm.history.family" rows="3"></textarea>
          </label>
        </div>

        <div v-else-if="medicalBackgroundForm" class="field-grid">
          <label class="profile-field profile-field--wide">
            <span>Dị ứng thuốc</span>
            <textarea v-model="medicalBackgroundForm.allergies.drug" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Dị ứng thực phẩm</span>
            <textarea v-model="medicalBackgroundForm.allergies.food" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Dị ứng môi trường</span>
            <textarea v-model="medicalBackgroundForm.allergies.environmental" rows="3"></textarea>
          </label>
        </div>
      </section>

      <section
        v-if="profileEditActionDraft"
        class="profile-edit-action-draft-card"
        aria-labelledby="profile-edit-action-draft-title"
      >
        <p>Local profile draft</p>
        <h2 id="profile-edit-action-draft-title">{{ profileEditActionDraft.title }}</h2>
        <span>{{ profileEditActionDraft.detail }}</span>
        <small>{{ profileEditActionDraft.backendScope }}</small>
      </section>

      <section class="pii-note" aria-label="PII audit note">
        <strong>Thông tin được mã hóa. Mỗi truy cập được ghi audit log.</strong>
        <p>Thông tin bảo hiểm, liên hệ khẩn, tiền sử và dị ứng gửi kèm audit reason khi lưu qua Customer patient API.</p>
      </section>

      <footer class="edit-actions">
        <RouterLink to="/patients" class="secondary-action" @click="recordCancelAction">Hủy</RouterLink>
        <button
          type="button"
          :disabled="
            saving
              || (!coreForm && activeTab === 'Thông tin')
              || (!insuranceForm && activeTab === 'Bảo hiểm')
              || (!emergencyContactForm && activeTab === 'Liên hệ khẩn')
              || (!medicalBackgroundForm && (activeTab === 'Tiền sử' || activeTab === 'Dị ứng'))
          "
          @click="saveActiveSection"
        >
          {{ saving ? "Đang lưu" : "Lưu" }}
        </button>
      </footer>

      <p v-if="editStatus" class="edit-status" role="status" aria-live="polite">
        {{ editStatus }}
      </p>
    </template>
  </section>
</template>

<style scoped>
.patient-profile-edit-page {
  min-width: 0;
  display: grid;
  gap: var(--space-4);
}

.profile-edit-header,
.profile-edit-card,
.profile-edit-action-draft-card,
.pii-note,
.edit-status {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.profile-edit-header {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: var(--space-4);
  padding: 20px 24px;
}

.profile-avatar {
  width: 64px;
  height: 64px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-muted));
  color: var(--color-brand-primary);
  font-size: 24px;
  font-weight: 900;
}

.profile-edit-header p,
.pii-note p,
.profile-tags span,
.profile-field span,
.contact-card span {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.profile-edit-header h2 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 900;
  line-height: 32px;
}

.profile-tags {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 8px;
}

.profile-tags span {
  border-radius: var(--radius-pill);
  padding: 4px 8px;
  background: var(--color-surface-muted);
}

.profile-edit-card {
  display: grid;
  gap: var(--space-4);
  padding: 20px 24px;
}

.profile-edit-action-draft-card {
  display: grid;
  gap: 6px;
  padding: 10px 12px;
  border-color: color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.profile-edit-action-draft-card p,
.profile-edit-action-draft-card h2,
.profile-edit-action-draft-card span,
.profile-edit-action-draft-card small {
  margin: 0;
}

.profile-edit-action-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 800;
  letter-spacing: 0;
  text-transform: uppercase;
}

.profile-edit-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.profile-edit-action-draft-card span,
.profile-edit-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.edit-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.edit-tab {
  min-height: 38px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 800;
  cursor: pointer;
}

.edit-tab--active {
  border-color: color-mix(in srgb, var(--color-brand-primary) 32%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  color: var(--color-brand-primary);
}

.field-grid,
.contacts-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.profile-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.profile-field--wide {
  grid-column: 1 / -1;
}

.profile-field input,
.profile-field select,
.profile-field textarea {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  resize: vertical;
}

.profile-field select {
  appearance: auto;
}

.contact-card {
  min-width: 0;
  display: grid;
  gap: 6px;
  border-radius: 8px;
  padding: 14px;
  background: var(--color-surface-muted);
}

.contact-card strong,
.pii-note strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
}

.pii-note {
  display: grid;
  gap: 4px;
  padding: 14px 16px;
}

.edit-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.edit-actions button,
.secondary-action {
  min-height: 40px;
  border: 0;
  border-radius: 8px;
  padding: 0 16px;
  font: inherit;
  font-size: 13px;
  font-weight: 900;
  cursor: pointer;
}

.edit-actions button {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.edit-actions button:disabled {
  cursor: not-allowed;
  opacity: 0.64;
}

.secondary-action {
  display: inline-flex;
  align-items: center;
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  text-decoration: none;
}

.edit-tab:focus-visible,
.edit-actions button:focus-visible,
.secondary-action:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

.edit-status {
  margin: 0;
  padding: 10px 12px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

@media (max-width: 760px) {
  .profile-edit-header,
  .profile-edit-card,
  .profile-edit-action-draft-card,
  .pii-note,
  .edit-status {
    border-radius: 10px;
  }

  .profile-edit-header {
    grid-template-columns: minmax(0, 1fr);
    padding: 18px 16px;
  }

  .field-grid,
  .contacts-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .profile-edit-card {
    padding: 18px 16px;
  }

  .edit-actions {
    display: grid;
  }

  .edit-actions button,
  .secondary-action {
    justify-content: center;
  }
}
</style>
