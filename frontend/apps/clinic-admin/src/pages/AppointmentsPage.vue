<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import type {
  Appointment,
  AppointmentStatus,
  AppointmentStatusAuditEntry,
  CreateAppointmentRequest
} from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  appointmentLegendItems,
  appointmentStatusLabel,
  buildAppointmentDateRange,
  buildAppointmentCalendarRows,
  buildAppointmentDetail,
  filterAppointmentsForCalendar,
  type AppointmentCalendarFilter,
  type AppointmentCalendarMode
} from "../components/appointmentCalendarModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

type SelectOption = {
  value: string;
  label: string;
};

const loading = ref(false);
const errorMessage = ref("");
const drawerMessage = ref("");
const calendarModeStatus = ref("");
const createAppointmentStatus = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const updatingAppointmentId = ref("");
const creatingAppointment = ref(false);
const showCreateAppointmentForm = ref(false);
const detailLoading = ref(false);
const detailSource = ref<ClinicOperationsSource>("mock");
const statusAuditLoading = ref(false);
const statusAuditMessage = ref("");
const statusAuditSource = ref<ClinicOperationsSource>("mock");
const statusAuditRows = ref<AppointmentStatusAuditEntry[]>([]);
const calendarMode = ref<AppointmentCalendarMode>("week");
const filterDate = ref("2026-05-18");
const appointments = ref<Appointment[]>([]);
const selectedAppointmentId = ref<string | null>(null);
type AppointmentCalendarActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const appointmentCalendarActionDraft = ref<AppointmentCalendarActionDraft | null>(null);
const filters = ref<AppointmentCalendarFilter>({
  staffId: "all",
  serviceId: "all",
  status: "all"
});
const createAppointmentForm = ref<CreateAppointmentRequest>(buildEmptyCreateAppointmentForm());

const statusOptions: { value: AppointmentStatus | "all"; label: string }[] = [
  { value: "all", label: "Status: All" },
  { value: "waiting", label: "Pending" },
  { value: "confirmed", label: "Confirmed" },
  { value: "in_progress", label: "Checked-in" },
  { value: "completed", label: "Done" },
  { value: "no_show", label: "No-show" },
  { value: "cancelled", label: "Cancelled" }
];

const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));
const appointmentRange = computed(() => buildAppointmentDateRange(calendarMode.value, filterDate.value));
const selectedAppointment = computed(() =>
  appointments.value.find((appointment) => appointment.id === selectedAppointmentId.value) ?? null
);
const detail = computed(() => (selectedAppointment.value ? buildAppointmentDetail(selectedAppointment.value) : null));
const filteredAppointments = computed(() => filterAppointmentsForCalendar(appointments.value, filters.value));
const calendarRows = computed(() => buildAppointmentCalendarRows(filteredAppointments.value, appointmentRange.value.days));
const staffOptions = computed<SelectOption[]>(() => buildUniqueOptions("BS: Tat ca", appointments.value, "staffId", "staffName"));
const serviceOptions = computed<SelectOption[]>(() => buildUniqueOptions("DV: Tat ca", appointments.value, "serviceId", "serviceName"));

function buildUniqueOptions(
  allLabel: string,
  items: Appointment[],
  valueKey: "staffId" | "serviceId",
  labelKey: "staffName" | "serviceName"
): SelectOption[] {
  const unique = new Map<string, string>();
  for (const item of items) {
    unique.set(item[valueKey], item[labelKey]);
  }

  return [
    { value: "all", label: allLabel },
    ...Array.from(unique, ([value, label]) => ({ value, label }))
  ];
}

