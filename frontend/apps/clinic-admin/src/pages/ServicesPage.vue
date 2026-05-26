<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type { ClinicService, ServiceStatus, StaffMember, UpsertServiceRequest } from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildStaffServiceAssignmentRequest,
  categoryLabel,
  categoryOptions,
  getDoctorAssignmentOptions,
  groupServicesForPricingEditor,
  selectInitialServiceId,
  toServiceEditorDraft
} from "../components/servicesPricingEditorModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type EditorTab = "services" | "categories";
type ServiceEditorActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const emptyDraft: UpsertServiceRequest = {
  name: "",
  category: "general",
  description: "",
  duration: 30,
  price: 0,
  currency: "VND",
  status: "active"
};

const loading = ref(false);
const savingService = ref(false);
const savingAssignments = ref(false);
const errorMessage = ref("");
const formMessage = ref("");
const assignmentMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const activeTab = ref<EditorTab>("services");
const selectedServiceId = ref<string | null>(null);
const editingService = ref<ClinicService | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const formDraft = ref<UpsertServiceRequest>({ ...emptyDraft });
const assignmentDraft = ref<Record<string, boolean>>({});
const serviceEditorActionDraft = ref<ServiceEditorActionDraft | null>(null);

const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));
const groupedServices = computed(() => groupServicesForPricingEditor(services.value));
const selectedService = computed(() => services.value.find((service) => service.id === selectedServiceId.value) ?? null);
const doctorAssignmentOptions = computed(() => {
  if (!selectedServiceId.value) {
    return [];
  }

  return getDoctorAssignmentOptions(staff.value, selectedServiceId.value);
});
const assignedDoctorNames = computed(() =>
  doctorAssignmentOptions.value
    .filter((doctor) => doctor.isAssigned)
    .map((doctor) => doctor.displayName)
);
const hasAssignmentChanges = computed(() =>
  doctorAssignmentOptions.value.some((doctor) => (assignmentDraft.value[doctor.id] ?? false) !== doctor.isAssigned)
);
const categorySummaries = computed(() =>
  categoryOptions
    .filter((option) => option.value !== "all")
    .map((option) => ({
      label: option.label,
      count: services.value.filter((service) => service.category === option.value).length
    }))
);
const previewDescription = computed(() => {
  const description = formDraft.value.description.trim();
  return description ? description : "Mo ta ngan se hien thi tren website cong khai.";
});
const onlineBookingEnabled = computed({
  get: () => formDraft.value.status === "active",
  set: (enabled: boolean) => {
    formDraft.value.status = enabled ? "active" : "inactive";
    serviceEditorActionDraft.value = {
      title: "Online booking draft",
      detail: `${formDraft.value.name || "Dich vu dang soan"}: da ${enabled ? "bat" : "tat"} online booking trong form local.`,
      backendScope:
        "Service publish audit, booking eligibility recalculation va public cache invalidation van la backend/provider slice sau."
    };
  }
});

function statusTone(status: ServiceStatus) {
  if (status === "active") return "success";
  if (status === "draft") return "warning";
  return "neutral";
}

function statusLabel(status: ServiceStatus): string {
  if (status === "active") return "Online";
  if (status === "draft") return "Nhap";
  return "An";
}

function formatPrice(price: number, currency: string): string {
  return new Intl.NumberFormat("vi-VN", {
    maximumFractionDigits: 0,
    style: "currency",
    currency
  }).format(price);
}

function formatPreviewPrice(price: number): string {
  return new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 0 }).format(price);
}

function selectService(service: ClinicService) {
  selectedServiceId.value = service.id;
  editingService.value = service;
  formDraft.value = toServiceEditorDraft(service);
  formMessage.value = "";
  assignmentMessage.value = "";
  resetDoctorAssignmentDraft();
}

