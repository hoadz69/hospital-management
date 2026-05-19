<script setup lang="ts">
import { ref, computed, onMounted, watch } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { Appointment, AppointmentStatus } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const updatingAppointmentId = ref("");
const filterDate = ref(new Date().toISOString().slice(0, 10));
const filterStatus = ref<AppointmentStatus | "all">("all");

const mockAppointments: Appointment[] = [
  {
    id: "apt-001",
    tenantId: mockTenant.id,
    patientName: "Nguyen Minh Anh",
    patientPhone: "0901234567",
    serviceId: "svc-001",
    serviceName: "Kham tong quat",
    staffId: "staff-001",
    staffName: "BS. Nguyen Thanh Lan",
    date: "2026-05-18",
    startTime: "08:30",
    endTime: "09:00",
    status: "in_progress",
    source: "online",
    notes: "Tai kham dinh ky",
    createdAt: "2026-05-17T10:00:00Z",
    updatedAt: "2026-05-18T08:30:00Z"
  },
  {
    id: "apt-002",
    tenantId: mockTenant.id,
    patientName: "Tran Quoc Bao",
    patientPhone: "0912345678",
    serviceId: "svc-001",
    serviceName: "Tai kham tim mach",
    staffId: "staff-002",
    staffName: "BS. Tran Quoc Huy",
    date: "2026-05-18",
    startTime: "09:10",
    endTime: "09:40",
    status: "waiting",
    source: "phone",
    notes: "",
    createdAt: "2026-05-16T14:00:00Z",
    updatedAt: "2026-05-16T14:00:00Z"
  },
  {
    id: "apt-003",
    tenantId: mockTenant.id,
    patientName: "Le Hoang Yen",
    patientPhone: "0923456789",
    serviceId: "svc-003",
    serviceName: "Tu van dinh duong",
    staffId: "staff-003",
    staffName: "CN. Le Thi Mai",
    date: "2026-05-18",
    startTime: "10:00",
    endTime: "10:40",
    status: "confirmed",
    source: "online",
    notes: "Lan dau kham",
    createdAt: "2026-05-15T09:00:00Z",
    updatedAt: "2026-05-15T09:00:00Z"
  },
  {
    id: "apt-004",
    tenantId: mockTenant.id,
    patientName: "Pham Van Duc",
    patientPhone: "0934567890",
    serviceId: "svc-002",
    serviceName: "Nha khoa - Lay cao rang",
    staffId: "staff-002",
    staffName: "BS. Tran Quoc Huy",
    date: "2026-05-18",
    startTime: "11:00",
    endTime: "11:45",
    status: "confirmed",
    source: "walk_in",
    notes: "",
    createdAt: "2026-05-18T07:30:00Z",
    updatedAt: "2026-05-18T07:30:00Z"
  },
  {
    id: "apt-005",
    tenantId: mockTenant.id,
    patientName: "Vo Thi Hoa",
    patientPhone: "0945678901",
    serviceId: "svc-001",
    serviceName: "Kham tong quat",
    staffId: "staff-001",
    staffName: "BS. Nguyen Thanh Lan",
    date: "2026-05-18",
    startTime: "14:00",
    endTime: "14:30",
    status: "cancelled",
    source: "online",
    notes: "Benh nhan huy vi ban",
    createdAt: "2026-05-14T11:00:00Z",
    updatedAt: "2026-05-17T20:00:00Z"
  },
  {
    id: "apt-006",
    tenantId: mockTenant.id,
    patientName: "Dang Thanh Son",
    patientPhone: "0956789012",
    serviceId: "svc-004",
    serviceName: "Vat ly tri lieu",
    staffId: "staff-003",
    staffName: "CN. Le Thi Mai",
    date: "2026-05-18",
    startTime: "15:00",
    endTime: "16:00",
    status: "completed",
    source: "referral",
    notes: "Phuc hoi sau phau thuat",
    createdAt: "2026-05-10T08:00:00Z",
    updatedAt: "2026-05-18T16:00:00Z"
  }
];

