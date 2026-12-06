<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { useRoute, useRouter } from "vue-router";
import {
  CalendarPlus,
  ChevronLeft,
  ChevronRight,
  Clock,
  Plus,
  RotateCcw,
  SlidersHorizontal,
  StickyNote,
  X
} from "lucide-vue-next";
import type {
  Appointment,
  AppointmentStatus,
  AppointmentStatusAuditEntry,
  ClinicService,
  CreateAppointmentRequest,
  StaffMember
} from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  appointmentLegendItems,
  appointmentStatusLabel,
  buildAppointmentCalendarRows,
  buildAppointmentDateRange,
  buildAppointmentDetail,
  filterAppointmentsForCalendar,
  formatDayHeaderParts,
  formatShortAppointmentId,
  formatTimeShort,
  getTodayLocalIsoDate,
  shiftIsoDate,
  type AppointmentCalendarFilter,
  type AppointmentCalendarMode,
  type AppointmentCalendarTone
} from "../components/appointmentCalendarModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

type SelectOption = {
  value: string;
  label: string;
};

const route = useRoute();
const router = useRouter();

const validStatuses: AppointmentStatus[] = [
  "waiting",
  "confirmed",
  "in_progress",
  "completed",
  "no_show",
  "cancelled"
];

function resolveInitialDate(): string {
  const queryDate = typeof route.query.date === "string" ? route.query.date.trim() : "";
  if (/^\d{4}-\d{2}-\d{2}$/.test(queryDate)) {
    return queryDate;
  }
  return getTodayLocalIsoDate();
}

function resolveInitialStatus(): AppointmentStatus | "all" {
  const queryStatus = typeof route.query.status === "string" ? route.query.status.trim() : "";
  if (validStatuses.includes(queryStatus as AppointmentStatus)) {
    return queryStatus as AppointmentStatus;
  }
  return "all";
}

const loading = ref(false);
const errorMessage = ref("");
const drawerMessage = ref("");
const calendarModeStatus = ref("");
const createAppointmentStatus = ref("");
const createAppointmentIsError = ref(false);
const dataSource = ref<ClinicOperationsSource>("mock");
const updatingAppointmentId = ref("");
const updatingTargetStatus = ref<AppointmentStatus | null>(null);
const creatingAppointment = ref(false);
const showCreateAppointmentForm = ref(false);
const mobileFiltersOpen = ref(false);
const detailLoading = ref(false);
const detailSource = ref<ClinicOperationsSource>("mock");
const statusAuditLoading = ref(false);
const statusAuditMessage = ref("");
const statusAuditSource = ref<ClinicOperationsSource>("mock");
const statusAuditRows = ref<AppointmentStatusAuditEntry[]>([]);
const calendarMode = ref<AppointmentCalendarMode>("week");
const filterDate = ref(resolveInitialDate());
const appointments = ref<Appointment[]>([]);
const availableServices = ref<ClinicService[]>([]);
const availableStaff = ref<StaffMember[]>([]);
const selectedAppointmentId = ref<string | null>(null);
const filters = ref<AppointmentCalendarFilter>({
  staffId: "all",
  serviceId: "all",
  status: resolveInitialStatus()
});
const createAppointmentForm = ref<CreateAppointmentRequest>(buildEmptyCreateAppointmentForm());

const statusOptions: { value: AppointmentStatus | "all"; label: string }[] = [
  { value: "all", label: "Trạng thái: Tất cả" },
  { value: "waiting", label: "Chờ xác nhận" },
  { value: "confirmed", label: "Đã xác nhận" },
  { value: "in_progress", label: "Đã tiếp nhận" },
  { value: "completed", label: "Hoàn thành" },
  { value: "no_show", label: "Vắng mặt" },
  { value: "cancelled", label: "Đã hủy" }
];

const modeLabels: Record<AppointmentCalendarMode, string> = {
  day: "Ngày",
  week: "Tuần",
  month: "Tháng"
};

const appointmentRange = computed(() => buildAppointmentDateRange(calendarMode.value, filterDate.value));
const dayHeaderEntries = computed(() =>
  appointmentRange.value.days.map((day) => ({
    ...day,
    parts: formatDayHeaderParts(day.date)
  }))
);

const selectedAppointment = computed(
  () => appointments.value.find((appointment) => appointment.id === selectedAppointmentId.value) ?? null
);
const detail = computed(() => (selectedAppointment.value ? buildAppointmentDetail(selectedAppointment.value) : null));
const hasInternalNote = computed(() => Boolean(selectedAppointment.value?.notes?.trim()));
const filteredAppointments = computed(() => filterAppointmentsForCalendar(appointments.value, filters.value));
const calendarRows = computed(() => buildAppointmentCalendarRows(filteredAppointments.value, appointmentRange.value.days));

const activeFilterCount = computed(() => {
  let count = 0;
  if (filters.value.staffId !== "all") count += 1;
  if (filters.value.serviceId !== "all") count += 1;
  if (filters.value.status !== "all") count += 1;
  return count;
});

const hasActiveFilters = computed(() => activeFilterCount.value > 0);

const staffOptions = computed<SelectOption[]>(() => {
  const unique = new Map<string, string>();
  for (const staff of availableStaff.value) {
    unique.set(staff.id, staff.fullName);
  }
  for (const item of appointments.value) {
    if (item.staffId && item.staffName) {
      unique.set(item.staffId, item.staffName);
    }
  }
  return [
    { value: "all", label: "Bác sĩ: Tất cả" },
    ...Array.from(unique, ([value, label]) => ({ value, label }))
  ];
});

const serviceOptions = computed<SelectOption[]>(() => {
  const unique = new Map<string, string>();
  for (const service of availableServices.value) {
    unique.set(service.id, service.name);
  }
  for (const item of appointments.value) {
    if (item.serviceId && item.serviceName) {
      unique.set(item.serviceId, item.serviceName);
    }
  }
  return [
    { value: "all", label: "Dịch vụ: Tất cả" },
    ...Array.from(unique, ([value, label]) => ({ value, label }))
  ];
});

const selectableServices = computed(() => {
  const active = availableServices.value.filter((service) => service.status !== "inactive");
  return active.length > 0 ? active : availableServices.value;
});

const selectableDoctors = computed(() => {
  const doctors = availableStaff.value.filter(
    (staff) => staff.status === "active" && staff.role === "doctor"
  );
  if (doctors.length > 0) {
    return doctors;
  }
  const activeStaff = availableStaff.value.filter((staff) => staff.status === "active");
  return activeStaff.length > 0 ? activeStaff : availableStaff.value;
});

const primaryNextAction = computed(() => {
  const current = selectedAppointment.value;
  if (!current) {
    return null;
  }
  if (current.status === "waiting") {
    return { label: "Xác nhận lịch hẹn", status: "confirmed" as AppointmentStatus };
  }
  if (current.status === "confirmed") {
    return { label: "Tiếp nhận bệnh nhân", status: "in_progress" as AppointmentStatus };
  }
  if (current.status === "in_progress") {
    return { label: "Hoàn thành khám", status: "completed" as AppointmentStatus };
  }
  return null;
});

const canCancelOrNoShow = computed(() => {
  const status = selectedAppointment.value?.status;
  return status === "waiting" || status === "confirmed";
});

const terminalStatusSummary = computed(() => {
  const status = selectedAppointment.value?.status;
  if (status === "completed") {
    return "Lịch hẹn đã hoàn thành khám.";
  }
  if (status === "no_show") {
    return "Lịch hẹn đã được ghi nhận vắng mặt.";
  }
  if (status === "cancelled") {
    return "Lịch hẹn này đã bị hủy.";
  }
  return "";
});

