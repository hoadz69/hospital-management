<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { useRouter } from "vue-router";
import {
  AlertTriangle,
  CalendarClock,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  Clock,
  Pencil,
  Plus,
  Save,
  Search
} from "lucide-vue-next";
import type { StaffMember, StaffStatus } from "@clinic-saas/shared-types";
import { EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildDoctorScheduleGrid,
  createDoctorCards,
  createOneOffScheduleDraft,
  oneOffScheduleRows,
  selectInitialDoctorId,
  selectOneOffScheduleRow,
  type DoctorCard,
  type DoctorScheduleBlockTone,
  type OneOffScheduleRow,
  type OneOffScheduleStatus
} from "../components/doctorDirectoryModel";
import { doctorCreateRoutePath } from "../router/paths";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import { normalizeDoctorDisplayName, normalizeVietnameseText } from "../utils/vietnameseName";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const staff = ref<StaffMember[]>([]);
const selectedDoctorId = ref<string | null>(null);
const scheduleMode = ref<"weekly" | "one-off">("weekly");
const weekOffset = ref(0);
const selectedMobileDayOfWeek = ref<number>(getCurrentIsoDayOfWeek());
const oneOffDraft = ref(createOneOffScheduleDraft(oneOffScheduleRows));
const staffActionStatus = ref("");
const savingSchedule = ref(false);

const searchQuery = ref("");
const specialtyFilter = ref<string>("all");
const statusFilter = ref<StaffStatus | "all">("all");

const router = useRouter();

const doctorCards = computed(() => createDoctorCards(staff.value));

const specialtyOptions = computed(() => {
  const unique = new Set<string>();
  for (const card of doctorCards.value) {
    if (card.specialty && card.specialty !== "Chưa cập nhật chuyên khoa") {
      unique.add(card.specialty);
    }
  }
  return Array.from(unique).sort((a, b) => a.localeCompare(b, "vi"));
});

const filteredDoctorCards = computed(() => {
  const query = normalizeVietnameseText(searchQuery.value);
  return doctorCards.value.filter((card) => {
    const matchesQuery =
      !query ||
      normalizeVietnameseText(card.displayName).includes(query) ||
      normalizeVietnameseText(card.specialty).includes(query);
    const matchesSpecialty = specialtyFilter.value === "all" || card.specialty === specialtyFilter.value;
    const matchesStatus = statusFilter.value === "all" || card.status === statusFilter.value;
    return matchesQuery && matchesSpecialty && matchesStatus;
  });
});

const selectedDoctor = computed(() => staff.value.find((member) => member.id === selectedDoctorId.value) ?? null);
const selectedDoctorCard = computed(
  () => doctorCards.value.find((doctor) => doctor.id === selectedDoctorId.value) ?? null
);
const selectedScheduleGrid = computed(() =>
  selectedDoctor.value ? buildDoctorScheduleGrid(selectedDoctor.value, weekOffset.value) : null
);

const activeMobileDay = computed(() => {
  const days = selectedScheduleGrid.value?.days ?? [];
  return days.find((d) => d.dayOfWeek === selectedMobileDayOfWeek.value) ?? days[0] ?? null;
});

const mobileDayShifts = computed(() => {
  if (!selectedScheduleGrid.value || !activeMobileDay.value) return [];
  const targetDay = activeMobileDay.value.dayOfWeek;
  return selectedScheduleGrid.value.rows
    .map((row) => {
      const cell = row.cells.find((c) => c.dayOfWeek === targetDay);
      return cell?.block ? { hour: row.hour, block: cell.block } : null;
    })
    .filter((item): item is { hour: string; block: NonNullable<typeof item>["block"] } => item !== null);
});

watch(filteredDoctorCards, (cards) => {
  if (cards.length === 0) {
    return;
  }
  if (!selectedDoctorId.value || !cards.some((card) => card.id === selectedDoctorId.value)) {
    selectedDoctorId.value = cards[0]!.id;
  }
});

watch(weekOffset, (offset) => {
  selectedMobileDayOfWeek.value = offset === 0 ? getCurrentIsoDayOfWeek() : 1;
});

function getCurrentIsoDayOfWeek(): number {
  const jsDay = new Date().getDay();
  return jsDay === 0 ? 7 : jsDay;
}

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