const appointments = ref<Appointment[]>(mockAppointments);

const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");

const statuses: { value: AppointmentStatus | "all"; label: string }[] = [
  { value: "all", label: "Tat ca" },
  { value: "confirmed", label: "Da xac nhan" },
  { value: "waiting", label: "Cho kham" },
  { value: "in_progress", label: "Dang kham" },
  { value: "completed", label: "Hoan tat" },
  { value: "cancelled", label: "Da huy" },
  { value: "no_show", label: "Vang mat" }
];

const filteredAppointments = computed(() => {
  let result = appointments.value;
  if (filterStatus.value !== "all") {
    result = result.filter((a) => a.status === filterStatus.value);
  }
  return result;
});

const summaryStats = computed(() => {
  const all = appointments.value;
  return {
    total: all.length,
    confirmed: all.filter((a) => a.status === "confirmed").length,
    inProgress: all.filter((a) => a.status === "in_progress").length,
    completed: all.filter((a) => a.status === "completed").length,
    cancelled: all.filter((a) => a.status === "cancelled").length
  };
});

function statusTone(status: AppointmentStatus): PillTone {
  switch (status) {
    case "confirmed": return "info";
    case "waiting": return "warning";
    case "in_progress": return "success";
    case "completed": return "neutral";
    case "cancelled": return "danger";
    case "no_show": return "danger";
    default: return "neutral";
  }
}

function statusLabel(status: AppointmentStatus): string {
  return statuses.find((s) => s.value === status)?.label ?? status;
}

function sourceLabel(source: string): string {
  switch (source) {
    case "online": return "Online";
    case "phone": return "Dien thoai";
    case "walk_in": return "Truc tiep";
    case "referral": return "Gioi thieu";
    default: return source;
  }
}

async function loadAppointments() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listAppointments(filterDate.value);
    appointments.value = result.items;
    dataSource.value = result.source;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc lich hen.";
  } finally {
    loading.value = false;
  }
}

async function updateStatus(apt: Appointment, newStatus: AppointmentStatus) {
  const previousStatus = apt.status;
  const previousUpdatedAt = apt.updatedAt;
  apt.status = newStatus;
  apt.updatedAt = new Date().toISOString();
  updatingAppointmentId.value = apt.id;
  errorMessage.value = "";

  try {
    const saved = await clinicOperationsClient.updateAppointmentStatus(apt.id, newStatus);
    Object.assign(apt, saved);
  } catch (error) {
    apt.status = previousStatus;
    apt.updatedAt = previousUpdatedAt;
    errorMessage.value = error instanceof Error ? error.message : "Khong cap nhat duoc trang thai lich hen.";
  } finally {
    updatingAppointmentId.value = "";
  }
}

onMounted(loadAppointments);
watch(filterDate, loadAppointments);
</script>

