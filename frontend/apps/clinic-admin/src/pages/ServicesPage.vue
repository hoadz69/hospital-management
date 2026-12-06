<script setup lang="ts">
import { computed, onMounted, ref, type Component } from "vue";
import {
  Activity,
  AlertTriangle,
  Apple,
  ArrowLeft,
  ArrowRight,
  ChevronDown,
  Clock,
  Eye,
  FlaskConical,
  HeartPulse,
  Plus,
  RefreshCw,
  Save,
  ScanLine,
  Search,
  ShieldCheck,
  Smile,
  Sparkles,
  Stethoscope,
  Users,
  X
} from "lucide-vue-next";
import type {
  ClinicService,
  ServiceCategory,
  ServiceStatus,
  StaffMember,
  UpsertServiceRequest
} from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildStaffServiceAssignmentRequest,
  categoryLabel,
  categoryOptions,
  getDoctorAssignmentOptions,
  groupServicesForPricingEditor,
  normalizeVietnameseSearchText,
  resolveServicePreviewVisual,
  selectInitialServiceId,
  serviceSupportsBhyt,
  toServiceEditorDraft,
  type ServicePreviewIconKey
} from "../components/servicesPricingEditorModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";

type EditorTab = "services" | "categories";
type MobilePane = "list" | "editor";

const emptyDraft: UpsertServiceRequest = {
  name: "",
  category: "general",
  description: "",
  duration: 30,
  price: 0,
  currency: "VND",
  status: "active"
};

const serviceIconMap: Record<ServicePreviewIconKey, Component> = {
  stethoscope: Stethoscope,
  heart: HeartPulse,
  smile: Smile,
  sparkles: Sparkles,
  apple: Apple,
  activity: Activity,
  flask: FlaskConical,
  scan: ScanLine,
  shield: ShieldCheck
};

const loading = ref(false);
const savingService = ref(false);
const errorMessage = ref("");
const formMessage = ref("");
const formMessageTone = ref<"success" | "danger">("success");
const activeTab = ref<EditorTab>("services");
const mobilePane = ref<MobilePane>("list");
const selectedServiceId = ref<string | null>(null);
const editingService = ref<ClinicService | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const formDraft = ref<UpsertServiceRequest>({ ...emptyDraft });
const assignmentDraft = ref<Record<string, boolean>>({});

const searchQuery = ref("");
const selectedCategoryFilter = ref<ServiceCategory | "all">("all");
const bhytOnly = ref(false);

const activeDoctors = computed(() =>
  staff.value.filter((member) => member.role === "doctor" && member.status === "active")
);

const filteredServices = computed(() => {
  const normalizedQuery = normalizeVietnameseSearchText(searchQuery.value);
  return services.value.filter((service) => {
    if (selectedCategoryFilter.value !== "all" && service.category !== selectedCategoryFilter.value) {
      return false;
    }

    if (bhytOnly.value && !serviceSupportsBhyt(service.category, service.name)) {
      return false;
    }

    if (normalizedQuery) {
      const haystack = normalizeVietnameseSearchText(
        `${service.name} ${categoryLabel(service.category)} ${service.description}`
      );
      if (!haystack.includes(normalizedQuery)) {
        return false;
      }
    }

    return true;
  });
});

const groupedServices = computed(() => groupServicesForPricingEditor(filteredServices.value));
const hasActiveListFilters = computed(
  () => searchQuery.value.trim().length > 0 || selectedCategoryFilter.value !== "all" || bhytOnly.value
);

const selectedService = computed(
  () => services.value.find((service) => service.id === selectedServiceId.value) ?? null
);

const doctorAssignmentOptions = computed(() => {
  if (selectedServiceId.value) {
    return getDoctorAssignmentOptions(staff.value, selectedServiceId.value);
  }

  return getDoctorAssignmentOptions(staff.value, "__new_service__");
});

const hasAssignmentChanges = computed(() =>
  doctorAssignmentOptions.value.some((doctor) => (assignmentDraft.value[doctor.id] ?? false) !== doctor.isAssigned)
);

const selectedAssignedDoctorCount = computed(() =>
  doctorAssignmentOptions.value.filter((doctor) => assignmentDraft.value[doctor.id] === true).length
);

const categorySummaries = computed(() =>
  categoryOptions
    .filter((option): option is { value: ServiceCategory; label: string } => option.value !== "all")
    .map((option) => {
      const items = services.value.filter((service) => service.category === option.value);
      const activeCount = items.filter((service) => service.status === "active").length;
      const visual = resolveServicePreviewVisual(option.value);
      return {
        value: option.value,
        label: option.label,
        count: items.length,
        activeCount,
        icon: visual.icon,
        toneClass: visual.toneClass
      };
    })
);

