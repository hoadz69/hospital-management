<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useRoute, useRouter } from "vue-router";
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
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

const route = useRoute();
const router = useRouter();

const loading = ref(false);
const saving = ref(false);
const errorMessage = ref("");
const saveStatus = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const staff = ref<StaffMember[]>([]);
const services = ref<ClinicService[]>([]);
const draft = ref<DoctorFormDraft>(createDoctorFormDraft());
type DoctorFormActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const doctorFormActionDraft = ref<DoctorFormActionDraft | null>(null);

const staffId = computed(() => {
  const value = route.params.staffId;
  return typeof value === "string" ? value : null;
});
const mode = computed<DoctorFormMode>(() => staffId.value ? doctorFormModes.edit : doctorFormModes.create);
const pageTitle = computed(() => formatDoctorFormMode(mode.value));
const selectedDoctor = computed(() => staff.value.find((member) => member.id === staffId.value && member.role === "doctor") ?? null);
const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");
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
    dataSource.value = staffResult.source === "api" && servicesResult.source === "api" ? "api" : "mock";

    if (staffId.value) {
      const doctor = staffResult.items.find((member) => member.id === staffId.value && member.role === "doctor");
      draft.value = createDoctorFormDraft(doctor);
      return;
    }

    draft.value = createDoctorFormDraft();
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc du lieu staff.";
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
    saveStatus.value =
      `${dataSourceLabel.value}: Created doctor ${scheduled.fullName} and saved weekly schedule through Catalog staff APIs.`;
  } catch (error) {
    saveStatus.value = error instanceof Error ? error.message : "Khong tao duoc bac si moi.";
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
    staff.value = staff.value.map((member) => member.id === updated.id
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
      : member);
    saveStatus.value =
      `${dataSourceLabel.value}: Updated doctor ${updated.fullName} profile and status through Catalog staff update. ` +
      `Weekly schedule (${activeDays} active days) and assigned services were saved through Catalog staff schedule.`;
  } catch (error) {
    saveStatus.value = error instanceof Error ? error.message : "Khong cap nhat duoc bac si.";
  } finally {
    saving.value = false;
  }
}

function goBackToStaff() {
  void router.push("/staff");
}

function recordServiceAssignmentDraft(serviceName: string) {
  doctorFormActionDraft.value = {
    label: "Local service assignment draft",
    title: serviceName,
    detail: `${assignedServiceCount.value} service đang được chọn trong doctor form local.`,
    backendScope: "Catalog assigned-service conflict audit, booking eligibility recalculation và public cache invalidation vẫn là backend/provider scope sau."
  };
  saveStatus.value =
    `${serviceName}: thay đổi service assignment local đã ghi nhận; save vẫn dùng Catalog staff schedule API hiện có.`;
}

function recordScheduleDraft(dayLabel: string) {
  doctorFormActionDraft.value = {
    label: "Local weekly schedule draft",
    title: dayLabel,
    detail: `${enabledScheduleDays.value} ngày đang bật trong weekly schedule local.`,
    backendScope: "Availability exception API, conflict audit và notification fan-out vẫn là backend/provider scope sau."
  };
  saveStatus.value =
    `${dayLabel}: thay đổi lịch local đã ghi nhận; save vẫn dùng Catalog staff schedule API hiện có.`;
}
</script>

<template>
  <div class="doctor-form-page">
    <StatePanel v-if="loading" title="Dang tai thong tin bac si..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section class="form-header" aria-labelledby="doctor-form-title">
        <div>
          <button class="back-link" type="button" @click="goBackToStaff">&lt; Doctors</button>
          <h2 id="doctor-form-title">{{ pageTitle }}</h2>
          <p>Doctor profile and schedule draft</p>
        </div>
        <div class="header-actions">
          <StatusPill :label="dataSourceLabel" tone="info" />
          <StatusPill :label="mode === 'create' ? 'Local draft' : 'Loaded from staff list'" tone="neutral" />
        </div>
      </section>

      <StatePanel
        v-if="isMissingEditTarget"
        title="Khong tim thay bac si can sua trong staff list."
        description="Quay lai Doctors de chon mot ho so dang ton tai."
        tone="warning"
      />

      <form v-else class="doctor-form" @submit.prevent="saveDoctorForm">
        <section class="form-panel" aria-labelledby="profile-title">
          <div class="panel-title">
            <h3 id="profile-title">Profile</h3>
            <span>{{ draft.role }}</span>
          </div>

          <div class="form-grid">
            <label>
              <span>Full name</span>
              <input v-model.trim="draft.fullName" required autocomplete="name" placeholder="BS. Nguyen Van A" />
            </label>
            <label>
              <span>Specialization</span>
              <input v-model.trim="draft.specialization" required placeholder="Noi tong quat" />
            </label>
            <label>
              <span>Phone</span>
              <input v-model.trim="draft.phone" required inputmode="tel" autocomplete="tel" placeholder="0901234567" />
            </label>
            <label>
              <span>Email</span>
              <input v-model.trim="draft.email" required type="email" autocomplete="email" placeholder="doctor@clinic.vn" />
            </label>
            <label>
              <span>Status</span>
              <select v-model="draft.status">
                <option value="active">Active</option>
                <option value="on_leave">On leave</option>
                <option value="inactive">Inactive</option>
              </select>
            </label>
            <div class="service-assignment-field">
              <div>
                <span>Assigned services</span>
                <small>{{ assignedServiceCount }} selected</small>
              </div>
              <p v-if="serviceOptions.length === 0" class="service-empty">
                Chua co service tu Catalog de gan cho bac si.
              </p>
              <div v-else class="service-option-list">
                <label
                  v-for="service in serviceOptions"
                  :key="service.id"
                  class="service-option-row"
                  :class="{ 'service-option-row--selected': service.isAssigned }"
                >
                  <input
                    v-model="draft.assignedServiceIds"
                    type="checkbox"
                    :value="service.id"
                    @change="recordServiceAssignmentDraft(service.name)"
                  />
                  <span>
                    <strong>{{ service.name }}</strong>
                    <small>{{ service.category }}</small>
                  </span>
                </label>
              </div>
            </div>
          </div>
        </section>

        <section class="form-panel" aria-labelledby="schedule-title">
          <div class="panel-title">
            <h3 id="schedule-title">Weekly schedule</h3>
            <span>{{ enabledScheduleDays }} active days</span>
          </div>

          <div class="schedule-draft">
            <label v-for="day in draft.schedule" :key="day.dayOfWeek" class="schedule-row">
              <input v-model="day.enabled" type="checkbox" @change="recordScheduleDraft(day.label)" />
              <span class="day-label">{{ day.label }}</span>
              <input
                v-model="day.startTime"
                :disabled="!day.enabled"
                type="time"
                @change="recordScheduleDraft(day.label)"
              />
              <input
                v-model="day.endTime"
                :disabled="!day.enabled"
                type="time"
                @change="recordScheduleDraft(day.label)"
              />
            </label>
          </div>
        </section>

        <section
          v-if="doctorFormActionDraft"
          class="doctor-form-action-card"
          aria-labelledby="doctor-form-action-title"
        >
          <p>{{ doctorFormActionDraft.label }}</p>
          <h3 id="doctor-form-action-title">{{ doctorFormActionDraft.title }}</h3>
          <span>{{ doctorFormActionDraft.detail }}</span>
          <small>{{ doctorFormActionDraft.backendScope }}</small>
        </section>

        <section class="form-footer" aria-label="Doctor form actions">
          <p v-if="saveStatus" class="save-status" role="status" aria-live="polite">{{ saveStatus }}</p>
          <button class="secondary-button" type="button" @click="goBackToStaff">Cancel</button>
          <button class="primary-button" type="submit" :disabled="saving">
            {{ saving ? "Saving..." : mode === "create" ? "Create doctor" : "Save doctor" }}
          </button>
        </section>
      </form>
    </template>
  </div>
