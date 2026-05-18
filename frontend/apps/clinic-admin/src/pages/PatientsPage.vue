<script setup lang="ts">
import { ref, computed } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { Patient, PatientStatus, PatientGender } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const searchQuery = ref("");
const filterStatus = ref<PatientStatus | "all">("all");

const mockPatients: Patient[] = [
  {
    id: "pat-001",
    tenantId: mockTenant.id,
    fullName: "Nguyen Minh Anh",
    gender: "female",
    dateOfBirth: "1990-03-15",
    phone: "0901234567",
    email: "minhanh@email.com",
    address: "123 Nguyen Hue, Q1, TP.HCM",
    status: "active",
    medicalNotes: [
      { id: "note-1", date: "2026-05-18", staffName: "BS. Nguyen Thanh Lan", content: "Kham tong quat dinh ky, chi so binh thuong." }
    ],
    lastVisit: "2026-05-18",
    totalVisits: 8,
    createdAt: "2025-06-10T08:00:00Z",
    updatedAt: "2026-05-18T09:00:00Z"
  },
  {
    id: "pat-002",
    tenantId: mockTenant.id,
    fullName: "Tran Quoc Bao",
    gender: "male",
    dateOfBirth: "1985-07-22",
    phone: "0912345678",
    email: "quocbao@email.com",
    address: "45 Le Loi, Q3, TP.HCM",
    status: "active",
    medicalNotes: [
      { id: "note-2", date: "2026-05-10", staffName: "BS. Tran Quoc Huy", content: "Tai kham tim mach, huyet ap on dinh." }
    ],
    lastVisit: "2026-05-10",
    totalVisits: 12,
    createdAt: "2024-11-01T08:00:00Z",
    updatedAt: "2026-05-10T10:00:00Z"
  },
  {
    id: "pat-003",
    tenantId: mockTenant.id,
    fullName: "Le Hoang Yen",
    gender: "female",
    dateOfBirth: "1995-12-01",
    phone: "0923456789",
    email: "hoangyen@email.com",
    address: "78 Tran Hung Dao, Q5, TP.HCM",
    status: "active",
    medicalNotes: [],
    lastVisit: "2026-04-20",
    totalVisits: 3,
    createdAt: "2026-02-15T08:00:00Z",
    updatedAt: "2026-04-20T11:00:00Z"
  },
  {
    id: "pat-004",
    tenantId: mockTenant.id,
    fullName: "Pham Van Duc",
    gender: "male",
    dateOfBirth: "1978-09-30",
    phone: "0934567890",
    email: "vanduc@email.com",
    address: "12 Hai Ba Trung, Q1, TP.HCM",
    status: "inactive",
    medicalNotes: [
      { id: "note-3", date: "2025-12-15", staffName: "BS. Nguyen Thanh Lan", content: "Benh nhan khong tai kham theo hen." }
    ],
    lastVisit: "2025-12-15",
    totalVisits: 5,
    createdAt: "2025-03-01T08:00:00Z",
    updatedAt: "2025-12-15T08:00:00Z"
  },
  {
    id: "pat-005",
    tenantId: mockTenant.id,
    fullName: "Vo Thi Hoa",
    gender: "female",
    dateOfBirth: "2000-01-20",
    phone: "0945678901",
    email: "thihoa@email.com",
    address: "56 Vo Van Tan, Q3, TP.HCM",
    status: "active",
    medicalNotes: [],
    lastVisit: null,
    totalVisits: 0,
    createdAt: "2026-05-17T08:00:00Z",
    updatedAt: "2026-05-17T08:00:00Z"
  }
];

const patients = ref<Patient[]>(mockPatients);

const filteredPatients = computed(() => {
  let result = patients.value;
  if (filterStatus.value !== "all") {
    result = result.filter((p) => p.status === filterStatus.value);
  }
  if (searchQuery.value.trim()) {
    const q = searchQuery.value.toLowerCase();
    result = result.filter(
      (p) =>
        p.fullName.toLowerCase().includes(q) ||
        p.phone.includes(q) ||
        p.email.toLowerCase().includes(q)
    );
  }
  return result;
});