function openDetail(appointment: Appointment) {
  selectedAppointmentId.value = appointment.id;
  drawerMessage.value = "";
  statusAuditMessage.value = "";
  statusAuditRows.value = [];
  detailSource.value = dataSource.value;
  appointmentCalendarActionDraft.value = {
    label: dataSource.value === "api" ? "API appointment detail" : "Local appointment detail",
    title: appointment.patientName,
    detail: `${appointment.date} ${appointment.startTime}-${appointment.endTime}: da mo drawer tu calendar snapshot.`,
    backendScope: dataSource.value === "api"
      ? "Appointment status audit timeline se doc tu Booking API neu co audit data runtime."
      : "Appointment detail read-model, audit timeline va cross-module workflow tracking can runtime API/seed de dong bo."
  };
  calendarModeStatus.value =
    `${appointment.patientName}: dang xem detail snapshot; status audit timeline se tai qua Booking API khi kha dung.`;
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
  return {
    patientName: "",
    patientPhone: "",
    serviceId: "",
    serviceName: "",
    staffId: "",
    staffName: "",
    date: filterDate.value,
    startTime: "08:30",
    endTime: "09:00",
    source: "phone",
    notes: ""
  };
}

function openCreateAppointmentForm() {
  createAppointmentForm.value = buildEmptyCreateAppointmentForm();
  showCreateAppointmentForm.value = true;
  createAppointmentStatus.value = "";
}

function cancelCreateAppointment() {
  showCreateAppointmentForm.value = false;
  createAppointmentForm.value = buildEmptyCreateAppointmentForm();
  createAppointmentStatus.value = "";
}

async function selectCalendarMode(mode: AppointmentCalendarMode) {
  calendarMode.value = mode;
  calendarModeStatus.value = `${mode[0].toUpperCase() + mode.slice(1)} range active: ${appointmentRange.value.from} -> ${appointmentRange.value.to}.`;
  appointmentCalendarActionDraft.value = {
    label: "Local calendar range",
    title: `${mode[0].toUpperCase() + mode.slice(1)} view draft`,
    detail: `${appointmentRange.value.from} -> ${appointmentRange.value.to}: range reload intent da ghi nhan trong UI.`,
    backendScope: "Appointment calendar range query, conflict window va audit-friendly filter API van la backend scope sau."
  };
  await loadAppointments();
}

async function selectFilterDate() {
  createAppointmentForm.value.date = filterDate.value;
  calendarModeStatus.value = `Reload range: ${appointmentRange.value.from} -> ${appointmentRange.value.to}.`;
  appointmentCalendarActionDraft.value = {
    label: "Local calendar date",
    title: `${filterDate.value} range draft`,
    detail: `${appointmentRange.value.from} -> ${appointmentRange.value.to}: ngay trung tam da doi trong UI.`,
    backendScope: "Appointment date-range API, timezone handling va provider availability reconciliation van la backend scope sau."
  };
  await loadAppointments();
}

async function recordAppointmentFilterAction(filterLabel: string) {
  appointmentCalendarActionDraft.value = {
    label: "Local appointment filter",
    title: `${filterLabel} filter draft`,
    detail: `Staff ${filters.value.staffId}, service ${filters.value.serviceId}, status ${filters.value.status}; ${filteredAppointments.value.length} appointments visible locally.`,
    backendScope: dataSource.value === "api"
      ? "Appointment staff/service/status filter dang duoc gui len Booking API; cursor pagination va conflict window van la slice sau."
      : "Appointment server-side filter, cursor pagination va calendar read-model persistence van la backend/API scope sau."
  };
  calendarModeStatus.value =
    "Da cap nhat filter cho appointment calendar; Booking API se nhan staff/service/status khi API mode kha dung.";
  await loadAppointments();
}

