<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { ArrowLeft, ChevronRight, Save } from "lucide-vue-next";
import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildDoctorServiceOptions,
  countEnabledScheduleDays,
  createDoctorFormDraft,
  createDoctorStaffScheduleRequest,
  createDoctorStaffRequest,
  createDoctorStaffUpdateRequest,
  doctorFormModes,
  formatDoctorFormMode,
  type DoctorFormDraft,
  type DoctorFormMode
} from "../components/doctorFormModel";
import { categoryLabel } from "../components/servicesPricingEditorModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";

const route = useRoute();
const router = useRouter();

const loading = ref(false);
const saving = ref(false);
const errorMessage = ref("");
const saveStatus = ref("");
const saveTone = ref<"success" | "danger">("success");
const staff = ref<StaffMember[]>([]);
const services = ref<ClinicService[]>([]);
const draft = ref<DoctorFormDraft>(createDoctorFormDraft());

const staffId = computed(() => {
  const value = route.params.staffId;
  return typeof value === "string" ? value : null;
});
const mode = computed<DoctorFormMode>(() => (staffId.value ? doctorFormModes.edit : doctorFormModes.create));
const pageTitle = computed(() => formatDoctorFormMode(mode.value));
const selectedDoctor = computed(() =>
  staff.value.find((member) => member.id === staffId.value && member.role === "doctor") ?? null
);
const enabledScheduleDays = computed(() => countEnabledScheduleDays(draft.value));
const serviceOptions = computed(() => buildDoctorServiceOptions(services.value, draft.value.assignedServiceIds));
const assignedServiceCount = computed(() => draft.value.assignedServiceIds.length);
const isMissingEditTarget = computed(() => mode.value === "edit" && !loading.value && !selectedDoctor.value);

watch(
  () => route.params.staffId,
  () => {
    void loadDoctorContext();
  },
  { immediate: true }
);

async function loadDoctorContext() {
  loading.value = true;
  errorMessage.value = "";
  saveStatus.value = "";

  try {
    const [staffResult, servicesResult] = await Promise.all([
      clinicOperationsClient.listStaff(),
      clinicOperationsClient.listServices()
    ]);
    staff.value = staffResult.items;
    services.value = servicesResult.items;

    if (staffId.value) {
      const doctor = staffResult.items.find((member) => member.id === staffId.value && member.role === "doctor");
      draft.value = createDoctorFormDraft(doctor);
      return;
    }

    draft.value = createDoctorFormDraft();
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu bác sĩ.";
  } finally {
    loading.value = false;
  }
}

async function saveDoctorForm() {
  if (mode.value === "edit") {
    await updateDoctorProfile();
    return;
  }

  saving.value = true;
  saveStatus.value = "";
  try {
    const created = await clinicOperationsClient.createStaff(createDoctorStaffRequest(draft.value));
    const scheduled = await clinicOperationsClient.updateStaffSchedule(
      created.id,
      createDoctorStaffScheduleRequest(draft.value, {
        auditReason: "clinic-admin.doctor.create.schedule_save",
        requestedBy: "clinic-admin-ui"
      })
    );
    saveTone.value = "success";
    saveStatus.value = `Đã tạo hồ sơ bác sĩ ${scheduled.fullName} và lưu lịch làm việc hàng tuần thành công.`;
  } catch (error) {
    saveTone.value = "danger";
    saveStatus.value = error instanceof Error ? error.message : "Không tạo được hồ sơ bác sĩ mới.";
  } finally {
    saving.value = false;
  }
}