function statusTone(status: PatientStatus): PillTone {
  return status === "active" ? "success" : "neutral";
}

function statusLabel(status: PatientStatus): string {
  return status === "active" ? "Dang theo doi" : "Ngung theo doi";
}

function genderLabel(gender: PatientGender): string {
  if (gender === "male") return "Nam";
  if (gender === "female") return "Nu";
  return "Khac";
}

function formatDate(date: string | null): string {
  if (!date) return "Chua kham";
  return new Date(date).toLocaleDateString("vi-VN");
}
</script>

<template>
  <div class="patients-page">
    <StatePanel v-if="loading" title="Dang tai danh sach benh nhan..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <div class="toolbar">
        <input
          v-model="searchQuery"
          type="search"
          class="search-input"
          placeholder="Tim benh nhan (ten, SDT, email)..."
          aria-label="Tim kiem benh nhan"
        />
        <select v-model="filterStatus" class="filter-select" aria-label="Loc theo trang thai">
          <option value="all">Tat ca</option>
          <option value="active">Dang theo doi</option>
          <option value="inactive">Ngung theo doi</option>
        </select>
        <AppButton label="Them benh nhan" @click="() => {}" />
      </div>

      <EmptyState
        v-if="filteredPatients.length === 0"
        label="Khong co benh nhan nao"
        helper="Chua co benh nhan phu hop voi bo loc hien tai."
      />

      <div v-else class="patients-grid">
        <article v-for="pat in filteredPatients" :key="pat.id" class="patient-card">
          <div class="card-header">
            <div class="avatar-placeholder" aria-hidden="true">
              {{ pat.fullName.charAt(0) }}
            </div>
            <div class="header-info">
              <h3 class="patient-name">{{ pat.fullName }}</h3>
              <span class="patient-dob">{{ genderLabel(pat.gender) }} - {{ formatDate(pat.dateOfBirth) }}</span>
            </div>
            <StatusPill :label="statusLabel(pat.status)" :tone="statusTone(pat.status)" />
          </div>
          <div class="card-meta">
            <span class="meta-item">{{ pat.phone }}</span>
            <span class="meta-item">{{ pat.email }}</span>
          </div>
          <div class="card-stats">
            <span class="stat">Lan kham cuoi: <strong>{{ formatDate(pat.lastVisit) }}</strong></span>
            <span class="stat">Tong luot kham: <strong>{{ pat.totalVisits }}</strong></span>
          </div>
          <div v-if="pat.medicalNotes.length > 0" class="card-notes">
            <span class="notes-label">Ghi chu gan nhat:</span>
            <p class="note-content">{{ pat.medicalNotes[0].content }}</p>
          </div>
        </article>
      </div>
    </template>
  </div>
</template>

<style scoped>
.patients-page {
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
  flex: 1 1 220px;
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

.patients-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(340px, 1fr));
  gap: 16px;
}

.patient-card {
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
  background: #3ebd93;
  color: #ffffff;
  font-weight: 900;
  font-size: 16px;
}

.header-info {
  min-width: 0;
}

.patient-name {
  margin: 0;
  font-size: 15px;
  font-weight: 800;
  color: #102a43;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.patient-dob {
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

.card-stats {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
}

.stat {
  font-size: 12px;
  color: #486581;
}

.stat strong {
  color: #102a43;
}

.card-notes {
  border-top: 1px solid #f0f4f8;
  padding-top: 10px;
}

.notes-label {
  font-size: 11px;
  font-weight: 800;
  color: #486581;
  text-transform: uppercase;
}

.note-content {
  margin: 4px 0 0;
  font-size: 12px;
  color: #627d98;
  line-height: 1.5;
}

@media (max-width: 640px) {
  .patients-grid {
    grid-template-columns: 1fr;
  }
}
</style>
