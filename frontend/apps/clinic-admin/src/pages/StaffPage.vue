<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { useRouter } from "vue-router";
import type { StaffMember } from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildDoctorScheduleGrid,
  createDoctorCards,
  createOneOffScheduleDraft,
  oneOffScheduleRows,
  selectOneOffScheduleRow,
  selectInitialDoctorId,
  type DoctorCard,
  type DoctorScheduleBlockTone,
  type OneOffScheduleRow,
  type OneOffScheduleStatus
} from "../components/doctorDirectoryModel";
import { doctorCreateRoutePath } from "../router";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type StaffScheduleActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const staff = ref<StaffMember[]>([]);
const selectedDoctorId = ref<string | null>(null);
const scheduleMode = ref<"weekly" | "one-off">("weekly");
const oneOffDraft = ref(createOneOffScheduleDraft(oneOffScheduleRows));
const staffActionStatus = ref("");
const staffScheduleActionDraft = ref<StaffScheduleActionDraft | null>(null);
const savingSchedule = ref(false);
const router = useRouter();

const doctorCards = computed(() => createDoctorCards(staff.value));
const selectedDoctor = computed(() => staff.value.find((member) => member.id === selectedDoctorId.value) ?? null);
const selectedDoctorCard = computed(() => doctorCards.value.find((doctor) => doctor.id === selectedDoctorId.value) ?? null);
const selectedScheduleGrid = computed(() => selectedDoctor.value ? buildDoctorScheduleGrid(selectedDoctor.value) : null);
const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");

watch(doctorCards, () => {
  selectedDoctorId.value = selectInitialDoctorId(staff.value, selectedDoctorId.value);
});

function statusTone(card: DoctorCard): PillTone {
  if (card.status === "active") return "success";
  if (card.status === "on_leave") return "warning";
  return "neutral";
}

function oneOffTone(status: OneOffScheduleStatus): PillTone {
  if (status === "blocked") return "danger";
  if (status === "pending") return "warning";
  return "success";
}

function selectDoctor(id: string) {
  selectedDoctorId.value = id;
}

function openCreateDoctorForm() {
  void router.push(doctorCreateRoutePath);
}

function openEditDoctorForm(id: string) {
  void router.push(`/staff/${id}/edit`);
}

async function saveSchedule() {
  const doctor = selectedDoctor.value;
  if (!doctor) {
    staffActionStatus.value = "Chon bac si truoc khi luu lich lam viec.";
    return;
  }

  savingSchedule.value = true;
  staffActionStatus.value = "";

  try {
    const saved = await clinicOperationsClient.updateStaffSchedule(doctor.id, {
      schedule: doctor.schedule,
      assignedServices: doctor.assignedServices,
      auditReason: "clinic-admin.staff.schedule.weekly_save",
      requestedBy: "clinic-admin-ui"
    });
    staff.value = staff.value.map((member) => member.id === saved.id ? saved : member);
    selectedDoctorId.value = saved.id;
    staffActionStatus.value = `Da luu lich lam viec cho ${saved.fullName}.`;
  } catch (error) {
    staffActionStatus.value = error instanceof Error ? error.message : "Khong luu duoc lich lam viec.";
  } finally {
    savingSchedule.value = false;
  }
}

function selectScheduleMode(mode: "weekly" | "one-off") {
  scheduleMode.value = mode;
  staffActionStatus.value =
    mode === "weekly"
      ? "Weekly schedule grid active: dùng staff read/list contract hiện có."
      : "One-off schedule draft local active; availability exception API vẫn là slice backend sau.";
  staffScheduleActionDraft.value = {
    title: mode === "weekly" ? "Weekly schedule view" : "One-off schedule draft",
    detail:
      mode === "weekly"
        ? "Dang xem weekly schedule grid API-backed hien co; Save se dung Catalog staff schedule API."
        : "Dang mo one-off schedule draft local; Save bi khoa de tranh ghi availability exception khi API chua co.",
    backendScope:
      mode === "weekly"
        ? "Recurring staff schedule update da dung contract hien co; conflict resolution nang cao van la slice sau."
        : "Availability exception API, conflict audit va notification fan-out van la backend/provider slice sau."
  };
}