function selectEditorTab(tab: EditorTab) {
  activeTab.value = tab;
  serviceEditorActionDraft.value = {
    title: tab === "services" ? "Services editor draft" : "Categories overview draft",
    detail:
      tab === "services"
        ? "Dang xem service editor voi create/update service API hien co."
        : `${categorySummaries.value.length} category summary dang render tu snapshot local hien tai.`,
    backendScope:
      tab === "services"
        ? "Pricing audit, public cache invalidation va rich-text/media provider van la backend/provider slice sau."
        : "Category management API, ordering, SEO metadata va public filter analytics van la backend/provider slice sau."
  };
}

function openCreate() {
  selectedServiceId.value = null;
  editingService.value = null;
  formDraft.value = { ...emptyDraft };
  formMessage.value = "";
  assignmentMessage.value = "";
  assignmentDraft.value = {};
  activeTab.value = "services";
  serviceEditorActionDraft.value = {
    title: "New service draft",
    detail: "Da mo form tao dich vu moi trong UI local; chua luu cho den khi bam Luu dich vu.",
    backendScope:
      "Service create API hien co se chay khi submit; pricing audit, media/rich-text provider va public cache invalidation van la slice sau."
  };
}

function resetDoctorAssignmentDraft() {
  assignmentDraft.value = Object.fromEntries(
    doctorAssignmentOptions.value.map((doctor) => [doctor.id, doctor.isAssigned])
  );
}

function recordDoctorAssignmentDraft(doctorName: string, assigned: boolean) {
  const serviceName = (selectedService.value?.name ?? formDraft.value.name) || "Dich vu dang chon";
  serviceEditorActionDraft.value = {
    title: "Doctor assignment draft",
    detail: `${doctorName}: da ${assigned ? "gan vao" : "go khoi"} ${serviceName} trong form local.`,
    backendScope:
      "Assigned-service conflict audit, booking eligibility recalculation va public cache invalidation van la backend/provider slice sau."
  };
}

async function saveService() {
  const name = formDraft.value.name.trim();
  if (!name) {
    formMessage.value = "Ten dich vu la bat buoc.";
    return;
  }

  savingService.value = true;
  formMessage.value = "";
  try {
    const request = { ...formDraft.value, name };
    const saved = editingService.value
      ? await clinicOperationsClient.updateService(editingService.value.id, request)
      : await clinicOperationsClient.createService(request);
    services.value = editingService.value
      ? services.value.map((item) => (item.id === saved.id ? saved : item))
      : [saved, ...services.value];
    selectService(saved);
    formMessage.value = "Da luu dich vu.";
  } catch (error) {
    formMessage.value = error instanceof Error ? error.message : "Khong luu duoc dich vu.";
  } finally {
    savingService.value = false;
  }
}

async function saveDoctorAssignments() {
  if (!selectedServiceId.value) {
    assignmentMessage.value = "Hay chon dich vu truoc khi gan bac si.";
    return;
  }

  const changedDoctors = doctorAssignmentOptions.value.filter((doctor) => (assignmentDraft.value[doctor.id] ?? false) !== doctor.isAssigned);
  if (changedDoctors.length === 0) {
    assignmentMessage.value = "Chua co thay doi phan cong bac si.";
    return;
  }

  savingAssignments.value = true;
  assignmentMessage.value = "";
  try {
    const serviceId = selectedServiceId.value;
    const updatedStaff = await Promise.all(
      changedDoctors.map((doctor) => {
        const member = staff.value.find((item) => item.id === doctor.id);
        if (!member) {
          throw new Error("Khong tim thay bac si trong danh sach hien tai.");
        }

        return clinicOperationsClient.updateStaffSchedule(
          member.id,
          buildStaffServiceAssignmentRequest(member, serviceId, assignmentDraft.value[member.id] === true, {
            auditReason: "clinic-admin.services.doctor_assignment_update",
            requestedBy: "clinic-admin-ui"
          })
        );
      })
    );
    staff.value = staff.value.map((member) => updatedStaff.find((item) => item.id === member.id) ?? member);
    resetDoctorAssignmentDraft();
    assignmentMessage.value = `Da cap nhat ${updatedStaff.length} bac si cho dich vu.`;
  } catch (error) {
    assignmentMessage.value = error instanceof Error ? error.message : "Khong luu duoc phan cong bac si.";
  } finally {
    savingAssignments.value = false;
  }
}

