<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { ArrowLeft, ChevronRight, Save, ShieldCheck } from "lucide-vue-next";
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
import { clinicOperationsClient } from "../services/clinicOperationsClient";

const route = useRoute();
const router = useRouter();
const loading = ref(false);
const errorMessage = ref("");
const patients = ref<Patient[]>([]);
const activeTab = ref<PatientProfileEditTab>("Thông tin");
const editStatus = ref("");
const editTone = ref<"success" | "danger">("success");
const saving = ref(false);
const coreForm = ref<UpdatePatientRequest | null>(null);
const insuranceForm = ref<UpdatePatientInsuranceRequest | null>(null);
const emergencyContactForm = ref<UpdatePatientEmergencyContactRequest | null>(null);
const medicalBackgroundForm = ref<UpdatePatientMedicalBackgroundRequest | null>(null);

const patientId = computed(() => String(route.params.patientId ?? ""));
const patient = computed(() => patients.value.find((item) => item.id === patientId.value) ?? null);
const draft = computed(() => (patient.value ? buildPatientProfileEditDraft(patient.value) : null));
const patientSensitiveAuditReason = "Quản trị phòng khám cập nhật thông tin hồ sơ bệnh nhân.";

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
  if (!patient.value || !coreForm.value) return;
  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatient(patient.value.id, coreForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editTone.value = "success";
    editStatus.value = "Đã lưu thông tin hành chính của bệnh nhân thành công.";
  } catch (error) {
    editTone.value = "danger";
    editStatus.value = error instanceof Error ? error.message : "Không lưu được hồ sơ bệnh nhân.";
  } finally {
    saving.value = false;
  }
}

async function saveInsuranceProfile() {
  if (!patient.value || !insuranceForm.value) return;
  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientInsurance(patient.value.id, insuranceForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editTone.value = "success";
    editStatus.value = "Đã cập nhật thông tin bảo hiểm y tế thành công.";
  } catch (error) {
    editTone.value = "danger";
    editStatus.value = error instanceof Error ? error.message : "Không lưu được thông tin bảo hiểm.";
  } finally {
    saving.value = false;
  }
}

async function saveEmergencyContactProfile() {
  if (!patient.value || !emergencyContactForm.value) return;
  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientEmergencyContact(patient.value.id, emergencyContactForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editTone.value = "success";
    editStatus.value = "Đã lưu thông tin người liên hệ khẩn cấp.";
  } catch (error) {
    editTone.value = "danger";
    editStatus.value = error instanceof Error ? error.message : "Không lưu được thông tin liên hệ khẩn cấp.";
  } finally {
    saving.value = false;
  }
}