async function updateDoctorProfile() {
  if (!staffId.value) {
    return;
  }

  saving.value = true;
  saveStatus.value = "";
  try {
    const activeDays = enabledScheduleDays.value;
    const updated = await clinicOperationsClient.updateStaff(staffId.value, createDoctorStaffUpdateRequest(draft.value));
    const scheduled = await clinicOperationsClient.updateStaffSchedule(
      staffId.value,
      createDoctorStaffScheduleRequest(draft.value, {
        auditReason: "clinic-admin.doctor.update.schedule_save",
        requestedBy: "clinic-admin-ui"
      })
    );
    staff.value = staff.value.map((member) =>
      member.id === updated.id
        ? {
            ...member,
            fullName: updated.fullName,
            role: updated.role,
            specialization: updated.specialization,
            phone: updated.phone,
            email: updated.email,
            status: updated.status,
            schedule: scheduled.schedule,
            assignedServices: scheduled.assignedServices,
            updatedAt: updated.updatedAt
          }
        : member
    );
    saveTone.value = "success";
    saveStatus.value = `Đã cập nhật hồ sơ ${updated.fullName}, lịch trực (${activeDays} ngày/tuần) và danh sách dịch vụ phụ trách.`;
  } catch (error) {
    saveTone.value = "danger";
    saveStatus.value = error instanceof Error ? error.message : "Không cập nhật được hồ sơ bác sĩ.";
  } finally {
    saving.value = false;
  }
}

function goBackToStaff() {
  void router.push("/staff");
}
</script>

<template>
  <div class="doctor-form-page">
    <!-- Thanh điều hướng quay lại + Breadcrumb -->
    <nav class="subpage-nav" aria-label="Điều hướng trang con">
      <button class="back-btn" type="button" @click="goBackToStaff">
        <ArrowLeft :size="15" aria-hidden="true" />
        <span>Quay lại Đội ngũ Bác sĩ</span>
      </button>
      <ol class="subpage-breadcrumb" aria-label="Đường dẫn">
        <li><RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li><RouterLink to="/staff">Đội ngũ Bác sĩ</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li aria-current="page">{{ pageTitle }}</li>
      </ol>
    </nav>

    <StatePanel v-if="loading" title="Đang tải thông tin bác sĩ..." tone="loading" busy />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section class="form-header" aria-labelledby="doctor-form-title">
        <div>
          <h2 id="doctor-form-title">{{ pageTitle }}</h2>
          <p>Cập nhật thông tin chuyên môn, phân công dịch vụ khám và khung giờ làm việc hàng tuần.</p>
        </div>
        <StatusPill :label="mode === 'create' ? 'Hồ sơ mới' : 'Đang chỉnh sửa'" tone="info" />
      </section>

      <StatePanel
        v-if="isMissingEditTarget"
        title="Không tìm thấy hồ sơ bác sĩ cần chỉnh sửa"
        description="Vui lòng quay lại danh sách Đội ngũ Bác sĩ để chọn một hồ sơ hợp lệ."
        tone="warning"
      />

      <form v-else class="doctor-form" @submit.prevent="saveDoctorForm">
        <section class="form-panel" aria-labelledby="profile-title">
          <div class="panel-title">
            <h3 id="profile-title">Thông tin chuyên môn</h3>
            <span>Vai trò: Bác sĩ chuyên khoa</span>
          </div>

          <div class="form-grid">
            <label>
              <span>Họ và tên bác sĩ *</span>
              <input v-model.trim="draft.fullName" required autocomplete="name" placeholder="Ví dụ: BS. Nguyễn Thành Lan" />
            </label>
            <label>
              <span>Chuyên khoa *</span>
              <input v-model.trim="draft.specialization" required placeholder="Ví dụ: Nội tổng quát" />
            </label>
            <label>
              <span>Số điện thoại *</span>
              <input v-model.trim="draft.phone" required inputmode="tel" autocomplete="tel" placeholder="0901234567" />
            </label>
            <label>
              <span>Email *</span>
              <input v-model.trim="draft.email" required type="email" autocomplete="email" placeholder="bacsi@phongkham.vn" />
            </label>
            <label>
              <span>Trạng thái làm việc</span>
              <select v-model="draft.status">
                <option value="active">Đang làm việc</option>
                <option value="on_leave">Đang nghỉ phép</option>
                <option value="inactive">Tạm ngưng</option>
              </select>
            </label>

            <div class="service-assignment-field">
              <div>
                <span>Dịch vụ phụ trách</span>
                <small>{{ assignedServiceCount }} dịch vụ đang chọn</small>
              </div>
              <p v-if="serviceOptions.length === 0" class="service-empty">
                Chưa có dịch vụ khám nào để gán cho bác sĩ.
              </p>
              <div v-else class="service-option-list">
                <label
                  v-for="service in serviceOptions"
                  :key="service.id"
                  class="service-option-row"
                  :class="{ 'service-option-row--selected': service.isAssigned }"
                >
                  <input v-model="draft.assignedServiceIds" type="checkbox" :value="service.id" />
                  <span>
                    <strong>{{ service.name }}</strong>
                    <small>{{ categoryLabel(service.category as any) }}</small>
                  </span>
                </label>
              </div>
            </div>
          </div>
        </section>

        <section class="form-panel" aria-labelledby="schedule-title">
          <div class="panel-title">
            <h3 id="schedule-title">Lịch làm việc hàng tuần</h3>
            <span>{{ enabledScheduleDays }} ngày hoạt động</span>
          </div>

          <div class="schedule-draft">
            <label v-for="day in draft.schedule" :key="day.dayOfWeek" class="schedule-row">
              <input v-model="day.enabled" type="checkbox" />
              <span class="day-label">{{ day.label }}</span>
              <input v-model="day.startTime" :disabled="!day.enabled" type="time" />
              <input v-model="day.endTime" :disabled="!day.enabled" type="time" />
            </label>
          </div>
        </section>

        <StatePanel v-if="saveStatus" :title="saveStatus" :tone="saveTone" />

        <section class="form-footer" aria-label="Thao tác lưu hồ sơ bác sĩ">
          <button class="secondary-button" type="button" @click="goBackToStaff">Hủy bỏ</button>
          <button class="primary-button" type="submit" :disabled="saving">
            <Save :size="15" aria-hidden="true" />
            <span>{{ saving ? "Đang lưu..." : mode === "create" ? "Tạo hồ sơ bác sĩ" : "Lưu thay đổi" }}</span>
          </button>
        </section>
      </form>
    </template>
  </div>