function formatCurrencyVnd(amount: number): string {
  return `${new Intl.NumberFormat("vi-VN").format(Math.round(amount))} ₫`;
}

function addMinutesToTime(timeHHmm: string, minutesToAdd: number): string {
  const parts = timeHHmm.split(":");
  const hour = Number(parts[0]);
  const minute = Number(parts[1]);
  if (Number.isNaN(hour) || Number.isNaN(minute)) {
    return "09:00";
  }
  const totalMinutes = Math.min(hour * 60 + minute + minutesToAdd, 21 * 60);
  const nextHour = Math.floor(totalMinutes / 60);
  const nextMinute = totalMinutes % 60;
  return `${String(nextHour).padStart(2, "0")}:${String(nextMinute).padStart(2, "0")}`;
}

function mapToneToStatusPill(
  tone: AppointmentCalendarTone
): "info" | "success" | "warning" | "danger" | "neutral" {
  switch (tone) {
    case "pending":
      return "warning";
    case "confirmed":
      return "success";
    case "checkedIn":
      return "info";
    case "done":
      return "success";
    case "noShow":
      return "danger";
    case "cancelled":
    default:
      return "neutral";
  }
}

function openDetail(appointment: Appointment) {
  selectedAppointmentId.value = appointment.id;
  drawerMessage.value = "";
  statusAuditMessage.value = "";
  statusAuditRows.value = [];
  detailSource.value = dataSource.value;
  calendarModeStatus.value = "";
  void loadAppointmentDetail(appointment.id);
  void loadAppointmentStatusAudit(appointment.id);
}

function closeDetail() {
  selectedAppointmentId.value = null;
  drawerMessage.value = "";
  statusAuditMessage.value = "";
  statusAuditRows.value = [];
}

function buildEmptyCreateAppointmentForm(): CreateAppointmentRequest {
  const defaultService = availableServices.value?.[0];
  const defaultStaff = availableStaff.value?.find((item) => item.role === "doctor") ?? availableStaff.value?.[0];
  const startTime = "08:30";
  const duration = defaultService?.duration || 30;

  return {
    patientName: "",
    patientPhone: "",
    serviceId: defaultService?.id ?? "",
    serviceName: defaultService?.name ?? "",
    staffId: defaultStaff?.id ?? "",
    staffName: defaultStaff?.fullName ?? "",
    date: filterDate?.value || getTodayLocalIsoDate(),
    startTime,
    endTime: addMinutesToTime(startTime, duration),
    source: "phone",
    notes: ""
  };
}

function handleServiceSelectionChange() {
  const selected = availableServices.value.find(
    (service) => service.id === createAppointmentForm.value.serviceId
  );
  if (selected) {
    createAppointmentForm.value.serviceName = selected.name;
    createAppointmentForm.value.endTime = addMinutesToTime(
      createAppointmentForm.value.startTime,
      selected.duration || 30
    );
  }
}

function handleStaffSelectionChange() {
  const selected = availableStaff.value.find(
    (staff) => staff.id === createAppointmentForm.value.staffId
  );
  if (selected) {
    createAppointmentForm.value.staffName = selected.fullName;
  }
}

function handleStartTimeChange() {
  const selected = availableServices.value.find(
    (service) => service.id === createAppointmentForm.value.serviceId
  );
  const duration = selected?.duration || 30;
  createAppointmentForm.value.endTime = addMinutesToTime(createAppointmentForm.value.startTime, duration);
}

function openCreateAppointmentForm() {
  createAppointmentForm.value = buildEmptyCreateAppointmentForm();
  showCreateAppointmentForm.value = true;
  createAppointmentStatus.value = "";
  createAppointmentIsError.value = false;
}

function cancelCreateAppointment() {
  showCreateAppointmentForm.value = false;
  createAppointmentForm.value = buildEmptyCreateAppointmentForm();
  createAppointmentIsError.value = false;
}

