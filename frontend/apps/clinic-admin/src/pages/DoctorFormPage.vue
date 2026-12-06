<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import {
  ArrowLeft,
  CalendarCheck,
  CheckCircle2,
  ChevronDown,
  ChevronRight,
  Circle,
  Clock,
  Globe,
  Save,
  Stethoscope
} from "lucide-vue-next";
import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildDoctorServiceOptions,
  countEnabledScheduleDays,
  createDoctorFormDraft,
  createDoctorStaffRequest,
  createDoctorStaffScheduleRequest,
  createDoctorStaffUpdateRequest,
  doctorFormModes,
  type DoctorFormDraft,
  type DoctorFormMode
} from "../components/doctorFormModel";
import { categoryLabel } from "../components/servicesPricingEditorModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import { getVietnameseNameInitials, normalizeDoctorDisplayName } from "../utils/vietnameseName";

const TIME_SLOT_OPTIONS: string[] = Array.from({ length: 33 }, (_, index) => {
  const totalMinutes = 6 * 60 + index * 30; // 06:00 -> 22:00
  const hh = String(Math.floor(totalMinutes / 60)).padStart(2, "0");
  const mm = String(totalMinutes % 60).padStart(2, "0");
  return `${hh}:${mm}`;
});

function getTimeOptionsForValue(currentValue: string): string[] {
  const clean = currentValue.trim();
  if (!clean || TIME_SLOT_OPTIONS.includes(clean)) {
    return TIME_SLOT_OPTIONS;
  }
  return [...TIME_SLOT_OPTIONS, clean].sort();
}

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
const selectedDoctor = computed(
  () => staff.value.find((member) => member.id === staffId.value && member.role === "doctor") ?? null
);
const enabledScheduleDays = computed(() => countEnabledScheduleDays(draft.value));
const serviceOptions = computed(() => buildDoctorServiceOptions(services.value, draft.value.assignedServiceIds));
const assignedServiceCount = computed(() => draft.value.assignedServiceIds.length);
const isMissingEditTarget = computed(() => mode.value === "edit" && !loading.value && !selectedDoctor.value);

const previewDisplayName = computed(
  () => normalizeDoctorDisplayName(draft.value.fullName) || "BS. Chưa nhập họ tên"
);
const previewInitials = computed(() =>
  draft.value.fullName.trim() ? getVietnameseNameInitials(draft.value.fullName) : "BS"
);
const breadcrumbCurrentLabel = computed(() => {
  if (mode.value === "create") {
    return "Thêm bác sĩ mới";
  }
  return normalizeDoctorDisplayName(draft.value.fullName || selectedDoctor.value?.fullName || "") || "Chỉnh sửa hồ sơ bác sĩ";
});

const statusMeta = computed(() => {
  if (draft.value.status === "on_leave") {
    return { label: "Đang nghỉ phép", tone: "warning" as const };
  }
  if (draft.value.status === "inactive") {
    return { label: "Tạm ngưng", tone: "neutral" as const };
  }
  return { label: "Đang làm việc", tone: "success" as const };
});

const previewAssignedServices = computed(() =>
  serviceOptions.value.filter((service) => service.isAssigned)
);

const previewScheduleSummary = computed(() => {
  const enabled = draft.value.schedule.filter((day) => day.enabled);
  if (enabled.length === 0) {
    return "Chưa thiết lập lịch làm việc";
  }
  const dayNames = enabled.map((d) => d.label);
  const dayRange =
    dayNames.length >= 2 ? `${dayNames[0]} – ${dayNames[dayNames.length - 1]}` : dayNames[0];
  const firstSlot = enabled[0]!;
  return `${dayRange} · ${firstSlot.startTime} – ${firstSlot.endTime} (${enabled.length} ngày/tuần)`;
});

