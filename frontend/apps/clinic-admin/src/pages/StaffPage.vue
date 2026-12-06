<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { useRouter } from "vue-router";
import { AlertTriangle, ArrowRight, Plus, Save } from "lucide-vue-next";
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
import { doctorCreateRoutePath } from "../router/paths";
import { clinicOperationsClient } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const staff = ref<StaffMember[]>([]);
const selectedDoctorId = ref<string | null>(null);
const scheduleMode = ref<"weekly" | "one-off">("weekly");
const oneOffDraft = ref(createOneOffScheduleDraft(oneOffScheduleRows));
const staffActionStatus = ref("");
const savingSchedule = ref(false);
const router = useRouter();

const doctorCards = computed(() => createDoctorCards(staff.value));
const selectedDoctor = computed(() => staff.value.find((member) => member.id === selectedDoctorId.value) ?? null);
const selectedDoctorCard = computed(() => doctorCards.value.find((doctor) => doctor.id === selectedDoctorId.value) ?? null);
const selectedScheduleGrid = computed(() => (selectedDoctor.value ? buildDoctorScheduleGrid(selectedDoctor.value) : null));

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
    staffActionStatus.value = "Vui lòng chọn bác sĩ trước khi lưu lịch làm việc.";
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
    staff.value = staff.value.map((member) => (member.id === saved.id ? saved : member));
    selectedDoctorId.value = saved.id;
    staffActionStatus.value = `Đã lưu lịch làm việc hàng tuần cho ${saved.fullName}.`;
  } catch (error) {
    staffActionStatus.value = error instanceof Error ? error.message : "Không lưu được lịch làm việc.";
  } finally {
    savingSchedule.value = false;
  }
}

function selectScheduleMode(mode: "weekly" | "one-off") {
  scheduleMode.value = mode;
  staffActionStatus.value = "";
}

function selectOneOffSchedule(row: OneOffScheduleRow) {
  oneOffDraft.value = selectOneOffScheduleRow(oneOffDraft.value, row.id);
  staffActionStatus.value = `Đã chọn lịch ngoại lệ: ${row.label} (${row.dateLabel}, ${row.timeWindow}).`;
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
    selectedDoctorId.value = selectInitialDoctorId(result.items, selectedDoctorId.value);
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được danh sách bác sĩ.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadStaff);
</script>

<template>
  <div class="doctors-page">
    <StatePanel v-if="loading" title="Đang tải danh sách bác sĩ..." tone="loading" busy />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <section class="doctors-header" aria-labelledby="doctors-title">
        <div>
          <h2 id="doctors-title">Đội ngũ Bác sĩ ({{ doctorCards.length }})</h2>
          <p>Quản lý thông tin chuyên môn, phân công dịch vụ khám và lịch làm việc theo tuần.</p>
        </div>
        <div class="header-actions">
          <AppButton label="Thêm bác sĩ" @click="openCreateDoctorForm">
            <template #icon>
              <Plus :size="15" />
            </template>
          </AppButton>
        </div>
      </section>

      <p v-if="staffActionStatus" class="staff-action-status" role="status" aria-live="polite">
        {{ staffActionStatus }}
      </p>

      <EmptyState
        v-if="doctorCards.length === 0"
        label="Chưa có hồ sơ bác sĩ"
        helper="Bấm 'Thêm bác sĩ' để tạo hồ sơ bác sĩ đầu tiên cho phòng khám."
      />

      <section v-else class="doctor-grid" aria-label="Danh sách bác sĩ">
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
            <StatusPill :label="doctor.statusLabel" :tone="statusTone(doctor)" dot />
            <span class="doctor-meta">{{ doctor.scheduleSummary }} · {{ doctor.serviceCount }} dịch vụ</span>
            <button class="edit-link" type="button" @click="openEditDoctorForm(doctor.id)">
              <span>Chỉnh sửa</span>
              <ArrowRight :size="13" aria-hidden="true" />
            </button>
          </div>
        </article>
      </section>

      <section v-if="selectedScheduleGrid && selectedDoctorCard" class="schedule-panel" aria-label="Lịch làm việc của bác sĩ">
        <div class="schedule-toolbar">
          <div>
            <h3>{{ selectedScheduleGrid.doctorName }} — {{ selectedScheduleGrid.weekLabel }}</h3>
            <p>Lịch khám cố định hàng tuần và các ca điều chỉnh đột xuất</p>
          </div>

          <div class="schedule-actions">
            <div class="mode-tabs" role="tablist" aria-label="Chế độ xem lịch">
              <button
                type="button"
                :class="{ active: scheduleMode === 'weekly' }"
                @click="selectScheduleMode('weekly')"
              >
                Lịch định kỳ tuần
              </button>
              <button
                type="button"
                :class="{ active: scheduleMode === 'one-off' }"
                @click="selectScheduleMode('one-off')"
              >
                Lịch điều chỉnh lẻ
              </button>
            </div>
            <AppButton
              label="Lưu lịch"
              :loading="savingSchedule"
              :disabled="scheduleMode === 'one-off'"
              @click="saveSchedule"
            >
              <template #icon>
                <Save :size="14" />
              </template>
            </AppButton>
          </div>
        </div>

        <div v-if="scheduleMode === 'weekly'" class="conflict-alert" role="status">
          <AlertTriangle :size="17" aria-hidden="true" />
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

        <div v-else class="one-off-panel" aria-label="Danh sách ca khám điều chỉnh">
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
  gap: 18px;
}