const previewVisual = computed(() => resolveServicePreviewVisual(formDraft.value.category, formDraft.value.name));

const previewDescription = computed(() => {
  const description = formDraft.value.description.trim();
  return description || "Mô tả ngắn gọn về quy trình khám, hạng mục bao gồm và quyền lợi dành cho bệnh nhân.";
});

const descriptionLength = computed(() => formDraft.value.description.length);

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

function resetDoctorAssignmentDraft() {
  assignmentDraft.value = Object.fromEntries(
    doctorAssignmentOptions.value.map((doctor) => [doctor.id, doctor.isAssigned])
  );
}

function selectService(service: ClinicService, switchMobile = false) {
  selectedServiceId.value = service.id;
  editingService.value = service;
  formDraft.value = toServiceEditorDraft(service);
  formMessage.value = "";
  resetDoctorAssignmentDraft();
  if (switchMobile) {
    mobilePane.value = "editor";
  }
}

function selectEditorTab(tab: EditorTab) {
  activeTab.value = tab;
}

function openCategoryFilter(category: ServiceCategory) {
  selectedCategoryFilter.value = category;
  activeTab.value = "services";
  mobilePane.value = "list";
}

function clearListFilters() {
  searchQuery.value = "";
  selectedCategoryFilter.value = "all";
  bhytOnly.value = false;
}

function openCreate() {
  selectedServiceId.value = null;
  editingService.value = null;
  formDraft.value = { ...emptyDraft };
  formMessage.value = "";
  assignmentDraft.value = Object.fromEntries(activeDoctors.value.map((doctor) => [doctor.id, false]));
  activeTab.value = "services";
  mobilePane.value = "editor";
}