async function loadServices() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const [servicesResult, staffResult] = await Promise.all([
      clinicOperationsClient.listServices(),
      clinicOperationsClient.listStaff()
    ]);
    services.value = servicesResult.items;
    staff.value = staffResult.items;
    dataSource.value = servicesResult.source === "api" && staffResult.source === "api" ? "api" : "mock";
    selectedServiceId.value = selectInitialServiceId(services.value, selectedServiceId.value);
    if (selectedService.value) {
      selectService(selectedService.value);
    } else {
      openCreate();
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach dich vu.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadServices);
</script>

<template>
  <div class="services-pricing-page">
    <div class="services-tabs" role="tablist" aria-label="Services pricing editor sections">
      <button
        class="services-tab"
        :class="{ 'services-tab--active': activeTab === 'services' }"
        type="button"
        role="tab"
        :aria-selected="activeTab === 'services'"
        @click="selectEditorTab('services')"
      >
        Services
      </button>
      <button
        class="services-tab"
        :class="{ 'services-tab--active': activeTab === 'categories' }"
        type="button"
        role="tab"
        :aria-selected="activeTab === 'categories'"
        @click="selectEditorTab('categories')"
      >
        Categories
      </button>
      <span class="tabs-source">
        <StatusPill :label="dataSourceLabel" tone="info" />
      </span>
    </div>

    <StatePanel v-if="loading" title="Dang tai danh sach dich vu..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section
        v-if="serviceEditorActionDraft"
        class="service-editor-action-draft-card"
        aria-labelledby="service-editor-action-draft-title"
      >
        <p>Local service draft</p>
        <h2 id="service-editor-action-draft-title">{{ serviceEditorActionDraft.title }}</h2>
        <span>{{ serviceEditorActionDraft.detail }}</span>
        <small>{{ serviceEditorActionDraft.backendScope }}</small>
      </section>

      <section v-if="activeTab === 'categories'" class="category-board" aria-label="Tong quan danh muc">
        <article v-for="category in categorySummaries" :key="category.label" class="category-card">
          <strong>{{ category.label }}</strong>
          <span>{{ category.count }} dich vu</span>
        </article>
      </section>

      <section v-else class="editor-body" aria-label="Services and pricing editor">
        <aside class="service-list-panel">
          <div class="panel-heading">
            <strong>Dich vu ({{ services.length }})</strong>
            <AppButton label="+ Them" size="sm" @click="openCreate" />
          </div>

          <EmptyState
            v-if="services.length === 0"
            label="Chua co dich vu"
            helper="Tao dich vu dau tien de hien thi tren website cong khai."
          />

          <div v-else class="group-list">
            <section v-for="group in groupedServices" :key="group.category" class="service-group">
              <div class="group-heading">{{ group.label }} ({{ group.services.length }})</div>
              <button
                v-for="service in group.services"
                :key="service.id"
                class="service-row"
                :class="{ 'service-row--active': selectedServiceId === service.id }"
                type="button"
                @click="selectService(service)"
              >
                <span class="drag-handle" aria-hidden="true">=</span>
                <span>{{ service.name }}</span>
              </button>
            </section>
          </div>
        </aside>

        <form class="service-editor-panel" @submit.prevent="saveService">
          <div class="editor-heading">
            <div>
              <h2>{{ editingService ? formDraft.name || "Dich vu" : "Them dich vu moi" }}</h2>
              <p>{{ categoryLabel(formDraft.category) }} · {{ formatPrice(formDraft.price, formDraft.currency) }}</p>
            </div>
            <StatusPill :label="statusLabel(formDraft.status)" :tone="statusTone(formDraft.status)" />
          </div>

          <StatePanel v-if="formMessage" :title="formMessage" :tone="formMessage.startsWith('Da ') ? 'success' : 'danger'" />

          <label class="field field-wide">
            <span>Ten dich vu *</span>
            <input v-model="formDraft.name" type="text" required />
          </label>

          <label class="field field-wide">
            <span>Danh muc</span>
            <select v-model="formDraft.category">
              <option v-for="category in categoryOptions.filter((item) => item.value !== 'all')" :key="category.value" :value="category.value">
                {{ category.label }}
              </option>
            </select>
          </label>

          <div class="number-row">
            <label class="field">
              <span>Thoi luong (phut)</span>
              <input v-model.number="formDraft.duration" type="number" min="1" required />
            </label>
            <label class="field">
              <span>Gia (VND)</span>
              <input v-model.number="formDraft.price" type="number" min="0" required />
            </label>
          </div>

          <label class="field field-wide">
            <span>Mo ta (rich-text)</span>
            <div class="rich-text-box">
              <div class="rich-toolbar" aria-hidden="true">
                <span>B</span>
                <span>I</span>
                <span>U</span>
                <span>•</span>
                <span>→</span>
              </div>
              <textarea v-model="formDraft.description" rows="3" />
            </div>
          </label>

          <div class="doctor-section">
            <div class="doctor-section-heading">
              <span>Bac si duoc phep kham</span>
              <small>{{ assignedDoctorNames.length }} dang duoc gan</small>
            </div>

            <StatePanel
              v-if="assignmentMessage"
              :title="assignmentMessage"
              :tone="assignmentMessage.startsWith('Da ') ? 'success' : 'danger'"
            />

            <div v-if="!selectedServiceId" class="assignment-empty">
              Luu dich vu truoc khi gan bac si.
            </div>
            <div v-else-if="doctorAssignmentOptions.length === 0" class="assignment-empty">
              Chua co bac si active de gan dich vu.
            </div>
            <div v-else class="doctor-assignment-list">
              <label
                v-for="doctor in doctorAssignmentOptions"
                :key="doctor.id"
                class="doctor-assignment-row"
                :class="{ 'doctor-assignment-row--selected': assignmentDraft[doctor.id] }"
              >
                <input
                  v-model="assignmentDraft[doctor.id]"
                  type="checkbox"
                  :disabled="savingAssignments"
                  @change="recordDoctorAssignmentDraft(doctor.displayName, assignmentDraft[doctor.id] === true)"
                />
                <span class="doctor-assignment-meta">
                  <strong>{{ doctor.displayName }}</strong>
                  <small>{{ doctor.specialization || "Chua co chuyen khoa" }}</small>
                </span>
                <span class="doctor-assignment-state">{{ assignmentDraft[doctor.id] ? "Gan" : "Chua gan" }}</span>
              </label>
            </div>

            <div v-if="selectedServiceId" class="doctor-assignment-actions">
              <span>{{ assignedDoctorNames.length ? assignedDoctorNames.join(", ") : "Chua gan bac si" }}</span>
              <AppButton
                label="Luu phan cong"
                size="sm"
                variant="secondary"
                :disabled="savingAssignments || !hasAssignmentChanges"
                :loading="savingAssignments"
                @click="saveDoctorAssignments"
              />
            </div>
          </div>

          <div class="toggle-row">
            <label class="switch">
              <input v-model="onlineBookingEnabled" type="checkbox" />
              <span aria-hidden="true"></span>
            </label>
            <strong>Online booking</strong>
            <p>Bac si co the nhan dat lich online cho dich vu nay</p>
          </div>

          <div class="editor-actions">
            <AppButton label="Tai lai" variant="secondary" :disabled="savingService" @click="loadServices" />
            <AppButton label="Luu dich vu" type="submit" :loading="savingService" />
          </div>
        </form>

        <aside class="preview-panel">
          <strong>Live preview public site</strong>
          <article class="preview-card">
            <div class="preview-icon" aria-hidden="true">+</div>
            <h3>{{ formDraft.name || "Ten dich vu" }}</h3>
            <p>{{ previewDescription }}</p>
            <div class="preview-footer">
              <strong>Tu {{ formatPreviewPrice(formDraft.price) }}d</strong>
              <span>Xem chi tiet -></span>
            </div>
          </article>
        </aside>
      </section>
    </template>
  </div>
