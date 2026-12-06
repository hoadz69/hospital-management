<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { ArrowRight, Eye, GripVertical, Plus, RefreshCw, Save, Stethoscope } from "lucide-vue-next";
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
import { clinicOperationsClient } from "../services/clinicOperationsClient";

type EditorTab = "services" | "categories";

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
const formMessageTone = ref<"success" | "danger">("success");
const assignmentMessage = ref("");
const assignmentMessageTone = ref<"success" | "danger">("success");
const activeTab = ref<EditorTab>("services");
const selectedServiceId = ref<string | null>(null);
const editingService = ref<ClinicService | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const formDraft = ref<UpsertServiceRequest>({ ...emptyDraft });
const assignmentDraft = ref<Record<string, boolean>>({});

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
      value: option.value,
      label: option.label,
      count: services.value.filter((service) => service.category === option.value).length
    }))
);
const previewDescription = computed(() => {
  const description = formDraft.value.description.trim();
  return description || "Mô tả ngắn gọn về quy trình khám và quyền lợi sẽ hiển thị trên website phòng khám.";
});
const onlineBookingEnabled = computed({
  get: () => formDraft.value.status === "active",
  set: (enabled: boolean) => {
    formDraft.value.status = enabled ? "active" : "inactive";
  }
});

function statusTone(status: ServiceStatus) {
  if (status === "active") return "success";
  if (status === "draft") return "warning";
  return "neutral";
}

function statusLabel(status: ServiceStatus): string {
  if (status === "active") return "Đang mở đặt lịch";
  if (status === "draft") return "Bản nháp";
  return "Đang tạm ẩn";
}

function formatPriceVnd(price: number): string {
  const normalized = Number.isFinite(price) ? Math.max(0, Math.round(price)) : 0;
  return `${new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 0 }).format(normalized)} ₫`;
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
}

function openCreate() {
  selectedServiceId.value = null;
  editingService.value = null;
  formDraft.value = { ...emptyDraft };
  formMessage.value = "";
  assignmentMessage.value = "";
  assignmentDraft.value = {};
  activeTab.value = "services";
}

function resetDoctorAssignmentDraft() {
  assignmentDraft.value = Object.fromEntries(
    doctorAssignmentOptions.value.map((doctor) => [doctor.id, doctor.isAssigned])
  );
}

async function saveService() {
  const name = formDraft.value.name.trim();
  if (!name) {
    formMessageTone.value = "danger";
    formMessage.value = "Vui lòng nhập tên dịch vụ.";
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
    formMessageTone.value = "success";
    formMessage.value = "Đã lưu thông tin dịch vụ và bảng giá thành công.";
  } catch (error) {
    formMessageTone.value = "danger";
    formMessage.value = error instanceof Error ? error.message : "Không thể lưu thông tin dịch vụ.";
  } finally {
    savingService.value = false;
  }
}

