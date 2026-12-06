<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import {
  AlertTriangle,
  ArrowLeft,
  ChevronDown,
  ChevronRight,
  Lock,
  Save,
  ShieldCheck
} from "lucide-vue-next";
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
import {
  calculateAgeVn,
  formatAllergyItems,
  formatIsoToDateVnInput,
  getVietnameseNameInitials,
  parseDateVnToIso
} from "../utils/vietnameseName";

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
const dobVnInput = ref("");
const insuranceExpiryVnInput = ref("");

const patientId = computed(() => String(route.params.patientId ?? ""));
const patient = computed(() => patients.value.find((item) => item.id === patientId.value) ?? null);
const draft = computed(() => (patient.value ? buildPatientProfileEditDraft(patient.value) : null));
const displayFullName = computed(() => coreForm.value?.fullName.trim() || draft.value?.info.fullName || "");
const displayInitials = computed(() => getVietnameseNameInitials(displayFullName.value));

const liveAllergyItems = computed(() =>
  formatAllergyItems(medicalBackgroundForm.value?.allergies ?? patient.value?.medicalBackground.allergies)
);
const hasLiveAllergies = computed(() => liveAllergyItems.value.length > 0);

const dobParsedIso = computed(() => parseDateVnToIso(dobVnInput.value));
const dobHelperText = computed(() => {
  const raw = dobVnInput.value.trim();
  if (!raw) return "Định dạng Ngày/Tháng/Năm (VD: 12/11/1995)";
  if (!dobParsedIso.value) return "Vui lòng nhập đúng định dạng DD/MM/YYYY (VD: 12/11/1995)";
  const age = calculateAgeVn(dobParsedIso.value);
  return age !== null ? `Hợp lệ · ${age} tuổi` : "Ngày sinh hợp lệ";
});
const dobHasError = computed(() => dobVnInput.value.trim().length > 0 && !dobParsedIso.value);

const insuranceExpiryParsedIso = computed(() => parseDateVnToIso(insuranceExpiryVnInput.value));
const insuranceExpiryHelperText = computed(() => {
  const raw = insuranceExpiryVnInput.value.trim();
  if (!raw) return "Định dạng Ngày/Tháng/Năm (VD: 31/12/2027)";
  if (!insuranceExpiryParsedIso.value) return "Vui lòng nhập đúng định dạng DD/MM/YYYY";
  return "Ngày hết hạn hợp lệ";
});
const insuranceExpiryHasError = computed(
  () => insuranceExpiryVnInput.value.trim().length > 0 && !insuranceExpiryParsedIso.value
);

const updateNoteReason = "Quản trị phòng khám cập nhật thông tin hồ sơ bệnh nhân.";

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
    auditReason: updateNoteReason
  };
}

function buildEmergencyContactForm(patientRecord: Patient): UpdatePatientEmergencyContactRequest {
  return {
    name: patientRecord.emergencyContact.name,
    relationship: patientRecord.emergencyContact.relationship,
    phone: patientRecord.emergencyContact.phone,
    auditReason: updateNoteReason
  };
}

function buildMedicalBackgroundForm(patientRecord: Patient): UpdatePatientMedicalBackgroundRequest {
  return {
    history: { ...patientRecord.medicalBackground.history },
    allergies: { ...patientRecord.medicalBackground.allergies },
    auditReason: updateNoteReason
  };
}