async function selectCalendarMode(mode: AppointmentCalendarMode) {
  calendarMode.value = mode;
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function navigateDateRange(direction: -1 | 1) {
  filterDate.value = shiftIsoDate(filterDate.value, calendarMode.value, direction);
  createAppointmentForm.value.date = filterDate.value;
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function goToToday() {
  filterDate.value = getTodayLocalIsoDate();
  createAppointmentForm.value.date = filterDate.value;
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function selectFilterDate() {
  createAppointmentForm.value.date = filterDate.value;
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function applyFilterChange() {
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function clearFilters() {
  filters.value = {
    staffId: "all",
    serviceId: "all",
    status: "all"
  };
  calendarModeStatus.value = "";
  await loadAppointments();
}

async function createAppointment() {
  creatingAppointment.value = true;
  createAppointmentStatus.value = "";
  createAppointmentIsError.value = false;
  errorMessage.value = "";

  const chosenService = availableServices.value.find(
    (item) => item.id === createAppointmentForm.value.serviceId
  );
  const chosenStaff = availableStaff.value.find(
    (item) => item.id === createAppointmentForm.value.staffId
  );

  try {
    const saved = await clinicOperationsClient.createAppointment({
      ...createAppointmentForm.value,
      patientName: createAppointmentForm.value.patientName.trim(),
      patientPhone: createAppointmentForm.value.patientPhone.trim(),
      serviceId: createAppointmentForm.value.serviceId.trim(),
      serviceName: (chosenService?.name ?? createAppointmentForm.value.serviceName ?? "").trim(),
      staffId: createAppointmentForm.value.staffId.trim(),
      staffName: (chosenStaff?.fullName ?? createAppointmentForm.value.staffName ?? "").trim(),
      notes: createAppointmentForm.value.notes.trim()
    });
    appointments.value = [saved, ...appointments.value.filter((item) => item.id !== saved.id)];
    filterDate.value = saved.date;
    showCreateAppointmentForm.value = false;
    createAppointmentForm.value = buildEmptyCreateAppointmentForm();
    createAppointmentStatus.value = `Đã tạo lịch hẹn ${formatShortAppointmentId(saved.id)} cho ${saved.patientName}.`;
    openDetail(saved);
  } catch (error) {
    createAppointmentIsError.value = true;
    createAppointmentStatus.value =
      error instanceof Error ? error.message : "Không thể tạo lịch hẹn mới. Vui lòng thử lại.";
  } finally {
    creatingAppointment.value = false;
  }
}

async function loadCatalogReferences() {
  try {
    const [servicesResult, staffResult] = await Promise.all([
      clinicOperationsClient.listServices(),
      clinicOperationsClient.listStaff()
    ]);
    availableServices.value = servicesResult.items;
    availableStaff.value = staffResult.items;

    if (showCreateAppointmentForm.value && !createAppointmentForm.value.serviceId) {
      createAppointmentForm.value = buildEmptyCreateAppointmentForm();
    }
  } catch {
    // Giữ nguyên danh sách tham chiếu hiện có nếu dịch vụ danh mục tạm thời chưa phản hồi.
  }
}

async function loadAppointments() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listAppointments({
      from: appointmentRange.value.from,
      to: appointmentRange.value.to,
      staffId: filters.value.staffId,
      serviceId: filters.value.serviceId,
      status: filters.value.status
    });
    appointments.value = result.items;
    dataSource.value = result.source;
    if (
      selectedAppointmentId.value &&
      !result.items.some((appointment) => appointment.id === selectedAppointmentId.value)
    ) {
      closeDetail();
    }
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : "Không tải được danh sách lịch hẹn.";
  } finally {
    loading.value = false;
  }
}

async function loadAppointmentDetail(appointmentId: string) {
  detailLoading.value = true;

  try {
    const result = await clinicOperationsClient.getAppointment(appointmentId);
    if (selectedAppointmentId.value !== appointmentId) {
      return;
    }

    const exists = appointments.value.some((item) => item.id === appointmentId);
    appointments.value = exists
      ? appointments.value.map((item) => (item.id === appointmentId ? result.items : item))
      : [result.items, ...appointments.value];
    detailSource.value = result.source;
  } catch (error) {
    if (selectedAppointmentId.value === appointmentId) {
      drawerMessage.value =
        error instanceof Error ? error.message : "Không tải được chi tiết lịch hẹn.";
    }
  } finally {
    if (selectedAppointmentId.value === appointmentId) {
      detailLoading.value = false;
    }
  }
}

async function loadAppointmentStatusAudit(appointmentId: string) {
  statusAuditLoading.value = true;
  statusAuditMessage.value = "";

  try {
    const result = await clinicOperationsClient.listAppointmentStatusAudit(appointmentId, 20);
    if (selectedAppointmentId.value !== appointmentId) {
      return;
    }

    statusAuditRows.value = result.items;
    statusAuditSource.value = result.source;
    statusAuditMessage.value =
      result.items.length === 0 ? "Chưa có lịch sử chuyển trạng thái cho lịch hẹn này." : "";
  } catch (error) {
    if (selectedAppointmentId.value === appointmentId) {
      statusAuditRows.value = [];
      statusAuditMessage.value =
        error instanceof Error ? error.message : "Không tải được lịch sử trạng thái.";
    }
  } finally {
    if (selectedAppointmentId.value === appointmentId) {
      statusAuditLoading.value = false;
    }
  }
}

async function updateStatus(appointment: Appointment, newStatus: AppointmentStatus) {
  const previousStatus = appointment.status;
  const previousUpdatedAt = appointment.updatedAt;
  appointment.status = newStatus;
  appointment.updatedAt = new Date().toISOString();
  updatingAppointmentId.value = appointment.id;
  updatingTargetStatus.value = newStatus;
  drawerMessage.value = "";
  errorMessage.value = "";

  try {
    const auditReasonVi = `Quản trị phòng khám cập nhật trạng thái từ "${appointmentStatusLabel(previousStatus)}" sang "${appointmentStatusLabel(newStatus)}"`;
    const saved = await clinicOperationsClient.updateAppointmentStatus(
      appointment.id,
      newStatus,
      auditReasonVi
    );
    appointments.value = appointments.value.map((item) => (item.id === saved.id ? saved : item));
    selectedAppointmentId.value = saved.id;
    drawerMessage.value = `Đã chuyển trạng thái sang "${appointmentStatusLabel(saved.status)}".`;
    await loadAppointmentStatusAudit(saved.id);
  } catch (error) {
    appointment.status = previousStatus;
    appointment.updatedAt = previousUpdatedAt;
    drawerMessage.value =
      error instanceof Error ? error.message : "Không thể cập nhật trạng thái lịch hẹn.";
  } finally {
    updatingAppointmentId.value = "";
    updatingTargetStatus.value = null;
  }
}

function formatAuditReason(reason: string | null | undefined, row: AppointmentStatusAuditEntry): string {
  const raw = (reason ?? "").trim();
  if (!raw || /^Clinic Admin changed appointment status from/i.test(raw)) {
    return `Cập nhật từ "${appointmentStatusLabel(row.previousStatus)}" sang "${appointmentStatusLabel(row.newStatus)}"`;
  }
  return raw;
}

function formatStatusAuditTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value || "—";
  }

  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  const month = String(date.getMonth() + 1).padStart(2, "0");
  return `${hours}:${minutes} · ${day}/${month}`;
}

function handleGlobalKeydown(event: KeyboardEvent) {
  if (event.key !== "Escape") {
    return;
  }
  if (showCreateAppointmentForm.value) {
    cancelCreateAppointment();
    return;
  }
  if (selectedAppointmentId.value) {
    closeDetail();
  }
}

async function openAppointmentFromQuery() {
  const appointmentId = typeof route.query.appointmentId === "string" ? route.query.appointmentId.trim() : "";
  if (!appointmentId) {
    return;
  }
  const matched = appointments.value.find((item) => item.id === appointmentId);
  if (matched) {
    openDetail(matched);
    return;
  }
  selectedAppointmentId.value = appointmentId;
  await loadAppointmentDetail(appointmentId);
  await loadAppointmentStatusAudit(appointmentId);
}

let unsubscribeAppointmentRealtime: (() => void) | null = null;

watch(
  () => route.query.create,
  (createFlag) => {
    if (createFlag === "1") {
      openCreateAppointmentForm();
      void router.replace({ query: { ...route.query, create: undefined } });
    }
  }
);

onMounted(async () => {
  window.addEventListener("keydown", handleGlobalKeydown);

  await Promise.all([loadCatalogReferences(), loadAppointments()]);

  if (route.query.create === "1") {
    openCreateAppointmentForm();
    void router.replace({ query: { ...route.query, create: undefined } });
  } else if (route.query.appointmentId) {
    await openAppointmentFromQuery();
  }

  unsubscribeAppointmentRealtime = clinicRealtimeService.subscribe("appointment.updated", () => {
    calendarModeStatus.value = "Lịch hẹn vừa có cập nhật mới; đã tự động đồng bộ danh sách.";
    void loadAppointments();
    if (selectedAppointmentId.value) {
      void loadAppointmentDetail(selectedAppointmentId.value);
    }
  });
});

onUnmounted(() => {
  window.removeEventListener("keydown", handleGlobalKeydown);
  unsubscribeAppointmentRealtime?.();
  unsubscribeAppointmentRealtime = null;
});
</script>

<template>
  <section class="appointments-calendar-page">
    <section class="calendar-toolbar-card" aria-label="Thanh công cụ và bộ lọc lịch hẹn">
      <div class="toolbar-row-primary">
        <div class="toolbar-nav-group">
          <div class="mode-tabs" role="tablist" aria-label="Chế độ xem lịch hẹn">
            <button
              v-for="mode in (['day', 'week', 'month'] as AppointmentCalendarMode[])"
              :key="mode"
              class="mode-tab"
              :class="{ 'mode-tab--active': calendarMode === mode }"
              type="button"
              role="tab"
              :aria-selected="calendarMode === mode"
              @click="selectCalendarMode(mode)"
            >
              {{ modeLabels[mode] }}
            </button>
          </div>

          <div class="date-stepper" role="group" aria-label="Chuyển nhanh khoảng thời gian">
            <button
              type="button"
              class="stepper-btn stepper-btn--icon"
              aria-label="Khoảng trước"
              title="Khoảng trước"
              @click="navigateDateRange(-1)"
            >
              <ChevronLeft :size="16" :stroke-width="2" aria-hidden="true" />
            </button>
            <button type="button" class="stepper-btn stepper-btn--today" @click="goToToday">
              Hôm nay
            </button>
            <button
              type="button"
              class="stepper-btn stepper-btn--icon"
              aria-label="Khoảng tiếp theo"
              title="Khoảng tiếp theo"
              @click="navigateDateRange(1)"
            >
              <ChevronRight :size="16" :stroke-width="2" aria-hidden="true" />
            </button>
          </div>

          <strong class="week-label">{{ appointmentRange.label }}</strong>

          <input
            v-model="filterDate"
            class="filter-date"
            type="date"
            aria-label="Chọn ngày xem lịch"
            @change="selectFilterDate"
          />
        </div>

        <div class="toolbar-primary-actions">
          <button
            type="button"
            class="mobile-filter-toggle-btn"
            :class="{ 'is-active': mobileFiltersOpen || activeFilterCount > 0 }"
            :aria-expanded="mobileFiltersOpen"
            aria-controls="appointments-filter-panel"
            @click="mobileFiltersOpen = !mobileFiltersOpen"
          >
            <SlidersHorizontal :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Bộ lọc</span>
            <span v-if="activeFilterCount > 0" class="filter-count-badge">{{ activeFilterCount }}</span>
          </button>

          <AppButton
            class="create-cta-btn"
            label="Tạo lịch hẹn"
            size="sm"
            @click="openCreateAppointmentForm"
          >
            <template #icon>
              <Plus :size="15" :stroke-width="2.2" />
            </template>
          </AppButton>
        </div>
      </div>

      <div
        id="appointments-filter-panel"
        class="toolbar-row-filters"
        :class="{ 'toolbar-row-filters--mobile-open': mobileFiltersOpen }"
      >
        <select
          v-model="filters.staffId"
          class="filter-select"
          aria-label="Lọc theo bác sĩ"
          @change="applyFilterChange"
        >
          <option v-for="option in staffOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.serviceId"
          class="filter-select"
          aria-label="Lọc theo dịch vụ"
          @change="applyFilterChange"
        >
          <option v-for="option in serviceOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.status"
          class="filter-select"
          aria-label="Lọc theo trạng thái"
          @change="applyFilterChange"
        >
          <option v-for="option in statusOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <button
          v-if="hasActiveFilters"
          type="button"
          class="clear-filters-btn"
          @click="clearFilters"
        >
          <RotateCcw :size="14" :stroke-width="2" aria-hidden="true" />
          <span>Xóa bộ lọc</span>
        </button>

        <span class="result-count-pill" aria-live="polite">
          Hiển thị <strong>{{ filteredAppointments.length }}</strong> lịch hẹn
        </span>
      </div>
    </section>

    <p v-if="calendarModeStatus" class="calendar-status-banner" role="status" aria-live="polite">
      {{ calendarModeStatus }}
    </p>
    <p
      v-if="createAppointmentStatus && !showCreateAppointmentForm"
      class="calendar-status-banner"
      :class="{ 'calendar-status-banner--error': createAppointmentIsError }"
      role="status"
      aria-live="polite"
    >
      {{ createAppointmentStatus }}
    </p>

    <StatePanel
      v-if="loading"
      title="Đang tải lịch hẹn..."
      description="Đang đồng bộ danh sách lịch hẹn của phòng khám."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được danh sách lịch hẹn"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <EmptyState
        v-if="filteredAppointments.length === 0 && hasActiveFilters"
        label="Không tìm thấy lịch hẹn phù hợp với bộ lọc"
        helper="Hãy thử thay đổi bác sĩ, dịch vụ, trạng thái hoặc đặt lại toàn bộ bộ lọc đang chọn."
        tone="neutral"
      >
        <template #action>
          <AppButton label="Xóa bộ lọc" variant="secondary" @click="clearFilters">
            <template #icon>
              <RotateCcw :size="15" />
            </template>
          </AppButton>
        </template>
      </EmptyState>

      <EmptyState
        v-else-if="filteredAppointments.length === 0"
        label="Chưa có lịch hẹn nào trong khoảng thời gian này"
        helper="Bạn có thể quay về ngày hôm nay, chuyển sang tuần khác hoặc tạo lịch hẹn mới cho bệnh nhân."
        tone="primary"
      >
        <template #action>
          <AppButton label="Về hôm nay" variant="secondary" @click="goToToday" />
          <AppButton label="Tạo lịch hẹn" @click="openCreateAppointmentForm">
            <template #icon>
              <Plus :size="15" />
            </template>
          </AppButton>
        </template>
      </EmptyState>

      <section v-else class="calendar-shell" aria-label="Bảng lịch hẹn phòng khám">
        <div class="calendar-scroll">
          <div class="calendar-grid" :style="{ '--calendar-day-count': appointmentRange.days.length }">
            <div class="calendar-head calendar-head--blank">Giờ</div>
            <div
              v-for="day in dayHeaderEntries"
              :key="day.date"
              class="calendar-head"
              :class="{ 'calendar-head--today': day.parts.isToday }"
            >
              <span class="calendar-head__weekday">{{ day.parts.weekday }}</span>
              <span class="calendar-head__date">{{ day.parts.dayMonth }}</span>
            </div>

            <template v-for="row in calendarRows" :key="row.hour">
              <time class="hour-label">{{ row.hour }}</time>
              <div
                v-for="cell in row.cells"
                :key="`${cell.date}-${cell.hour}`"
                class="calendar-cell"
                :class="{ 'calendar-cell--today': cell.date === getTodayLocalIsoDate() }"
              >
                <button
                  v-for="event in cell.events"
                  :key="event.appointment.id"
                  class="calendar-event"
                  :class="[
                    `calendar-event--${event.tone}`,
                    { 'calendar-event--selected': selectedAppointmentId === event.appointment.id }
                  ]"
                  type="button"
                  :title="`${formatTimeShort(event.appointment.startTime)} – ${formatTimeShort(event.appointment.endTime)} · ${event.appointment.patientName} · ${event.appointment.staffName} · ${event.appointment.serviceName}`"
                  @click="openDetail(event.appointment)"
                >
                  <span class="calendar-event__time-row">
                    <span class="calendar-event__status-dot" aria-hidden="true"></span>
                    <span class="calendar-event__time">{{ formatTimeShort(event.appointment.startTime) }}</span>
                  </span>
                  <span class="calendar-event__patient">{{ event.appointment.patientName }}</span>
                  <span class="calendar-event__secondary">
                    {{ event.appointment.staffName }} · {{ event.appointment.serviceName }}
                  </span>
                </button>
              </div>
            </template>
          </div>
        </div>
      </section>

      <div class="legend-row" aria-label="Chú thích trạng thái lịch hẹn">
        <span v-for="item in appointmentLegendItems" :key="item.tone" class="legend-item">
          <span class="legend-swatch" :class="`legend-swatch--${item.tone}`" aria-hidden="true"></span>
          <span>{{ item.label }}</span>
        </span>
      </div>
    </template>

    <!-- Modal Tạo lịch hẹn mới (2 cột sạch sẽ, chọn Dịch vụ & Bác sĩ trực tiếp) -->
    <div
      v-if="showCreateAppointmentForm"
      class="create-modal-backdrop"
      @click.self="cancelCreateAppointment"
    >
      <div
        class="create-modal-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="create-appointment-title"
      >
        <div class="create-modal-header">
          <div class="create-modal-heading">
            <span class="create-modal-icon" aria-hidden="true">
              <CalendarPlus :size="18" :stroke-width="2" />
            </span>
            <div>
              <h2 id="create-appointment-title">Tạo lịch hẹn mới</h2>
              <p>Điền thông tin tiếp đón bệnh nhân và chọn dịch vụ, bác sĩ phụ trách.</p>
            </div>
          </div>
          <button
            type="button"
            class="modal-close-btn"
            aria-label="Đóng biểu mẫu tạo lịch hẹn"
            @click="cancelCreateAppointment"
          >
            <X :size="18" />
          </button>
        </div>

        <form class="create-appointment-form" @submit.prevent="createAppointment">
          <div class="create-modal-body">
            <StatePanel
              v-if="createAppointmentStatus && createAppointmentIsError"
              :title="createAppointmentStatus"
              tone="danger"
            />

            <div class="form-grid-2col">
              <label class="form-field">
                <span>Họ và tên bệnh nhân *</span>
                <input
                  v-model="createAppointmentForm.patientName"
                  type="text"
                  autocomplete="name"
                  placeholder="Ví dụ: Nguyễn Minh Anh"
                  required
                />
              </label>

              <label class="form-field">
                <span>Số điện thoại *</span>
                <input
                  v-model="createAppointmentForm.patientPhone"
                  type="tel"
                  autocomplete="tel"
                  placeholder="Ví dụ: 0909 123 456"
                  required
                />
              </label>

              <label class="form-field">
                <span>Dịch vụ khám *</span>
                <select
                  v-model="createAppointmentForm.serviceId"
                  required
                  @change="handleServiceSelectionChange"
                >
                  <option value="" disabled>Chọn dịch vụ khám...</option>
                  <option
                    v-for="service in selectableServices"
                    :key="service.id"
                    :value="service.id"
                  >
                    {{ service.name }} · {{ service.duration }} phút · {{ formatCurrencyVnd(service.price) }}
                  </option>
                </select>
              </label>

              <label class="form-field">
                <span>Bác sĩ phụ trách *</span>
                <select
                  v-model="createAppointmentForm.staffId"
                  required
                  @change="handleStaffSelectionChange"
                >
                  <option value="" disabled>Chọn bác sĩ phụ trách...</option>
                  <option
                    v-for="doctor in selectableDoctors"
                    :key="doctor.id"
                    :value="doctor.id"
                  >
                    {{ doctor.fullName }}<template v-if="doctor.specialization"> · {{ doctor.specialization }}</template>
                  </option>
                </select>
              </label>

              <label class="form-field">
                <span>Ngày hẹn *</span>
                <input v-model="createAppointmentForm.date" type="date" required />
              </label>

              <label class="form-field">
                <span>Nguồn đặt lịch</span>
                <select v-model="createAppointmentForm.source" required>
                  <option value="phone">Qua điện thoại</option>
                  <option value="walk_in">Đến trực tiếp</option>
                  <option value="online">Đặt trực tuyến</option>
                  <option value="referral">Giới thiệu</option>
                </select>
              </label>

              <label class="form-field">
                <span>Giờ bắt đầu *</span>
                <input
                  v-model="createAppointmentForm.startTime"
                  type="time"
                  required
                  @change="handleStartTimeChange"
                />
              </label>

              <label class="form-field">
                <span>Giờ kết thúc *</span>
                <input v-model="createAppointmentForm.endTime" type="time" required />
              </label>

              <label class="form-field form-field--full">
                <span>Ghi chú tiếp đón</span>
                <textarea
                  v-model="createAppointmentForm.notes"
                  rows="3"
                  placeholder="Triệu chứng ban đầu, tiền sử lưu ý hoặc yêu cầu hỗ trợ đặc biệt..."
                ></textarea>
              </label>
            </div>
          </div>

          <div class="create-modal-footer">
            <AppButton
              label="Hủy bỏ"
              variant="secondary"
              :disabled="creatingAppointment"
              @click="cancelCreateAppointment"
            />
            <AppButton label="Lưu lịch hẹn" type="submit" :loading="creatingAppointment">
              <template #icon>
                <Plus :size="15" />
              </template>
            </AppButton>
          </div>
        </form>
      </div>
    </div>

    <!-- Slide-Over Drawer Chi Tiết 3 Vùng: Sticky Header · Scrollable Body · Sticky Action Footer -->
    <div
      v-if="detail && selectedAppointment"
      class="drawer-backdrop"
      aria-hidden="true"
      @click="closeDetail"
    ></div>

    <aside
      v-if="detail && selectedAppointment"
      class="detail-drawer"
      role="dialog"
      aria-modal="true"
      aria-labelledby="appointment-detail-title"
    >
      <header class="drawer-header">
        <div class="drawer-header__copy">
          <h2 id="appointment-detail-title">{{ selectedAppointment.patientName }}</h2>
          <div class="drawer-header__meta">
            <span class="appointment-code-badge" :title="`Mã hệ thống: ${selectedAppointment.id}`">
              {{ formatShortAppointmentId(selectedAppointment.id) }}
            </span>
            <StatusPill
              :label="detail.statusLabel"
              :tone="mapToneToStatusPill(detail.tone)"
            />
          </div>
        </div>
        <button
          type="button"
          class="drawer-close"
          aria-label="Đóng chi tiết lịch hẹn"
          @click="closeDetail"
        >
          <X :size="18" />
        </button>
      </header>

      <div class="drawer-body">
        <p v-if="detailLoading" class="detail-loading-status">
          <Clock :size="14" aria-hidden="true" />
          <span>Đang đồng bộ chi tiết lịch hẹn...</span>
        </p>

        <StatePanel
          v-if="drawerMessage"
          :title="drawerMessage"
          :tone="drawerMessage.startsWith('Đã ') ? 'success' : 'danger'"
        />

        <section class="detail-section" aria-label="Thông tin lịch hẹn">
          <div v-for="section in detail.sections" :key="section.label" class="detail-row">
            <span>{{ section.label }}</span>
            <strong>{{ section.value }}</strong>
          </div>
        </section>

        <section
          class="internal-note"
          :class="{ 'internal-note--highlighted': hasInternalNote }"
          aria-label="Ghi chú nội bộ"
        >
          <div class="internal-note__head">
            <StickyNote :size="14" :stroke-width="2" aria-hidden="true" />
            <strong>Ghi chú nội bộ</strong>
          </div>
          <p>{{ detail.note }}</p>
        </section>

        <section class="drawer-block" aria-label="Tiến trình khám">
          <h3>Tiến trình khám</h3>
          <ol class="stepper-timeline">
            <li
              v-for="step in detail.timeline"
              :key="step.label"
              class="stepper-item"
              :class="{ 'stepper-item--active': step.active }"
            >
              <span
                class="stepper-dot"
                :class="`stepper-dot--${step.tone}`"
                aria-hidden="true"
              ></span>
              <span class="stepper-label">{{ step.label }}</span>
              <time class="stepper-time">{{ step.value }}</time>
            </li>
          </ol>
        </section>

        <section class="status-audit-section" aria-label="Lịch sử cập nhật trạng thái">
          <div class="status-audit-header">
            <h3>Lịch sử chuyển trạng thái</h3>
          </div>
          <p v-if="statusAuditLoading" class="status-audit-message">Đang tải lịch sử trạng thái...</p>
          <p v-else-if="statusAuditMessage" class="status-audit-message">{{ statusAuditMessage }}</p>
          <div v-if="statusAuditRows.length" class="status-audit-list">
            <article v-for="row in statusAuditRows" :key="row.id" class="status-audit-row">
              <span class="status-audit-transition">
                {{ appointmentStatusLabel(row.previousStatus) }} → {{ appointmentStatusLabel(row.newStatus) }}
              </span>
              <strong>{{ formatAuditReason(row.auditReason, row) }}</strong>
              <small>{{ row.requestedBy }} · {{ formatStatusAuditTime(row.createdAtUtc) }}</small>
            </article>
          </div>
        </section>
      </div>

      <footer class="drawer-footer" aria-label="Thao tác xử lý lịch hẹn">
        <template v-if="primaryNextAction || canCancelOrNoShow">
          <AppButton
            v-if="primaryNextAction"
            class="drawer-primary-action"
            :label="primaryNextAction.label"
            variant="primary"
            :disabled="updatingAppointmentId === selectedAppointment.id"
            :loading="
              updatingAppointmentId === selectedAppointment.id &&
              updatingTargetStatus === primaryNextAction.status
            "
            @click="updateStatus(selectedAppointment, primaryNextAction.status)"
          />

          <div v-if="canCancelOrNoShow" class="drawer-secondary-actions">
            <button
              type="button"
              class="drawer-action-btn drawer-action-btn--amber"
              :disabled="updatingAppointmentId === selectedAppointment.id"
              @click="updateStatus(selectedAppointment, 'no_show')"
            >
              <span
                v-if="
                  updatingAppointmentId === selectedAppointment.id &&
                  updatingTargetStatus === 'no_show'
                "
                class="drawer-action-spinner"
                aria-hidden="true"
              ></span>
              <span>
                {{
                  updatingAppointmentId === selectedAppointment.id &&
                  updatingTargetStatus === "no_show"
                    ? "Đang xử lý..."
                    : "Đánh dấu vắng mặt"
                }}
              </span>
            </button>

            <button
              type="button"
              class="drawer-action-btn drawer-action-btn--danger-outline"
              :disabled="updatingAppointmentId === selectedAppointment.id"
              @click="updateStatus(selectedAppointment, 'cancelled')"
            >
              <span
                v-if="
                  updatingAppointmentId === selectedAppointment.id &&
                  updatingTargetStatus === 'cancelled'
                "
                class="drawer-action-spinner"
                aria-hidden="true"
              ></span>
              <span>
                {{
                  updatingAppointmentId === selectedAppointment.id &&
                  updatingTargetStatus === "cancelled"
                    ? "Đang xử lý..."
                    : "Hủy lịch hẹn"
                }}
              </span>
            </button>
          </div>
        </template>

        <p v-else class="drawer-terminal-note">
          {{ terminalStatusSummary }}
        </p>
      </footer>
    </aside>
  </section>