function selectOneOffSchedule(row: OneOffScheduleRow) {
  oneOffDraft.value = selectOneOffScheduleRow(oneOffDraft.value, row.id);
  staffActionStatus.value =
    `${row.dateLabel} ${row.timeWindow}: chọn ${row.label} trong draft local; chưa lưu availability exception.`;
  staffScheduleActionDraft.value = {
    title: "One-off availability draft",
    detail: `${row.label}: ${row.dateLabel} ${row.timeWindow} da chon trong UI local voi trang thai ${row.statusLabel}.`,
    backendScope:
      "Catalog availability exception API, provider conflict check va audit persistence van la backend slice sau."
  };
}

function blockClass(tone: DoctorScheduleBlockTone) {
  return `schedule-block schedule-block--${tone}`;
}

function oneOffStatusClass(status: OneOffScheduleStatus) {
  return `one-off-row one-off-row--${status}`;
}

async function loadStaff() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listStaff();
    staff.value = result.items;
    dataSource.value = result.source;
    selectedDoctorId.value = selectInitialDoctorId(result.items, selectedDoctorId.value);
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach bac si.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadStaff);
</script>

<template>
  <div class="doctors-page">
    <StatePanel v-if="loading" title="Dang tai danh sach bac si..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section class="doctors-header" aria-labelledby="doctors-title">
        <div>
          <h2 id="doctors-title">Bác sĩ ({{ doctorCards.length }})</h2>
          <p>Doctor directory</p>
        </div>
        <div class="header-actions">
          <StatusPill :label="dataSourceLabel" tone="info" />
          <AppButton label="+ Add doctor" @click="openCreateDoctorForm" />
        </div>
      </section>

      <p v-if="staffActionStatus" class="staff-action-status" role="status" aria-live="polite">
        {{ staffActionStatus }}
      </p>

      <section
        v-if="staffScheduleActionDraft"
        class="staff-schedule-draft-card"
        aria-labelledby="staff-schedule-draft-title"
      >
        <p>Local schedule draft</p>
        <h2 id="staff-schedule-draft-title">{{ staffScheduleActionDraft.title }}</h2>
        <span>{{ staffScheduleActionDraft.detail }}</span>
        <small>{{ staffScheduleActionDraft.backendScope }}</small>
      </section>

      <EmptyState
        v-if="doctorCards.length === 0"
        label="Chua co bac si"
        helper="Danh sach staff hien tai chua co nguoi dung role doctor."
      />

      <section v-else class="doctor-grid" aria-label="Danh sach bac si">
        <article
          v-for="doctor in doctorCards"
          :key="doctor.id"
          class="doctor-card"
          :class="{ 'doctor-card--selected': doctor.id === selectedDoctorId }"
        >
          <button class="doctor-select" type="button" @click="selectDoctor(doctor.id)">
            <span class="doctor-avatar" :class="`doctor-avatar--${doctor.tone}`" aria-hidden="true">
              {{ doctor.initial }}
            </span>
            <span class="doctor-copy">
              <strong>{{ doctor.displayName }}</strong>
              <span>{{ doctor.specialty }}</span>
              <small>{{ doctor.experienceLabel }}</small>
            </span>
          </button>

          <div class="doctor-card-footer">
            <span class="doctor-toggle" :class="{ 'doctor-toggle--off': !doctor.active }" aria-hidden="true">
              <span />
            </span>
            <StatusPill :label="doctor.statusLabel" :tone="statusTone(doctor)" />
            <span class="doctor-meta">{{ doctor.scheduleSummary }} · {{ doctor.serviceCount }} dịch vụ</span>
            <button class="edit-link" type="button" @click="openEditDoctorForm(doctor.id)">Edit →</button>
          </div>
        </article>
      </section>

      <section v-if="selectedScheduleGrid && selectedDoctorCard" class="schedule-panel" aria-label="Lich lam viec bac si">
        <div class="schedule-toolbar">
          <div>
            <h3>{{ selectedScheduleGrid.doctorName }} — {{ selectedScheduleGrid.weekLabel }}</h3>
            <p>Weekly schedule grid</p>
          </div>

          <div class="schedule-actions">
            <div class="mode-tabs" role="tablist" aria-label="Che do lich">
              <button
                type="button"
                :class="{ active: scheduleMode === 'weekly' }"
                @click="selectScheduleMode('weekly')"
              >
                Weekly recurring
              </button>
              <button
                type="button"
                :class="{ active: scheduleMode === 'one-off' }"
                @click="selectScheduleMode('one-off')"
              >
                One-off
              </button>
            </div>
            <AppButton
              label="Save"
              :loading="savingSchedule"
              :disabled="scheduleMode === 'one-off'"
              @click="saveSchedule"
            />
          </div>
        </div>

        <div v-if="scheduleMode === 'weekly'" class="conflict-alert" role="status">
          <strong>!</strong>
          <span>{{ selectedScheduleGrid.conflictMessage }}</span>
        </div>

        <div v-if="scheduleMode === 'weekly'" class="schedule-scroll">
          <div class="schedule-grid">
            <div class="schedule-corner" />
            <div
              v-for="day in selectedScheduleGrid.days"
              :key="day.label"
              class="schedule-day"
              :class="{ 'schedule-day--holiday': day.isHoliday }"
            >
              {{ day.label }}
            </div>

            <template v-for="row in selectedScheduleGrid.rows" :key="row.hour">
              <div class="schedule-hour">{{ row.hour }}</div>
              <div v-for="cell in row.cells" :key="`${row.hour}-${cell.dayLabel}`" class="schedule-cell">
                <span v-if="cell.block" :class="blockClass(cell.block.tone)">
                  {{ cell.block.label }}
                </span>
              </div>
            </template>
          </div>
        </div>

        <div v-else class="one-off-panel" aria-label="One-off schedule draft">
          <article
            v-for="row in oneOffDraft"
            :key="row.id"
            :class="[oneOffStatusClass(row.status), { 'one-off-row--selected': row.selected }]"
          >
            <button type="button" :aria-pressed="row.selected" @click="selectOneOffSchedule(row)">
              <span>
                <strong>{{ row.label }}</strong>
                <small>{{ row.dateLabel }} · {{ row.timeWindow }}</small>
              </span>
              <StatusPill :label="row.statusLabel" :tone="oneOffTone(row.status)" />
            </button>
            <p>{{ row.helper }}</p>
          </article>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.doctors-page {
  display: grid;
  gap: var(--space-4);
}