function shiftWeek(delta: number) {
  weekOffset.value += delta;
}

function resetToCurrentWeek() {
  weekOffset.value = 0;
  selectedMobileDayOfWeek.value = getCurrentIsoDayOfWeek();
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
    staffActionStatus.value = `Đã lưu lịch làm việc hàng tuần cho ${normalizeDoctorDisplayName(saved.fullName)}.`;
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
  staffActionStatus.value = `Đã chọn lịch điều chỉnh: ${row.label} (${row.dateLabel}, ${row.timeWindow}).`;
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
      <!-- Thanh tìm kiếm & lọc -->
      <section class="staff-filter-bar" aria-label="Tìm kiếm và lọc đội ngũ bác sĩ">
        <div class="search-field">
          <Search :size="16" class="search-icon" aria-hidden="true" />
          <input
            v-model="searchQuery"
            type="search"
            placeholder="Tìm tên bác sĩ hoặc chuyên khoa..."
            aria-label="Tìm kiếm bác sĩ"
          />
        </div>

        <div class="select-wrap">
          <select v-model="specialtyFilter" class="filter-select" aria-label="Lọc theo chuyên khoa">
            <option value="all">Chuyên khoa: Tất cả</option>
            <option v-for="spec in specialtyOptions" :key="spec" :value="spec">
              {{ spec }}
            </option>
          </select>
          <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
        </div>

        <div class="select-wrap">
          <select v-model="statusFilter" class="filter-select" aria-label="Lọc theo trạng thái làm việc">
            <option value="all">Trạng thái: Tất cả</option>
            <option value="active">Đang làm việc</option>
            <option value="on_leave">Đang nghỉ phép</option>
            <option value="inactive">Tạm ngưng</option>
          </select>
          <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
        </div>

        <span class="doctor-count-pill tabular-num">
          {{ filteredDoctorCards.length }}/{{ doctorCards.length }} bác sĩ
        </span>

        <button type="button" class="btn-primary-teal" @click="openCreateDoctorForm">
          <Plus :size="16" :stroke-width="2.2" aria-hidden="true" />
          <span>Thêm bác sĩ</span>
        </button>
      </section>

      <p v-if="staffActionStatus" class="staff-action-status" role="status" aria-live="polite">
        {{ staffActionStatus }}
      </p>

      <EmptyState
        v-if="doctorCards.length === 0"
        label="Chưa có hồ sơ bác sĩ"
        helper="Bấm 'Thêm bác sĩ' để tạo hồ sơ bác sĩ đầu tiên cho phòng khám."
      />

      <EmptyState
        v-else-if="filteredDoctorCards.length === 0"
        label="Không tìm thấy bác sĩ phù hợp"
        helper="Thử đổi từ khóa tìm kiếm, chuyên khoa hoặc trạng thái làm việc."
      />

      <!-- Lưới thẻ Bác sĩ -->
      <section v-else class="doctor-grid" aria-label="Danh sách bác sĩ">
        <article
          v-for="doctor in filteredDoctorCards"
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
              <small class="tabular-num">{{ doctor.experienceLabel }}</small>
            </span>
          </button>

          <div class="doctor-meta-strip tabular-num">
            <span>{{ doctor.scheduleSummary }}</span>
            <span aria-hidden="true">·</span>
            <span>{{ doctor.serviceCount }} dịch vụ phụ trách</span>
          </div>

          <div class="doctor-card-footer">
            <StatusPill :label="doctor.statusLabel" :tone="statusTone(doctor)" dot />
            <button class="edit-btn" type="button" @click="openEditDoctorForm(doctor.id)">
              <Pencil :size="13" aria-hidden="true" />
              <span>Chỉnh sửa</span>
            </button>
          </div>
        </article>
      </section>

      <!-- Bảng lịch trực tuần động -->
      <section v-if="selectedScheduleGrid && selectedDoctorCard" class="schedule-panel" aria-label="Lịch làm việc của bác sĩ">
        <div class="schedule-toolbar">
          <div class="schedule-heading">
            <h3>{{ selectedScheduleGrid.doctorName }}</h3>
            <p class="tabular-num">
              <CalendarClock :size="14" aria-hidden="true" />
              <span>{{ selectedScheduleGrid.weekLabel }}</span>
            </p>
          </div>

          <div class="schedule-actions">
            <div v-if="scheduleMode === 'weekly'" class="week-nav-group" role="group" aria-label="Điều hướng tuần">
              <button type="button" class="week-nav-btn" @click="shiftWeek(-1)">
                <ChevronLeft :size="15" aria-hidden="true" />
                <span>Tuần trước</span>
              </button>
              <button
                type="button"
                class="week-nav-btn"
                :class="{ 'week-nav-btn--current': weekOffset === 0 }"
                @click="resetToCurrentWeek"
              >
                Tuần này
              </button>
              <button type="button" class="week-nav-btn" @click="shiftWeek(1)">
                <span>Tuần sau</span>
                <ChevronRight :size="15" aria-hidden="true" />
              </button>
            </div>

            <div class="mode-tabs" role="tablist" aria-label="Chế độ xem lịch">
              <button
                type="button"
                role="tab"
                :aria-selected="scheduleMode === 'weekly'"
                :class="{ active: scheduleMode === 'weekly' }"
                @click="selectScheduleMode('weekly')"
              >
                Lịch định kỳ tuần
              </button>
              <button
                type="button"
                role="tab"
                :aria-selected="scheduleMode === 'one-off'"
                :class="{ active: scheduleMode === 'one-off' }"
                @click="selectScheduleMode('one-off')"
              >
                Lịch điều chỉnh lẻ
              </button>
            </div>

            <button
              type="button"
              class="btn-primary-teal btn-sm save-schedule-btn"
              :disabled="savingSchedule || scheduleMode === 'one-off'"
              @click="saveSchedule"
            >
              <Save :size="14" aria-hidden="true" />
              <span>{{ savingSchedule ? "Đang lưu..." : "Lưu lịch" }}</span>
            </button>
          </div>
        </div>

        <div v-if="scheduleMode === 'weekly' && selectedScheduleGrid.conflictMessage" class="conflict-alert" role="status">
          <AlertTriangle :size="17" aria-hidden="true" />
          <span>{{ selectedScheduleGrid.conflictMessage }}</span>
        </div>

        <template v-if="scheduleMode === 'weekly'">
          <!-- Desktop Weekly Grid (> 768px) -->
          <div class="schedule-scroll schedule-desktop-only">
            <div class="schedule-grid">
              <div class="schedule-corner" />
              <div
                v-for="day in selectedScheduleGrid.days"
                :key="day.dateFull"
                class="schedule-day"
                :class="{
                  'schedule-day--holiday': day.isHoliday,
                  'schedule-day--today': day.isToday
                }"
              >
                <span class="tabular-num">{{ day.label }}</span>
                <span v-if="day.isToday" class="today-badge">Hôm nay</span>
              </div>

              <template v-for="row in selectedScheduleGrid.rows" :key="row.hour">
                <div class="schedule-hour tabular-num">{{ row.hour }}</div>
                <div v-for="cell in row.cells" :key="`${row.hour}-${cell.dayOfWeek}`" class="schedule-cell">
                  <span v-if="cell.block" :class="blockClass(cell.block.tone)">
                    {{ cell.block.label }}
                  </span>
                </div>
              </template>
            </div>
          </div>

          <!-- Mobile 7-day Selector + Vertical Shift List (<= 768px) -->
          <div class="schedule-mobile-only">
            <div class="mobile-day-strip" role="tablist" aria-label="Chọn ngày trong tuần">
              <button
                v-for="day in selectedScheduleGrid.days"
                :key="day.dateFull"
                type="button"
                role="tab"
                :aria-selected="activeMobileDay?.dayOfWeek === day.dayOfWeek"
                class="mobile-day-btn"
                :class="{
                  'mobile-day-btn--active': activeMobileDay?.dayOfWeek === day.dayOfWeek,
                  'mobile-day-btn--today': day.isToday,
                  'mobile-day-btn--holiday': day.isHoliday
                }"
                @click="selectedMobileDayOfWeek = day.dayOfWeek"
              >
                <span class="mobile-day-short">{{ day.shortDay }}</span>
                <strong class="mobile-day-num tabular-num">{{ day.dateNumber }}</strong>
                <span v-if="day.isToday" class="mobile-today-dot" aria-label="Hôm nay"></span>
              </button>
            </div>

            <div v-if="activeMobileDay" class="mobile-day-summary">
              <strong class="tabular-num">
                {{ activeMobileDay.shortDay }} · {{ activeMobileDay.dateFull }}
              </strong>
              <span v-if="activeMobileDay.isToday" class="today-badge">Hôm nay</span>
              <span v-if="activeMobileDay.isHoliday" class="holiday-badge">Ngày lễ</span>
            </div>

            <div v-if="mobileDayShifts.length === 0" class="mobile-shift-empty">
              <Clock :size="20" aria-hidden="true" />
              <span>Không có ca trực nào được phân công trong ngày này.</span>
            </div>

            <div v-else class="mobile-shift-list">
              <article v-for="shift in mobileDayShifts" :key="shift.hour" class="mobile-shift-card">
                <span class="mobile-shift-hour tabular-num">{{ shift.hour }}</span>
                <span :class="blockClass(shift.block.tone)">{{ shift.block.label }}</span>
              </article>
            </div>
          </div>
        </template>

        <!-- Chế độ Lịch điều chỉnh lẻ -->
        <div v-else class="one-off-panel" aria-label="Danh sách ca khám điều chỉnh">
          <article
            v-for="row in oneOffDraft"
            :key="row.id"
            :class="[oneOffStatusClass(row.status), { 'one-off-row--selected': row.selected }]"
          >
            <button type="button" :aria-pressed="row.selected" @click="selectOneOffSchedule(row)">
              <span>
                <strong>{{ row.label }}</strong>
                <small class="tabular-num">{{ row.dateLabel }} · {{ row.timeWindow }}</small>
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
  min-width: 0;
  display: grid;
  gap: 16px;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

