<script setup lang="ts">
import { ref, computed, onMounted } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { StaffMember, StaffRole, StaffStatus } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const searchQuery = ref("");
const filterRole = ref<StaffRole | "all">("all");

const mockStaff: StaffMember[] = [
  {
    id: "staff-001",
    tenantId: mockTenant.id,
    fullName: "BS. Nguyen Thanh Lan",
    role: "doctor",
    specialization: "Noi tong quat",
    phone: "0901234567",
    email: "lan.nguyen@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 2, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 3, startTime: "08:00", endTime: "12:00", isAvailable: true },
      { dayOfWeek: 4, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 5, startTime: "08:00", endTime: "17:00", isAvailable: true }
    ],
    assignedServices: ["svc-001"],
    createdAt: "2026-01-10T08:00:00Z",
    updatedAt: "2026-04-01T08:00:00Z"
  },
  {
    id: "staff-002",
    tenantId: mockTenant.id,
    fullName: "BS. Tran Quoc Huy",
    role: "doctor",
    specialization: "Tim mach",
    phone: "0912345678",
    email: "huy.tran@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 3, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 5, startTime: "08:00", endTime: "17:00", isAvailable: true }
    ],
    assignedServices: ["svc-001"],
    createdAt: "2026-01-15T08:00:00Z",
    updatedAt: "2026-03-20T08:00:00Z"
  },
  {
    id: "staff-003",
    tenantId: mockTenant.id,
    fullName: "CN. Le Thi Mai",
    role: "therapist",
    specialization: "Dinh duong lam sang",
    phone: "0923456789",
    email: "mai.le@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 2, startTime: "08:00", endTime: "16:00", isAvailable: true },
      { dayOfWeek: 4, startTime: "08:00", endTime: "16:00", isAvailable: true }
    ],
    assignedServices: ["svc-003"],
    createdAt: "2026-02-01T08:00:00Z",
    updatedAt: "2026-04-10T08:00:00Z"
  },
  {
    id: "staff-004",
    tenantId: mockTenant.id,
    fullName: "DD. Pham Hoang Nam",
    role: "nurse",
    specialization: "Dieu duong da khoa",
    phone: "0934567890",
    email: "nam.pham@clinic.local",
    avatarUrl: null,
    status: "on_leave",
    schedule: [
      { dayOfWeek: 1, startTime: "07:00", endTime: "15:00", isAvailable: true },
      { dayOfWeek: 2, startTime: "07:00", endTime: "15:00", isAvailable: true },
      { dayOfWeek: 3, startTime: "07:00", endTime: "15:00", isAvailable: true },
      { dayOfWeek: 4, startTime: "07:00", endTime: "15:00", isAvailable: true },
      { dayOfWeek: 5, startTime: "07:00", endTime: "15:00", isAvailable: true }
    ],
    assignedServices: ["svc-001", "svc-005"],
    createdAt: "2026-01-20T08:00:00Z",
    updatedAt: "2026-05-10T08:00:00Z"
  },
  {
    id: "staff-005",
    tenantId: mockTenant.id,
    fullName: "Le Van Tiep",
    role: "receptionist",
    specialization: "Le tan",
    phone: "0945678901",
    email: "tiep.le@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 1, startTime: "07:30", endTime: "17:30", isAvailable: true },
      { dayOfWeek: 2, startTime: "07:30", endTime: "17:30", isAvailable: true },
      { dayOfWeek: 3, startTime: "07:30", endTime: "17:30", isAvailable: true },
      { dayOfWeek: 4, startTime: "07:30", endTime: "17:30", isAvailable: true },
      { dayOfWeek: 5, startTime: "07:30", endTime: "17:30", isAvailable: true },
      { dayOfWeek: 6, startTime: "08:00", endTime: "12:00", isAvailable: true }
    ],
    assignedServices: [],
    createdAt: "2026-03-01T08:00:00Z",
    updatedAt: "2026-05-01T08:00:00Z"
  }
];

const staff = ref<StaffMember[]>(mockStaff);

const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");

const roles: { value: StaffRole | "all"; label: string }[] = [
  { value: "all", label: "Tat ca" },
  { value: "doctor", label: "Bac si" },
  { value: "nurse", label: "Dieu duong" },
  { value: "technician", label: "Ky thuat vien" },
  { value: "receptionist", label: "Le tan" },
  { value: "pharmacist", label: "Duoc si" },
  { value: "therapist", label: "Chuyen vien" },
  { value: "other", label: "Khac" }
];

const filteredStaff = computed(() => {
  let result = staff.value;
  if (filterRole.value !== "all") {
    result = result.filter((s) => s.role === filterRole.value);
  }
  if (searchQuery.value.trim()) {
    const q = searchQuery.value.toLowerCase();
    result = result.filter(
      (s) =>
        s.fullName.toLowerCase().includes(q) ||
        s.specialization.toLowerCase().includes(q) ||
        s.email.toLowerCase().includes(q)
    );
  }
  return result;
});