async function saveDoctorAssignmentsForService(serviceId: string): Promise<number> {
  const currentOptions = getDoctorAssignmentOptions(staff.value, serviceId);
  const changedDoctors = currentOptions.filter(
    (doctor) => (assignmentDraft.value[doctor.id] ?? false) !== doctor.isAssigned
  );

  if (changedDoctors.length === 0) {
    return 0;
  }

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
  return updatedStaff.length;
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
    const request: UpsertServiceRequest = {
      ...formDraft.value,
      name,
      duration: Math.max(5, Number(formDraft.value.duration) || 30),
      price: Math.max(0, Number(formDraft.value.price) || 0)
    };
    const isEditing = editingService.value !== null;
    const saved = editingService.value
      ? await clinicOperationsClient.updateService(editingService.value.id, request)
      : await clinicOperationsClient.createService(request);

    services.value = isEditing
      ? services.value.map((item) => (item.id === saved.id ? saved : item))
      : [saved, ...services.value];

    selectedServiceId.value = saved.id;
    editingService.value = saved;
    formDraft.value = toServiceEditorDraft(saved);

    let updatedDoctorsCount = 0;
    try {
      updatedDoctorsCount = await saveDoctorAssignmentsForService(saved.id);
    } catch (assignmentError) {
      resetDoctorAssignmentDraft();
      formMessageTone.value = "danger";
      formMessage.value =
        assignmentError instanceof Error
          ? `Đã lưu dịch vụ, nhưng chưa cập nhật được phân công bác sĩ: ${assignmentError.message}`
          : "Đã lưu dịch vụ, nhưng chưa cập nhật được phân công bác sĩ.";
      return;
    }

    resetDoctorAssignmentDraft();
    formMessageTone.value = "success";
    formMessage.value =
      updatedDoctorsCount > 0
        ? `Đã lưu dịch vụ và cập nhật phân công cho ${updatedDoctorsCount} bác sĩ.`
        : "Đã lưu thông tin dịch vụ và bảng giá thành công.";
  } catch (error) {
    formMessageTone.value = "danger";
    formMessage.value = error instanceof Error ? error.message : "Không thể lưu thông tin dịch vụ.";
  } finally {
    savingService.value = false;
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
      selectService(selectedService.value, false);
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
      <div class="tabs-left">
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
      </div>

      <div class="tabs-actions">
        <AppButton label="Thêm dịch vụ" size="sm" @click="openCreate">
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
        <button
          v-for="category in categorySummaries"
          :key="category.value"
          type="button"
          class="category-card"
          @click="openCategoryFilter(category.value)"
        >
          <span class="category-card__icon" :class="category.toneClass" aria-hidden="true">
            <component :is="serviceIconMap[category.icon]" :size="20" :stroke-width="2" />
          </span>
          <div class="category-card__body">
            <strong>{{ category.label }}</strong>
            <span>{{ category.count }} dịch vụ · {{ category.activeCount }} đang mở đặt lịch</span>
          </div>
          <ArrowRight :size="15" class="category-card__arrow" aria-hidden="true" />
        </button>
      </section>

      <template v-else>
        <!-- Mobile Segmented Control (<= 820px) -->
        <div class="mobile-segmented" role="tablist" aria-label="Chuyển đổi danh sách và chỉnh sửa dịch vụ">
          <button
            type="button"
            role="tab"
            class="mobile-segmented__btn"
            :class="{ 'is-active': mobilePane === 'list' }"
            :aria-selected="mobilePane === 'list'"
            @click="mobilePane = 'list'"
          >
            Danh sách ({{ filteredServices.length }})
          </button>
          <button
            type="button"
            role="tab"
            class="mobile-segmented__btn"
            :class="{ 'is-active': mobilePane === 'editor' }"
            :aria-selected="mobilePane === 'editor'"
            @click="mobilePane = 'editor'"
          >
            Chỉnh sửa &amp; Xem trước
          </button>
        </div>

        <section
          class="editor-body"
          :data-mobile-pane="mobilePane"
          aria-label="Quản lý dịch vụ và bảng giá"
        >
          <!-- Cột 1: Danh sách dịch vụ -->
          <aside class="service-list-panel" aria-label="Danh sách dịch vụ phòng khám">
            <div class="panel-heading">
              <strong>Danh sách dịch vụ</strong>
              <span class="count-pill">{{ filteredServices.length }}/{{ services.length }}</span>
            </div>

            <div class="list-search-box">
              <Search :size="15" class="list-search-icon" aria-hidden="true" />
              <input
                v-model="searchQuery"
                type="search"
                placeholder="Tìm tên dịch vụ..."
                aria-label="Tìm tên dịch vụ"
                autocomplete="off"
              />
              <button
                v-if="searchQuery.trim()"
                type="button"
                class="list-search-clear"
                aria-label="Xóa từ khóa tìm kiếm"
                @click="searchQuery = ''"
              >
                <X :size="13" :stroke-width="2.2" aria-hidden="true" />
              </button>
            </div>

            <div class="list-filter-row">
              <div class="select-wrap select-wrap--compact">
                <select
                  v-model="selectedCategoryFilter"
                  class="styled-select styled-select--compact"
                  aria-label="Lọc theo chuyên khoa"
                >
                  <option value="all">Tất cả chuyên khoa</option>
                  <option
                    v-for="cat in categoryOptions.filter((item) => item.value !== 'all')"
                    :key="cat.value"
                    :value="cat.value"
                  >
                    {{ cat.label }}
                  </option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>

              <button
                type="button"
                class="bhyt-filter-chip"
                :class="{ 'is-active': bhytOnly }"
                :aria-pressed="bhytOnly"
                title="Chỉ hiển thị dịch vụ hỗ trợ BHYT"
                aria-label="Lọc dịch vụ hỗ trợ BHYT"
                @click="bhytOnly = !bhytOnly"
              >
                <ShieldCheck :size="13" :stroke-width="2.2" aria-hidden="true" />
                <span>BHYT</span>
              </button>
            </div>

            <EmptyState
              v-if="services.length === 0"
              label="Chưa có dịch vụ nào"
              helper="Tạo dịch vụ đầu tiên để hiển thị bảng giá trên website công khai."
            />

            <div v-else-if="groupedServices.length === 0" class="list-empty-filter">
              <p>Không tìm thấy dịch vụ phù hợp với bộ lọc hiện tại.</p>
              <button v-if="hasActiveListFilters" type="button" class="reset-filter-btn" @click="clearListFilters">
                Xóa bộ lọc
              </button>
            </div>

            <div v-else class="group-list">
              <section v-for="group in groupedServices" :key="group.category" class="service-group">
                <div class="group-heading">{{ group.label }} ({{ group.services.length }})</div>
                <button
                  v-for="service in group.services"
                  :key="service.id"
                  class="service-row"
                  :class="{ 'service-row--active': selectedServiceId === service.id }"
                  type="button"
                  @click="selectService(service, true)"
                >
                  <span
                    class="status-dot"
                    :data-status="service.status"
                    :title="statusLabel(service.status)"
                    aria-hidden="true"
                  ></span>
                  <span class="service-row-copy">
                    <strong class="service-row-name">{{ service.name }}</strong>
                    <span class="service-row-meta">
                      <span class="service-row-price">{{ formatPriceVnd(service.price) }}</span>
                      <span class="meta-sep" aria-hidden="true">·</span>
                      <span class="service-row-duration">{{ service.duration }} phút</span>
                      <span
                        v-if="serviceSupportsBhyt(service.category, service.name)"
                        class="mini-bhyt-chip"
                      >
                        BHYT
                      </span>
                    </span>
                  </span>
                </button>
              </section>
            </div>
          </aside>

          <!-- Cột 2: Biểu mẫu chỉnh sửa 2 cột -->
          <form class="service-editor-panel" @submit.prevent="saveService">
            <button type="button" class="mobile-back-list-btn" @click="mobilePane = 'list'">
              <ArrowLeft :size="14" :stroke-width="2.2" aria-hidden="true" />
              <span>Đổi dịch vụ</span>
            </button>

            <div class="editor-heading">
              <div class="editor-heading__copy">
                <h2>{{ editingService ? formDraft.name || "Chi tiết dịch vụ" : "Thêm dịch vụ mới" }}</h2>
                <p>
                  <span>{{ categoryLabel(formDraft.category) }}</span>
                  <span aria-hidden="true">·</span>
                  <span class="tabular-price">{{ formatPriceVnd(formDraft.price) }}</span>
                </p>
              </div>
              <StatusPill :label="statusLabel(formDraft.status)" :tone="statusTone(formDraft.status)" dot />
            </div>

            <StatePanel v-if="formMessage" :title="formMessage" :tone="formMessageTone" />

            <div class="form-grid-2col">
              <!-- Hàng 1 -->
              <label class="field">
                <span class="field-label">Tên dịch vụ <em class="required-star">*</em></span>
                <input
                  v-model="formDraft.name"
                  type="text"
                  placeholder="Ví dụ: Khám tổng quát chuyên sâu"
                  required
                />
              </label>

              <label class="field">
                <span class="field-label">Danh mục chuyên khoa</span>
                <div class="select-wrap">
                  <select v-model="formDraft.category" class="styled-select">
                    <option
                      v-for="category in categoryOptions.filter((item) => item.value !== 'all')"
                      :key="category.value"
                      :value="category.value"
                    >
                      {{ category.label }}
                    </option>
                  </select>
                  <ChevronDown :size="16" class="select-chevron" aria-hidden="true" />
                </div>
              </label>

              <!-- Hàng 2 -->
              <label class="field">
                <span class="field-label">Thời lượng khám (phút)</span>
                <input
                  v-model.number="formDraft.duration"
                  type="number"
                  min="5"
                  step="5"
                  class="tabular-input"
                  required
                />
              </label>

              <label class="field">
                <span class="field-label field-label--split">
                  <span>Giá khám (VNĐ)</span>
                  <span class="price-preview-badge">{{ formatPriceVnd(formDraft.price) }}</span>
                </span>
                <input
                  v-model.number="formDraft.price"
                  type="number"
                  min="0"
                  step="10000"
                  class="tabular-input"
                  required
                />
              </label>

              <!-- Hàng 3 -->
              <label class="field field-span-2">
                <span class="field-label field-label--split">
                  <span>Mô tả chi tiết</span>
                  <span class="char-counter" :class="{ 'is-over': descriptionLength > 300 }">
                    {{ descriptionLength }} / 300
                  </span>
                </span>
                <textarea
                  v-model="formDraft.description"
                  rows="3"
                  placeholder="Mô tả quy trình thực hiện, hạng mục bao gồm và lưu ý cho bệnh nhân..."
                />
              </label>

              <!-- Hàng 4: Bác sĩ phụ trách -->
              <div class="doctor-section field-span-2">
                <div class="doctor-section-heading">
                  <div class="doctor-heading-left">
                    <span>Bác sĩ phụ trách</span>
                    <span v-if="hasAssignmentChanges" class="assignment-dirty-badge">
                      Có thay đổi phân công
                    </span>
                  </div>
                  <small>{{ selectedAssignedDoctorCount }} bác sĩ đang phụ trách</small>
                </div>

                <div v-if="doctorAssignmentOptions.length === 0" class="assignment-empty">
                  Chưa có bác sĩ đang làm việc để phân công cho dịch vụ này.
                </div>
                <div v-else class="doctor-assignment-grid">
                  <label
                    v-for="doctor in doctorAssignmentOptions"
                    :key="doctor.id"
                    class="doctor-assignment-row"
                    :class="{ 'doctor-assignment-row--selected': assignmentDraft[doctor.id] }"
                  >
                    <input
                      v-model="assignmentDraft[doctor.id]"
                      type="checkbox"
                      :disabled="savingService"
                    />
                    <span class="doctor-assignment-meta">
                      <strong>{{ doctor.displayName }}</strong>
                      <small>{{ doctor.specialization || "Chưa cập nhật chuyên khoa" }}</small>
                    </span>
                    <span v-if="assignmentDraft[doctor.id]" class="doctor-assignment-state is-assigned">
                      Phụ trách
                    </span>
                  </label>
                </div>
              </div>

              <!-- Hàng 5: Công tắc đặt lịch trực tuyến -->
              <div class="toggle-block field-span-2">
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

                <p v-if="!onlineBookingEnabled" class="booking-paused-note" role="status">
                  <AlertTriangle :size="15" aria-hidden="true" />
                  <span>
                    Dịch vụ hiện đang tạm ẩn khỏi quy trình đặt lịch trực tuyến trên Website công khai.
                  </span>
                </p>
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

          <!-- Cột 3: Xem trước 1:1 thẻ dịch vụ :5173 -->
          <aside class="preview-panel" aria-label="Xem trước hiển thị trên Website">
            <div class="preview-panel-head">
              <div class="preview-panel-title">
                <Eye :size="15" aria-hidden="true" />
                <strong>Xem trước trên Website</strong>
              </div>
              <span
                class="preview-visibility-pill"
                :class="formDraft.status === 'active' ? 'is-live' : 'is-hidden'"
              >
                {{ formDraft.status === "active" ? "Đang hiển thị" : "Đang tạm ẩn" }}
              </span>
            </div>

            <article
              class="public-preview-card"
              :class="{ 'public-preview-card--dimmed': formDraft.status !== 'active' }"
            >
              <!-- Hàng 1: Icon chuyên khoa + Pill thời lượng -->
              <div class="public-card-top">
                <span class="public-service-icon" :class="previewVisual.toneClass" aria-hidden="true">
                  <component :is="serviceIconMap[previewVisual.icon]" :size="20" :stroke-width="2" />
                </span>
                <span class="public-duration-pill">
                  <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                  <span>{{ formDraft.duration || 30 }} phút</span>
                </span>
              </div>

              <!-- Hàng 2: Chip chuyên khoa + BHYT -->
              <div class="public-card-tags">
                <span class="public-cat-tag">{{ previewVisual.categoryLabel }}</span>
                <span v-if="previewVisual.supportsBhyt" class="public-bhyt-badge">
                  <ShieldCheck :size="12" :stroke-width="2.2" aria-hidden="true" />
                  <span>Hỗ trợ BHYT</span>
                </span>
              </div>

              <!-- Hàng 3: Tên dịch vụ + Mô tả 3 dòng -->
              <h3>{{ formDraft.name.trim() || "Tên dịch vụ khám" }}</h3>
              <p>{{ previewDescription }}</p>

              <!-- Hàng 4: Footer giá + CTA -->
              <div class="public-card-footer">
                <strong class="public-service-price">{{ formatPriceVnd(formDraft.price) }}</strong>
                <span class="public-book-pill">
                  <span>Đặt lịch khám</span>
                  <ArrowRight :size="13" :stroke-width="2.2" aria-hidden="true" />
                </span>
              </div>
            </article>

            <div class="preview-panel-foot">
              <Users :size="14" aria-hidden="true" />
              <span>
                {{
                  selectedAssignedDoctorCount > 0
                    ? `${selectedAssignedDoctorCount} bác sĩ phụ trách dịch vụ này`
                    : "Chưa phân công bác sĩ phụ trách"
                }}
              </span>
            </div>
          </aside>
        </section>
      </template>
    </template>
  </div>
</template>

<style scoped>
.services-pricing-page {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.services-tabs {
  min-height: 54px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  padding: 7px 14px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.tabs-left {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.services-tab {
  min-height: 38px;
  border: 0;
  border-radius: 10px;
  padding: 0 15px;
  background: transparent;
  color: var(--color-text-secondary, #475569);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.services-tab:hover:not(.services-tab--active) {
  background: #f1f5f9;
  color: #0f172a;
}

.services-tab--active {
  background: #f0fdfa;
  color: #0f766e;
  font-weight: 700;
}

.tabs-actions {
  display: flex;
  align-items: center;
}

/* Tab Danh mục */
.category-board {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
  gap: 14px;
  padding: 18px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 16px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.category-card {
  display: flex;
  align-items: center;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 14px 16px;
  background: #f8fafc;
  text-align: left;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, transform 150ms ease;
}

.category-card:hover {
  border-color: #99f6e4;
  background: #f0fdfa;
  transform: translateY(-1px);
}

.category-card__icon {
  width: 40px;
  height: 40px;
  border-radius: 11px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.category-card__body {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 3px;
}

.category-card__body strong {
  color: #0f172a;
  font-size: 14px;
  font-weight: 700;
}

.category-card__body span {
  color: #475569;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.category-card__arrow {
  color: #94a3b8;
  flex-shrink: 0;
}

.category-card:hover .category-card__arrow {
  color: #0f766e;
}

/* Mobile Segmented Control */
.mobile-segmented {
  display: none;
}

.mobile-back-list-btn {
  display: none;
}

/* Layout 3 cột Desktop */
.editor-body {
  min-width: 0;
  display: grid;
  grid-template-columns: 310px minmax(0, 1fr) 320px;
  align-items: start;
  gap: 18px;
}

.service-list-panel,
.service-editor-panel,
.preview-panel {
  min-width: 0;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 16px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
}

/* Cột 1: Danh sách dịch vụ */
.service-list-panel {
  position: sticky;
  top: 20px;
  max-height: calc(100vh - 120px);
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 15px;
}

.panel-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.panel-heading strong {
  color: #0f172a;
  font-size: 14px;
  font-weight: 700;
}

.count-pill {
  border-radius: 999px;
  padding: 2px 9px;
  background: #f1f5f9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.list-search-box {
  position: relative;
  display: flex;
  align-items: center;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.list-search-box:focus-within {
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.18);
}

.list-search-icon {
  position: absolute;
  left: 10px;
  color: #64748b;
  pointer-events: none;
}

.list-search-box input {
  width: 100%;
  min-height: 38px;
  padding: 0 32px 0 32px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
  outline: none;
}

.list-search-box input::placeholder {
  color: #94a3b8;
}

.list-search-clear {
  position: absolute;
  right: 6px;
  width: 24px;
  height: 24px;
  border: 0;
  border-radius: 999px;
  background: #f1f5f9;
  color: #475569;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.list-search-clear:hover {
  background: #e2e8f0;
  color: #0f172a;
}

.list-filter-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 8px;
  align-items: center;
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
  min-width: 0;
}

.styled-select {
  appearance: none;
  -webkit-appearance: none;
  -moz-appearance: none;
  width: 100%;
  min-height: 42px;
  padding: 0 34px 0 12px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13.5px;
  cursor: pointer;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.styled-select--compact {
  min-height: 34px;
  padding: 0 28px 0 10px;
  font-size: 12px;
  font-weight: 600;
  border-radius: 9px;
}

.styled-select:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.select-chevron {
  position: absolute;
  right: 10px;
  color: #64748b;
  pointer-events: none;
}

.select-wrap--compact .select-chevron {
  right: 8px;
}

.bhyt-filter-chip {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  padding: 0 9px;
  background: #ffffff;
  color: #475569;
  font: inherit;
  font-size: 11.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: all 140ms ease;
}

.bhyt-filter-chip:hover {
  border-color: #99f6e4;
  color: #0f766e;
}

.bhyt-filter-chip.is-active {
  border-color: #0d9488;
  background: #ecfdf5;
  color: #047857;
}

.list-empty-filter {
  border: 1px dashed #cbd5e1;
  border-radius: 12px;
  padding: 18px 14px;
  background: #f8fafc;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.list-empty-filter p {
  margin: 0;
  color: #64748b;
  font-size: 12.5px;
  line-height: 18px;
}

.reset-filter-btn {
  min-height: 32px;
  border: 1px solid #99f6e4;
  border-radius: 8px;
  padding: 0 12px;
  background: #f0fdfa;
  color: #0f766e;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.group-list {
  min-height: 0;
  overflow-y: auto;
  display: grid;
  align-content: start;
  gap: 10px;
  padding-right: 2px;
}

.service-group {
  display: grid;
  gap: 4px;
}

.group-heading {
  border-radius: 7px;
  padding: 5px 9px;
  background: #f8fafc;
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
  align-items: flex-start;
  gap: 9px;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 9px 10px;
  background: transparent;
  color: #0f172a;
  text-align: left;
  cursor: pointer;
  transition: background-color 130ms ease, border-color 130ms ease;
}

.service-row:hover:not(.service-row--active) {
  background: #f8fafc;
  border-color: #e2e8f0;
}

.service-row--active {
  border-color: #99f6e4;
  background: #f0fdfa;
}

.status-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  flex: 0 0 8px;
  margin-top: 5px;
  background: #94a3b8;
}

.status-dot[data-status="active"] {
  background: #10b981;
}

.status-dot[data-status="draft"] {
  background: #f59e0b;
}

.status-dot[data-status="inactive"] {
  background: #94a3b8;
}

.service-row-copy {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 4px;
}

.service-row-name {
  font-size: 13px;
  line-height: 1.35;
  font-weight: 600;
  color: #0f172a;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.service-row--active .service-row-name {
  color: #0f766e;
  font-weight: 700;
}

.service-row-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 5px;
  font-size: 11.5px;
  color: #64748b;
}

.service-row-price {
  color: #0f766e;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.meta-sep {
  color: #cbd5e1;
}

.service-row-duration {
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.mini-bhyt-chip {
  padding: 1px 6px;
  border-radius: 999px;
  background: #ecfdf5;
  border: 1px solid #a7f3d0;
  color: #047857;
  font-size: 10px;
  font-weight: 700;
  line-height: 14px;
}

/* Cột 2: Biểu mẫu chỉnh sửa 2 cột */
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
  border-bottom: 1px solid #f1f5f9;
}

.editor-heading__copy {
  min-width: 0;
  flex: 1;
}

.editor-heading h2 {
  margin: 0;
  color: #0f172a;
  font-size: 18px;
  font-weight: 700;
  line-height: 1.35;
}

.editor-heading p {
  margin: 4px 0 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.tabular-price {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.form-grid-2col {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  align-items: end;
  gap: 14px;
}

.field-span-2 {
  grid-column: 1 / -1;
}

.field {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 6px;
}

.field-label {
  min-height: 24px;
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.field-label--split {
  display: flex;
  flex-wrap: nowrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.required-star {
  color: #dc2626;
  font-style: normal;
}

.price-preview-badge {
  border-radius: 999px;
  padding: 2px 8px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
  font-size: 11px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.char-counter {
  color: #64748b;
  font-size: 11.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.char-counter.is-over {
  color: #d97706;
}

.field input,
.field textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13.5px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.field input {
  min-height: 42px;
  padding: 0 12px;
}

.tabular-input {
  font-variant-numeric: tabular-nums;
}

.field textarea {
  padding: 10px 12px;
  line-height: 20px;
  resize: vertical;
}

.field input:focus,
.field textarea:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

/* Bác sĩ phụ trách */
.doctor-section {
  display: grid;
  gap: 10px;
  padding-top: 4px;
}

.doctor-section-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.doctor-heading-left {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.doctor-heading-left > span:first-child {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.assignment-dirty-badge {
  border-radius: 999px;
  padding: 2px 8px;
  background: #fef3c7;
  border: 1px solid #fde68a;
  color: #b45309;
  font-size: 11px;
  font-weight: 700;
}

.doctor-section-heading small {
  color: #64748b;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.assignment-empty {
  border: 1px dashed #cbd5e1;
  border-radius: 10px;
  padding: 12px 14px;
  background: #f8fafc;
  color: #64748b;
  font-size: 12.5px;
}

.doctor-assignment-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  max-height: 210px;
  overflow-y: auto;
  padding-right: 2px;
}

.doctor-assignment-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 9px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 9px 11px;
  background: #ffffff;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.doctor-assignment-row:hover {
  border-color: #cbd5e1;
  background: #f8fafc;
}

.doctor-assignment-row--selected {
  border-color: #99f6e4;
  background: #f0fdfa;
}

.doctor-assignment-row input {
  width: 16px;
  height: 16px;
  accent-color: #0d9488;
  cursor: pointer;
}

.doctor-assignment-meta {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 1px;
}

.doctor-assignment-meta strong {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-assignment-meta small {
  color: #64748b;
  font-size: 11px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-assignment-state {
  border-radius: 999px;
  padding: 2px 8px;
  background: #f1f5f9;
  color: #64748b;
  font-size: 10.5px;
  font-weight: 700;
  white-space: nowrap;
}

.doctor-assignment-state.is-assigned {
  background: #ccfbf1;
  color: #0f766e;
}

/* Công tắc đặt lịch trực tuyến */
.toggle-block {
  display: grid;
  gap: 8px;
}

.toggle-row {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 13px 14px;
  background: #f8fafc;
}

.toggle-copy {
  display: grid;
  gap: 2px;
}

.toggle-copy strong {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
}

.toggle-copy p {
  margin: 0;
  color: #475569;
  font-size: 12px;
  line-height: 18px;
}

.booking-paused-note {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #fde68a;
  border-radius: 10px;
  padding: 9px 12px;
  background: #fffbeb;
  color: #92400e;
  font-size: 12px;
  font-weight: 500;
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
  background: #cbd5e1;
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
  background: #ffffff;
  content: "";
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.2);
  transition: transform 150ms ease;
}

.switch input:checked + span {
  background: #0d9488;
}

.switch input:checked + span::before {
  transform: translateX(18px);
}

.editor-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #f1f5f9;
}

/* Cột 3: Live Preview 1:1 public-web */
.preview-panel {
  position: sticky;
  top: 20px;
  display: grid;
  align-content: start;
  gap: 14px;
  padding: 16px;
}

.preview-panel-head {
  display: flex;
  flex-wrap: nowrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.preview-panel-title {
  min-width: 0;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0f766e;
  font-size: 13px;
  white-space: nowrap;
}

.preview-panel-title strong {
  color: #0f172a;
  font-weight: 700;
}

.preview-visibility-pill {
  border-radius: 999px;
  padding: 3px 9px;
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.preview-visibility-pill.is-live {
  background: #ecfdf5;
  color: #047857;
}

.preview-visibility-pill.is-hidden {
  background: #f1f5f9;
  color: #64748b;
}

.public-preview-card {
  display: grid;
  gap: 11px;
  padding: 18px;
  border-radius: 18px;
  border: 1px solid #e2e8f0;
  background: #ffffff;
  box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
  transition: opacity 150ms ease;
}

.public-preview-card--dimmed {
  opacity: 0.72;
}

.public-card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.public-service-icon,
.category-card__icon {
  background: #ccfbf1;
  color: #0f766e;
}

.public-service-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.service-tone-rose {
  background: #ffe4e6 !important;
  color: #be123c !important;
}

.service-tone-violet {
  background: #ede9fe !important;
  color: #6d28d9 !important;
}

.service-tone-amber {
  background: #fef3c7 !important;
  color: #b45309 !important;
}

.service-tone-emerald {
  background: #d1fae5 !important;
  color: #047857 !important;
}

.service-tone-sky {
  background: #e0f2fe !important;
  color: #0369a1 !important;
}

.service-tone-teal {
  background: #ccfbf1 !important;
  color: #0f766e !important;
}

.public-duration-pill {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #f1f5f9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.public-card-tags {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.public-cat-tag {
  display: inline-flex;
  align-items: center;
  padding: 3px 10px;
  border-radius: 999px;
  background: #f0fdfa;
  border: 1px solid #ccfbf1;
  color: #0f766e;
  font-size: 11.5px;
  font-weight: 700;
}

.public-bhyt-badge {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 3px 9px;
  border-radius: 999px;
  background: #ecfdf5;
  border: 1px solid #a7f3d0;
  color: #047857;
  font-size: 11px;
  font-weight: 700;
}

.public-preview-card h3 {
  margin: 0;
  color: #0f172a;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.4;
}

.public-preview-card p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 1.55;
  display: -webkit-box;
  -webkit-line-clamp: 3;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.public-card-footer {
  display: flex;
  flex-wrap: nowrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-top: 12px;
  border-top: 1px solid #f1f5f9;
}

.public-service-price {
  color: #0f766e;
  font-size: 16px;
  font-weight: 800;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.public-book-pill {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 34px;
  padding: 0 12px;
  border-radius: 999px;
  background: #0d9488;
  color: #ffffff;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.preview-panel-foot {
  display: flex;
  align-items: center;
  gap: 7px;
  border-radius: 10px;
  padding: 9px 11px;
  background: #f8fafc;
  border: 1px solid #f1f5f9;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

@media (max-width: 1220px) {
  .editor-body {
    grid-template-columns: 300px minmax(0, 1fr);
  }

  .preview-panel {
    position: static;
    grid-column: 1 / -1;
  }
}

@media (max-width: 640px) {
  .tabs-actions {
    width: 100%;
  }

  .tabs-actions :deep(button) {
    width: 100%;
    justify-content: center;
  }
}

@media (max-width: 820px) {
  .mobile-segmented {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 6px;
    padding: 5px;
    border: 1px solid #e2e8f0;
    border-radius: 12px;
    background: #ffffff;
  }

  .mobile-segmented__btn {
    min-height: 44px;
    border: 0;
    border-radius: 9px;
    padding: 0 10px;
    background: transparent;
    color: #475569;
    font: inherit;
    font-size: 13px;
    font-weight: 600;
    cursor: pointer;
    transition: background-color 140ms ease, color 140ms ease;
  }

  .mobile-segmented__btn.is-active {
    background: #0d9488;
    color: #ffffff;
    font-weight: 700;
  }

  .mobile-back-list-btn {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    justify-self: start;
    min-height: 36px;
    border: 1px solid #cbd5e1;
    border-radius: 9px;
    padding: 0 12px;
    background: #ffffff;
    color: #0f172a;
    font: inherit;
    font-size: 12.5px;
    font-weight: 600;
    cursor: pointer;
  }

  .editor-body {
    grid-template-columns: minmax(0, 1fr);
  }

  .service-list-panel {
    position: static;
    max-height: none;
  }

  .editor-body[data-mobile-pane="list"] .service-editor-panel,
  .editor-body[data-mobile-pane="list"] .preview-panel {
    display: none;
  }

  .editor-body[data-mobile-pane="editor"] .service-list-panel {
    display: none;
  }

  .service-editor-panel {
    padding: 18px 16px;
  }

  .form-grid-2col,
  .doctor-assignment-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .field-span-2 {
    grid-column: auto;
  }
}
</style>
