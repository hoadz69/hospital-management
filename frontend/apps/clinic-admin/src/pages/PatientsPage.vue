<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink } from "vue-router";
import {
  AlertTriangle,
  ArrowLeft,
  ChevronDown,
  Clock,
  Eye,
  EyeOff,
  FileHeart,
  FileText,
  HeartPulse,
  Pencil,
  PhoneCall,
  Plus,
  Search,
  ShieldCheck,
  StickyNote,
  X
} from "lucide-vue-next";
import type { CreatePatientRequest, Patient, PatientProfileAccessAudit } from "@clinic-saas/shared-types";
import { EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildPatientDetail,
  filterPatientDirectoryRows,
  patientLastVisitOptions,
  patientProfileTabLabels,
  patientTagOptions,
  toPatientDirectoryRows,
  translateAuditReason,
  translateAuditSection,
  translateInsuranceVerifyStatus,
  type PatientDirectoryFilter,
  type PatientProfileTab
} from "../components/patientDirectoryModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import {
  calculateAgeVn,
  formatAllergyItems,
  formatDateTimeVn,
  formatDateVn,
  normalizeDoctorDisplayName,
  parseDateVnToIso
} from "../utils/vietnameseName";

const loading = ref(false);
const errorMessage = ref("");
const patients = ref<Patient[]>([]);
const selectedPatientId = ref<string | null>(null);
const activeDetailTab = ref<PatientProfileTab>("History");
const mobilePane = ref<"list" | "detail">("list");
const phoneRevealed = ref(false);
const revealingPhone = ref(false);

const patientActionStatus = ref("");
const patientActionTone = ref<"success" | "danger">("success");
const detailLoading = ref(false);
const profileAccessAuditLoading = ref(false);
const profileAccessAuditRows = ref<PatientProfileAccessAudit[]>([]);

const showCreatePatientModal = ref(false);
const creatingPatient = ref(false);
const createModalError = ref("");
const filters = ref<PatientDirectoryFilter>({
  query: "",
  status: "active",
  lastVisit: "all",
  tag: "all"
});
const createPatientForm = ref<CreatePatientRequest>(buildEmptyCreatePatientForm());
const createDobInput = ref("");

const filteredPatients = computed(() => filterPatientDirectoryRows(patients.value, filters.value));
const directoryRows = computed(() => toPatientDirectoryRows(filteredPatients.value));
const selectedPatient = computed(
  () => patients.value.find((patient) => patient.id === selectedPatientId.value) ?? filteredPatients.value[0] ?? null
);
const patientDetail = computed(() => (selectedPatient.value ? buildPatientDetail(selectedPatient.value) : null));
const selectedAllergies = computed(() => formatAllergyItems(selectedPatient.value));
const insuranceStatusMeta = computed(() =>
  translateInsuranceVerifyStatus(selectedPatient.value?.insurance?.verifyStatus)
);
const createDobPreview = computed(() => {
  const iso = parseDateVnToIso(createDobInput.value);
  if (!iso) return "";
  const formatted = formatDateVn(iso, "");
  const age = calculateAgeVn(iso);
  return age !== null ? `${formatted} (${age} tuổi)` : formatted;
});

watch(selectedPatientId, () => {
  phoneRevealed.value = false;
});

function buildEmptyCreatePatientForm(): CreatePatientRequest {
  return {
    fullName: "",
    gender: "female",
    dateOfBirth: "",
    phone: "",
    email: "",
    address: ""
  };
}

function selectPatient(patientId: string) {
  selectedPatientId.value = patientId;
  activeDetailTab.value = "History";
  phoneRevealed.value = false;
  profileAccessAuditRows.value = [];
  patientActionStatus.value = "";
  mobilePane.value = "detail";
  void loadPatientDetail(patientId);
}

function selectPatientDetailTab(tab: PatientProfileTab) {
  activeDetailTab.value = tab;
  if (tab === "Communication log" && selectedPatient.value && profileAccessAuditRows.value.length === 0) {
    void loadPatientProfileAccessAudits(selectedPatient.value.id);
  }
}

function handleFilterChange() {
  selectedPatientId.value = filteredPatients.value[0]?.id ?? null;
  phoneRevealed.value = false;
  void loadPatients();
}

function openCreatePatientModal() {
  createPatientForm.value = buildEmptyCreatePatientForm();
  createDobInput.value = "";
  createModalError.value = "";
  showCreatePatientModal.value = true;
}

function closeCreatePatientModal() {
  if (creatingPatient.value) return;
  showCreatePatientModal.value = false;
  createModalError.value = "";
}

async function createPatient() {
  createModalError.value = "";
  const fullName = createPatientForm.value.fullName.trim();
  const phone = createPatientForm.value.phone.trim();
  const parsedDobIso = parseDateVnToIso(createDobInput.value);
  if (!fullName || !phone || !parsedDobIso) {
    createModalError.value = "Vui lòng nhập đầy đủ họ tên, số điện thoại và ngày sinh hợp lệ (DD/MM/YYYY).";
    return;
  }

  creatingPatient.value = true;
  patientActionStatus.value = "";
  try {
    const created = await clinicOperationsClient.createPatient({
      ...createPatientForm.value,
      fullName,
      dateOfBirth: parsedDobIso,
      phone,
      email: createPatientForm.value.email.trim(),
      address: createPatientForm.value.address.trim()
    });
    patients.value = [created, ...patients.value.filter((patient) => patient.id !== created.id)];
    selectedPatientId.value = created.id;
    activeDetailTab.value = "History";
    mobilePane.value = "detail";
    showCreatePatientModal.value = false;
    createPatientForm.value = buildEmptyCreatePatientForm();
    createDobInput.value = "";
    patientActionTone.value = "success";
    patientActionStatus.value = `Đã tiếp nhận hồ sơ bệnh nhân ${created.fullName} thành công.`;
  } catch (error) {
    createModalError.value = error instanceof Error ? error.message : "Không thể tạo hồ sơ bệnh nhân mới.";
  } finally {
    creatingPatient.value = false;
  }
}