function statusTone(status: StaffStatus): PillTone {
  if (status === "active") return "success";
  if (status === "on_leave") return "warning";
  return "neutral";
}

function statusLabel(status: StaffStatus): string {
  if (status === "active") return "Dang lam";
  if (status === "on_leave") return "Nghi phep";
  return "Nghi viec";
}

function roleLabel(role: StaffRole): string {
  return roles.find((r) => r.value === role)?.label ?? role;
}

function dayName(day: number): string {
  const names = ["", "T2", "T3", "T4", "T5", "T6", "T7", "CN"];
  return names[day] ?? "";
}

function scheduleText(member: StaffMember): string {
  if (member.schedule.length === 0) return "Chua co lich";
  const days = member.schedule.filter((s) => s.isAvailable).map((s) => dayName(s.dayOfWeek));
  return days.join(", ");
}

async function loadStaff() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listStaff();
    staff.value = result.items;
    dataSource.value = result.source;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach nhan su.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadStaff);
</script>

<template>
  <div class="staff-page">
    <StatePanel v-if="loading" title="Dang tai danh sach nhan su..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <div class="toolbar">
        <input
          v-model="searchQuery"
          type="search"
          class="search-input"
          placeholder="Tim nhan su..."
          aria-label="Tim kiem nhan su"
        />
        <select v-model="filterRole" class="filter-select" aria-label="Loc theo vai tro">
          <option v-for="r in roles" :key="r.value" :value="r.value">
            {{ r.label }}
          </option>
        </select>
        <AppButton label="Them nhan su" @click="() => {}" />
        <StatusPill :label="dataSourceLabel" tone="info" />
      </div>

      <EmptyState
        v-if="filteredStaff.length === 0"
        label="Khong co nhan su nao"
        helper="Chua co nhan su phu hop voi bo loc hien tai."
      />

      <div v-else class="staff-grid">
        <article v-for="member in filteredStaff" :key="member.id" class="staff-card">
          <div class="card-header">
            <div class="avatar-placeholder" aria-hidden="true">
              {{ member.fullName.charAt(0) }}
            </div>
            <div class="header-info">
              <h3 class="staff-name">{{ member.fullName }}</h3>
              <span class="staff-spec">{{ member.specialization }}</span>
            </div>
            <StatusPill :label="statusLabel(member.status)" :tone="statusTone(member.status)" />
          </div>
          <div class="card-meta">
            <span class="meta-item">{{ roleLabel(member.role) }}</span>
            <span class="meta-item">{{ member.phone }}</span>
            <span class="meta-item">{{ member.email }}</span>
          </div>
          <div class="card-schedule">
            <span class="schedule-label">Lich lam viec:</span>
            <span class="schedule-days">{{ scheduleText(member) }}</span>
          </div>
          <div v-if="member.assignedServices.length > 0" class="card-services">
            <span class="services-label">Dich vu phu trach: {{ member.assignedServices.length }}</span>
          </div>
        </article>
      </div>
    </template>
  </div>
</template>

<style scoped>
.staff-page {
  display: grid;
  gap: 20px;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.search-input {
  flex: 1 1 200px;
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 13px;
  color: #102a43;
  background: #ffffff;
}

.search-input:focus {
  outline: 2px solid #0e7c86;
  outline-offset: -1px;
}

.filter-select {
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 13px;
  color: #102a43;
  background: #ffffff;
}

.staff-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(340px, 1fr));
  gap: 16px;
}

.staff-card {
  display: grid;
  gap: 12px;
  border: 1px solid #d9e2ec;
  border-radius: 10px;
  padding: 18px;
  background: #ffffff;
}

.card-header {
  display: grid;
  grid-template-columns: 44px minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
}

.avatar-placeholder {
  width: 44px;
  height: 44px;
  display: grid;
  place-items: center;
  border-radius: 50%;
  background: #0e7c86;
  color: #ffffff;
  font-weight: 900;
  font-size: 16px;
}

.header-info {
  min-width: 0;
}

.staff-name {
  margin: 0;
  font-size: 15px;
  font-weight: 800;
  color: #102a43;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.staff-spec {
  font-size: 12px;
  color: #627d98;
  font-weight: 700;
}

.card-meta {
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
  padding: 4px 8px;
}

.card-schedule {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 12px;
}

.schedule-label {
  color: #486581;
  font-weight: 800;
}

.schedule-days {
  color: #0e7c86;
  font-weight: 700;
}

.card-services {
  font-size: 12px;
  color: #486581;
  font-weight: 700;
}

@media (max-width: 640px) {
  .staff-grid {
    grid-template-columns: 1fr;
  }
}
</style>