async function createAppointment() {
  creatingAppointment.value = true;
  createAppointmentStatus.value = "";
  errorMessage.value = "";

  try {
    const saved = await clinicOperationsClient.createAppointment({
      ...createAppointmentForm.value,
      patientName: createAppointmentForm.value.patientName.trim(),
      patientPhone: createAppointmentForm.value.patientPhone.trim(),
      serviceId: createAppointmentForm.value.serviceId.trim(),
      serviceName: createAppointmentForm.value.serviceName?.trim() ?? "",
      staffId: createAppointmentForm.value.staffId.trim(),
      staffName: createAppointmentForm.value.staffName?.trim() ?? "",
      notes: createAppointmentForm.value.notes.trim()
    });
    appointments.value = [saved, ...appointments.value.filter((item) => item.id !== saved.id)];
    selectedAppointmentId.value = saved.id;
    showCreateAppointmentForm.value = false;
    createAppointmentForm.value = buildEmptyCreateAppointmentForm();
    createAppointmentStatus.value = "Da tao lich hen moi qua Appointment API.";
  } catch (error) {
    createAppointmentStatus.value = error instanceof Error ? error.message : "Khong tao duoc lich hen moi.";
  } finally {
    creatingAppointment.value = false;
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
    if (selectedAppointmentId.value && !result.items.some((appointment) => appointment.id === selectedAppointmentId.value)) {
      closeDetail();
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc lich hen.";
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

    appointments.value = appointments.value.map((item) => (item.id === appointmentId ? result.items : item));
    detailSource.value = result.source;
    appointmentCalendarActionDraft.value = {
      label: result.source === "api" ? "API appointment detail" : "Mock appointment detail",
      title: result.items.patientName,
      detail: `${result.items.date} ${result.items.startTime}-${result.items.endTime}: detail drawer da refresh tu ${result.source === "api" ? "Booking API" : "mock fallback"}.`,
      backendScope: result.source === "api"
        ? "Appointment detail read path dang dung Booking API; richer patient/insurance fields van can backend contract rieng."
        : "Appointment detail read path can runtime API va seeded appointment de thoat mock fallback."
    };
  } catch (error) {
    if (selectedAppointmentId.value === appointmentId) {
      drawerMessage.value = error instanceof Error ? error.message : "Khong tai duoc chi tiet lich hen.";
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
    statusAuditMessage.value = result.source === "api"
      ? result.items.length > 0
        ? "Da tai status audit tu Booking API."
        : "Booking API chua co status audit row cho lich hen nay."
      : "Dang dung mock fallback; status audit runtime chua kha dung.";
  } catch (error) {
    if (selectedAppointmentId.value === appointmentId) {
      statusAuditRows.value = [];
      statusAuditMessage.value = error instanceof Error ? error.message : "Khong tai duoc status audit.";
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
  drawerMessage.value = "";
  errorMessage.value = "";

  try {
    const saved = await clinicOperationsClient.updateAppointmentStatus(
      appointment.id,
      newStatus,
      `Clinic Admin changed appointment status from ${previousStatus} to ${newStatus}`
    );
    appointments.value = appointments.value.map((item) => (item.id === saved.id ? saved : item));
    selectedAppointmentId.value = saved.id;
    drawerMessage.value = "Da cap nhat trang thai lich hen.";
    await loadAppointmentStatusAudit(saved.id);
  } catch (error) {
    appointment.status = previousStatus;
    appointment.updatedAt = previousUpdatedAt;
    drawerMessage.value = error instanceof Error ? error.message : "Khong cap nhat duoc trang thai lich hen.";
  } finally {
    updatingAppointmentId.value = "";
  }
}

function formatStatusAuditTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value || "-";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit"
  }).format(date);
}

let unsubscribeAppointmentRealtime: (() => void) | null = null;

onMounted(() => {
  void loadAppointments();
  unsubscribeAppointmentRealtime = clinicRealtimeService.subscribe("appointment.updated", () => {
    if (dataSource.value === "api") {
      calendarModeStatus.value = "Lịch hẹn vừa có cập nhật mới theo thời gian thực; đã đồng bộ từ Booking API.";
      void loadAppointments();
      if (selectedAppointmentId.value) {
        void loadAppointmentDetail(selectedAppointmentId.value);
      }
      return;
    }

    calendarModeStatus.value = "Nhận sự kiện cập nhật lịch hẹn qua kênh realtime (đang ở chế độ offline/mock).";
  });
});

onUnmounted(() => {
  unsubscribeAppointmentRealtime?.();
  unsubscribeAppointmentRealtime = null;
});
</script>

<template>
  <section class="appointments-calendar-page">
    <StatePanel
      v-if="loading"
      title="Dang tai lich hen"
      description="Calendar se hien thi lich hen theo Figma V3 khi du lieu san sang."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Khong tai duoc lich hen"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <div class="calendar-toolbar">
        <div class="mode-tabs" role="tablist" aria-label="Calendar view mode">
          <button
            v-for="mode in ['day', 'week', 'month']"
            :key="mode"
            class="mode-tab"
            :class="{ 'mode-tab--active': calendarMode === mode }"
            type="button"
            role="tab"
            :aria-selected="calendarMode === mode"
            @click="selectCalendarMode(mode as AppointmentCalendarMode)"
          >
            {{ mode[0].toUpperCase() + mode.slice(1) }}
          </button>
        </div>

        <strong class="week-label">{{ appointmentRange.label }}</strong>
        <input
          v-model="filterDate"
          class="filter-date"
          type="date"
          aria-label="Ngay trung tam cua calendar"
          @change="selectFilterDate"
        />
        <span class="toolbar-spacer"></span>

        <StatusPill :label="dataSourceLabel" tone="info" />
        <AppButton label="+ Lich hen" @click="openCreateAppointmentForm" />

        <select
          v-model="filters.staffId"
          class="filter-select"
          aria-label="Loc theo bac si"
          @change="recordAppointmentFilterAction('Staff')"
        >
          <option v-for="option in staffOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.serviceId"
          class="filter-select"
          aria-label="Loc theo dich vu"
          @change="recordAppointmentFilterAction('Service')"
        >
          <option v-for="option in serviceOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>

        <select
          v-model="filters.status"
          class="filter-select"
          aria-label="Loc theo trang thai"
          @change="recordAppointmentFilterAction('Status')"
        >
          <option v-for="option in statusOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>
      </div>

      <p v-if="calendarModeStatus" class="calendar-mode-status" role="status" aria-live="polite">
        {{ calendarModeStatus }}
      </p>
      <p v-if="createAppointmentStatus" class="calendar-mode-status" role="status" aria-live="polite">
        {{ createAppointmentStatus }}
      </p>

      <section
        v-if="appointmentCalendarActionDraft"
        class="appointment-calendar-draft-card"
        aria-labelledby="appointment-calendar-draft-title"
      >
        <p>{{ appointmentCalendarActionDraft.label }}</p>
        <h2 id="appointment-calendar-draft-title">{{ appointmentCalendarActionDraft.title }}</h2>
        <span>{{ appointmentCalendarActionDraft.detail }}</span>
        <small>{{ appointmentCalendarActionDraft.backendScope }}</small>
      </section>

      <form
        v-if="showCreateAppointmentForm"
        class="create-appointment-panel"
        aria-label="Tao lich hen moi"
        @submit.prevent="createAppointment"
      >
        <label>
          <span>Benh nhan</span>
          <input v-model="createAppointmentForm.patientName" type="text" autocomplete="name" required />
        </label>
        <label>
          <span>So dien thoai</span>
          <input v-model="createAppointmentForm.patientPhone" type="tel" autocomplete="tel" required />
        </label>
        <label>
          <span>Service ID</span>
          <input v-model="createAppointmentForm.serviceId" type="text" required />
        </label>
        <label>
          <span>Service name</span>
          <input v-model="createAppointmentForm.serviceName" type="text" required />
        </label>
        <label>
          <span>Staff ID</span>
          <input v-model="createAppointmentForm.staffId" type="text" required />
        </label>
        <label>
          <span>Staff name</span>
          <input v-model="createAppointmentForm.staffName" type="text" required />
        </label>
        <label>
          <span>Ngay hen</span>
          <input v-model="createAppointmentForm.date" type="date" required />
        </label>
        <label>
          <span>Bat dau</span>
          <input v-model="createAppointmentForm.startTime" type="time" required />
        </label>
        <label>
          <span>Ket thuc</span>
          <input v-model="createAppointmentForm.endTime" type="time" required />
        </label>
        <label>
          <span>Nguon</span>
          <select v-model="createAppointmentForm.source" required>
            <option value="online">Online</option>
            <option value="phone">Phone</option>
            <option value="walk_in">Walk-in</option>
            <option value="referral">Referral</option>
          </select>
        </label>
        <label class="create-appointment-notes">
          <span>Ghi chu</span>
          <input v-model="createAppointmentForm.notes" type="text" />
        </label>
        <div class="create-appointment-actions">
          <AppButton label="Huy" variant="secondary" :disabled="creatingAppointment" @click="cancelCreateAppointment" />
          <AppButton label="Tao lich hen" type="submit" :loading="creatingAppointment" />
        </div>
      </form>

      <EmptyState
        v-if="appointments.length === 0"
        label="Chua co lich hen"
        helper="Calendar dang ket noi appointment API hien co; khong dung mock de pass real smoke khi fallback bi tat."
      />

      <section v-else class="calendar-shell" aria-label="Appointments calendar">
        <div class="calendar-scroll">
          <div class="calendar-grid" :style="{ '--calendar-day-count': appointmentRange.days.length }">
            <div class="calendar-head calendar-head--blank"></div>
            <div v-for="day in appointmentRange.days" :key="day.date" class="calendar-head">
              {{ day.label }}
            </div>

            <template v-for="row in calendarRows" :key="row.hour">
              <time class="hour-label">{{ row.hour }}</time>
              <div v-for="cell in row.cells" :key="`${cell.date}-${cell.hour}`" class="calendar-cell">
                <button
                  v-for="event in cell.events"
                  :key="event.appointment.id"
                  class="calendar-event"
                  :class="`calendar-event--${event.tone}`"
                  type="button"
                  @click="openDetail(event.appointment)"
                >
                  {{ event.title }}
                </button>
              </div>
            </template>
          </div>
        </div>
      </section>

      <div class="legend-row" aria-label="Appointment status legend">
        <span v-for="item in appointmentLegendItems" :key="item.tone" class="legend-item">
          <span class="legend-swatch" :class="`legend-swatch--${item.tone}`" aria-hidden="true"></span>
          {{ item.label }}
        </span>
      </div>

      <aside v-if="detail && selectedAppointment" class="detail-drawer" aria-labelledby="appointment-detail-title">
        <div class="drawer-header">
          <h2 id="appointment-detail-title">{{ detail.title }}</h2>
          <button type="button" class="drawer-close" aria-label="Dong chi tiet lich hen" @click="closeDetail">x</button>
        </div>

        <span class="detail-status" :class="`detail-status--${detail.tone}`">{{ detail.statusLabel }}</span>
        <p v-if="detailLoading" class="detail-loading-status">Dang refresh chi tiet lich hen...</p>
        <p v-else class="detail-loading-status">
          {{ detailSource === "api" ? "Detail API-backed" : "Detail mock fallback" }}
        </p>

        <section class="detail-section" aria-label="Thong tin lich hen">
          <div v-for="section in detail.sections" :key="section.label" class="detail-row">
            <span>{{ section.label }}</span>
            <strong>{{ section.value }}</strong>
          </div>
        </section>

        <h3>Status timeline</h3>
        <div class="timeline-list">
          <div v-for="step in detail.timeline" :key="step.label" class="timeline-step">
            <span class="timeline-dot" :class="`timeline-dot--${step.tone}`" aria-hidden="true"></span>
            <span :class="{ 'timeline-active': step.active }">{{ step.label }}</span>
            <time>{{ step.value }}</time>
          </div>
        </div>

        <section class="status-audit-section" aria-label="Status audit">
          <div class="status-audit-header">
            <h3>Audit timeline</h3>
            <StatusPill
              :label="statusAuditSource === 'api' ? 'API-backed' : 'Mock fallback'"
              :tone="statusAuditSource === 'api' ? 'success' : 'warning'"
            />
          </div>
          <p v-if="statusAuditLoading" class="status-audit-message">Dang tai status audit...</p>
          <p v-else-if="statusAuditMessage" class="status-audit-message">{{ statusAuditMessage }}</p>
          <div v-if="statusAuditRows.length" class="status-audit-list">
            <article v-for="row in statusAuditRows" :key="row.id" class="status-audit-row">
              <span>{{ appointmentStatusLabel(row.previousStatus) }} -> {{ appointmentStatusLabel(row.newStatus) }}</span>
              <strong>{{ row.auditReason || "Khong co ly do audit" }}</strong>
              <small>{{ row.requestedBy }} · {{ formatStatusAuditTime(row.createdAtUtc) }}</small>
            </article>
          </div>
        </section>

        <section class="internal-note" aria-label="Internal note">
          <strong>Internal note</strong>
          <p>{{ detail.note }}</p>
        </section>

        <StatePanel
          v-if="drawerMessage"
          :title="drawerMessage"
          :tone="drawerMessage.startsWith('Da ') ? 'success' : 'danger'"
        />

        <h3>Actions (state machine)</h3>
        <div class="drawer-actions">
          <AppButton
            v-for="action in detail.actions"
            :key="action.label"
            :label="action.label"
            :variant="action.variant"
            :disabled="!action.enabled || !action.status"
            :loading="updatingAppointmentId === selectedAppointment.id && action.status === selectedAppointment.status"
            @click="action.status && updateStatus(selectedAppointment, action.status)"
          />
        </div>
      </aside>
    </template>
  </section>
</template>

<style scoped>
.appointments-calendar-page {
  display: grid;
  gap: 16px;
}

.calendar-toolbar {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
}

.mode-tabs {
  display: flex;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.mode-tab {
  min-height: 30px;
  border: 0;
  border-radius: 6px;
  padding: 0 14px;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
}

.mode-tab--active {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.week-label {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.toolbar-spacer {
  flex: 1 1 auto;
}

.filter-select,
.filter-date {
  min-height: 34px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.filter-select:focus,
.filter-date:focus,
.mode-tab:focus-visible,
.calendar-event:focus-visible,
.drawer-close:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 2px;
}

.calendar-mode-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.appointment-calendar-draft-card {
  display: grid;
  gap: 6px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.appointment-calendar-draft-card p,
.appointment-calendar-draft-card h2,
.appointment-calendar-draft-card span,
.appointment-calendar-draft-card small {
  margin: 0;
}

.appointment-calendar-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.appointment-calendar-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.appointment-calendar-draft-card span,
.appointment-calendar-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.create-appointment-panel {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 16px;
  background: var(--color-surface-elevated);
}

.create-appointment-panel label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.create-appointment-panel span {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.create-appointment-panel input,
.create-appointment-panel select {
  min-width: 0;
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.create-appointment-panel input:focus,
.create-appointment-panel select:focus {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 2px;
}

.create-appointment-notes,
.create-appointment-actions {
  grid-column: span 2;
}

.create-appointment-actions {
  display: flex;
  align-items: end;
  justify-content: flex-end;
  gap: 8px;
}

.calendar-shell {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
  overflow: hidden;
}

.calendar-scroll {
  min-width: 0;
  overflow-x: auto;
}

.calendar-grid {
  min-width: 920px;
  display: grid;
  grid-template-columns: 50px repeat(var(--calendar-day-count), minmax(124px, 1fr));
}

.calendar-head,
.hour-label,
.calendar-cell {
  border-right: 1px solid var(--color-border-subtle);
  border-bottom: 1px solid var(--color-border-subtle);
}

.calendar-head {
  min-height: 44px;
  display: flex;
  align-items: center;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 800;
}

.calendar-head--blank,
.hour-label {
  background: var(--color-surface-muted);
}

.hour-label {
  min-height: 60px;
  padding: 6px 8px;
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 800;
}

.calendar-cell {
  min-height: 60px;
  display: grid;
  align-content: start;
  gap: 3px;
  padding: 2px;
}

.calendar-event {
  min-width: 0;
  min-height: 22px;
  border: 0;
  border-radius: 4px;
  padding: 0 6px;
  color: var(--color-on-brand);
  font: inherit;
  font-size: 9px;
  font-weight: 800;
  text-align: left;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.calendar-event--pending,
.legend-swatch--pending,
.detail-status--pending,
.timeline-dot--pending {
  background: var(--color-status-warning);
}

.calendar-event--confirmed,
.legend-swatch--confirmed,
.detail-status--confirmed {
  background: var(--color-brand-primary);
}

.calendar-event--checkedIn,
.legend-swatch--checkedIn,
.detail-status--checkedIn {
  background: var(--color-brand-accent);
}

.calendar-event--done,
.legend-swatch--done,
.detail-status--done {
  background: var(--color-status-draft);
}

.calendar-event--noShow,
.legend-swatch--noShow,
.detail-status--noShow {
  background: var(--color-status-danger);
}

.calendar-event--cancelled,
.legend-swatch--cancelled,
.detail-status--cancelled {
  background: var(--color-text-muted);
}

.legend-row {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
}

.legend-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: var(--color-text-secondary);
  font-size: 11px;
}

.legend-swatch {
  width: 12px;
  height: 12px;
  border-radius: 4px;
}

.detail-drawer {
  position: fixed;
  z-index: 20;
  top: 0;
  right: 0;
  bottom: 0;
  width: min(480px, 100vw);
  display: grid;
  align-content: start;
  gap: 16px;
  border-left: 1px solid var(--color-border-subtle);
  padding: 24px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-3);
  overflow-y: auto;
}

.drawer-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.drawer-header h2,
.detail-drawer h3,
.internal-note p {
  margin: 0;
}

.drawer-header h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 22px;
}

.drawer-close {
  width: 28px;
  height: 28px;
  border: 0;
  border-radius: 6px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 14px;
  font-weight: 700;
}

.detail-status {
  width: fit-content;
  border-radius: 999px;
  padding: 6px 12px;
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
}

.detail-loading-status {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 800;
  line-height: 18px;
}

.detail-section,
.internal-note {
  display: grid;
  gap: 10px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 12px;
  padding: 16px;
  background: var(--color-surface-muted);
}

.detail-row {
  display: grid;
  grid-template-columns: minmax(110px, 1fr) minmax(0, 1.4fr);
  gap: 12px;
  font-size: 12px;
}

.detail-row span,
.timeline-step time {
  color: var(--color-text-secondary);
}

.detail-row strong {
  min-width: 0;
  color: var(--color-text-primary);
  text-align: right;
  overflow-wrap: anywhere;
}

.detail-drawer h3,
.internal-note strong {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 18px;
}

.timeline-list {
  display: grid;
  gap: 18px;
}

.timeline-step {
  display: grid;
  grid-template-columns: 12px minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  min-height: 42px;
  font-size: 12px;
}

.timeline-dot {
  width: 12px;
  height: 12px;
  border-radius: 999px;
  background: var(--color-surface-muted);
}

.timeline-dot--success {
  background: var(--color-status-success);
}

.timeline-dot--checkedIn {
  background: var(--color-brand-accent);
}

.timeline-dot--done {
  background: var(--color-status-draft);
}

.timeline-dot--muted {
  background: var(--color-surface-muted);
}

.timeline-active {
  color: var(--color-text-primary);
  font-weight: 800;
}

.timeline-step time {
  font-size: 11px;
}

.status-audit-section {
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 14px;
  background: var(--color-surface-elevated);
}

.status-audit-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.status-audit-header h3,
.status-audit-message,
.status-audit-row span,
.status-audit-row strong,
.status-audit-row small {
  margin: 0;
}

.status-audit-message {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.status-audit-list {
  display: grid;
  gap: 8px;
}

.status-audit-row {
  min-width: 0;
  display: grid;
  gap: 4px;
  border-left: 3px solid var(--color-brand-primary);
  padding-left: 10px;
}

.status-audit-row span,
.status-audit-row small {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 16px;
}

.status-audit-row strong {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 18px;
  overflow-wrap: anywhere;
}

.internal-note p {
  color: var(--color-text-primary);
  font-size: 11px;
  line-height: 16px;
}

.drawer-actions {
  display: grid;
  gap: 8px;
}

@media (max-width: 900px) {
  .calendar-toolbar {
    align-items: stretch;
    flex-wrap: wrap;
  }

  .toolbar-spacer {
    display: none;
  }

  .filter-select,
  .week-label {
    flex: 1 1 180px;
  }

  .create-appointment-panel {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .calendar-shell,
  .detail-section,
  .internal-note {
    border-radius: 10px;
  }

  .detail-drawer {
    width: 100vw;
    padding: 20px;
  }

  .create-appointment-panel {
    grid-template-columns: minmax(0, 1fr);
  }

  .create-appointment-notes,
  .create-appointment-actions {
    grid-column: auto;
  }

  .create-appointment-actions {
    justify-content: stretch;
  }

  .detail-row {
    grid-template-columns: minmax(0, 1fr);
    gap: 4px;
  }

  .detail-row strong {
    text-align: left;
  }
}
</style>