const progressItems = computed(() => [
  {
    key: "identity",
    label: "Họ tên bác sĩ & chuyên khoa",
    done: Boolean(draft.value.fullName.trim() && draft.value.specialization.trim())
  },
  {
    key: "contact",
    label: "Số điện thoại & email liên hệ",
    done: Boolean(draft.value.phone.trim() && draft.value.email.trim())
  },
  {
    key: "services",
    label: "Phân công ít nhất 1 dịch vụ khám",
    done: draft.value.assignedServiceIds.length > 0
  },
  {
    key: "schedule",
    label: "Bật lịch làm việc hàng tuần",
    done: enabledScheduleDays.value > 0
  }
]);

const completedProgressCount = computed(
  () => progressItems.value.filter((item) => item.done).length
);

watch(
  () => route.params.staffId,
  () => {
    void loadDoctorContext();
  },
  { immediate: true }
);

function applySchedulePreset(preset: "weekdays" | "mon-sat") {
  const maxDay = preset === "weekdays" ? 5 : 6;
  draft.value.schedule = draft.value.schedule.map((day) => ({
    ...day,
    enabled: day.dayOfWeek <= maxDay,
    startTime: day.startTime || "08:00",
    endTime: day.dayOfWeek === 6 && preset === "mon-sat" ? "12:00" : day.endTime || "17:00"
  }));
}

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
      const loadedDraft = createDoctorFormDraft(doctor);
      loadedDraft.fullName = normalizeDoctorDisplayName(loadedDraft.fullName);
      draft.value = loadedDraft;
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
    saveStatus.value = `Đã tạo hồ sơ bác sĩ ${normalizeDoctorDisplayName(scheduled.fullName)} và lưu lịch làm việc hàng tuần thành công.`;
  } catch (error) {
    saveTone.value = "danger";
    saveStatus.value = error instanceof Error ? error.message : "Không tạo được hồ sơ bác sĩ mới.";
  } finally {
    saving.value = false;
  }
}