</template>

<style scoped>
.services-pricing-page {
  display: grid;
  gap: 18px;
}

.services-tabs {
  min-height: 48px;
  display: flex;
  align-items: stretch;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
}

.services-tab {
  position: relative;
  border: 0;
  padding: 0 16px;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
}

.services-tab--active {
  color: var(--color-brand-primary);
}

.services-tab--active::after {
  position: absolute;
  right: 16px;
  bottom: 0;
  left: 16px;
  height: 2px;
  border-radius: 999px;
  background: var(--color-brand-primary);
  content: "";
}

.service-editor-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 12px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.service-editor-action-draft-card p,
.service-editor-action-draft-card h2,
.service-editor-action-draft-card span,
.service-editor-action-draft-card small {
  margin: 0;
}

.service-editor-action-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 900;
  letter-spacing: 0;
  text-transform: uppercase;
}

.service-editor-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.service-editor-action-draft-card span,
.service-editor-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.tabs-source {
  margin-left: auto;
  display: flex;
  align-items: center;
}

.editor-body {
  min-height: calc(100vh - 220px);
  display: grid;
  grid-template-columns: minmax(240px, 320px) minmax(360px, 1fr) minmax(280px, 360px);
  gap: 24px;
}

.service-list-panel,
.service-editor-panel,
.preview-panel,
.category-board {
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
}