async function saveMedicalBackgroundProfile() {
  if (!patient.value || !medicalBackgroundForm.value) return;
  saving.value = true;
  editStatus.value = "";
  try {
    const saved = await clinicOperationsClient.updatePatientMedicalBackground(patient.value.id, medicalBackgroundForm.value);
    patients.value = patients.value.map((item) => (item.id === saved.id ? saved : item));
    editTone.value = "success";
    editStatus.value = "Đã lưu tiền sử bệnh và thông tin dị ứng thành công.";
  } catch (error) {
    editTone.value = "danger";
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
  editStatus.value = "";
}

function goBackToPatients() {
  void router.push("/patients");
}

async function loadPatients() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listPatients();
    patients.value = result.items;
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
    <!-- Thanh điều hướng quay lại + Breadcrumb -->
    <nav class="subpage-nav" aria-label="Điều hướng trang con">
      <button class="back-btn" type="button" @click="goBackToPatients">
        <ArrowLeft :size="15" aria-hidden="true" />
        <span>Quay lại Hồ sơ Bệnh nhân</span>
      </button>
      <ol class="subpage-breadcrumb" aria-label="Đường dẫn">
        <li><RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li><RouterLink to="/patients">Hồ sơ Bệnh nhân</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li aria-current="page">{{ draft?.info.fullName || "Chỉnh sửa hồ sơ" }}</li>
      </ol>
    </nav>

    <StatePanel
      v-if="loading"
      title="Đang tải hồ sơ bệnh nhân..."
      description="Đang đồng bộ thông tin chi tiết của bệnh nhân."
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
      title="Không tìm thấy hồ sơ bệnh nhân"
      description="Vui lòng quay lại danh sách Hồ sơ Bệnh nhân để chọn một hồ sơ hợp lệ."
      tone="warning"
    />

    <template v-else>
      <header class="profile-edit-header">
        <div class="profile-avatar" aria-hidden="true">{{ draft.avatarInitial }}</div>
        <div>
          <p>Chỉnh sửa hồ sơ bệnh nhân</p>
          <h2 id="patient-profile-edit-title">{{ draft.info.fullName }}</h2>
          <div class="profile-tags">
            <StatusPill :label="draft.status" tone="info" />
            <span v-for="tag in draft.tags" :key="tag">{{ tag }}</span>
          </div>
        </div>
      </header>

      <section class="profile-edit-card" aria-label="Biểu mẫu chỉnh sửa hồ sơ bệnh nhân">
        <div class="edit-tabs" role="tablist" aria-label="Phân mục hồ sơ">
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
            <span>Họ và tên</span>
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
            <span>Trạng thái hồ sơ</span>
            <select v-model="coreForm.status">
              <option value="active">Đang theo dõi</option>
              <option value="inactive">Đã lưu trữ</option>
            </select>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Địa chỉ liên hệ</span>
            <input v-model="coreForm.address" autocomplete="street-address" />
          </label>
        </div>

        <div v-else-if="activeTab === 'Bảo hiểm' && insuranceForm" class="field-grid">
          <label class="profile-field">
            <span>Đơn vị bảo hiểm</span>
            <input v-model="insuranceForm.provider" autocomplete="off" placeholder="BHYT / Bảo Việt / PVI..." />
          </label>
          <label class="profile-field">
            <span>Mã thẻ / Số hợp đồng</span>
            <input v-model="insuranceForm.policyCode" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Ngày hết hạn</span>
            <input
              :value="insuranceForm.expiresAt ?? ''"
              type="date"
              @input="insuranceForm.expiresAt = ($event.target as HTMLInputElement).value || null"
            />
          </label>
          <label class="profile-field">
            <span>Gói quyền lợi</span>
            <input v-model="insuranceForm.plan" autocomplete="off" />
          </label>
          <label class="profile-field profile-field--wide">
            <span>Trạng thái xác minh</span>
            <select v-model="insuranceForm.verifyStatus">
              <option value="verified">Đã xác minh</option>
              <option value="pending">Đang chờ xác minh</option>
              <option value="not_verified">Chưa xác minh</option>
              <option value="expired">Đã hết hạn</option>
            </select>
          </label>
        </div>

        <div v-else-if="activeTab === 'Liên hệ khẩn' && emergencyContactForm" class="field-grid">
          <label class="profile-field">
            <span>Họ tên người liên hệ</span>
            <input v-model="emergencyContactForm.name" autocomplete="off" />
          </label>
          <label class="profile-field">
            <span>Mối quan hệ</span>
            <input v-model="emergencyContactForm.relationship" autocomplete="off" placeholder="Vợ/Chồng, Cha/Mẹ, Người thân..." />
          </label>
          <label class="profile-field">
            <span>Số điện thoại khẩn cấp</span>
            <input v-model="emergencyContactForm.phone" autocomplete="tel" />
          </label>
        </div>

        <div v-else-if="activeTab === 'Tiền sử' && medicalBackgroundForm" class="field-grid">
          <label class="profile-field profile-field--wide">
            <span>Bệnh lý mạn tính</span>
            <textarea v-model="medicalBackgroundForm.history.chronic" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Tiền sử phẫu thuật / thủ thuật</span>
            <textarea v-model="medicalBackgroundForm.history.surgeries" rows="3"></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Tiền sử bệnh gia đình</span>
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
            <span>Dị ứng môi trường / thời tiết</span>
            <textarea v-model="medicalBackgroundForm.allergies.environmental" rows="3"></textarea>
          </label>
        </div>
      </section>

      <section class="pii-note" aria-label="Lưu ý bảo mật dữ liệu y tế">
        <ShieldCheck :size="18" class="pii-icon" aria-hidden="true" />
        <div>
          <strong>Thông tin cá nhân và y khoa được bảo mật theo quy chuẩn phòng khám</strong>
          <p>Mọi thao tác chỉnh sửa bảo hiểm, liên hệ khẩn cấp, tiền sử và dị ứng đều được ghi nhận nhật ký truy cập.</p>
        </div>
      </section>

      <StatePanel v-if="editStatus" :title="editStatus" :tone="editTone" />

      <footer class="edit-actions">
        <RouterLink to="/patients" class="secondary-action">Hủy bỏ</RouterLink>
        <button
          type="button"
          class="primary-action"
          :disabled="
            saving ||
            (!coreForm && activeTab === 'Thông tin') ||
            (!insuranceForm && activeTab === 'Bảo hiểm') ||
            (!emergencyContactForm && activeTab === 'Liên hệ khẩn') ||
            (!medicalBackgroundForm && (activeTab === 'Tiền sử' || activeTab === 'Dị ứng'))
          "
          @click="saveActiveSection"
        >
          <Save :size="15" aria-hidden="true" />
          <span>{{ saving ? "Đang lưu..." : "Lưu thay đổi" }}</span>
        </button>
      </footer>
    </template>
  </section>
</template>

<style scoped>
.patient-profile-edit-page {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.subpage-nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.back-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.back-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.subpage-breadcrumb {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  color: #64748B;
  font-size: 12.5px;
}

.subpage-breadcrumb a {
  color: #0D9488;
  font-weight: 600;
}

.subpage-breadcrumb li[aria-current="page"] {
  color: #0F172A;
  font-weight: 600;
}

.profile-edit-header,
.profile-edit-card,
.pii-note {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.profile-edit-header {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: 16px;
  padding: 20px 24px;
}

.profile-avatar {
  width: 60px;
  height: 60px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 22px;
  font-weight: 800;
}

.profile-edit-header p,
.pii-note p {
  margin: 0;
  color: #475569;
  font-size: 12.5px;
  line-height: 18px;
}

.profile-edit-header h2 {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 22px;
  font-weight: 800;
  line-height: 28px;
}

.profile-tags {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-top: 8px;
}

.profile-tags span {
  border-radius: 999px;
  padding: 4px 10px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.profile-edit-card {
  display: grid;
  gap: 18px;
  padding: 20px 24px;
}

.edit-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  padding-bottom: 12px;
  border-bottom: 1px solid #F1F5F9;
}

.edit-tab {
  min-height: 38px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.edit-tab--active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.field-grid {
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

.profile-field span {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.profile-field input,
.profile-field select,
.profile-field textarea {
  min-width: 0;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  resize: vertical;
}

.pii-note {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 14px 18px;
  background: #F0FDFA;
  border-color: #99F6E4;
}

.pii-icon {
  color: #0D9488;
  flex: 0 0 auto;
  margin-top: 2px;
}

.pii-note strong {
  display: block;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  margin-bottom: 2px;
}

.edit-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.primary-action,
.secondary-action {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 18px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.primary-action {
  border: 0;
  background: #0D9488;
  color: #FFFFFF;
}

.primary-action:hover:not(:disabled) {
  background: #0F766E;
}

.primary-action:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}

.secondary-action {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  text-decoration: none;
}

@media (max-width: 760px) {
  .profile-edit-header,
  .field-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .edit-actions {
    display: grid;
  }
}
</style>