async function saveCoreProfile() {
  if (!patient.value || !coreForm.value) return;
  const isoDob = parseDateVnToIso(dobVnInput.value);
  if (!isoDob) {
    editTone.value = "danger";
    editStatus.value = "Ngày sinh không hợp lệ. Vui lòng nhập theo định dạng DD/MM/YYYY (ví dụ 12/11/1995).";
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const payload: UpdatePatientRequest = {
      ...coreForm.value,
      dateOfBirth: isoDob
    };
    const saved = await clinicOperationsClient.updatePatient(patient.value.id, payload);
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
  const rawExpiry = insuranceExpiryVnInput.value.trim();
  const isoExpiry = rawExpiry ? parseDateVnToIso(rawExpiry) : null;
  if (rawExpiry && !isoExpiry) {
    editTone.value = "danger";
    editStatus.value = "Ngày hết hạn bảo hiểm không hợp lệ. Vui lòng nhập theo định dạng DD/MM/YYYY.";
    return;
  }

  saving.value = true;
  editStatus.value = "";
  try {
    const payload: UpdatePatientInsuranceRequest = {
      ...insuranceForm.value,
      expiresAt: isoExpiry
    };
    const saved = await clinicOperationsClient.updatePatientInsurance(patient.value.id, payload);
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
    dobVnInput.value = patientRecord ? formatIsoToDateVnInput(patientRecord.dateOfBirth) : "";
    insuranceExpiryVnInput.value = patientRecord?.insurance.expiresAt
      ? formatIsoToDateVnInput(patientRecord.insurance.expiresAt)
      : "";
  },
  { immediate: true }
);
</script>

<template>
  <section class="patient-profile-edit-page" aria-labelledby="patient-profile-edit-title">
    <!-- Thanh điều hướng phụ gọn (ẩn breadcrumb thừa trên Mobile) -->
    <nav class="subpage-nav" aria-label="Điều hướng trang con">
      <button class="back-btn" type="button" @click="goBackToPatients">
        <ArrowLeft :size="15" aria-hidden="true" />
        <span>Quay lại Danh sách Bệnh nhân</span>
      </button>
      <ol class="subpage-breadcrumb" aria-label="Đường dẫn">
        <li><RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li><RouterLink to="/patients">Hồ sơ Bệnh nhân</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li aria-current="page">{{ displayFullName || "Hồ sơ bệnh nhân" }}</li>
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
      <!-- Header hồ sơ gọn (không lặp chữ "Chỉnh sửa hồ sơ bệnh nhân") -->
      <header class="profile-edit-header">
        <div class="profile-avatar" aria-hidden="true">{{ displayInitials }}</div>
        <div class="profile-header-copy">
          <h2 id="patient-profile-edit-title">{{ displayFullName }}</h2>
          <div class="profile-tags">
            <StatusPill
              :label="coreForm?.status === 'inactive' ? 'Đã lưu trữ' : 'Đang theo dõi'"
              :tone="coreForm?.status === 'inactive' ? 'neutral' : 'success'"
              dot
            />
            <span v-for="tag in draft.tags" :key="tag" class="meta-chip tabular-num">{{ tag }}</span>
          </div>
        </div>
      </header>

      <!-- Banner Cảnh báo Dị ứng luôn hiển thị ở mọi tab, cập nhật realtime -->
      <section
        v-if="hasLiveAllergies"
        class="allergy-banner allergy-banner--danger"
        role="alert"
        aria-label="Cảnh báo dị ứng bệnh nhân"
      >
        <div class="allergy-banner-main">
          <AlertTriangle :size="19" class="allergy-banner-icon" aria-hidden="true" />
          <div class="allergy-banner-copy">
            <strong>Cảnh báo dị ứng cần lưu ý</strong>
            <div class="allergy-pill-list">
              <span v-for="item in liveAllergyItems" :key="item.key" class="allergy-pill">
                <b>{{ item.label }}:</b> {{ item.value }}
              </span>
            </div>
          </div>
        </div>
        <button
          v-if="activeTab !== 'Dị ứng'"
          type="button"
          class="allergy-banner-btn allergy-banner-btn--danger"
          @click="selectProfileEditTab('Dị ứng')"
        >
          Cập nhật dị ứng
        </button>
      </section>

      <section
        v-else
        class="allergy-banner allergy-banner--safe"
        aria-label="Trạng thái dị ứng bệnh nhân"
      >
        <div class="allergy-banner-main">
          <ShieldCheck :size="18" class="allergy-banner-icon" aria-hidden="true" />
          <div class="allergy-banner-copy">
            <strong>Chưa ghi nhận dị ứng thuốc hoặc thực phẩm</strong>
            <span>Bác sĩ và điều dưỡng nên xác nhận lại tiền sử dị ứng trước khi kê đơn.</span>
          </div>
        </div>
        <button
          v-if="activeTab !== 'Dị ứng'"
          type="button"
          class="allergy-banner-btn allergy-banner-btn--safe"
          @click="selectProfileEditTab('Dị ứng')"
        >
          Ghi nhận dị ứng
        </button>
      </section>

      <!-- Khối Form 5 Tab -->
      <section class="profile-edit-card" aria-label="Biểu mẫu chỉnh sửa hồ sơ bệnh nhân">
        <div class="edit-tabs-scroll">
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
              <span>{{ tab }}</span>
              <span
                v-if="tab === 'Dị ứng' && hasLiveAllergies"
                class="tab-alert-dot"
                title="Có cảnh báo dị ứng"
                aria-hidden="true"
              ></span>
            </button>
          </div>
        </div>

        <!-- Tab 1: Thông tin -->
        <div v-if="activeTab === 'Thông tin' && coreForm" class="field-grid">
          <label class="profile-field">
            <span>Họ và tên *</span>
            <input v-model="coreForm.fullName" autocomplete="name" placeholder="Nhập họ và tên đầy đủ" />
          </label>
          <label class="profile-field">
            <span>Số điện thoại *</span>
            <input v-model="coreForm.phone" autocomplete="tel" placeholder="0901 234 567" class="tabular-num" />
          </label>
          <label class="profile-field">
            <span>Email</span>
            <input v-model="coreForm.email" type="email" autocomplete="email" placeholder="benhnhan@email.com" />
          </label>
          <label class="profile-field">
            <span>Ngày sinh (DD/MM/YYYY)</span>
            <input
              v-model="dobVnInput"
              type="text"
              inputmode="numeric"
              placeholder="DD/MM/YYYY (VD: 12/11/1995)"
              class="tabular-num"
              :class="{ 'input-error': dobHasError }"
            />
            <small
              class="date-preview-hint tabular-num"
              :class="{ 'date-preview-hint--error': dobHasError }"
            >
              {{ dobHelperText }}
            </small>
          </label>
          <label class="profile-field">
            <span>Giới tính</span>
            <div class="select-wrap">
              <select v-model="coreForm.gender">
                <option value="female">Nữ</option>
                <option value="male">Nam</option>
                <option value="other">Khác</option>
              </select>
              <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
            </div>
          </label>
          <label class="profile-field">
            <span>Trạng thái hồ sơ</span>
            <div class="select-wrap">
              <select v-model="coreForm.status">
                <option value="active">Đang theo dõi</option>
                <option value="inactive">Đã lưu trữ</option>
              </select>
              <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
            </div>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Địa chỉ liên hệ</span>
            <input v-model="coreForm.address" autocomplete="street-address" placeholder="Số nhà, đường, quận/huyện, thành phố" />
          </label>
        </div>

        <!-- Tab 2: Bảo hiểm -->
        <div v-else-if="activeTab === 'Bảo hiểm' && insuranceForm" class="field-grid">
          <label class="profile-field">
            <span>Đơn vị bảo hiểm</span>
            <input v-model="insuranceForm.provider" autocomplete="off" placeholder="BHYT / Bảo Việt / PVI..." />
          </label>
          <label class="profile-field">
            <span>Mã thẻ / Số hợp đồng</span>
            <input v-model="insuranceForm.policyCode" autocomplete="off" class="tabular-num" placeholder="Nhập mã thẻ bảo hiểm" />
          </label>
          <label class="profile-field">
            <span>Ngày hết hạn (DD/MM/YYYY)</span>
            <input
              v-model="insuranceExpiryVnInput"
              type="text"
              inputmode="numeric"
              placeholder="DD/MM/YYYY (VD: 31/12/2027)"
              class="tabular-num"
              :class="{ 'input-error': insuranceExpiryHasError }"
            />
            <small
              class="date-preview-hint tabular-num"
              :class="{ 'date-preview-hint--error': insuranceExpiryHasError }"
            >
              {{ insuranceExpiryHelperText }}
            </small>
          </label>
          <label class="profile-field">
            <span>Gói quyền lợi</span>
            <input v-model="insuranceForm.plan" autocomplete="off" placeholder="Gói tiêu chuẩn / Nội trú / Ngoại trú" />
          </label>
          <label class="profile-field profile-field--wide">
            <span>Trạng thái xác minh</span>
            <div class="select-wrap">
              <select v-model="insuranceForm.verifyStatus">
                <option value="verified">Đã xác minh</option>
                <option value="pending">Đang chờ xác minh</option>
                <option value="not_verified">Chưa xác minh</option>
                <option value="expired">Đã hết hạn</option>
              </select>
              <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
            </div>
          </label>
        </div>

        <!-- Tab 3: Liên hệ khẩn -->
        <div v-else-if="activeTab === 'Liên hệ khẩn' && emergencyContactForm" class="field-grid">
          <label class="profile-field">
            <span>Họ tên người liên hệ</span>
            <input v-model="emergencyContactForm.name" autocomplete="off" placeholder="Nhập họ tên người thân" />
          </label>
          <label class="profile-field">
            <span>Mối quan hệ</span>
            <input
              v-model="emergencyContactForm.relationship"
              autocomplete="off"
              placeholder="Vợ/Chồng, Cha/Mẹ, Con cái..."
            />
          </label>
          <label class="profile-field">
            <span>Số điện thoại khẩn cấp</span>
            <input v-model="emergencyContactForm.phone" autocomplete="tel" class="tabular-num" placeholder="0901 000 222" />
          </label>
        </div>

        <!-- Tab 4: Tiền sử -->
        <div v-else-if="activeTab === 'Tiền sử' && medicalBackgroundForm" class="field-grid">
          <label class="profile-field profile-field--wide">
            <span>Bệnh lý mạn tính</span>
            <textarea
              v-model="medicalBackgroundForm.history.chronic"
              rows="3"
              placeholder="Ví dụ: Tăng huyết áp, đái tháo đường týp 2, hen phế quản..."
            ></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Tiền sử phẫu thuật / thủ thuật</span>
            <textarea
              v-model="medicalBackgroundForm.history.surgeries"
              rows="3"
              placeholder="Ghi rõ tên phẫu thuật và năm thực hiện (nếu có)..."
            ></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Tiền sử bệnh gia đình</span>
            <textarea
              v-model="medicalBackgroundForm.history.family"
              rows="3"
              placeholder="Ví dụ: Bệnh tim mạch, tiểu đường, ung thư ở người thân..."
            ></textarea>
          </label>
        </div>

        <!-- Tab 5: Dị ứng -->
        <div v-else-if="medicalBackgroundForm" class="field-grid">
          <label class="profile-field profile-field--wide">
            <span>Dị ứng thuốc</span>
            <textarea
              v-model="medicalBackgroundForm.allergies.drug"
              rows="3"
              placeholder="Ví dụ: Penicillin, Aspirin, NSAID... (để trống nếu không có)"
            ></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Dị ứng thực phẩm</span>
            <textarea
              v-model="medicalBackgroundForm.allergies.food"
              rows="3"
              placeholder="Ví dụ: Hải sản, đậu phộng, sữa bò..."
            ></textarea>
          </label>
          <label class="profile-field profile-field--wide">
            <span>Dị ứng môi trường / thời tiết</span>
            <textarea
              v-model="medicalBackgroundForm.allergies.environmental"
              rows="3"
              placeholder="Ví dụ: Phấn hoa, lông thú cưng, bụi mịn..."
            ></textarea>
          </label>
        </div>
      </section>

      <section class="security-note" aria-label="Lưu ý bảo mật dữ liệu y tế">
        <Lock :size="16" class="security-icon" aria-hidden="true" />
        <p>
          Mọi thay đổi về thông tin cá nhân, bảo hiểm và tiền sử y khoa đều được bảo mật và lưu lịch sử chỉnh sửa theo quy chuẩn phòng khám.
        </p>
      </section>

      <StatePanel v-if="editStatus" :title="editStatus" :tone="editTone" />

      <!-- Thanh hành động tĩnh ở cuối biểu mẫu (không đè lên trường nhập liệu) -->
      <footer class="edit-actions-footer">
        <span class="footer-context-label">
          Đang chỉnh sửa mục: <strong>{{ activeTab }}</strong>
        </span>
        <div class="footer-btn-group">
          <RouterLink to="/patients" class="secondary-action">Hủy</RouterLink>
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
        </div>
      </footer>
    </template>
  </section>
</template>

<style scoped>
.patient-profile-edit-page {
  min-width: 0;
  display: grid;
  gap: 16px;
  padding-bottom: 12px;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

.subpage-nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.back-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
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
  text-decoration: none;
}

.subpage-breadcrumb a:hover {
  text-decoration: underline;
}

.subpage-breadcrumb li[aria-current="page"] {
  color: #0F172A;
  font-weight: 600;
}

.profile-edit-header,
.profile-edit-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.profile-edit-header {
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 16px 20px;
}

.profile-avatar {
  width: 52px;
  height: 52px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: linear-gradient(135deg, #CCFBF1, #99F6E4);
  color: #0F766E;
  font-size: 17px;
  font-weight: 700;
}

.profile-header-copy {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.profile-header-copy h2 {
  margin: 0;
  color: #0F172A;
  font-size: 20px;
  font-weight: 700;
  line-height: 27px;
}

.profile-tags {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.meta-chip {
  border-radius: 999px;
  padding: 3px 10px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

/* Prominent Allergy Warning Banner */
.allergy-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border-radius: 14px;
  padding: 13px 16px;
}

.allergy-banner--danger {
  border: 1px solid #FECACA;
  border-left: 4px solid #DC2626;
  background: #FEF2F2;
  color: #991B1B;
}

.allergy-banner--safe {
  border: 1px solid #A7F3D0;
  border-left: 4px solid #059669;
  background: #ECFDF5;
  color: #065F46;
}

.allergy-banner-main {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  min-width: 0;
  flex: 1 1 280px;
}

.allergy-banner-icon {
  flex: 0 0 auto;
  margin-top: 2px;
}

.allergy-banner-copy {
  min-width: 0;
  display: grid;
  gap: 5px;
}

.allergy-banner-copy strong {
  font-size: 13.5px;
  font-weight: 700;
  line-height: 19px;
}

.allergy-banner-copy > span {
  font-size: 12.5px;
  line-height: 18px;
  opacity: 0.9;
}

.allergy-pill-list {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.allergy-pill {
  border-radius: 999px;
  padding: 3px 10px;
  background: #FFFFFF;
  border: 1px solid #FECACA;
  color: #991B1B;
  font-size: 12px;
  font-weight: 500;
}

.allergy-banner-btn {
  min-height: 36px;
  border-radius: 9px;
  padding: 0 12px;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.allergy-banner-btn--danger {
  border: 1px solid #FCA5A5;
  background: #FFFFFF;
  color: #B91C1C;
}

.allergy-banner-btn--danger:hover {
  background: #FEE2E2;
}

.allergy-banner-btn--safe {
  border: 1px solid #6EE7B7;
  background: #FFFFFF;
  color: #047857;
}

.allergy-banner-btn--safe:hover {
  background: #D1FAE5;
}

/* Edit Card + Tabs */
.profile-edit-card {
  display: grid;
  gap: 18px;
  padding: 18px 22px 22px;
}

.edit-tabs-scroll {
  overflow-x: auto;
  scrollbar-width: none;
  padding-bottom: 10px;
  border-bottom: 1px solid #E2E8F0;
}

.edit-tabs-scroll::-webkit-scrollbar {
  display: none;
}

.edit-tabs {
  display: flex;
  flex-wrap: nowrap;
  gap: 6px;
  width: max-content;
  min-width: 100%;
}

.edit-tab {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 0 14px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
}

.edit-tab:hover:not(.edit-tab--active) {
  background: #F1F5F9;
  color: #0F172A;
}

.edit-tab--active {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.tab-alert-dot {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  background: #DC2626;
  box-shadow: 0 0 0 2px rgba(220, 38, 38, 0.2);
}

.field-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px 16px;
}

.profile-field {
  min-width: 0;
  display: grid;
  align-content: start;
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
  width: 100%;
  box-sizing: border-box;
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 9px 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  line-height: 20px;
  resize: vertical;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.profile-field input:focus,
.profile-field select:focus,
.profile-field textarea:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
}

.select-wrap select {
  appearance: none;
  padding-right: 36px;
  cursor: pointer;
}

.select-chevron {
  position: absolute;
  right: 12px;
  color: #64748B;
  pointer-events: none;
}

.date-preview-hint {
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
}

.date-preview-hint--error {
  color: #DC2626;
}

.profile-field input.input-error {
  border-color: #DC2626;
  background: #FEF2F2;
}

.security-note {
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 11px 16px;
  background: #F8FAFC;
  color: #475569;
  font-size: 12.5px;
  line-height: 18px;
}

.security-icon {
  color: #0D9488;
  flex: 0 0 auto;
}

.security-note p {
  margin: 0;
}

/* Static Action Footer Bar */
.edit-actions-footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.footer-context-label {
  color: #475569;
  font-size: 12.5px;
}

.footer-context-label strong {
  color: #0F172A;
}

.footer-btn-group {
  display: flex;
  align-items: center;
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
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease;
}

.primary-action {
  border: 0;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.24);
}

.primary-action:hover:not(:disabled) {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.primary-action:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}

.secondary-action {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.secondary-action:hover {
  border-color: #94A3B8;
  background: #F8FAFC;
}

@media (max-width: 760px) {
  .subpage-breadcrumb {
    display: none;
  }

  .profile-edit-header {
    padding: 14px 16px;
  }

  .profile-edit-card {
    padding: 14px 16px 18px;
  }

  .edit-tabs-scroll {
    overflow: visible;
  }

  .edit-tabs {
    width: 100%;
    flex-wrap: wrap;
    gap: 6px;
  }

  .edit-tab {
    min-height: 36px;
    padding: 6px 11px;
    font-size: 12.5px;
    border-color: #E2E8F0;
    background: #F8FAFC;
  }

  .edit-tab--active {
    border-color: #0D9488;
    background: #F0FDFA;
  }

  .field-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .edit-actions-footer {
    padding: 12px 14px;
  }

  .footer-context-label {
    display: none;
  }

  .footer-btn-group {
    width: 100%;
    display: grid;
    grid-template-columns: auto 1fr;
  }
}
</style>
