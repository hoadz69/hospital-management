<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { Patient } from "@clinic-saas/shared-types";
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

const patientId = computed(() => String(route.params.patientId ?? ""));
const patient = computed(() => patients.value.find((item) => item.id === patientId.value) ?? null);
const draft = computed(() => (patient.value ? buildPatientProfileEditDraft(patient.value) : null));
const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));

function fieldRows(values: object) {
  return Object.entries(values).map(([label, value]) => ({ label, value }));
}

function recordSaveAction() {
  editStatus.value =
    "UI-only: Lưu hồ sơ chờ customer-service update API, field-level encryption và audit log; chưa gọi persistence.";
}

function recordCancelAction() {
  editStatus.value =
    "UI-only: Hủy chỉnh sửa chỉ quay về danh sách khi người dùng chọn link; chưa discard state từ backend.";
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
            @click="activeTab = tab"
          >
            {{ tab }}
          </button>
        </div>

        <div v-if="activeTab === 'Thông tin'" class="field-grid">
          <label v-for="row in fieldRows(draft.info)" :key="row.label" class="profile-field">
            <span>{{ row.label }}</span>
            <input :value="row.value" readonly />
          </label>
        </div>

        <div v-else-if="activeTab === 'Bảo hiểm'" class="field-grid">
          <label v-for="row in fieldRows(draft.insurance)" :key="row.label" class="profile-field">
            <span>{{ row.label }}</span>
            <input :value="row.value" readonly />
          </label>
        </div>

        <div v-else-if="activeTab === 'Liên hệ khẩn'" class="contacts-grid">
          <article v-for="contact in draft.emergencyContacts" :key="contact.name" class="contact-card">
            <strong>{{ contact.name }}</strong>
            <span>{{ contact.relationship }}</span>
            <span>{{ contact.phone }}</span>
          </article>
        </div>

        <div v-else-if="activeTab === 'Tiền sử'" class="field-grid">
          <label v-for="row in fieldRows(draft.history)" :key="row.label" class="profile-field profile-field--wide">
            <span>{{ row.label }}</span>
            <textarea :value="row.value" readonly rows="3"></textarea>
          </label>
        </div>

        <div v-else class="field-grid">
          <label v-for="row in fieldRows(draft.allergies)" :key="row.label" class="profile-field profile-field--wide">
            <span>{{ row.label }}</span>
            <textarea :value="row.value" readonly rows="3"></textarea>
          </label>
        </div>
      </section>

      <section class="pii-note" aria-label="PII audit note">
        <strong>Thông tin được mã hóa. Mỗi truy cập được ghi audit log.</strong>
        <p>UI hiện chỉ đọc dữ liệu danh sách bệnh nhân; chỉnh sửa, mã hóa field-level và audit write chờ customer-service contract.</p>
      </section>

      <footer class="edit-actions">
        <RouterLink to="/patients" class="secondary-action" @click="recordCancelAction">Hủy</RouterLink>
        <button type="button" @click="recordSaveAction">Lưu</button>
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