async function updateDoctorProfile() {
  if (!staffId.value) return;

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
    saveStatus.value = `Đã cập nhật hồ sơ ${normalizeDoctorDisplayName(updated.fullName)}, lịch trực (${activeDays} ngày/tuần) và danh sách dịch vụ phụ trách.`;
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
    <!-- Thanh điều hướng phụ gọn (ẩn breadcrumb trên Mobile) -->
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
        <li aria-current="page">{{ breadcrumbCurrentLabel }}</li>
      </ol>
    </nav>

    <StatePanel v-if="loading" title="Đang tải thông tin bác sĩ..." tone="loading" busy />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <!-- Dải ngữ cảnh gọn (bỏ H2 lặp lại topbar H1, badge luôn fit-content trên Mobile) -->
      <section class="form-context-strip" aria-label="Ngữ cảnh biểu mẫu bác sĩ">
        <p>
          {{
            mode === "create"
              ? "Khởi tạo hồ sơ bác sĩ mới, phân công dịch vụ khám và cấu hình lịch trực hàng tuần để đồng bộ lên Website đặt lịch."
              : "Cập nhật thông tin chuyên môn, dịch vụ khám phụ trách và khung giờ làm việc hàng tuần của bác sĩ."
          }}
        </p>
        <div class="mode-badge-wrap">
          <StatusPill :label="mode === 'create' ? 'Hồ sơ mới' : 'Đang chỉnh sửa'" tone="info" dot />
        </div>
      </section>

      <StatePanel
        v-if="isMissingEditTarget"
        title="Không tìm thấy hồ sơ bác sĩ cần chỉnh sửa"
        description="Vui lòng quay lại danh sách Đội ngũ Bác sĩ để chọn một hồ sơ hợp lệ."
        tone="warning"
      />

      <form v-else class="doctor-form-layout" @submit.prevent="saveDoctorForm">
        <!-- Cột trái: 3 khối sạch -->
        <div class="form-main-column">
          <!-- Khối 1: Thông tin cơ bản -->
          <section class="form-panel" aria-labelledby="profile-title">
            <div class="panel-title">
              <div>
                <h3 id="profile-title">Thông tin cơ bản</h3>
                <p>Họ tên kèm học vị sẽ tự động chuẩn hóa hiển thị trên Website đặt lịch.</p>
              </div>
              <span class="role-badge">Bác sĩ chuyên khoa</span>
            </div>

            <div class="form-grid">
              <label class="form-field">
                <span>Họ và tên bác sĩ *</span>
                <input
                  v-model.trim="draft.fullName"
                  required
                  autocomplete="name"
                  placeholder="Ví dụ: BS. CKI Lê Thảo Nhi"
                />
              </label>
              <label class="form-field">
                <span>Chuyên khoa *</span>
                <input
                  v-model.trim="draft.specialization"
                  required
                  placeholder="Ví dụ: Nội tổng quát, Nhi khoa, Da liễu..."
                />
              </label>
              <label class="form-field">
                <span>Số điện thoại *</span>
                <input
                  v-model.trim="draft.phone"
                  required
                  inputmode="tel"
                  autocomplete="tel"
                  class="tabular-num"
                  placeholder="0901 234 567"
                />
              </label>
              <label class="form-field">
                <span>Email *</span>
                <input
                  v-model.trim="draft.email"
                  required
                  type="email"
                  autocomplete="email"
                  placeholder="bacsi@phongkham.vn"
                />
              </label>
              <label class="form-field form-field--full">
                <span>Trạng thái làm việc</span>
                <div class="select-wrap">
                  <select v-model="draft.status">
                    <option value="active">Đang làm việc</option>
                    <option value="on_leave">Đang nghỉ phép</option>
                    <option value="inactive">Tạm ngưng</option>
                  </select>
                  <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
                </div>
              </label>
            </div>
          </section>

          <!-- Khối 2: Phân công dịch vụ (tên dịch vụ 2 dòng -webkit-line-clamp: 2) -->
          <section class="form-panel" aria-labelledby="services-title">
            <div class="panel-title">
              <div>
                <h3 id="services-title">Phân công dịch vụ khám</h3>
                <p>Chọn các dịch vụ mà bác sĩ đảm nhận để hiển thị khi bệnh nhân đặt lịch.</p>
              </div>
              <span class="count-pill tabular-num">{{ assignedServiceCount }} dịch vụ đã chọn</span>
            </div>

            <p v-if="serviceOptions.length === 0" class="service-empty">
              Chưa có dịch vụ khám nào trong danh mục phòng khám để phân công.
            </p>
            <div v-else class="service-option-list">
              <label
                v-for="service in serviceOptions"
                :key="service.id"
                class="service-option-row"
                :class="{ 'service-option-row--selected': service.isAssigned }"
              >
                <input v-model="draft.assignedServiceIds" type="checkbox" :value="service.id" />
                <span class="service-option-copy">
                  <strong class="service-name-clamp">{{ service.name }}</strong>
                  <small>{{ categoryLabel(service.category as any) }}</small>
                </span>
              </label>
            </div>
          </section>

          <!-- Khối 3: Lịch làm việc hàng tuần (T2–CN) kèm 2 nút chọn nhanh -->
          <section class="form-panel" aria-labelledby="schedule-title">
            <div class="panel-title">
              <div>
                <h3 id="schedule-title">Lịch làm việc hàng tuần</h3>
                <p>Thiết lập khung giờ tiếp nhận khám cho từng ngày trong tuần.</p>
              </div>
              <div class="schedule-preset-group">
                <button type="button" class="preset-btn" @click="applySchedulePreset('weekdays')">
                  T2–T6 (Hành chính)
                </button>
                <button type="button" class="preset-btn" @click="applySchedulePreset('mon-sat')">
                  T2–T7
                </button>
              </div>
            </div>

            <div class="schedule-meta-line">
              <span class="count-pill tabular-num">{{ enabledScheduleDays }} ngày hoạt động</span>
            </div>

            <div class="schedule-draft">
              <div
                v-for="day in draft.schedule"
                :key="day.dayOfWeek"
                class="schedule-row"
                :class="{ 'schedule-row--active': day.enabled }"
              >
                <label class="day-toggle">
                  <input v-model="day.enabled" type="checkbox" />
                  <span class="day-label">{{ day.label }}</span>
                </label>

                <div class="select-wrap time-select-wrap">
                  <select
                    v-model="day.startTime"
                    :disabled="!day.enabled"
                    :aria-label="`Giờ bắt đầu ${day.label}`"
                    class="time-select tabular-num"
                  >
                    <option v-for="slot in getTimeOptionsForValue(day.startTime)" :key="slot" :value="slot">
                      {{ slot }}
                    </option>
                  </select>
                  <ChevronDown :size="14" class="select-chevron" aria-hidden="true" />
                </div>

                <span class="time-sep" aria-hidden="true">–</span>

                <div class="select-wrap time-select-wrap">
                  <select
                    v-model="day.endTime"
                    :disabled="!day.enabled"
                    :aria-label="`Giờ kết thúc ${day.label}`"
                    class="time-select tabular-num"
                  >
                    <option v-for="slot in getTimeOptionsForValue(day.endTime)" :key="slot" :value="slot">
                      {{ slot }}
                    </option>
                  </select>
                  <ChevronDown :size="14" class="select-chevron" aria-hidden="true" />
                </div>
              </div>
            </div>
          </section>

          <StatePanel v-if="saveStatus" :title="saveStatus" :tone="saveTone" />

          <!-- Thanh hành động tĩnh cuối biểu mẫu (không đè lên khối dịch vụ/lịch trực) -->
          <footer class="form-footer-bar" aria-label="Thao tác lưu hồ sơ bác sĩ">
            <span class="footer-hint tabular-num">
              Hoàn thiện {{ completedProgressCount }}/{{ progressItems.length }} hạng mục
            </span>
            <div class="footer-btn-group">
              <button class="secondary-button" type="button" @click="goBackToStaff">Hủy bỏ</button>
              <button class="primary-button" type="submit" :disabled="saving">
                <Save :size="15" aria-hidden="true" />
                <span>{{ saving ? "Đang lưu..." : mode === "create" ? "Tạo hồ sơ bác sĩ" : "Lưu thay đổi" }}</span>
              </button>
            </div>
          </footer>
        </div>

        <!-- Cột phải (Sticky): Live Preview Thẻ Bác sĩ chuẩn :5173 + Tiến độ hoàn thiện -->
        <aside class="preview-column" aria-label="Xem trước thẻ bác sĩ trên website">
          <div class="preview-sticky-wrap">
            <section class="live-preview-card">
              <header class="preview-card-eyebrow">
                <Globe :size="14" aria-hidden="true" />
                <span>Xem trước trên Website đặt lịch</span>
              </header>

              <div class="public-doctor-preview">
                <div class="public-doc-top">
                  <span class="public-doc-avatar" aria-hidden="true">{{ previewInitials }}</span>
                  <div class="public-doc-identity">
                    <strong>{{ previewDisplayName }}</strong>
                    <span class="public-doc-spec">
                      <Stethoscope :size="13" aria-hidden="true" />
                      {{ draft.specialization.trim() || "Chưa chọn chuyên khoa" }}
                    </span>
                    <StatusPill :label="statusMeta.label" :tone="statusMeta.tone" dot />
                  </div>
                </div>

                <div class="public-doc-section">
                  <small>Dịch vụ phụ trách</small>
                  <div v-if="previewAssignedServices.length === 0" class="preview-empty-chip">
                    Chưa phân công dịch vụ
                  </div>
                  <div v-else class="preview-service-chips">
                    <span
                      v-for="srv in previewAssignedServices.slice(0, 4)"
                      :key="srv.id"
                      class="preview-service-chip"
                    >
                      {{ srv.name }}
                    </span>
                    <span v-if="previewAssignedServices.length > 4" class="preview-service-more tabular-num">
                      +{{ previewAssignedServices.length - 4 }} khác
                    </span>
                  </div>
                </div>

                <div class="public-doc-schedule">
                  <Clock :size="14" aria-hidden="true" />
                  <span class="tabular-num">{{ previewScheduleSummary }}</span>
                </div>

                <div class="public-doc-cta" aria-hidden="true">
                  <CalendarCheck :size="15" />
                  <span>Đặt lịch khám với bác sĩ</span>
                </div>
              </div>
            </section>

            <!-- Tiến độ hoàn thiện hồ sơ -->
            <section class="progress-card" aria-label="Tiến độ hoàn thiện hồ sơ bác sĩ">
              <header class="progress-head">
                <h4>Tiến độ hoàn thiện hồ sơ</h4>
                <span class="tabular-num">{{ completedProgressCount }}/{{ progressItems.length }}</span>
              </header>
              <ul class="progress-list">
                <li
                  v-for="item in progressItems"
                  :key="item.key"
                  :class="{ 'is-done': item.done }"
                >
                  <component :is="item.done ? CheckCircle2 : Circle" :size="15" aria-hidden="true" />
                  <span>{{ item.label }}</span>
                </li>
              </ul>
            </section>
          </div>
        </aside>
      </form>
    </template>
  </div>
</template>

<style scoped>
.doctor-form-page {
  min-width: 0;
  display: grid;
  gap: 16px;
  padding-bottom: 12px;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

/* Subpage Nav */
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

/* Context strip (no duplicate H2, fit-content badge) */
.form-context-strip {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 13px 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.form-context-strip p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 19px;
  flex: 1 1 280px;
}

.mode-badge-wrap {
  width: fit-content;
  align-self: flex-start;
  flex-shrink: 0;
}

/* 2-Column Layout */
.doctor-form-layout {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) 330px;
  gap: 18px;
  align-items: start;
}

.form-main-column {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.form-panel {
  min-width: 0;
  display: grid;
  gap: 14px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 18px 20px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.panel-title {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
}

.panel-title h3 {
  margin: 0;
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
}

.panel-title p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.role-badge,
.count-pill {
  width: fit-content;
  border-radius: 999px;
  padding: 4px 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.form-field {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 6px;
}

.form-field--full {
  grid-column: 1 / -1;
}

.form-field span {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
}

.form-field input,
.form-field select,
.time-select {
  width: 100%;
  box-sizing: border-box;
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  color: #0F172A;
  background: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.form-field input:focus,
.form-field select:focus,
.time-select:focus {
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
  padding-right: 34px;
  cursor: pointer;
}

.select-chevron {
  position: absolute;
  right: 11px;
  color: #64748B;
  pointer-events: none;
}

/* Service Assignment (2-line clamp!) */
.service-empty {
  margin: 0;
  border: 1px dashed #CBD5E1;
  border-radius: 10px;
  padding: 14px;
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
  align-items: flex-start;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 11px 12px;
  background: #FFFFFF;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.service-option-row:hover {
  border-color: #CBD5E1;
  background: #F8FAFC;
}

.service-option-row--selected {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.service-option-row input {
  width: 16px;
  height: 16px;
  margin-top: 2px;
  accent-color: #0D9488;
}

.service-option-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.service-name-clamp {
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
  line-height: 18px;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.service-option-copy small {
  color: #64748B;
  font-size: 11.5px;
}

/* Weekly Schedule */
.schedule-preset-group {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.preset-btn {
  min-height: 34px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 11px;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.preset-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

.schedule-meta-line {
  display: flex;
  align-items: center;
}

.schedule-draft {
  display: grid;
  gap: 8px;
}

.schedule-row {
  display: grid;
  grid-template-columns: 74px minmax(0, 1fr) auto minmax(0, 1fr);
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 9px 12px;
  background: #F8FAFC;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.schedule-row--active {
  border-color: #CCFBF1;
  background: #FFFFFF;
}

.day-toggle {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  cursor: pointer;
}

.day-toggle input[type="checkbox"] {
  width: 16px;
  height: 16px;
  accent-color: #0D9488;
}

.time-select-wrap {
  min-width: 0;
}

.time-select:disabled {
  background: #F1F5F9;
  color: #94A3B8;
  cursor: not-allowed;
}

.day-label {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.time-sep {
  color: #94A3B8;
  font-weight: 600;
}

/* Static Action Footer */
.form-footer-bar {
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

.footer-hint {
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
}

.footer-btn-group {
  display: flex;
  align-items: center;
  gap: 10px;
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
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.primary-button {
  border: 0;
  color: #FFFFFF;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.24);
}

.primary-button:hover:not(:disabled) {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.primary-button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.secondary-button {
  border: 1px solid #CBD5E1;
  color: #334155;
  background: #FFFFFF;
}

.secondary-button:hover {
  border-color: #94A3B8;
  background: #F8FAFC;
}

/* Right Sticky Preview Column */
.preview-column {
  min-width: 0;
}

.preview-sticky-wrap {
  position: sticky;
  top: 84px;
  display: grid;
  gap: 14px;
}

.live-preview-card,
.progress-card {
  display: grid;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.preview-card-eyebrow {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.public-doctor-preview {
  display: grid;
  gap: 14px;
  border: 1px solid #CCFBF1;
  border-radius: 14px;
  padding: 16px;
  background: linear-gradient(180deg, #F0FDFA 0%, #FFFFFF 48%);
}

.public-doc-top {
  display: flex;
  align-items: flex-start;
  gap: 12px;
}

.public-doc-avatar {
  width: 56px;
  height: 56px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 14px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font-size: 18px;
  font-weight: 700;
  box-shadow: 0 4px 10px rgba(13, 148, 136, 0.25);
}

.public-doc-identity {
  min-width: 0;
  display: grid;
  gap: 5px;
}

.public-doc-identity strong {
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
  line-height: 20px;
}

.public-doc-spec {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 600;
}

.public-doc-section {
  display: grid;
  gap: 6px;
}

.public-doc-section small {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.preview-empty-chip {
  color: #94A3B8;
  font-size: 12px;
  font-style: italic;
}

.preview-service-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.preview-service-chip {
  border-radius: 999px;
  padding: 3px 9px;
  background: #F1F5F9;
  color: #334155;
  font-size: 11.5px;
  font-weight: 600;
}

.preview-service-more {
  border-radius: 999px;
  padding: 3px 9px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.public-doc-schedule {
  display: flex;
  align-items: center;
  gap: 7px;
  border-top: 1px solid #E2E8F0;
  padding-top: 10px;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.public-doc-schedule svg {
  color: #0D9488;
  flex: 0 0 auto;
}

.public-doc-cta {
  min-height: 38px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 12.5px;
  font-weight: 600;
}

/* Tiến độ hoàn thiện hồ sơ */
.progress-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.progress-head h4 {
  margin: 0;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.progress-head span {
  border-radius: 999px;
  padding: 2px 9px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.progress-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 8px;
}

.progress-list li {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.progress-list li.is-done {
  color: #0F766E;
  font-weight: 600;
}

.progress-list li.is-done svg {
  color: #059669;
}

@media (max-width: 1040px) {
  .doctor-form-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .preview-sticky-wrap {
    position: static;
  }
}

@media (max-width: 760px) {
  .subpage-breadcrumb {
    display: none;
  }

  .form-panel {
    padding: 14px 16px;
  }

  .form-grid,
  .service-option-list {
    grid-template-columns: minmax(0, 1fr);
  }

  .schedule-row {
    grid-template-columns: 64px minmax(0, 1fr) auto minmax(0, 1fr);
    gap: 6px;
    padding: 8px 10px;
  }

  .form-footer-bar {
    padding: 12px 14px;
  }

  .footer-hint {
    display: none;
  }

  .footer-btn-group {
    width: 100%;
    display: grid;
    grid-template-columns: auto 1fr;
  }
}
</style>