<template>
  <div class="appointments-page">
    <StatePanel v-if="loading" title="Dang tai lich hen..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <div class="summary-bar">
        <div class="stat-chip">Tong: <strong>{{ summaryStats.total }}</strong></div>
        <div class="stat-chip stat-info">Xac nhan: <strong>{{ summaryStats.confirmed }}</strong></div>
        <div class="stat-chip stat-success">Dang kham: <strong>{{ summaryStats.inProgress }}</strong></div>
        <div class="stat-chip stat-neutral">Hoan tat: <strong>{{ summaryStats.completed }}</strong></div>
        <div class="stat-chip stat-danger">Huy: <strong>{{ summaryStats.cancelled }}</strong></div>
      </div>

      <div class="toolbar">
        <input
          v-model="filterDate"
          type="date"
          class="date-input"
          aria-label="Chon ngay"
        />
        <select v-model="filterStatus" class="filter-select" aria-label="Loc theo trang thai">
          <option v-for="s in statuses" :key="s.value" :value="s.value">
            {{ s.label }}
          </option>
        </select>
        <AppButton label="Dat lich moi" @click="() => {}" />
        <StatusPill :label="dataSourceLabel" tone="info" />
      </div>

      <EmptyState
        v-if="filteredAppointments.length === 0"
        label="Khong co lich hen nao"
        helper="Chua co lich hen phu hop voi bo loc hien tai."
      />

      <div v-else class="appointments-list">
        <article v-for="apt in filteredAppointments" :key="apt.id" class="apt-card">
          <div class="apt-time">
            <span class="time-slot">{{ apt.startTime }}</span>
            <span class="time-sep">-</span>
            <span class="time-slot">{{ apt.endTime }}</span>
          </div>
          <div class="apt-info">
            <div class="apt-header">
              <h3 class="patient-name">{{ apt.patientName }}</h3>
              <StatusPill :label="statusLabel(apt.status)" :tone="statusTone(apt.status)" />
            </div>
            <div class="apt-meta">
              <span class="meta-item">{{ apt.serviceName }}</span>
              <span class="meta-item">{{ apt.staffName }}</span>
              <span class="meta-item">{{ sourceLabel(apt.source) }}</span>
            </div>
            <p v-if="apt.notes" class="apt-notes">{{ apt.notes }}</p>
          </div>
          <div class="apt-actions">
            <AppButton
              v-if="apt.status === 'confirmed'"
              label="Bat dau kham"
              :loading="updatingAppointmentId === apt.id"
              @click="updateStatus(apt, 'in_progress')"
            />
            <AppButton
              v-if="apt.status === 'in_progress'"
              label="Hoan tat"
              :loading="updatingAppointmentId === apt.id"
              @click="updateStatus(apt, 'completed')"
            />
            <AppButton
              v-if="apt.status === 'confirmed' || apt.status === 'waiting'"
              label="Huy"
              :loading="updatingAppointmentId === apt.id"
              @click="updateStatus(apt, 'cancelled')"
            />
          </div>
        </article>
      </div>
    </template>
  </div>
</template>

<style scoped>
.appointments-page {
  display: grid;
  gap: 20px;
}

.summary-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.stat-chip {
  font-size: 12px;
  font-weight: 700;
  color: #486581;
  background: #f0f4f8;
  border-radius: 6px;
  padding: 6px 12px;
}

.stat-chip strong {
  color: #102a43;
}

.stat-info strong { color: #0e7c86; }
.stat-success strong { color: #27ab83; }
.stat-neutral strong { color: #486581; }
.stat-danger strong { color: #e12d39; }

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.date-input,
.filter-select {
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 13px;
  color: #102a43;
  background: #ffffff;
}

.date-input:focus,
.filter-select:focus {
  outline: 2px solid #0e7c86;
  outline-offset: -1px;
}

.appointments-list {
  display: grid;
  gap: 12px;
}

.apt-card {
  display: grid;
  grid-template-columns: 80px minmax(0, 1fr) auto;
  align-items: start;
  gap: 16px;
  border: 1px solid #d9e2ec;
  border-radius: 10px;
  padding: 16px;
  background: #ffffff;
}

.apt-time {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 2px;
}

.time-slot {
  font-size: 14px;
  font-weight: 900;
  color: #0e7c86;
}

.time-sep {
  font-size: 11px;
  color: #9fb3c8;
}

.apt-info {
  display: grid;
  gap: 8px;
  min-width: 0;
}

.apt-header {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.patient-name {
  margin: 0;
  font-size: 15px;
  font-weight: 800;
  color: #102a43;
}

.apt-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.meta-item {
  font-size: 12px;
  font-weight: 700;
  color: #627d98;
  background: #f0f4f8;
  border-radius: 6px;
  padding: 3px 8px;
}

.apt-notes {
  margin: 0;
  font-size: 12px;
  color: #486581;
  font-style: italic;
}

.apt-actions {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

@media (max-width: 640px) {
  .apt-card {
    grid-template-columns: 1fr;
  }

  .apt-time {
    flex-direction: row;
    gap: 6px;
  }

  .apt-actions {
    flex-direction: row;
  }
}
</style>