</template>

<style scoped>
.doctor-form-page {
  display: grid;
  gap: var(--space-4);
}

.form-header,
.panel-title,
.form-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
}

.form-header h2,
.panel-title h3 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 800;
  line-height: 1.25;
}

.panel-title h3 {
  font-size: 15px;
}

.form-header p,
.panel-title span {
  margin: 4px 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.back-link {
  border: 0;
  padding: 0;
  color: var(--color-text-secondary);
  background: transparent;
  font-size: 12px;
  font-weight: 800;
  cursor: pointer;
}

.header-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--space-2);
}

.doctor-form,
.form-panel,
.doctor-form-action-card {
  display: grid;
  gap: var(--space-4);
}

.form-panel {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: var(--space-4);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.doctor-form-action-card {
  gap: 6px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: var(--space-3);
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.doctor-form-action-card p,
.doctor-form-action-card h3,
.doctor-form-action-card span,
.doctor-form-action-card small {
  margin: 0;
}

.doctor-form-action-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.doctor-form-action-card h3 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.doctor-form-action-card span,
.doctor-form-action-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.form-grid label,
.schedule-row {
  display: grid;
  gap: 6px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.service-assignment-field {
  display: grid;
  gap: 8px;
  grid-column: 1 / -1;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.service-assignment-field > div:first-child {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.service-assignment-field small,
.service-option-row small {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 16px;
}

.service-empty {
  margin: 0;
  border: 1px dashed var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.service-option-list {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-2);
}

.service-option-row {
  min-width: 0;
  min-height: 44px;
  display: grid;
  grid-template-columns: 18px minmax(0, 1fr);
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 8px 10px;
  background: var(--color-surface-muted);
}

.service-option-row--selected {
  border-color: color-mix(in srgb, var(--color-brand-primary) 34%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.service-option-row input {
  width: 16px;
  height: 16px;
  accent-color: var(--color-brand-primary);
}

.service-option-row span {
  min-width: 0;
  display: grid;
  gap: 1px;
}

.service-option-row strong {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 16px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.form-grid input,
.form-grid select,
.schedule-row input[type="time"] {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  color: var(--color-text-primary);
  background: var(--color-surface-elevated);
  font: inherit;
}

.schedule-draft {
  display: grid;
  gap: var(--space-2);
}

.schedule-row {
  grid-template-columns: 18px 52px repeat(2, minmax(96px, 1fr));
  align-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
}

.day-label {
  color: var(--color-text-primary);
}

.form-footer {
  flex-wrap: wrap;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: var(--space-3);
  background: var(--color-surface-elevated);
}

.save-status {
  flex: 1 1 100%;
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.primary-button,
.secondary-button {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 14px;
  font-size: 12px;
  font-weight: 800;
  cursor: pointer;
}

.primary-button {
  border-color: var(--color-brand-primary);
  color: var(--color-on-brand);
  background: var(--color-brand-primary);
}

.secondary-button {
  color: var(--color-text-secondary);
  background: var(--color-surface-elevated);
}

@media (max-width: 720px) {
  .form-header,
  .form-footer,
  .header-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .form-footer {
    flex-wrap: nowrap;
  }

  .save-status {
    flex: 0 1 auto;
  }

  .primary-button,
  .secondary-button {
    width: 100%;
  }

  .form-grid {
    grid-template-columns: 1fr;
  }

  .service-option-list {
    grid-template-columns: 1fr;
  }

  .schedule-row {
    grid-template-columns: 18px 42px repeat(2, minmax(0, 1fr));
  }
}
</style>