.doctors-header,
.schedule-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
}

.doctors-header h2,
.schedule-toolbar h3 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 800;
  line-height: 1.25;
}

.schedule-toolbar h3 {
  font-size: 16px;
}

.doctors-header p,
.schedule-toolbar p,
.staff-action-status {
  margin: 4px 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.staff-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
}

.staff-schedule-draft-card {
  min-width: 0;
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.staff-schedule-draft-card p,
.staff-schedule-draft-card h2,
.staff-schedule-draft-card span,
.staff-schedule-draft-card small {
  margin: 0;
}

.staff-schedule-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 800;
  letter-spacing: 0;
  text-transform: uppercase;
}

.staff-schedule-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.staff-schedule-draft-card span,
.staff-schedule-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.header-actions,
.schedule-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: var(--space-2);
}

.doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.doctor-card {
  display: grid;
  min-height: 162px;
  gap: var(--space-6);
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 18px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.doctor-card--selected {
  border-color: var(--color-brand-primary);
  box-shadow: var(--shadow-elevation-2);
}

.doctor-select {
  display: grid;
  grid-template-columns: 72px minmax(0, 1fr);
  align-items: center;
  gap: var(--space-3);
  border: 0;
  padding: 0;
  background: transparent;
  text-align: left;
  cursor: pointer;
}

.doctor-avatar {
  display: grid;
  width: 72px;
  height: 72px;
  place-items: center;
  border-radius: 8px;
  color: var(--color-on-brand);
  font-size: 28px;
  font-weight: 900;
}

.doctor-avatar--danger {
  background: var(--color-status-danger);
}

.doctor-avatar--warning {
  background: var(--color-status-warning);
}

.doctor-avatar--secondary {
  background: var(--color-brand-secondary);
}

.doctor-avatar--specialty {
  background: var(--color-status-specialty);
}

.doctor-avatar--info {
  background: var(--color-status-info);
}

.doctor-avatar--accent {
  background: var(--color-brand-accent);
}

.doctor-copy {
  display: grid;
  min-width: 0;
  gap: 3px;
}

.doctor-copy strong {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 800;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-copy span {
  overflow: hidden;
  color: var(--color-text-secondary);
  font-size: 12px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-copy small {
  overflow: hidden;
  color: var(--color-text-muted);
  font-size: 11px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-card-footer {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  min-width: 0;
}

.doctor-toggle {
  display: flex;
  width: 36px;
  height: 20px;
  align-items: center;
  border-radius: var(--radius-pill);
  padding: 2px;
  background: var(--color-status-success);
}

.doctor-toggle span {
  width: 16px;
  height: 16px;
  border-radius: var(--radius-pill);
  background: var(--color-on-brand);
}

.doctor-toggle--off {
  justify-content: flex-end;
  background: var(--color-text-muted);
}

.doctor-meta {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.edit-link {
  margin-left: auto;
  border: 0;
  padding: 0;
  color: var(--color-text-secondary);
  background: transparent;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
  white-space: nowrap;
}

.schedule-panel {
  display: grid;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: var(--space-4);
  background: var(--color-surface-elevated);
}

.mode-tabs {
  display: flex;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.mode-tabs button {
  border: 0;
  border-radius: 6px;
  padding: 6px 12px;
  color: var(--color-text-secondary);
  background: transparent;
  font-size: 11px;
  font-weight: 700;
  cursor: pointer;
}

.mode-tabs button.active {
  color: var(--color-on-brand);
  background: var(--color-brand-primary);
}

.conflict-alert {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-status-warning);
  border-radius: 8px;
  padding: var(--space-3) var(--space-4);
  color: var(--color-text-primary);
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  font-size: 12px;
  font-weight: 700;
}

.conflict-alert strong {
  color: var(--color-status-warning);
  font-size: 16px;
}

.schedule-scroll {
  overflow-x: auto;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
}

.schedule-grid {
  display: grid;
  grid-template-columns: 50px repeat(7, minmax(112px, 1fr));
  min-width: 834px;
  background: var(--color-border-subtle);
}

.schedule-corner,
.schedule-day,
.schedule-hour,
.schedule-cell {
  min-height: 50px;
  background: var(--color-surface-elevated);
}

.schedule-corner,
.schedule-day,
.schedule-hour {
  background: var(--color-surface-muted);
}

.schedule-day {
  display: flex;
  align-items: center;
  padding: 0 var(--space-2);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 800;
}

.schedule-day--holiday {
  color: var(--color-status-danger);
  background: color-mix(in srgb, var(--color-status-warning) 10%, var(--color-surface-elevated));
}

.schedule-hour {
  padding: 8px;
  color: var(--color-text-secondary);
  font-size: 9px;
  font-weight: 800;
}

.schedule-cell {
  padding: 2px;
}

.schedule-block {
  display: flex;
  height: 100%;
  min-height: 44px;
  align-items: flex-start;
  border-radius: 4px;
  padding: 5px 6px;
  color: var(--color-on-brand);
  font-size: 9px;
  font-weight: 800;
}

.schedule-block--morning {
  background: var(--color-status-success);
}

.schedule-block--afternoon {
  background: var(--color-brand-primary);
}

.schedule-block--consult {
  background: var(--color-status-specialty);
}

.schedule-block--holiday {
  background: var(--color-status-danger);
}

.schedule-block--vip {
  background: var(--color-brand-secondary);
}

.one-off-panel {
  display: grid;
  gap: var(--space-3);
}

.one-off-row {
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 12px;
  background: var(--color-surface-muted);
}

.one-off-row--selected {
  border-color: color-mix(in srgb, var(--color-brand-primary) 52%, var(--color-border-strong));
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.one-off-row button {
  display: flex;
  min-width: 0;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  border: 0;
  padding: 0;
  background: transparent;
  color: inherit;
  font: inherit;
  text-align: left;
  cursor: pointer;
}

.one-off-row strong,
.one-off-row small,
.one-off-row p {
  display: block;
}

.one-off-row strong {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 18px;
}

.one-off-row small,
.one-off-row p {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  line-height: 16px;
}

.one-off-row p {
  margin: 0;
}

@media (max-width: 980px) {
  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .doctors-header,
  .schedule-toolbar,
  .header-actions,
  .schedule-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .doctor-grid {
    grid-template-columns: 1fr;
  }

  .doctor-card {
    min-height: auto;
  }

  .doctor-card-footer {
    flex-wrap: wrap;
  }

  .doctor-meta {
    flex: 1 1 100%;
  }
}
</style>