async function togglePhoneReveal() {
  const patient = selectedPatient.value;
  if (!patient) return;

  if (phoneRevealed.value) {
    phoneRevealed.value = false;
    return;
  }

  phoneRevealed.value = true;
  revealingPhone.value = true;
  try {
    await clinicOperationsClient.registerPatientProfileAccess(patient.id, {
      section: "phone-reveal",
      detail: `Hiển thị số điện thoại đầy đủ của bệnh nhân ${patient.fullName}.`,
      auditReason: "clinic-admin.patient.phone_reveal"
    });
    if (selectedPatientId.value === patient.id) {
      await loadPatientProfileAccessAudits(patient.id);
    }
  } catch {
    // Vẫn cho phép hiển thị SĐT nếu nhật ký truy cập tạm thời gián đoạn
  } finally {
    revealingPhone.value = false;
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
    const nextId = filteredPatients.value[0]?.id ?? result.items[0]?.id ?? null;
    selectedPatientId.value = nextId;
    if (nextId) {
      void loadPatientProfileAccessAudits(nextId);
    }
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
    await recordPatientProfileAccess(result.items);
  } catch (error) {
    if (selectedPatientId.value === patientId) {
      patientActionTone.value = "danger";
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
    await clinicOperationsClient.registerPatientProfileAccess(patient.id, {
      section: activeDetailTab.value || "profile-summary",
      detail: `Mở xem hồ sơ bệnh nhân ${patient.fullName}.`,
      auditReason: "clinic-admin.patient.profile_access"
    });
    if (selectedPatientId.value !== patient.id) {
      return;
    }
    await loadPatientProfileAccessAudits(patient.id);
  } catch {
    // Bỏ qua lỗi ghi nhật ký khi chưa kết nối
  }
}

async function loadPatientProfileAccessAudits(patientId: string) {
  profileAccessAuditLoading.value = true;
  try {
    const result = await clinicOperationsClient.listPatientProfileAccesses(patientId, 8);
    if (selectedPatientId.value !== patientId) {
      return;
    }
    profileAccessAuditRows.value = result.items;
  } catch {
    if (selectedPatientId.value === patientId) {
      profileAccessAuditRows.value = [];
    }
  } finally {
    if (selectedPatientId.value === patientId) {
      profileAccessAuditLoading.value = false;
    }
  }
}

function handleWindowKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && showCreatePatientModal.value) {
    closeCreatePatientModal();
  }
}

onMounted(() => {
  void loadPatients();
  window.addEventListener("keydown", handleWindowKeydown);
});