.service-list-panel {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 6px;
  padding: 16px;
}

.panel-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 0 4px 8px;
}

.panel-heading strong,
.preview-panel > strong {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 17px;
}

.group-list,
.service-group {
  display: grid;
  gap: 6px;
}

.group-heading {
  border-radius: 6px;
  padding: 6px 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
}

.service-row {
  min-width: 0;
  min-height: 32px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 0;
  border-radius: 6px;
  padding: 0 8px;
  background: transparent;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  text-align: left;
}

.service-row span:last-child {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.service-row--active {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-weight: 700;
}

.drag-handle {
  width: 14px;
  flex: 0 0 14px;
  color: var(--color-text-muted);
  text-align: center;
}

.service-editor-panel {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 20px 24px;
}

.editor-heading {
  display: flex;
  justify-content: space-between;
  gap: 16px;
}

.editor-heading h2,
.preview-card h3 {
  margin: 0;
  color: var(--color-text-primary);
}

.editor-heading h2 {
  font-size: 16px;
  line-height: 20px;
}

.editor-heading p {
  margin: 5px 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
}

.field {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.field span,
.doctor-section > span {
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 700;
}

.field input,
.field select,
.rich-text-box {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.field input,
.field select {
  min-height: 40px;
  padding: 0 12px;
}

.field input:focus,
.field select:focus,
.rich-text-box:focus-within {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 35%, transparent);
  outline-offset: 0;
}

.number-row {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.rich-text-box {
  display: grid;
  gap: 8px;
  padding: 12px;
}

.rich-toolbar {
  display: flex;
  gap: 4px;
}

.rich-toolbar span {
  width: 20px;
  height: 20px;
  display: grid;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 9px;
  font-weight: 600;
}

.rich-text-box textarea {
  min-height: 44px;
  border: 0;
  padding: 0;
  resize: vertical;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  line-height: 18px;
}

.rich-text-box textarea:focus {
  outline: 0;
}

.doctor-section {
  display: grid;
  gap: 8px;
}

.doctor-section-heading,
.doctor-assignment-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.doctor-section-heading small,
.doctor-assignment-actions span,
.doctor-assignment-meta small {
  min-width: 0;
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 16px;
}

.assignment-empty {
  border: 1px dashed var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.doctor-assignment-list {
  display: grid;
  gap: 6px;
}

.doctor-assignment-row {
  min-width: 0;
  min-height: 44px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 8px 10px;
  background: var(--color-surface-muted);
}

.doctor-assignment-row--selected {
  border-color: color-mix(in srgb, var(--color-brand-primary) 34%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.doctor-assignment-row input {
  width: 16px;
  height: 16px;
  accent-color: var(--color-brand-primary);
}

.doctor-assignment-meta {
  min-width: 0;
  display: grid;
  gap: 1px;
}

.doctor-assignment-meta strong {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 16px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-assignment-state {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
}

.doctor-assignment-actions span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.toggle-row {
  display: grid;
  grid-template-columns: auto auto minmax(0, 1fr);
  align-items: center;
  gap: 12px;
  padding-top: 8px;
}

.toggle-row strong {
  color: var(--color-text-primary);
  font-size: 13px;
}

.toggle-row p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 11px;
}

.switch input {
  position: absolute;
  opacity: 0;
  pointer-events: none;
}

.switch span {
  width: 40px;
  height: 22px;
  display: block;
  border-radius: 999px;
  padding: 2px;
  background: var(--color-text-muted);
}

.switch span::before {
  width: 18px;
  height: 18px;
  display: block;
  border-radius: 999px;
  background: var(--color-surface-elevated);
  content: "";
  transition: transform var(--motion-duration-sm) var(--motion-ease-standard);
}

.switch input:checked + span {
  background: var(--color-status-success);
}

.switch input:checked + span::before {
  transform: translateX(18px);
}

.editor-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.preview-panel {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 20px;
}

.preview-card {
  min-width: 0;
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 16px;
  background: var(--color-surface-elevated);
}

.preview-icon {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: var(--color-status-danger);
  color: var(--color-on-brand);
  font-size: 18px;
  font-weight: 800;
}

.preview-card h3 {
  overflow-wrap: anywhere;
  font-size: 14px;
  line-height: 18px;
}

.preview-card p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 16px;
}

.preview-footer {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-top: 4px;
}

.preview-footer strong {
  color: var(--color-brand-primary);
  font-size: 13px;
}

.preview-footer span {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.category-board {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 12px;
  padding: 20px;
}

.category-card {
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 16px;
  background: var(--color-surface-muted);
}

.category-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
}

.category-card span {
  color: var(--color-text-secondary);
  font-size: 12px;
}

@media (max-width: 1280px) {
  .editor-body {
    grid-template-columns: minmax(220px, 300px) minmax(0, 1fr);
  }

  .preview-panel {
    grid-column: 2;
  }
}

@media (max-width: 900px) {
  .services-tabs {
    overflow-x: auto;
  }

  .editor-body {
    min-height: 0;
    grid-template-columns: minmax(0, 1fr);
  }

  .preview-panel {
    grid-column: auto;
  }
}

@media (max-width: 640px) {
  .services-tabs {
    border-radius: 12px;
  }

  .service-editor-panel,
  .service-list-panel,
  .preview-panel,
  .category-board {
    border-radius: 12px;
  }

  .number-row,
  .toggle-row {
    grid-template-columns: minmax(0, 1fr);
  }

  .editor-heading,
  .panel-heading,
  .editor-actions,
  .preview-footer {
    align-items: stretch;
    flex-direction: column;
  }
}

@media (prefers-reduced-motion: reduce) {
  .switch span::before {
    transition: none;
  }
}
</style>
