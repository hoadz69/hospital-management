<script setup lang="ts">
import { ref, computed, onMounted } from "vue";
import type { Patient, PatientStatus, PatientGender } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const searchQuery = ref("");
const filterStatus = ref<PatientStatus | "all">("all");

const patients = ref<Patient[]>([]);
const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");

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

async function loadPatients() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listPatients();
    patients.value = result.items;
    dataSource.value = result.source;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach benh nhan.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadPatients);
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
        <StatusPill :label="dataSourceLabel" tone="info" />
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