</template>

<style scoped>
.doctor-form-page {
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

.form-header,
.panel-title,
.form-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.form-header h2,
.panel-title h3 {
  margin: 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 700;
}

.panel-title h3 {
  font-size: 15px;
}

.form-header p,
.panel-title span {
  margin: 4px 0 0;
  color: #475569;
  font-size: 13px;
}

.doctor-form,
.form-panel {
  display: grid;
  gap: 16px;
}

.form-panel {
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px 22px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.form-grid label {
  display: grid;
  gap: 6px;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.form-grid input,
.form-grid select,
.schedule-row input[type="time"] {
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  color: #0F172A;
  background: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
}

.service-assignment-field {
  display: grid;
  gap: 8px;
  grid-column: 1 / -1;
}

.service-assignment-field > div:first-child {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.service-assignment-field > div:first-child span {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.service-assignment-field small,
.service-option-row small {
  color: #64748B;
  font-size: 12px;
}

.service-empty {
  margin: 0;
  border: 1px dashed #CBD5E1;
  border-radius: 10px;
  padding: 12px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 13px;
}

.service-option-list {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.service-option-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 18px minmax(0, 1fr);
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FFFFFF;
  cursor: pointer;
}

.service-option-row--selected {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.service-option-row input {
  width: 16px;
  height: 16px;
  accent-color: #0D9488;
}

.service-option-row span {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.service-option-row strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.schedule-draft {
  display: grid;
  gap: 8px;
}

.schedule-row {
  display: grid;
  grid-template-columns: 20px 56px repeat(2, minmax(110px, 1fr));
  align-items: center;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F8FAFC;
}

.schedule-row input[type="checkbox"] {
  width: 16px;
  height: 16px;
  accent-color: #0D9488;
}

.day-label {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.form-footer {
  justify-content: flex-end;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 18px;
  background: #FFFFFF;
}

.primary-button,
.secondary-button {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 18px;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.primary-button {
  border: 0;
  color: #FFFFFF;
  background: #0D9488;
}

.primary-button:hover:not(:disabled) {
  background: #0F766E;
}

.secondary-button {
  border: 1px solid #CBD5E1;
  color: #334155;
  background: #FFFFFF;
}

@media (max-width: 720px) {
  .form-header,
  .form-footer {
    align-items: stretch;
    flex-direction: column;
  }

  .form-grid,
  .service-option-list {
    grid-template-columns: 1fr;
  }

  .schedule-row {
    grid-template-columns: 20px 44px repeat(2, minmax(0, 1fr));
  }
}
</style>
