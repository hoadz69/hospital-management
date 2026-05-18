<script setup lang="ts">
import { ref, computed } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService, ServiceCategory, ServiceStatus } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const searchQuery = ref("");
const filterCategory = ref<ServiceCategory | "all">("all");
const showForm = ref(false);
const editingService = ref<ClinicService | null>(null);

const mockServices: ClinicService[] = [
  {
    id: "svc-001",
    tenantId: mockTenant.id,
    name: "Kham tong quat",
    category: "general",
    description: "Kham suc khoe tong quat dinh ky, do huyet ap, xet nghiem co ban.",
    duration: 30,
    price: 350000,
    currency: "VND",
    status: "active",
    createdAt: "2026-01-15T08:00:00Z",
    updatedAt: "2026-03-10T10:00:00Z"
  },
  {
    id: "svc-002",
    tenantId: mockTenant.id,
    name: "Nha khoa - Lay cao rang",
    category: "dental",
    description: "Lay cao rang sieu am, danh bong men rang.",
    duration: 45,
    price: 250000,
    currency: "VND",
    status: "active",
    createdAt: "2026-01-20T08:00:00Z",
    updatedAt: "2026-04-01T09:00:00Z"
  },
  {
    id: "svc-003",
    tenantId: mockTenant.id,
    name: "Tu van dinh duong",
    category: "nutrition",
    description: "Tu van che do an, lap thuc don theo tinh trang suc khoe.",
    duration: 40,
    price: 200000,
    currency: "VND",
    status: "active",
    createdAt: "2026-02-01T08:00:00Z",
    updatedAt: "2026-04-15T11:00:00Z"
  },
  {
    id: "svc-004",
    tenantId: mockTenant.id,
    name: "Vat ly tri lieu",
    category: "rehabilitation",
    description: "Phuc hoi chuc nang, tri lieu van dong, dien xung.",
    duration: 60,
    price: 450000,
    currency: "VND",
    status: "draft",
    createdAt: "2026-03-01T08:00:00Z",
    updatedAt: "2026-05-01T08:00:00Z"
  },
  {
    id: "svc-005",
    tenantId: mockTenant.id,
    name: "Xet nghiem mau",
    category: "laboratory",
    description: "Xet nghiem cong thuc mau, duong huyet, mo mau, chuc nang gan than.",
    duration: 15,
    price: 180000,
    currency: "VND",
    status: "inactive",
    createdAt: "2026-01-10T08:00:00Z",
    updatedAt: "2026-02-20T08:00:00Z"
  }
];

const services = ref<ClinicService[]>(mockServices);

const categories: { value: ServiceCategory | "all"; label: string }[] = [
  { value: "all", label: "Tat ca" },
  { value: "general", label: "Tong quat" },
  { value: "specialist", label: "Chuyen khoa" },
  { value: "dental", label: "Nha khoa" },
  { value: "dermatology", label: "Da lieu" },
  { value: "nutrition", label: "Dinh duong" },
  { value: "rehabilitation", label: "Phuc hoi" },
  { value: "laboratory", label: "Xet nghiem" },
  { value: "imaging", label: "Chan doan hinh anh" },
  { value: "other", label: "Khac" }
];

const filteredServices = computed(() => {
  let result = services.value;
  if (filterCategory.value !== "all") {
    result = result.filter((s) => s.category === filterCategory.value);
  }
  if (searchQuery.value.trim()) {
    const q = searchQuery.value.toLowerCase();
    result = result.filter(
      (s) => s.name.toLowerCase().includes(q) || s.description.toLowerCase().includes(q)
    );
  }
  return result;
});

function statusTone(status: ServiceStatus): PillTone {
  if (status === "active") return "success";
  if (status === "draft") return "warning";
  return "neutral";
}

function statusLabel(status: ServiceStatus): string {
  if (status === "active") return "Hoat dong";
  if (status === "draft") return "Nhap";
  return "Ngung";
}

function categoryLabel(cat: ServiceCategory): string {
  return categories.find((c) => c.value === cat)?.label ?? cat;
}

function formatPrice(price: number, currency: string): string {
  return new Intl.NumberFormat("vi-VN", { style: "currency", currency }).format(price);
}

function openCreate() {
  editingService.value = null;
  showForm.value = true;
}

function openEdit(service: ClinicService) {
  editingService.value = { ...service };
  showForm.value = true;
}

function toggleStatus(service: ClinicService) {
  const next: ServiceStatus = service.status === "active" ? "inactive" : "active";
  service.status = next;
  service.updatedAt = new Date().toISOString();
}

function closeForm() {
  showForm.value = false;
  editingService.value = null;
}
</script>

<template>
  <div class="services-page">
    <StatePanel v-if="loading" title="Dang tai danh sach dich vu..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <div class="toolbar">
        <input
          v-model="searchQuery"
          type="search"
          class="search-input"
          placeholder="Tim dich vu..."
          aria-label="Tim kiem dich vu"
        />
        <select v-model="filterCategory" class="filter-select" aria-label="Loc theo danh muc">
          <option v-for="cat in categories" :key="cat.value" :value="cat.value">
            {{ cat.label }}
          </option>
        </select>
        <AppButton label="Them dich vu" @click="openCreate" />
      </div>

      <EmptyState
        v-if="filteredServices.length === 0"
        label="Khong co dich vu nao"
        helper="Chua co dich vu phu hop voi bo loc hien tai."
      />

      <div v-else class="services-grid">
        <article v-for="svc in filteredServices" :key="svc.id" class="service-card">
          <div class="card-header">
            <h3 class="service-name">{{ svc.name }}</h3>
            <StatusPill :label="statusLabel(svc.status)" :tone="statusTone(svc.status)" />
          </div>
          <p class="service-desc">{{ svc.description }}</p>
          <div class="card-meta">
            <span class="meta-item">{{ categoryLabel(svc.category) }}</span>
            <span class="meta-item">{{ svc.duration }} phut</span>
            <span class="meta-item meta-price">{{ formatPrice(svc.price, svc.currency) }}</span>
          </div>
          <div class="card-actions">
            <AppButton label="Sua" @click="openEdit(svc)" />
            <AppButton
              :label="svc.status === 'active' ? 'Ngung' : 'Kich hoat'"
              @click="toggleStatus(svc)"
            />
          </div>
        </article>
      </div>
    </template>
  </div>
</template>

<style scoped>
.services-page {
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

.services-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 16px;
}

.service-card {
  display: grid;
  gap: 12px;
  border: 1px solid #d9e2ec;
  border-radius: 10px;
  padding: 18px;
  background: #ffffff;
}

.card-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.service-name {
  margin: 0;
  font-size: 15px;
  font-weight: 800;
  color: #102a43;
}

.service-desc {
  margin: 0;
  font-size: 13px;
  color: #486581;
  line-height: 1.5;
}

.card-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.meta-item {
  font-size: 12px;
  font-weight: 700;
  color: #627d98;
  background: #f0f4f8;
  border-radius: 6px;
  padding: 4px 8px;
}

.meta-price {
  color: #0e7c86;
  background: #e6fffa;
}

.card-actions {
  display: flex;
  gap: 8px;
}

@media (max-width: 640px) {
  .services-grid {
    grid-template-columns: 1fr;
  }
}
</style>