.doctors-header,
.schedule-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.doctors-header h2,
.schedule-toolbar h3 {
  margin: 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 800;
}

.schedule-toolbar h3 {
  font-size: 16px;
}

.doctors-header p,
.schedule-toolbar p {
  margin: 4px 0 0;
  color: #475569;
  font-size: 13px;
}

.staff-action-status {
  margin: 0;
  border: 1px solid #99F6E4;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.header-actions,
.schedule-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.doctor-card {
  display: grid;
  gap: 16px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.doctor-card--selected {
  border-color: #0D9488;
  box-shadow: 0 6px 20px rgba(13, 148, 136, 0.12);
}

.doctor-select {
  display: grid;
  grid-template-columns: 60px minmax(0, 1fr);
  align-items: center;
  gap: 12px;
  border: 0;
  padding: 0;
  background: transparent;
  text-align: left;
  cursor: pointer;
}

.doctor-avatar {
  display: grid;
  width: 60px;
  height: 60px;
  place-items: center;
  border-radius: 14px;
  color: #FFFFFF;
  font-size: 24px;
  font-weight: 800;
}

.doctor-avatar--danger { background: #0F766E; }
.doctor-avatar--warning { background: #0D9488; }
.doctor-avatar--secondary { background: #0284C7; }
.doctor-avatar--specialty { background: #7C3AED; }
.doctor-avatar--info { background: #0369A1; }
.doctor-avatar--accent { background: #059669; }

.doctor-copy {
  display: grid;
  min-width: 0;
  gap: 3px;
}

.doctor-copy strong {
  overflow: hidden;
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-copy span {
  overflow: hidden;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.doctor-copy small {
  color: #64748B;
  font-size: 11.5px;
}

.doctor-card-footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
}

.doctor-meta {
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.edit-link {
  margin-left: auto;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 0;
  padding: 0;
  color: #0D9488;
  background: transparent;
  font-size: 12.5px;
  font-weight: 700;
  cursor: pointer;
}

.schedule-panel {
  display: grid;
  gap: 14px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px;
  background: #FFFFFF;
}

.mode-tabs {
  display: flex;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 3px;
  background: #F1F5F9;
}

.mode-tabs button {
  border: 0;
  border-radius: 7px;
  padding: 7px 14px;
  color: #475569;
  background: transparent;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.mode-tabs button.active {
  color: #FFFFFF;
  background: #0D9488;
  font-weight: 700;
}

.conflict-alert {
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid #FDE68A;
  border-radius: 10px;
  padding: 11px 14px;
  color: #92400E;
  background: #FFFBEB;
  font-size: 12.5px;
  font-weight: 600;
}

.schedule-scroll {
  overflow-x: auto;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
}

.schedule-grid {
  display: grid;
  grid-template-columns: 56px repeat(7, minmax(112px, 1fr));
  min-width: 840px;
  gap: 1px;
  background: #E2E8F0;
}

.schedule-corner,
.schedule-day,
.schedule-hour,
.schedule-cell {
  min-height: 48px;
  background: #FFFFFF;
}

.schedule-corner,
.schedule-day,
.schedule-hour {
  background: #F8FAFC;
}

.schedule-day {
  display: flex;
  align-items: center;
  padding: 0 10px;
  color: #0F172A;
  font-size: 12px;
  font-weight: 700;
}

.schedule-day--holiday {
  color: #DC2626;
  background: #FEF2F2;
}

.schedule-hour {
  padding: 8px;
  color: #475569;
  font-size: 11px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.schedule-cell {
  padding: 3px;
}

.schedule-block {
  display: flex;
  height: 100%;
  min-height: 42px;
  align-items: center;
  border-radius: 7px;
  padding: 4px 8px;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 700;
}

.schedule-block--morning { background: #0D9488; }
.schedule-block--afternoon { background: #0284C7; }
.schedule-block--consult { background: #7C3AED; }
.schedule-block--holiday { background: #DC2626; }
.schedule-block--vip { background: #D97706; }

.one-off-panel {
  display: grid;
  gap: 10px;
}

.one-off-row {
  display: grid;
  gap: 6px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px;
  background: #F8FAFC;
}

.one-off-row--selected {
  border-color: #0D9488;
  background: #F0FDFA;
}

.one-off-row button {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 0;
  padding: 0;
  background: transparent;
  text-align: left;
  cursor: pointer;
}

.one-off-row strong {
  display: block;
  color: #0F172A;
  font-size: 13.5px;
}

.one-off-row small,
.one-off-row p {
  margin: 0;
  color: #475569;
  font-size: 12px;
}

@media (max-width: 1080px) {
  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 680px) {
  .doctor-grid {
    grid-template-columns: 1fr;
  }
}
</style>