</template>

<style scoped>
.appointments-calendar-page {
  display: grid;
  gap: 16px;
}

/* 2-Tier Anti-Break Toolbar Card */
.calendar-toolbar-card {
  min-width: 0;
  display: grid;
  gap: 12px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 14px;
  padding: 14px 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.toolbar-row-primary {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.toolbar-nav-group {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.mode-tabs {
  display: inline-flex;
  gap: 3px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 3px;
  background: #F1F5F9;
}

.mode-tab {
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 13px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease, color 140ms ease, box-shadow 140ms ease;
}

.mode-tab:hover:not(.mode-tab--active) {
  color: #0F172A;
}

.mode-tab--active {
  background: #0D9488;
  color: #FFFFFF;
  box-shadow: 0 1px 3px rgba(13, 148, 136, 0.28);
}

.date-stepper {
  display: inline-flex;
  align-items: center;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  overflow: hidden;
  background: #FFFFFF;
}

.stepper-btn {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 0;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.stepper-btn:hover {
  background: #F0FDFA;
  color: #0F766E;
}

.stepper-btn--icon {
  width: 34px;
  padding: 0;
}

.stepper-btn--today {
  border-left: 1px solid #E2E8F0;
  border-right: 1px solid #E2E8F0;
  padding: 0 12px;
  white-space: nowrap;
}

.week-label {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.filter-date {
  width: 148px;
  flex: 0 0 148px;
  min-height: 36px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 10px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-variant-numeric: tabular-nums;
}

.toolbar-primary-actions {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex: 0 0 auto;
}

.mobile-filter-toggle-btn {
  display: none;
  min-height: 44px;
  align-items: center;
  justify-content: center;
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
  white-space: nowrap;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.mobile-filter-toggle-btn.is-active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.filter-count-badge {
  min-width: 19px;
  height: 19px;
  padding: 0 5px;
  display: inline-grid;
  place-items: center;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.create-cta-btn {
  flex: 0 0 auto;
  white-space: nowrap;
}

.toolbar-row-filters {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.filter-select {
  flex: 0 1 215px;
  min-width: 150px;
  max-width: 230px;
  min-height: 36px;
  appearance: none;
  -webkit-appearance: none;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 34px 0 12px;
  background-color: #FFFFFF;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%2364748B' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 11px center;
  background-size: 15px 15px;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 500;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  cursor: pointer;
}

.clear-filters-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 140ms ease, color 140ms ease, background-color 140ms ease;
}

.clear-filters-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.result-count-pill {
  margin-left: auto;
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  padding: 0 12px;
  background: #F8FAFC;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.result-count-pill strong {
  color: #0F172A;
  font-weight: 700;
}

.filter-select:focus,
.filter-date:focus,
.form-field input:focus,
.form-field select:focus,
.form-field textarea:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
}

.mode-tab:focus-visible,
.stepper-btn:focus-visible,
.clear-filters-btn:focus-visible,
.calendar-event:focus-visible,
.drawer-close:focus-visible,
.modal-close-btn:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.25));
}

.calendar-status-banner {
  margin: 0;
  border: 1px solid #A7F3D0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #ECFDF5;
  color: #047857;
  font-size: 12.5px;
  font-weight: 600;
  line-height: 18px;
}

.calendar-status-banner--error {
  border-color: #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

/* Calendar Grid */
.calendar-shell {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.calendar-scroll {
  min-width: 0;
  overflow-x: auto;
}

.calendar-grid {
  min-width: 920px;
  display: grid;
  grid-template-columns: 58px repeat(var(--calendar-day-count), minmax(144px, 1fr));
}

.calendar-head,
.hour-label,
.calendar-cell {
  border-right: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
}

.calendar-head {
  min-height: 54px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 2px;
  padding: 8px 10px;
  background: #F8FAFC;
  color: #0F172A;
}

.calendar-head--blank {
  font-size: 11px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.calendar-head__weekday {
  color: #64748B;
  font-size: 11px;
  font-weight: 600;
  line-height: 14px;
}

.calendar-head__date {
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
  line-height: 20px;
  padding: 1px 8px;
  border-radius: 999px;
  font-variant-numeric: tabular-nums;
}

.calendar-head--today {
  background: #F0FDFA;
}

.calendar-head--today .calendar-head__weekday {
  color: #0F766E;
}

.calendar-head--today .calendar-head__date {
  background: #0D9488;
  color: #FFFFFF;
}

.hour-label {
  min-height: 68px;
  padding: 8px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 11px;
  font-weight: 700;
  text-align: center;
  font-variant-numeric: tabular-nums;
}

.calendar-cell {
  min-height: 68px;
  display: grid;
  align-content: start;
  gap: 5px;
  padding: 5px;
  background: #FFFFFF;
}

.calendar-cell--today {
  background: rgba(240, 253, 250, 0.45);
}

/* 3-Line Pastel Event Cards (Time Row + Full-Width Patient Name + Slim Doctor/Service) */
.calendar-event {
  min-width: 0;
  width: 100%;
  display: grid;
  gap: 2px;
  border: 1px solid var(--event-border, #CBD5E1);
  border-left: 3px solid var(--event-accent, #0D9488);
  border-radius: 8px;
  padding: 6px 8px;
  background: var(--event-bg, #F0FDFA);
  color: #0F172A;
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition: transform 120ms ease, box-shadow 120ms ease, border-color 120ms ease;
}

.calendar-event:hover {
  transform: translateY(-1px);
  box-shadow: 0 4px 10px -4px rgba(15, 23, 42, 0.16);
}

.calendar-event--selected {
  box-shadow: 0 0 0 2px #0D9488;
}

.calendar-event__time-row {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-size: 10.5px;
  font-weight: 600;
  line-height: 14px;
  color: #475569;
  font-variant-numeric: tabular-nums;
}

.calendar-event__status-dot {
  width: 6px;
  height: 6px;
  flex: 0 0 6px;
  border-radius: 999px;
  background: var(--event-accent, #0D9488);
}

.calendar-event__time {
  color: #475569;
}

.calendar-event__patient {
  width: 100%;
  min-width: 0;
  font-size: 12px;
  font-weight: 700;
  line-height: 16px;
  color: #0F172A;
  overflow-wrap: break-word;
}

.calendar-event__secondary {
  min-width: 0;
  font-size: 10.5px;
  font-weight: 500;
  line-height: 14px;
  color: #64748B;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.calendar-event--pending {
  --event-bg: #FFFBEB;
  --event-border: #FDE68A;
  --event-accent: #D97706;
  --event-accent-text: #B45309;
}

.calendar-event--confirmed {
  --event-bg: #F0FDFA;
  --event-border: #99F6E4;
  --event-accent: #0D9488;
  --event-accent-text: #0F766E;
}

.calendar-event--checkedIn {
  --event-bg: #F0F9FF;
  --event-border: #BAE6FD;
  --event-accent: #0284C7;
  --event-accent-text: #0369A1;
}

.calendar-event--done {
  --event-bg: #ECFDF5;
  --event-border: #A7F3D0;
  --event-accent: #059669;
  --event-accent-text: #047857;
}

.calendar-event--noShow {
  --event-bg: #FEF2F2;
  --event-border: #FECACA;
  --event-accent: #DC2626;
  --event-accent-text: #B91C1C;
}

.calendar-event--cancelled {
  --event-bg: #F8FAFC;
  --event-border: #CBD5E1;
  --event-accent: #64748B;
  --event-accent-text: #475569;
  opacity: 0.78;
}

.legend-row {
  display: flex;
  flex-wrap: wrap;
  gap: 8px 16px;
  padding: 2px 4px;
}

.legend-item {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.legend-swatch {
  width: 10px;
  height: 10px;
  border-radius: 3px;
}

.legend-swatch--pending { background: #D97706; }
.legend-swatch--confirmed { background: #0D9488; }
.legend-swatch--checkedIn { background: #0284C7; }
.legend-swatch--done { background: #059669; }
.legend-swatch--noShow { background: #DC2626; }
.legend-swatch--cancelled { background: #64748B; }

/* Create Appointment Modal */
.create-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 58;
  display: grid;
  place-items: center;
  padding: 16px;
  background: rgba(15, 23, 42, 0.48);
  backdrop-filter: blur(2px);
  overflow-y: auto;
}

.create-modal-dialog {
  width: min(680px, 100%);
  max-height: calc(100vh - 32px);
  display: flex;
  flex-direction: column;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 24px 48px -12px rgba(15, 23, 42, 0.24);
  overflow: hidden;
}

.create-modal-header {
  flex: 0 0 auto;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding: 18px 22px;
  border-bottom: 1px solid #E2E8F0;
}

.create-modal-heading {
  display: flex;
  align-items: flex-start;
  gap: 12px;
}

.create-modal-icon {
  width: 38px;
  height: 38px;
  flex: 0 0 38px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
}

.create-modal-heading h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 700;
  line-height: 23px;
}

.create-modal-heading p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.modal-close-btn {
  width: 36px;
  height: 36px;
  flex: 0 0 36px;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 9px;
  background: #FFFFFF;
  color: #475569;
  cursor: pointer;
}

.modal-close-btn:hover {
  background: #F8FAFC;
  color: #0F172A;
}

.create-appointment-form {
  display: flex;
  flex-direction: column;
  min-height: 0;
  flex: 1 1 auto;
}

.create-modal-body {
  flex: 1 1 auto;
  overflow-y: auto;
  padding: 20px 22px;
  display: grid;
  gap: 16px;
}

.form-grid-2col {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px 16px;
}

.form-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.form-field--full {
  grid-column: 1 / -1;
}

.form-field span {
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
}

.form-field input,
.form-field select,
.form-field textarea {
  min-width: 0;
  width: 100%;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 9px 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  line-height: 20px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.form-field input,
.form-field select {
  min-height: 40px;
}

.form-field select {
  appearance: none;
  -webkit-appearance: none;
  padding-right: 34px;
  text-overflow: ellipsis;
  background-color: #FFFFFF;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%2364748B' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 11px center;
  background-size: 15px 15px;
  cursor: pointer;
}

.form-field textarea {
  resize: vertical;
  min-height: 76px;
}

.create-modal-footer {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  padding: 14px 22px;
  border-top: 1px solid #E2E8F0;
  background: #F8FAFC;
}

/* 3-Region Slide-Over Detail Drawer */
.drawer-backdrop {
  position: fixed;
  inset: 0;
  z-index: 55;
  background: rgba(15, 23, 42, 0.42);
  backdrop-filter: blur(2px);
}

.detail-drawer {
  position: fixed;
  z-index: 60;
  top: 0;
  right: 0;
  bottom: 0;
  width: min(460px, 100vw);
  display: flex;
  flex-direction: column;
  border-left: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: -12px 0 36px rgba(15, 23, 42, 0.16);
  overflow: hidden;
}

.drawer-header {
  flex: 0 0 auto;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding: 18px 20px 16px;
  border-bottom: 1px solid #E2E8F0;
  background: #FFFFFF;
}

.drawer-header__copy {
  min-width: 0;
  display: grid;
  gap: 8px;
}

.drawer-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 700;
  line-height: 23px;
  overflow-wrap: anywhere;
}

.drawer-header__meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.appointment-code-badge {
  display: inline-flex;
  align-items: center;
  min-height: 24px;
  padding: 0 9px;
  border: 1px solid #E2E8F0;
  border-radius: 7px;
  background: #F8FAFC;
  color: #334155;
  font-family: "JetBrains Mono", ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: 11.5px;
  font-weight: 600;
  letter-spacing: 0.02em;
}

.drawer-close {
  width: 36px;
  height: 36px;
  flex: 0 0 36px;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 9px;
  background: #FFFFFF;
  color: #475569;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.drawer-close:hover {
  background: #F1F5F9;
  color: #0F172A;
}

.drawer-body {
  flex: 1 1 auto;
  min-height: 0;
  overflow-y: auto;
  padding: 18px 20px 22px;
  display: grid;
  align-content: start;
  gap: 16px;
}

.detail-loading-status {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
}

.detail-section {
  display: grid;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F8FAFC;
}

.detail-row {
  display: grid;
  grid-template-columns: minmax(112px, 0.9fr) minmax(0, 1.4fr);
  gap: 10px;
  font-size: 12.5px;
  line-height: 18px;
}

.detail-row span {
  color: #64748B;
  font-weight: 500;
}

.detail-row strong {
  min-width: 0;
  color: #0F172A;
  font-weight: 600;
  text-align: right;
  overflow-wrap: anywhere;
  font-variant-numeric: tabular-nums;
}

.internal-note {
  display: grid;
  gap: 6px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 13px 15px;
  background: #F8FAFC;
}

.internal-note--highlighted {
  border-color: #FDE68A;
  background: #FFFBEB;
}

.internal-note__head {
  display: flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-size: 12.5px;
}

.internal-note--highlighted .internal-note__head {
  color: #B45309;
}

.internal-note strong {
  color: inherit;
  font-size: 12.5px;
  font-weight: 700;
}

.internal-note p {
  margin: 0;
  color: #334155;
  font-size: 13px;
  line-height: 19px;
}

.drawer-block {
  display: grid;
  gap: 12px;
}

.drawer-block h3,
.status-audit-header h3 {
  margin: 0;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  line-height: 19px;
}

/* Compact Vertical Stepper */
.stepper-timeline {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 0;
}

.stepper-item {
  position: relative;
  display: grid;
  grid-template-columns: 16px minmax(0, 1fr) auto;
  align-items: center;
  gap: 10px;
  padding: 8px 0;
  font-size: 12.5px;
}

.stepper-item:not(:last-child)::before {
  content: "";
  position: absolute;
  left: 5px;
  top: 22px;
  bottom: -10px;
  width: 2px;
  background: #E2E8F0;
}

.stepper-item--active:not(:last-child)::before {
  background: #99F6E4;
}

.stepper-dot {
  position: relative;
  z-index: 1;
  width: 12px;
  height: 12px;
  border-radius: 999px;
  border: 2px solid #FFFFFF;
  background: #CBD5E1;
  box-shadow: 0 0 0 1px #CBD5E1;
}

.stepper-dot--success {
  background: #059669;
  box-shadow: 0 0 0 2px #A7F3D0;
}

.stepper-dot--pending {
  background: #D97706;
  box-shadow: 0 0 0 2px #FDE68A;
}

.stepper-dot--checkedIn {
  background: #0284C7;
  box-shadow: 0 0 0 2px #BAE6FD;
}

.stepper-dot--done {
  background: #0D9488;
  box-shadow: 0 0 0 2px #99F6E4;
}

.stepper-dot--noShow {
  background: #DC2626;
  box-shadow: 0 0 0 2px #FECACA;
}

.stepper-dot--cancelled {
  background: #64748B;
  box-shadow: 0 0 0 2px #CBD5E1;
}

.stepper-label {
  color: #64748B;
  font-weight: 500;
}

.stepper-item--active .stepper-label {
  color: #0F172A;
  font-weight: 700;
}

.stepper-time {
  color: #64748B;
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
}

.status-audit-section {
  display: grid;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px 16px;
  background: #FFFFFF;
}

.status-audit-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.status-audit-message {
  margin: 0;
  color: #64748B;
  font-size: 12px;
  line-height: 18px;
}

.status-audit-list {
  display: grid;
  gap: 10px;
}

.status-audit-row {
  min-width: 0;
  display: grid;
  gap: 3px;
  border-left: 3px solid #0D9488;
  padding-left: 10px;
}

.status-audit-transition {
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.status-audit-row strong {
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 500;
  line-height: 18px;
  overflow-wrap: anywhere;
}

.status-audit-row small {
  color: #64748B;
  font-size: 11px;
  font-variant-numeric: tabular-nums;
}

/* Sticky Action Footer */
.drawer-footer {
  flex: 0 0 auto;
  display: grid;
  gap: 10px;
  padding: 14px 20px 18px;
  border-top: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 -6px 18px -10px rgba(15, 23, 42, 0.14);
}

.drawer-primary-action {
  width: 100%;
}

.drawer-secondary-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
}

.drawer-action-btn {
  width: 100%;
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 12px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  line-height: 18px;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.drawer-action-btn:disabled {
  opacity: 0.56;
  cursor: not-allowed;
}

.drawer-action-btn:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.25));
}

.drawer-action-btn--amber {
  background: #FFFBEB;
  border: 1px solid #FCD34D;
  color: #B45309;
}

.drawer-action-btn--amber:hover:not(:disabled) {
  background: #FEF3C7;
  border-color: #F59E0B;
  color: #92400E;
}

.drawer-action-btn--danger-outline {
  background: #FFFFFF;
  border: 1px solid #FECACA;
  color: #DC2626;
}

.drawer-action-btn--danger-outline:hover:not(:disabled) {
  background: #FEF2F2;
  border-color: #FCA5A5;
  color: #B91C1C;
}

.drawer-action-spinner {
  width: 13px;
  height: 13px;
  flex: 0 0 13px;
  border: 2px solid currentColor;
  border-right-color: transparent;
  border-radius: 999px;
  animation: drawer-btn-spin 700ms linear infinite;
}

@keyframes drawer-btn-spin {
  to {
    transform: rotate(360deg);
  }
}

.drawer-terminal-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  text-align: center;
}

@media (max-width: 900px) {
  .result-count-pill {
    margin-left: 0;
  }
}

@media (max-width: 640px) {
  .calendar-toolbar-card {
    gap: 8px;
    padding: 10px 12px;
  }

  .toolbar-row-primary {
    display: grid;
    gap: 8px;
  }

  .toolbar-nav-group {
    display: grid;
    grid-template-columns: minmax(0, 1fr) 132px;
    gap: 8px;
    align-items: center;
  }

  .mode-tabs {
    grid-column: 1 / -1;
    width: 100%;
    display: grid;
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }

  .mode-tab {
    min-height: 34px;
  }

  .date-stepper {
    grid-column: 1;
    grid-row: 2;
    width: 100%;
    display: grid;
    grid-template-columns: 36px minmax(0, 1fr) 36px;
  }

  .stepper-btn {
    min-height: 38px;
  }

  .stepper-btn--icon {
    width: 100%;
  }

  .filter-date {
    grid-column: 2;
    grid-row: 2;
    width: 100%;
    min-width: 0;
    flex: 1 1 auto;
    min-height: 38px;
    padding: 0 8px;
    font-size: 12px;
  }

  .week-label {
    grid-column: 1 / -1;
    grid-row: 3;
    font-size: 12px;
    line-height: 16px;
    color: #475569;
  }

  .toolbar-primary-actions {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
    width: 100%;
  }

  .mobile-filter-toggle-btn {
    display: inline-flex;
    width: 100%;
    min-height: 44px;
  }

  .create-cta-btn {
    width: 100%;
    min-height: 44px;
  }

  .toolbar-row-filters {
    display: none;
    flex-direction: column;
    align-items: stretch;
    gap: 8px;
  }

  .toolbar-row-filters--mobile-open {
    display: flex;
  }

  .filter-select {
    flex: 1 1 auto;
    min-width: 0;
    max-width: none;
    width: 100%;
    min-height: 44px;
  }

  .clear-filters-btn {
    min-height: 44px;
    justify-content: center;
  }

  .result-count-pill {
    justify-content: center;
  }

  .form-grid-2col {
    grid-template-columns: minmax(0, 1fr);
  }

  .create-modal-footer {
    flex-direction: column-reverse;
    align-items: stretch;
  }

  .create-modal-footer :deep(.app-button) {
    width: 100%;
  }

  .detail-drawer {
    width: 100vw;
  }

  .detail-row {
    grid-template-columns: minmax(0, 1fr);
    gap: 2px;
  }

  .detail-row strong {
    text-align: left;
  }

  .drawer-secondary-actions {
    grid-template-columns: minmax(0, 1fr);
  }

  .drawer-action-btn {
    min-height: 44px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .calendar-event {
    transition: none;
  }
}
</style>