/* Filter bar */
.staff-filter-bar {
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
  min-width: 220px;
  flex: 1 1 240px;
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

.filter-select {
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
}

.filter-select:focus {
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

.doctor-count-pill {
  border-radius: 999px;
  padding: 6px 12px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
}

.btn-primary-teal {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.22);
  transition: background-color 140ms ease;
}

.btn-primary-teal:hover:not(:disabled) {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.btn-primary-teal:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.btn-sm {
  min-height: 36px;
  padding: 0 14px;
  font-size: 12.5px;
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

/* Doctor Cards Grid */
.doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.doctor-card {
  min-width: 0;
  display: grid;
  gap: 14px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  transition: border-color 140ms ease, box-shadow 140ms ease, transform 140ms ease;
}

.doctor-card:hover {
  border-color: #CBD5E1;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.06);
}

.doctor-card--selected {
  border-color: #0D9488;
  box-shadow: 0 6px 20px rgba(13, 148, 136, 0.14);
}

.doctor-select {
  display: grid;
  grid-template-columns: 54px minmax(0, 1fr);
  align-items: center;
  gap: 12px;
  border: 0;
  padding: 0;
  background: transparent;
  text-align: left;
  font: inherit;
  cursor: pointer;
}

.doctor-avatar {
  display: grid;
  width: 54px;
  height: 54px;
  place-items: center;
  border-radius: 14px;
  color: #FFFFFF;
  font-size: 18px;
  font-weight: 700;
  letter-spacing: 0.02em;
}

.doctor-avatar--danger { background: linear-gradient(135deg, #0F766E, #115E59); }
.doctor-avatar--warning { background: linear-gradient(135deg, #0D9488, #0F766E); }
.doctor-avatar--secondary { background: linear-gradient(135deg, #0284C7, #0369A1); }
.doctor-avatar--specialty { background: linear-gradient(135deg, #7C3AED, #6D28D9); }
.doctor-avatar--info { background: linear-gradient(135deg, #0891B2, #0E7490); }
.doctor-avatar--accent { background: linear-gradient(135deg, #059669, #047857); }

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
  line-height: 20px;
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

.doctor-meta-strip {
  display: flex;
  align-items: center;
  gap: 6px;
  border-radius: 8px;
  padding: 6px 10px;
  background: #F8FAFC;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.doctor-card-footer {
  display: flex;
  flex-wrap: nowrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.edit-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.edit-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

/* Schedule Panel */
.schedule-panel {
  min-width: 0;
  display: grid;
  gap: 14px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 18px 20px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.schedule-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.schedule-heading h3 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
}

.schedule-heading p {
  margin: 4px 0 0;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.schedule-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.week-nav-group {
  display: inline-flex;
  align-items: center;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  overflow: hidden;
  background: #FFFFFF;
}

.week-nav-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 0;
  border-right: 1px solid #E2E8F0;
  padding: 0 10px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.week-nav-btn:last-child {
  border-right: 0;
}

.week-nav-btn:hover {
  background: #F0FDFA;
  color: #0F766E;
}

.week-nav-btn--current {
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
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
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 12px;
  color: #475569;
  background: transparent;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.mode-tabs button.active {
  color: #FFFFFF;
  background: #0D9488;
  font-weight: 600;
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

/* Desktop Weekly Grid */
.schedule-scroll {
  overflow-x: auto;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
}

.schedule-grid {
  display: grid;
  grid-template-columns: 58px repeat(7, minmax(112px, 1fr));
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
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 4px;
  padding: 6px 10px;
  color: #0F172A;
  font-size: 12px;
  font-weight: 700;
}

.schedule-day--today {
  background: #F0FDFA;
  color: #0F766E;
}

.schedule-day--holiday {
  color: #DC2626;
  background: #FEF2F2;
}

.today-badge {
  border-radius: 999px;
  padding: 2px 7px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 10.5px;
  font-weight: 700;
  white-space: nowrap;
}

.holiday-badge {
  border-radius: 999px;
  padding: 2px 7px;
  background: #FEE2E2;
  color: #B91C1C;
  font-size: 10.5px;
  font-weight: 700;
}

.schedule-hour {
  padding: 8px;
  color: #475569;
  font-size: 11.5px;
  font-weight: 600;
}

.schedule-cell {
  padding: 3px;
}

.schedule-block {
  display: flex;
  height: 100%;
  min-height: 40px;
  align-items: center;
  border-radius: 7px;
  padding: 4px 10px;
  color: #FFFFFF;
  font-size: 11.5px;
  font-weight: 600;
}

.schedule-block--morning { background: #0D9488; }
.schedule-block--afternoon { background: #0284C7; }
.schedule-block--consult { background: #7C3AED; }
.schedule-block--holiday { background: #DC2626; }
.schedule-block--vip { background: #D97706; }

/* Mobile Weekly Schedule */
.schedule-mobile-only {
  display: none;
  gap: 12px;
}

.mobile-day-strip {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 5px;
}

.mobile-day-btn {
  min-height: 56px;
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 2px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 6px 2px;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  cursor: pointer;
}

.mobile-day-short {
  font-size: 11px;
  font-weight: 600;
  color: #64748B;
}

.mobile-day-num {
  font-size: 14px;
  font-weight: 700;
}

.mobile-day-btn--today {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.mobile-day-btn--holiday {
  border-color: #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

.mobile-day-btn--active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.mobile-day-btn--active .mobile-day-short {
  color: rgba(255, 255, 255, 0.85);
}

.mobile-today-dot {
  width: 5px;
  height: 5px;
  border-radius: 999px;
  background: #0D9488;
}

.mobile-day-btn--active .mobile-today-dot {
  background: #FFFFFF;
}

.mobile-day-summary {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F172A;
  font-size: 13.5px;
}

.mobile-shift-empty {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: 1px dashed #CBD5E1;
  border-radius: 12px;
  padding: 20px 14px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 13px;
  text-align: center;
}

.mobile-shift-list {
  display: grid;
  gap: 8px;
}

.mobile-shift-card {
  display: grid;
  grid-template-columns: 64px minmax(0, 1fr);
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 8px 10px;
  background: #F8FAFC;
}

.mobile-shift-hour {
  color: #334155;
  font-size: 13px;
  font-weight: 700;
}

/* One-off schedule panel */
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
  font: inherit;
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

@media (max-width: 768px) {
  .staff-filter-bar {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    padding: 12px;
  }

  .search-field {
    min-width: 0;
  }

  .doctor-count-pill {
    width: fit-content;
  }

  .doctor-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .schedule-panel {
    padding: 14px;
  }

  .schedule-desktop-only {
    display: none;
  }

  .schedule-mobile-only {
    display: grid;
  }

  .week-nav-group {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr auto 1fr;
  }

  .week-nav-btn {
    justify-content: center;
  }

  .schedule-actions {
    width: 100%;
  }

  .mode-tabs {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .save-schedule-btn {
    width: 100%;
    min-height: 40px;
  }
}
</style>