onUnmounted(() => {
  window.removeEventListener("keydown", handleWindowKeydown);
});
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
      <!-- Thanh tìm kiếm & lọc -->
      <section class="patient-filters" aria-label="Tìm kiếm và lọc bệnh nhân">
        <div class="search-field">
          <Search :size="16" class="search-icon" aria-hidden="true" />
          <input
            v-model="filters.query"
            type="search"
            placeholder="Tìm họ tên, SĐT hoặc mã hồ sơ..."
            aria-label="Tìm kiếm bệnh nhân"
            @input="handleFilterChange"
          />
        </div>

        <div class="select-wrap">
          <select
            v-model="filters.status"
            class="filter-select"
            aria-label="Lọc theo trạng thái"
            @change="handleFilterChange"
          >
            <option value="all">Trạng thái: Tất cả</option>
            <option value="active">Đang theo dõi</option>
            <option value="inactive">Đã lưu trữ</option>
          </select>
          <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
        </div>

        <div class="select-wrap">
          <select
            v-model="filters.lastVisit"
            class="filter-select"
            aria-label="Lọc theo lần khám gần nhất"
            @change="handleFilterChange"
          >
            <option v-for="option in patientLastVisitOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
          <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
        </div>

        <div class="select-wrap">
          <select
            v-model="filters.tag"
            class="filter-select"
            aria-label="Lọc theo phân loại"
            @change="handleFilterChange"
          >
            <option v-for="option in patientTagOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
          <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
        </div>

        <button type="button" class="btn-primary-teal" @click="openCreatePatientModal">
          <Plus :size="16" :stroke-width="2.2" aria-hidden="true" />
          <span>Bệnh nhân mới</span>
        </button>
      </section>

      <div
        v-if="patientActionStatus"
        class="patient-action-status"
        :class="{ 'patient-action-status--danger': patientActionTone === 'danger' }"
        role="status"
        aria-live="polite"
      >
        <span>{{ patientActionStatus }}</span>
        <button type="button" class="status-dismiss" aria-label="Đóng thông báo" @click="patientActionStatus = ''">
          <X :size="14" />
        </button>
      </div>

      <!-- Mobile Segmented Control (< 1024px) -->
      <div class="mobile-segmented" role="tablist" aria-label="Chuyển đổi danh sách và chi tiết">
        <button
          type="button"
          role="tab"
          :aria-selected="mobilePane === 'list'"
          class="segmented-btn"
          :class="{ 'segmented-btn--active': mobilePane === 'list' }"
          @click="mobilePane = 'list'"
        >
          Danh sách (<span class="tabular-num">{{ directoryRows.length }}</span>)
        </button>
        <button
          type="button"
          role="tab"
          :aria-selected="mobilePane === 'detail'"
          class="segmented-btn"
          :class="{ 'segmented-btn--active': mobilePane === 'detail' }"
          :disabled="!patientDetail"
          @click="mobilePane = 'detail'"
        >
          Chi tiết hồ sơ
        </button>
      </div>

      <!-- Master-Detail 2 cột -->
      <section class="patients-main-grid">
        <!-- Cột trái: Master List dạng thẻ hàng gọn -->
        <article
          class="patient-list-card"
          :class="{ 'mobile-hidden': mobilePane === 'detail' }"
          aria-labelledby="patients-list-title"
        >
          <header class="list-card-header">
            <div class="list-card-heading">
              <h2 id="patients-list-title">Danh sách bệnh nhân</h2>
              <p>Chọn hồ sơ để xem nhanh tiền sử, đơn thuốc và lịch sử khám.</p>
            </div>
            <span class="count-badge tabular-num">{{ directoryRows.length }} hồ sơ</span>
          </header>

          <EmptyState
            v-if="directoryRows.length === 0"
            label="Không có bệnh nhân phù hợp"
            helper="Thử đổi từ khóa tìm kiếm hoặc bấm 'Bệnh nhân mới' để tiếp nhận hồ sơ mới."
          />

          <div v-else class="patient-card-list" role="listbox" aria-label="Danh sách bệnh nhân">
            <button
              v-for="row in directoryRows"
              :key="row.id"
              type="button"
              role="option"
              :aria-selected="selectedPatient?.id === row.id"
              class="patient-row-card"
              :class="{ 'patient-row-card--active': selectedPatient?.id === row.id }"
              @click="selectPatient(row.id)"
            >
              <span class="avatar-circle" aria-hidden="true">{{ row.initials }}</span>

              <div class="row-content">
                <div class="row-top-line">
                  <div class="row-name-line">
                    <strong>{{ row.name }}</strong>
                    <span v-if="row.hasAllergy" class="allergy-mini-badge" title="Bệnh nhân có ghi nhận dị ứng">
                      <AlertTriangle :size="11" :stroke-width="2.2" aria-hidden="true" />
                      <span>Dị ứng</span>
                    </span>
                  </div>
                  <span class="tag-pill" :class="`tag-pill--${row.tag.tone}`">{{ row.tag.label }}</span>
                </div>

                <div class="row-bottom-line tabular-num">
                  <span class="row-sub-info">{{ row.age }} tuổi · {{ row.genderLabel }} · {{ row.phone }}</span>
                  <small class="row-visits">{{ row.totalVisits }} lượt · {{ row.lastVisit }}</small>
                </div>
              </div>
            </button>
          </div>
        </article>

        <!-- Cột phải: Chi tiết hồ sơ bệnh nhân -->
        <aside
          v-if="patientDetail && selectedPatient"
          class="patient-detail-card"
          :class="{ 'mobile-hidden': mobilePane === 'list' }"
          aria-labelledby="patient-detail-title"
        >
          <button type="button" class="mobile-back-list-btn" @click="mobilePane = 'list'">
            <ArrowLeft :size="15" aria-hidden="true" />
            <span>Về danh sách</span>
          </button>

          <header class="detail-header">
            <div class="detail-identity">
              <div class="avatar-circle avatar-circle--lg" aria-hidden="true">{{ patientDetail.initials }}</div>
              <div class="detail-title-group">
                <div class="detail-name-row">
                  <h2 id="patient-detail-title">{{ patientDetail.title }}</h2>
                  <span
                    v-for="tag in patientDetail.tags"
                    :key="tag.label"
                    class="tag-pill"
                    :class="`tag-pill--${tag.tone}`"
                  >
                    {{ tag.label }}
                  </span>
                </div>
                <p class="detail-meta tabular-num">{{ patientDetail.summary }}</p>
                <span v-if="detailLoading" class="detail-sync-hint">Đang đồng bộ thông tin hồ sơ...</span>
              </div>
            </div>

            <div class="detail-header-actions">
              <RouterLink
                class="btn-secondary-outline"
                :to="{ path: '/records', query: { patientId: selectedPatient.id } }"
              >
                <FileHeart :size="15" aria-hidden="true" />
                <span>Mở bệnh án</span>
              </RouterLink>
              <RouterLink class="btn-primary-teal btn-sm" :to="`/patients/${selectedPatient.id}/edit`">
                <Pencil :size="14" aria-hidden="true" />
                <span>Chỉnh sửa hồ sơ</span>
              </RouterLink>
            </div>
          </header>

          <!-- Cảnh báo dị ứng gọn ngay dưới header -->
          <div v-if="selectedAllergies.length > 0" class="allergy-alert-strip" role="alert">
            <AlertTriangle :size="16" class="allergy-alert-icon" aria-hidden="true" />
            <div class="allergy-alert-copy">
              <strong>Lưu ý dị ứng:</strong>
              <span>
                <template v-for="(item, idx) in selectedAllergies" :key="item.key">
                  {{ item.label }}: <b>{{ item.value }}</b
                  ><template v-if="idx < selectedAllergies.length - 1"> · </template>
                </template>
              </span>
            </div>
          </div>

          <!-- Thông tin liên hệ (viền liền #E2E8F0, nền #F8FAFC) -->
          <section class="contact-card" aria-label="Thông tin liên hệ bệnh nhân">
            <div class="contact-grid">
              <div class="contact-item contact-item--phone">
                <span class="contact-label">Số điện thoại</span>
                <div class="phone-reveal-group">
                  <strong class="contact-value tabular-num">
                    {{ phoneRevealed ? selectedPatient.phone : patientDetail.piiRows[0]?.value }}
                  </strong>
                  <button
                    type="button"
                    class="phone-reveal-btn"
                    :disabled="revealingPhone"
                    @click="togglePhoneReveal"
                  >
                    <component :is="phoneRevealed ? EyeOff : Eye" :size="14" aria-hidden="true" />
                    <span>{{ phoneRevealed ? "Ẩn bớt SĐT" : "Hiện SĐT đầy đủ" }}</span>
                  </button>
                </div>
              </div>

              <div class="contact-item">
                <span class="contact-label">Email</span>
                <strong class="contact-value">{{ selectedPatient.email || "Chưa cập nhật" }}</strong>
              </div>

              <div class="contact-item">
                <span class="contact-label">Ngày sinh</span>
                <strong class="contact-value tabular-num">
                  {{ formatDateVn(selectedPatient.dateOfBirth, "Chưa cập nhật") }}
                </strong>
              </div>

              <div class="contact-item">
                <span class="contact-label">Lần khám gần nhất</span>
                <strong class="contact-value tabular-num">
                  {{ formatDateVn(selectedPatient.lastVisit, "Chưa khám") }}
                </strong>
              </div>

              <div class="contact-item contact-item--full">
                <span class="contact-label">Địa chỉ</span>
                <strong class="contact-value">{{ selectedPatient.address || "Chưa cập nhật" }}</strong>
              </div>
            </div>
          </section>

          <!-- 5 Tab nằm gọn 1 hàng cuộn ngang mượt -->
          <div class="detail-tabs-scroll">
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
          </div>

          <!-- Tab 1: Lịch sử khám -->
          <section v-if="activeDetailTab === 'History'" class="tab-panel" aria-label="Lịch sử khám bệnh">
            <div class="tab-panel-head">
              <h3>Lịch sử khám bệnh (<span class="tabular-num">{{ selectedPatient.totalVisits }}</span> lần)</h3>
              <RouterLink
                class="text-link"
                :to="{ path: '/records', query: { patientId: selectedPatient.id } }"
              >
                Xem tất cả trong EMR →
              </RouterLink>
            </div>
            <div class="timeline-list">
              <article
                v-for="item in patientDetail.timeline"
                :key="`${item.date}-${item.title}`"
                class="timeline-item"
              >
                <div class="timeline-meta">
                  <strong class="tabular-num">{{ item.date }}</strong>
                  <StatusPill
                    :label="item.status === 'Done' ? 'Hoàn tất' : 'Chờ khám'"
                    :tone="item.status === 'Done' ? 'success' : 'warning'"
                  />
                </div>
                <div class="timeline-body">
                  <strong>{{ normalizeDoctorDisplayName(item.title) || item.title }}</strong>
                  <p>{{ item.summary }}</p>
                </div>
              </article>
            </div>
          </section>

          <!-- Tab 2: Thông tin (Bảo hiểm, Liên hệ khẩn cấp, Tiền sử & Dị ứng) -->
          <section v-else-if="activeDetailTab === 'Info'" class="tab-panel" aria-label="Thông tin y tế chi tiết">
            <div class="tab-panel-head">
              <h3>Thông tin bổ sung & Y khoa</h3>
              <RouterLink class="text-link" :to="`/patients/${selectedPatient.id}/edit`">
                Cập nhật thông tin →
              </RouterLink>
            </div>

            <div class="info-cards-stack">
              <article class="info-subcard">
                <div class="info-subcard-head">
                  <h4><ShieldCheck :size="15" aria-hidden="true" /> Bảo hiểm y tế</h4>
                  <StatusPill :label="insuranceStatusMeta.label" :tone="insuranceStatusMeta.tone" />
                </div>
                <dl class="info-dl">
                  <div>
                    <dt>Đơn vị bảo hiểm</dt>
                    <dd>{{ selectedPatient.insurance.provider || "Chưa cập nhật" }}</dd>
                  </div>
                  <div>
                    <dt>Mã thẻ / Hợp đồng</dt>
                    <dd class="tabular-num">{{ selectedPatient.insurance.policyCode || "Chưa cập nhật" }}</dd>
                  </div>
                  <div>
                    <dt>Gói quyền lợi</dt>
                    <dd>{{ selectedPatient.insurance.plan || "Chưa cập nhật" }}</dd>
                  </div>
                  <div>
                    <dt>Ngày hết hạn</dt>
                    <dd class="tabular-num">
                      {{ formatDateVn(selectedPatient.insurance.expiresAt, "Chưa cập nhật") }}
                    </dd>
                  </div>
                </dl>
              </article>

              <article class="info-subcard">
                <div class="info-subcard-head">
                  <h4><PhoneCall :size="15" aria-hidden="true" /> Liên hệ khẩn cấp</h4>
                </div>
                <dl class="info-dl">
                  <div>
                    <dt>Người liên hệ</dt>
                    <dd>{{ selectedPatient.emergencyContact.name || "Chưa cập nhật" }}</dd>
                  </div>
                  <div>
                    <dt>Mối quan hệ</dt>
                    <dd>{{ selectedPatient.emergencyContact.relationship || "Chưa cập nhật" }}</dd>
                  </div>
                  <div>
                    <dt>Số điện thoại</dt>
                    <dd class="tabular-num">{{ selectedPatient.emergencyContact.phone || "Chưa cập nhật" }}</dd>
                  </div>
                </dl>
              </article>

              <article class="info-subcard">
                <div class="info-subcard-head">
                  <h4><HeartPulse :size="15" aria-hidden="true" /> Tiền sử bệnh & Dị ứng</h4>
                </div>
                <dl class="info-dl info-dl--single">
                  <div>
                    <dt>Bệnh lý mạn tính</dt>
                    <dd>{{ selectedPatient.medicalBackground.history.chronic || "Chưa ghi nhận" }}</dd>
                  </div>
                  <div>
                    <dt>Phẫu thuật / Thủ thuật</dt>
                    <dd>{{ selectedPatient.medicalBackground.history.surgeries || "Chưa ghi nhận" }}</dd>
                  </div>
                  <div>
                    <dt>Tiền sử gia đình</dt>
                    <dd>{{ selectedPatient.medicalBackground.history.family || "Chưa ghi nhận" }}</dd>
                  </div>
                  <div>
                    <dt>Dị ứng đã ghi nhận</dt>
                    <dd v-if="selectedAllergies.length === 0">Chưa ghi nhận dị ứng thuốc, thực phẩm hoặc môi trường</dd>
                    <dd v-else class="allergy-inline-list">
                      <span v-for="item in selectedAllergies" :key="item.key" class="allergy-chip">
                        {{ item.label }}: {{ item.value }}
                      </span>
                    </dd>
                  </div>
                </dl>
              </article>
            </div>
          </section>

          <!-- Tab 3: Tài liệu -->
          <section v-else-if="activeDetailTab === 'Files'" class="tab-panel" aria-label="Tài liệu khám bệnh">
            <div class="tab-panel-head">
              <h3>Tài liệu & Kết quả cận lâm sàng</h3>
            </div>
            <div class="panel-empty-box">
              <div class="panel-empty-icon" aria-hidden="true">
                <FileText :size="24" />
              </div>
              <strong>Tài liệu xét nghiệm và hình ảnh được quản lý tập trung tại Bệnh án EMR</strong>
              <p>Mở phân hệ Bệnh án điện tử để xem phiếu xét nghiệm, điện tâm đồ, siêu âm và tệp đính kèm theo từng lần khám.</p>
              <RouterLink
                class="btn-primary-teal btn-sm"
                :to="{ path: '/records', query: { patientId: selectedPatient.id } }"
              >
                <FileHeart :size="14" aria-hidden="true" />
                <span>Xem tài liệu trong Bệnh án EMR</span>
              </RouterLink>
            </div>
          </section>

          <!-- Tab 4: Ghi chú -->
          <section v-else-if="activeDetailTab === 'Notes'" class="tab-panel" aria-label="Ghi chú lâm sàng">
            <div class="tab-panel-head">
              <h3>Ghi chú lâm sàng (<span class="tabular-num">{{ selectedPatient.medicalNotes.length }}</span>)</h3>
            </div>
            <div v-if="selectedPatient.medicalNotes.length === 0" class="panel-empty-box">
              <div class="panel-empty-icon" aria-hidden="true">
                <StickyNote :size="24" />
              </div>
              <strong>Chưa có ghi chú lâm sàng nào</strong>
              <p>Các ghi chú từ bác sĩ trong quá trình thăm khám sẽ hiển thị tại đây.</p>
            </div>
            <div v-else class="notes-stack">
              <article v-for="note in selectedPatient.medicalNotes" :key="note.id" class="note-card">
                <header>
                  <strong>{{ normalizeDoctorDisplayName(note.staffName) || note.staffName }}</strong>
                  <time class="tabular-num">{{ formatDateVn(note.date, "—") }}</time>
                </header>
                <p>{{ note.content }}</p>
              </article>
            </div>
          </section>

          <!-- Tab 5: Nhật ký liên hệ & Truy cập -->
          <section v-else class="tab-panel" aria-label="Nhật ký liên hệ và truy cập hồ sơ">
            <div class="tab-panel-head">
              <h3>Nhật ký liên hệ & Truy cập hồ sơ</h3>
            </div>
            <p v-if="profileAccessAuditLoading" class="panel-muted-text">Đang tải nhật ký truy cập...</p>
            <div v-else-if="profileAccessAuditRows.length === 0" class="panel-empty-box">
              <div class="panel-empty-icon" aria-hidden="true">
                <Clock :size="24" />
              </div>
              <strong>Chưa có lượt truy cập hoặc liên hệ nào gần đây</strong>
              <p>Hệ thống tự động lưu lại lịch sử mở xem hồ sơ và số điện thoại để đảm bảo an toàn thông tin người bệnh.</p>
            </div>
            <div v-else class="audit-list">
              <article v-for="row in profileAccessAuditRows" :key="row.id" class="audit-row">
                <div class="audit-row-main">
                  <strong>{{ translateAuditSection(row.section) }}</strong>
                  <span>{{ translateAuditReason(row.auditReason) }}</span>
                </div>
                <time class="tabular-num">{{ formatDateTimeVn(row.createdAtUtc) }}</time>
              </article>
            </div>
          </section>
        </aside>

        <aside v-else class="patient-detail-card patient-detail-empty" :class="{ 'mobile-hidden': mobilePane === 'list' }">
          <EmptyState
            label="Chưa chọn bệnh nhân"
            helper="Chọn một bệnh nhân ở danh sách bên trái để xem thông tin chi tiết."
          />
        </aside>
      </section>
    </template>

    <!-- Modal Tạo Bệnh nhân mới -->
    <div
      v-if="showCreatePatientModal"
      class="modal-backdrop"
      role="presentation"
      @click.self="closeCreatePatientModal"
    >
      <div
        class="modal-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="create-patient-modal-title"
      >
        <header class="modal-header">
          <div>
            <h2 id="create-patient-modal-title">Tiếp nhận bệnh nhân mới</h2>
            <p>Nhập thông tin hành chính cơ bản để khởi tạo hồ sơ khám bệnh.</p>
          </div>
          <button type="button" class="modal-close-btn" aria-label="Đóng hộp thoại" @click="closeCreatePatientModal">
            <X :size="18" />
          </button>
        </header>

        <form class="modal-form" @submit.prevent="createPatient">
          <div v-if="createModalError" class="modal-error" role="alert">
            <AlertTriangle :size="15" aria-hidden="true" />
            <span>{{ createModalError }}</span>
          </div>

          <div class="modal-form-grid">
            <label class="form-field">
              <span>Họ và tên *</span>
              <input
                v-model="createPatientForm.fullName"
                type="text"
                autocomplete="name"
                placeholder="Ví dụ: Nguyễn Minh Anh"
                required
              />
            </label>

            <label class="form-field">
              <span>Giới tính</span>
              <div class="select-wrap">
                <select v-model="createPatientForm.gender" required>
                  <option value="female">Nữ</option>
                  <option value="male">Nam</option>
                  <option value="other">Khác</option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>
            </label>

            <label class="form-field">
              <span>Ngày sinh *</span>
              <input
                v-model="createDobInput"
                type="text"
                inputmode="numeric"
                placeholder="DD/MM/YYYY (VD: 12/11/1995)"
                class="tabular-num"
                required
              />
              <small class="field-hint tabular-num">
                {{ createDobPreview ? `Xác nhận: ${createDobPreview}` : "Nhập theo định dạng Ngày/Tháng/Năm (DD/MM/YYYY)" }}
              </small>
            </label>

            <label class="form-field">
              <span>Số điện thoại *</span>
              <input
                v-model="createPatientForm.phone"
                type="tel"
                autocomplete="tel"
                placeholder="0901 234 567"
                required
              />
            </label>

            <label class="form-field">
              <span>Email</span>
              <input
                v-model="createPatientForm.email"
                type="email"
                autocomplete="email"
                placeholder="benhnhan@email.com"
              />
            </label>

            <label class="form-field form-field--full">
              <span>Địa chỉ liên hệ</span>
              <input
                v-model="createPatientForm.address"
                type="text"
                autocomplete="street-address"
                placeholder="Số nhà, đường, phường/xã, quận/huyện, tỉnh/thành phố"
              />
            </label>
          </div>

          <footer class="modal-footer">
            <button
              type="button"
              class="btn-secondary-outline"
              :disabled="creatingPatient"
              @click="closeCreatePatientModal"
            >
              Hủy bỏ
            </button>
            <button type="submit" class="btn-primary-teal" :disabled="creatingPatient">
              <Plus :size="15" aria-hidden="true" />
              <span>{{ creatingPatient ? "Đang tạo..." : "Tạo hồ sơ" }}</span>
            </button>
          </footer>
        </form>
      </div>
    </div>
  </section>
</template>

<style scoped>
.patients-directory-page {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

/* Filter bar */
.patient-filters {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  padding: 14px 16px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.search-field {
  min-width: 240px;
  flex: 1 1 260px;
  display: flex;
  align-items: center;
  gap: 8px;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.search-field:focus-within {
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.search-icon {
  color: #64748B;
  flex: 0 0 auto;
}

.search-field input {
  width: 100%;
  min-width: 0;
  border: 0;
  padding: 0;
  background: transparent;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
}

.search-field input:focus {
  outline: none;
}

.select-wrap {
  position: relative;
  display: inline-flex;
  align-items: center;
  min-width: 0;
}

.filter-select,
.modal-form select {
  width: 100%;
  min-height: 40px;
  appearance: none;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 34px 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.filter-select:focus,
.modal-form select:focus,
.modal-form input:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.select-chevron {
  position: absolute;
  right: 10px;
  color: #64748B;
  pointer-events: none;
}

/* Buttons */
.btn-primary-teal,
.btn-secondary-outline {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 16px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.btn-primary-teal {
  border: 0;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.22);
}

.btn-primary-teal:hover:not(:disabled) {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.btn-primary-teal:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.btn-secondary-outline {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.btn-secondary-outline:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-sm {
  min-height: 38px;
  padding: 0 14px;
  font-size: 12.5px;
}

.patient-action-status {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #99F6E4;
  border-radius: 12px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.patient-action-status--danger {
  border-color: #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

.status-dismiss {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: inherit;
  cursor: pointer;
}

/* Mobile Segmented Control */
.mobile-segmented {
  display: none;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 4px;
  padding: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  background: #F1F5F9;
}

.segmented-btn {
  min-height: 44px;
  border: 0;
  border-radius: 9px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.segmented-btn--active {
  background: #FFFFFF;
  color: #0F766E;
  font-weight: 700;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.08);
}

.segmented-btn:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

/* Master-Detail Grid */
.patients-main-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(360px, 430px) minmax(0, 1fr);
  gap: 16px;
  align-items: start;
}

.patient-list-card,
.patient-detail-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.patient-list-card {
  display: grid;
  gap: 12px;
  padding: 16px;
}

.list-card-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.list-card-heading {
  min-width: 0;
}

.list-card-heading h2 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
  line-height: 22px;
}

.list-card-heading p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12px;
  line-height: 17px;
}

.count-badge {
  flex-shrink: 0;
  white-space: nowrap;
  border-radius: 999px;
  padding: 4px 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
}

.patient-card-list {
  display: grid;
  gap: 8px;
}

.patient-row-card {
  width: 100%;
  min-width: 0;
  display: grid;
  grid-template-columns: 40px minmax(0, 1fr);
  align-items: center;
  gap: 11px;
  border: 1px solid #E2E8F0;
  border-left: 3px solid transparent;
  border-radius: 12px;
  padding: 11px 12px;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, box-shadow 140ms ease;
}

.patient-row-card:hover {
  background: #F8FAFC;
  border-color: #CBD5E1;
}

.patient-row-card--active {
  border-color: #99F6E4;
  border-left-color: #0D9488;
  background: #F0FDFA;
  box-shadow: 0 2px 8px rgba(13, 148, 136, 0.08);
}

.avatar-circle {
  width: 40px;
  height: 40px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  letter-spacing: 0.02em;
}

.avatar-circle--lg {
  width: 52px;
  height: 52px;
  font-size: 17px;
  background: linear-gradient(135deg, #CCFBF1, #99F6E4);
  color: #0F766E;
}

.row-content {
  min-width: 0;
  display: grid;
  gap: 5px;
}

.row-top-line {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-width: 0;
}

.row-name-line {
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
}

.row-name-line strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.allergy-mini-badge {
  display: inline-flex;
  align-items: center;
  gap: 3px;
  flex-shrink: 0;
  border-radius: 999px;
  padding: 2px 7px;
  background: #FEF2F2;
  border: 1px solid #FECACA;
  color: #B91C1C;
  font-size: 10.5px;
  font-weight: 600;
}

.row-bottom-line {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 4px 10px;
  min-width: 0;
}

.row-sub-info {
  color: #475569;
  font-size: 12px;
  font-weight: 500;
  line-height: 17px;
  white-space: nowrap;
}

.row-visits {
  color: #64748B;
  font-size: 11.5px;
  white-space: nowrap;
}

.tag-pill {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  border-radius: 999px;
  padding: 3px 9px;
  font-size: 11px;
  font-weight: 600;
  white-space: nowrap;
}

.tag-pill--vip {
  background: #FEF3C7;
  color: #B45309;
}

.tag-pill--insurance {
  background: #E0F2FE;
  color: #0369A1;
}

.tag-pill--chronic {
  background: #EDE9FE;
  color: #6D28D9;
}

.tag-pill--senior {
  background: #FCE7F3;
  color: #BE185D;
}

.tag-pill--pediatric {
  background: #ECFDF5;
  color: #047857;
}

.tag-pill--active {
  background: #F0FDFA;
  color: #0F766E;
}

/* Detail Panel */
.patient-detail-card {
  display: grid;
  gap: 16px;
  padding: 20px;
}

.patient-detail-empty {
  padding: 32px 20px;
}

.mobile-back-list-btn {
  display: none;
  width: fit-content;
  min-height: 38px;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.detail-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.detail-identity {
  display: flex;
  align-items: center;
  gap: 14px;
  min-width: 0;
  flex: 1 1 240px;
}

.detail-title-group {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.detail-name-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.detail-title-group h2 {
  margin: 0;
  color: #0F172A;
  font-size: 19px;
  font-weight: 700;
  line-height: 26px;
}

.detail-meta {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 19px;
}

.detail-sync-hint {
  color: #0D9488;
  font-size: 11.5px;
  font-weight: 600;
}

.detail-header-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.detail-header-actions .btn-secondary-outline {
  min-height: 38px;
  padding: 0 13px;
  font-size: 12.5px;
}

/* Allergy Alert Banner */
.allergy-alert-strip {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  border: 1px solid #FECACA;
  border-left: 4px solid #DC2626;
  border-radius: 10px;
  padding: 10px 14px;
  background: #FEF2F2;
  color: #991B1B;
  font-size: 13px;
  line-height: 19px;
}

.allergy-alert-icon {
  color: #DC2626;
  flex: 0 0 auto;
  margin-top: 2px;
}

.allergy-alert-copy {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 6px;
}

/* Contact Card */
.contact-card {
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F8FAFC;
}

.contact-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px 18px;
}

.contact-item {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.contact-item--full {
  grid-column: 1 / -1;
}

.contact-label {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.contact-value {
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 19px;
  word-break: break-word;
}

.phone-reveal-group {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.phone-reveal-btn {
  min-height: 32px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 10px;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.phone-reveal-btn:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
}

/* 5 Tabs single scrollable row */
.detail-tabs-scroll {
  overflow-x: auto;
  scrollbar-width: none;
  border-bottom: 1px solid #E2E8F0;
  padding-bottom: 10px;
}

.detail-tabs-scroll::-webkit-scrollbar {
  display: none;
}

.detail-tabs {
  display: flex;
  flex-wrap: nowrap;
  gap: 6px;
  width: max-content;
  min-width: 100%;
}

.detail-tab {
  min-height: 36px;
  border: 1px solid transparent;
  border-radius: 9px;
  padding: 0 13px;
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

.detail-tab:hover:not(.detail-tab--active) {
  background: #F1F5F9;
  color: #0F172A;
}

.detail-tab--active {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

/* Tab Content */
.tab-panel {
  display: grid;
  gap: 12px;
}

.tab-panel-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.tab-panel-head h3 {
  margin: 0;
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.text-link {
  color: #0D9488;
  font-size: 12.5px;
  font-weight: 600;
  text-decoration: none;
}

.text-link:hover {
  text-decoration: underline;
}

.timeline-list,
.info-cards-stack,
.notes-stack,
.audit-list {
  display: grid;
  gap: 10px;
}

.timeline-item {
  display: grid;
  grid-template-columns: 112px minmax(0, 1fr);
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #FFFFFF;
}

.timeline-meta {
  display: grid;
  align-content: start;
  gap: 6px;
}

.timeline-meta strong {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 700;
}

.timeline-body strong {
  display: block;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  margin-bottom: 3px;
}

.timeline-body p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 19px;
}

/* Info Tab subcards */
.info-subcard {
  display: grid;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F8FAFC;
}

.info-subcard-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.info-subcard-head h4 {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.info-subcard-head svg {
  color: #0D9488;
}

.info-dl {
  margin: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px 16px;
}

.info-dl--single {
  grid-template-columns: minmax(0, 1fr);
}

.info-dl div {
  display: grid;
  gap: 2px;
}

.info-dl dt {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.info-dl dd {
  margin: 0;
  color: #0F172A;
  font-size: 13px;
  font-weight: 500;
  line-height: 19px;
}

.allergy-inline-list {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-top: 2px;
}

.allergy-chip {
  border-radius: 999px;
  padding: 3px 10px;
  background: #FEF2F2;
  border: 1px solid #FECACA;
  color: #991B1B;
  font-size: 12px;
  font-weight: 600;
}

/* Empty panel state */
.panel-empty-box {
  display: grid;
  justify-items: center;
  text-align: center;
  gap: 8px;
  border: 1px dashed #CBD5E1;
  border-radius: 14px;
  padding: 24px 18px;
  background: #F8FAFC;
}

.panel-empty-icon {
  width: 48px;
  height: 48px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
}

.panel-empty-box strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
}

.panel-empty-box p {
  margin: 0;
  max-width: 420px;
  color: #64748B;
  font-size: 13px;
  line-height: 19px;
}

.panel-muted-text {
  margin: 0;
  color: #64748B;
  font-size: 13px;
}

/* Notes */
.note-card {
  display: grid;
  gap: 6px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #FFFFFF;
}

.note-card header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.note-card strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.note-card time {
  color: #64748B;
  font-size: 12px;
}

.note-card p {
  margin: 0;
  color: #334155;
  font-size: 13px;
  line-height: 19px;
}

/* Audit log */
.audit-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-left: 3px solid #0D9488;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F8FAFC;
}

.audit-row-main {
  display: grid;
  gap: 2px;
}

.audit-row-main strong {
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
}

.audit-row-main span {
  color: #475569;
  font-size: 12px;
}

.audit-row time {
  color: #64748B;
  font-size: 12px;
  white-space: nowrap;
}

/* Modal */
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  display: grid;
  place-items: center;
  padding: 16px;
  background: rgba(15, 23, 42, 0.54);
  backdrop-filter: blur(3px);
}

.modal-dialog {
  width: min(620px, 100%);
  max-height: calc(100vh - 32px);
  overflow-y: auto;
  display: grid;
  gap: 16px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px 22px;
  background: #FFFFFF;
  box-shadow: 0 20px 44px rgba(15, 23, 42, 0.22);
}

.modal-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.modal-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 700;
}

.modal-header p {
  margin: 4px 0 0;
  color: #64748B;
  font-size: 13px;
}

.modal-close-btn {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 9px;
  background: #FFFFFF;
  color: #475569;
  cursor: pointer;
}

.modal-close-btn:hover {
  border-color: #CBD5E1;
  background: #F8FAFC;
  color: #0F172A;
}

.modal-error {
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #FECACA;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FEF2F2;
  color: #B91C1C;
  font-size: 13px;
  font-weight: 600;
}

.modal-form {
  display: grid;
  gap: 16px;
}

.modal-form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px 14px;
}

.form-field {
  min-width: 0;
  display: grid;
  gap: 5px;
}

.form-field--full {
  grid-column: 1 / -1;
}

.form-field span {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.form-field input {
  width: 100%;
  box-sizing: border-box;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
}

.field-hint {
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 500;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
}

@media (max-width: 1023px) {
  .mobile-segmented {
    display: grid;
  }

  .patients-main-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .mobile-hidden {
    display: none;
  }

  .mobile-back-list-btn {
    display: inline-flex;
  }
}

@media (max-width: 760px) {
  .patient-filters {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    padding: 12px;
  }

  .search-field {
    min-width: 0;
  }

  .patient-list-card,
  .patient-detail-card {
    padding: 14px;
  }

  .detail-tabs-scroll {
    overflow: visible;
  }

  .detail-tabs {
    width: 100%;
    flex-wrap: wrap;
    gap: 6px;
  }

  .detail-tab {
    min-height: 36px;
    padding: 6px 11px;
    font-size: 12.5px;
    border-color: #E2E8F0;
    background: #F8FAFC;
  }

  .detail-tab--active {
    border-color: #0D9488;
    background: #F0FDFA;
  }

  .contact-grid,
  .info-dl,
  .timeline-item,
  .modal-form-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .detail-header-actions {
    width: 100%;
  }

  .detail-header-actions > * {
    flex: 1 1 auto;
  }

  .audit-row {
    flex-direction: column;
    align-items: flex-start;
  }

  .modal-footer {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