async function saveDoctorAssignments() {
  if (!selectedServiceId.value) {
    assignmentMessageTone.value = "danger";
    assignmentMessage.value = "Vui lòng chọn hoặc lưu dịch vụ trước khi phân công bác sĩ.";
    return;
  }

  const changedDoctors = doctorAssignmentOptions.value.filter(
    (doctor) => (assignmentDraft.value[doctor.id] ?? false) !== doctor.isAssigned
  );
  if (changedDoctors.length === 0) {
    assignmentMessageTone.value = "danger";
    assignmentMessage.value = "Chưa có thay đổi nào về phân công bác sĩ.";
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
          throw new Error("Không tìm thấy bác sĩ trong danh sách hiện tại.");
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
    assignmentMessageTone.value = "success";
    assignmentMessage.value = `Đã cập nhật phân công cho ${updatedStaff.length} bác sĩ.`;
  } catch (error) {
    assignmentMessageTone.value = "danger";
    assignmentMessage.value = error instanceof Error ? error.message : "Không thể lưu phân công bác sĩ.";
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
    selectedServiceId.value = selectInitialServiceId(services.value, selectedServiceId.value);
    if (selectedService.value) {
      selectService(selectedService.value);
    } else {
      openCreate();
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được danh sách dịch vụ.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadServices);
</script>

<template>
  <div class="services-pricing-page">
    <div class="services-tabs" role="tablist" aria-label="Chế độ xem dịch vụ và danh mục">
      <button
        class="services-tab"
        :class="{ 'services-tab--active': activeTab === 'services' }"
        type="button"
        role="tab"
        :aria-selected="activeTab === 'services'"
        @click="selectEditorTab('services')"
      >
        Danh sách dịch vụ ({{ services.length }})
      </button>
      <button
        class="services-tab"
        :class="{ 'services-tab--active': activeTab === 'categories' }"
        type="button"
        role="tab"
        :aria-selected="activeTab === 'categories'"
        @click="selectEditorTab('categories')"
      >
        Danh mục ({{ categorySummaries.length }})
      </button>
      <div class="tabs-actions">
        <AppButton label="+ Thêm dịch vụ" size="sm" @click="openCreate">
          <template #icon>
            <Plus :size="15" />
          </template>
        </AppButton>
      </div>
    </div>

    <StatePanel v-if="loading" title="Đang tải danh sách dịch vụ..." tone="loading" busy />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section v-if="activeTab === 'categories'" class="category-board" aria-label="Tổng quan danh mục dịch vụ">
        <article v-for="category in categorySummaries" :key="category.value" class="category-card">
          <strong>{{ category.label }}</strong>
          <span>{{ category.count }} dịch vụ đang niêm yết</span>
        </article>
      </section>

      <section v-else class="editor-body" aria-label="Quản lý dịch vụ và bảng giá">
        <aside class="service-list-panel">
          <div class="panel-heading">
            <strong>Dịch vụ ({{ services.length }})</strong>
            <button type="button" class="add-inline-btn" @click="openCreate">
              <Plus :size="14" aria-hidden="true" />
              <span>Thêm mới</span>
            </button>
          </div>

          <EmptyState
            v-if="services.length === 0"
            label="Chưa có dịch vụ nào"
            helper="Tạo dịch vụ đầu tiên để hiển thị bảng giá trên website công khai."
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
                <GripVertical class="drag-handle" :size="14" aria-hidden="true" />
                <span class="service-row-copy">
                  <strong class="service-row-name">{{ service.name }}</strong>
                  <small class="service-row-price">{{ formatPriceVnd(service.price) }}</small>
                </span>
              </button>
            </section>
          </div>
        </aside>

        <form class="service-editor-panel" @submit.prevent="saveService">
          <div class="editor-heading">
            <div>
              <h2>{{ editingService ? formDraft.name || "Chi tiết dịch vụ" : "Thêm dịch vụ mới" }}</h2>
              <p>{{ categoryLabel(formDraft.category) }} · {{ formatPriceVnd(formDraft.price) }}</p>
            </div>
            <StatusPill :label="statusLabel(formDraft.status)" :tone="statusTone(formDraft.status)" dot />
          </div>

          <StatePanel v-if="formMessage" :title="formMessage" :tone="formMessageTone" />

          <label class="field field-wide">
            <span>Tên dịch vụ *</span>
            <input v-model="formDraft.name" type="text" placeholder="Ví dụ: Khám tổng quát chuyên sâu" required />
          </label>

          <label class="field field-wide">
            <span>Danh mục</span>
            <select v-model="formDraft.category">
              <option
                v-for="category in categoryOptions.filter((item) => item.value !== 'all')"
                :key="category.value"
                :value="category.value"
              >
                {{ category.label }}
              </option>
            </select>
          </label>

          <div class="number-row">
            <label class="field">
              <span>Thời lượng (phút)</span>
              <input v-model.number="formDraft.duration" type="number" min="5" step="5" required />
            </label>
            <label class="field">
              <span>Giá khám (VNĐ)</span>
              <input v-model.number="formDraft.price" type="number" min="0" step="10000" required />
            </label>
          </div>

          <label class="field field-wide">
            <span>Mô tả chi tiết</span>
            <textarea
              v-model="formDraft.description"
              rows="4"
              placeholder="Mô tả quy trình thực hiện, hạng mục bao gồm và lưu ý cho bệnh nhân..."
            />
          </label>

          <div class="doctor-section">
            <div class="doctor-section-heading">
              <span>Bác sĩ phụ trách</span>
              <small>{{ assignedDoctorNames.length }} bác sĩ đang phụ trách</small>
            </div>

            <StatePanel v-if="assignmentMessage" :title="assignmentMessage" :tone="assignmentMessageTone" />

            <div v-if="!selectedServiceId" class="assignment-empty">
              Vui lòng lưu dịch vụ mới trước khi phân công bác sĩ phụ trách.
            </div>
            <div v-else-if="doctorAssignmentOptions.length === 0" class="assignment-empty">
              Chưa có bác sĩ đang làm việc để phân công cho dịch vụ này.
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
                />
                <span class="doctor-assignment-meta">
                  <strong>{{ doctor.displayName }}</strong>
                  <small>{{ doctor.specialization || "Chưa cập nhật chuyên khoa" }}</small>
                </span>
                <span
                  class="doctor-assignment-state"
                  :class="{ 'is-assigned': assignmentDraft[doctor.id] }"
                >
                  {{ assignmentDraft[doctor.id] ? "Đã gán" : "Chưa gán" }}
                </span>
              </label>
            </div>

            <div v-if="selectedServiceId && doctorAssignmentOptions.length > 0" class="doctor-assignment-actions">
              <span>{{ assignedDoctorNames.length ? assignedDoctorNames.join(", ") : "Chưa có bác sĩ phụ trách" }}</span>
              <AppButton
                label="Lưu phân công"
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
            <div class="toggle-copy">
              <strong>Cho phép đặt lịch trực tuyến</strong>
              <p>Hiển thị dịch vụ này trong quy trình đặt lịch khám trực tuyến trên Website phòng khám.</p>
            </div>
          </div>

          <div class="editor-actions">
            <AppButton label="Tải lại" variant="secondary" :disabled="savingService" @click="loadServices">
              <template #icon>
                <RefreshCw :size="14" />
              </template>
            </AppButton>
            <AppButton label="Lưu dịch vụ" type="submit" :loading="savingService">
              <template #icon>
                <Save :size="14" />
              </template>
            </AppButton>
          </div>
        </form>

        <aside class="preview-panel" aria-label="Xem trước hiển thị trên Website">
          <div class="preview-panel-head">
            <Eye :size="15" aria-hidden="true" />
            <strong>Xem trước trên Website</strong>
          </div>
          <article class="preview-card">
            <div class="preview-card-top">
              <div class="preview-icon" aria-hidden="true">
                <Stethoscope :size="20" :stroke-width="2" />
              </div>
              <span class="preview-category">{{ categoryLabel(formDraft.category) }}</span>
            </div>
            <h3>{{ formDraft.name || "Tên dịch vụ khám" }}</h3>
            <p>{{ previewDescription }}</p>
            <div class="preview-meta">
              <span>Thời lượng dự kiến: {{ formDraft.duration || 30 }} phút</span>
            </div>
            <div class="preview-footer">
              <strong>Từ {{ formatPriceVnd(formDraft.price) }}</strong>
              <span class="preview-cta">
                Xem chi tiết
                <ArrowRight :size="14" aria-hidden="true" />
              </span>
            </div>
          </article>
        </aside>
      </section>
    </template>
  </div>
</template>

<style scoped>
.services-pricing-page {
  min-width: 0;
  display: grid;
  gap: 18px;
}

.services-tabs {
  min-height: 52px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 14px;
  padding: 6px 14px;
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.services-tab {
  position: relative;
  min-height: 38px;
  border: 0;
  border-radius: 9px;
  padding: 0 16px;
  background: transparent;
  color: var(--color-text-secondary, #475569);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.services-tab:hover:not(.services-tab--active) {
  background: #F1F5F9;
  color: #0F172A;
}

.services-tab--active {
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.tabs-actions {
  margin-left: auto;
  display: flex;
  align-items: center;
}

.category-board {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
  gap: 14px;
  padding: 18px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 16px;
  background: var(--color-surface-elevated, #FFFFFF);
}

.category-card {
  display: grid;
  gap: 6px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 16px;
  background: #F8FAFC;
}

.category-card strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
}

.category-card span {
  color: #475569;
  font-size: 12.5px;
}

.editor-body {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(220px, 270px) minmax(0, 1fr) minmax(240px, 300px);
  align-items: start;
  gap: 20px;
}

.service-list-panel,
.service-editor-panel,
.preview-panel {
  min-width: 0;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 16px;
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.service-list-panel {
  display: grid;
  align-content: start;
  gap: 10px;
  padding: 16px;
}

.panel-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-bottom: 10px;
  border-bottom: 1px solid #F1F5F9;
}

.panel-heading strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
}

.add-inline-btn {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px solid #99F6E4;
  border-radius: 8px;
  padding: 0 10px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.group-list,
.service-group {
  display: grid;
  gap: 6px;
}

.group-heading {
  border-radius: 7px;
  padding: 6px 10px;
  background: #F8FAFC;
  color: #475569;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.03em;
  text-transform: uppercase;
}

.service-row {
  min-width: 0;
  width: 100%;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 9px 10px;
  background: transparent;
  color: #0F172A;
  text-align: left;
  cursor: pointer;
  transition: background-color 130ms ease, border-color 130ms ease;
}

.service-row:hover:not(.service-row--active) {
  background: #F8FAFC;
  border-color: #E2E8F0;
}

.service-row--active {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.drag-handle {
  flex: 0 0 auto;
  color: #94A3B8;
}

.service-row-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.service-row-name {
  font-size: 13px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.service-row-price {
  color: #64748B;
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
}

.service-row--active .service-row-name {
  font-weight: 700;
}

.service-editor-panel {
  display: grid;
  align-content: start;
  gap: 16px;
  padding: 22px 24px;
}

.editor-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 14px;
  border-bottom: 1px solid #F1F5F9;
}

.editor-heading h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 700;
  line-height: 24px;
}

.editor-heading p {
  margin: 4px 0 0;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.field span,
.doctor-section-heading > span {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.field input,
.field select,
.field textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
}

.field input,
.field select {
  min-height: 42px;
  padding: 0 12px;
}

.field textarea {
  padding: 10px 12px;
  line-height: 20px;
  resize: vertical;
}

.number-row {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.doctor-section {
  display: grid;
  gap: 10px;
  padding-top: 6px;
}

.doctor-section-heading,
.doctor-assignment-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.doctor-section-heading small,
.doctor-assignment-actions span,
.doctor-assignment-meta small {
  color: #64748B;
  font-size: 12px;
}

.assignment-empty {
  border: 1px dashed #CBD5E1;
  border-radius: 10px;
  padding: 12px 14px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 12.5px;
}

.doctor-assignment-list {
  display: grid;
  gap: 8px;
}

.doctor-assignment-row {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FFFFFF;
  cursor: pointer;
}

.doctor-assignment-row--selected {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.doctor-assignment-row input {
  width: 16px;
  height: 16px;
  accent-color: #0D9488;
}

.doctor-assignment-meta {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.doctor-assignment-meta strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-assignment-state {
  border-radius: 999px;
  padding: 3px 9px;
  background: #F1F5F9;
  color: #64748B;
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.doctor-assignment-state.is-assigned {
  background: #CCFBF1;
  color: #0F766E;
}

.toggle-row {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px;
  background: #F8FAFC;
}

.toggle-copy {
  display: grid;
  gap: 2px;
}

.toggle-copy strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.toggle-copy p {
  margin: 0;
  color: #475569;
  font-size: 12px;
  line-height: 18px;
}

.switch {
  position: relative;
  width: 42px;
  height: 24px;
  flex: 0 0 auto;
  display: inline-block;
  margin-top: 2px;
}

.switch input {
  position: absolute;
  opacity: 0;
  width: 0;
  height: 0;
}

.switch span {
  position: absolute;
  inset: 0;
  border-radius: 999px;
  background: #CBD5E1;
  cursor: pointer;
  transition: background-color 150ms ease;
}

.switch span::before {
  position: absolute;
  top: 3px;
  left: 3px;
  width: 18px;
  height: 18px;
  border-radius: 999px;
  background: #FFFFFF;
  content: "";
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.2);
  transition: transform 150ms ease;
}

.switch input:checked + span {
  background: #0D9488;
}

.switch input:checked + span::before {
  transform: translateX(18px);
}

.editor-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 10px;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
}

.preview-panel {
  display: grid;
  align-content: start;
  gap: 14px;
  padding: 18px;
}

.preview-panel-head {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
  font-size: 13.5px;
}

.preview-panel-head strong {
  color: #0F172A;
}

.preview-card {
  display: grid;
  gap: 12px;
  border: 1px solid #CCFBF1;
  border-radius: 16px;
  padding: 18px;
  background: linear-gradient(180deg, #F0FDFA 0%, #FFFFFF 36%);
  box-shadow: 0 6px 20px rgba(13, 148, 136, 0.08);
}

.preview-card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.preview-icon {
  width: 42px;
  height: 42px;
  display: grid;
  place-items: center;
  border-radius: 12px;
  background: #0D9488;
  color: #FFFFFF;
}

.preview-category {
  border-radius: 999px;
  padding: 4px 10px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11px;
  font-weight: 700;
}

.preview-card h3 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
  line-height: 22px;
}

.preview-card p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

.preview-meta {
  color: #64748B;
  font-size: 12px;
}

.preview-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 12px;
  border-top: 1px solid #E2E8F0;
}

.preview-footer strong {
  color: #0F766E;
  font-size: 15px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.preview-cta {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #0D9488;
  font-size: 12.5px;
  font-weight: 700;
}

@media (max-width: 1180px) {
  .editor-body {
    grid-template-columns: minmax(220px, 260px) minmax(0, 1fr);
  }

  .preview-panel {
    grid-column: 1 / -1;
  }
}

@media (max-width: 820px) {
  .editor-body {
    grid-template-columns: minmax(0, 1fr);
  }

  .number-row {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
