<script setup lang="ts">
import { ref, computed, onMounted } from "vue";
import type { ClinicService, ServiceCategory, ServiceStatus, UpsertServiceRequest } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel, EmptyState } from "@clinic-saas/ui";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const searchQuery = ref("");
const filterCategory = ref<ServiceCategory | "all">("all");
const showForm = ref(false);
const editingService = ref<ClinicService | null>(null);
const savingService = ref(false);
const formMessage = ref("");
const formDraft = ref<UpsertServiceRequest>({
  name: "",
  category: "general",
  description: "",
  duration: 30,
  price: 0,
  currency: "VND",
  status: "active"
});

const services = ref<ClinicService[]>([]);

const dataSourceLabel = computed(() => dataSource.value === "api" ? "API-backed" : "Mock fallback");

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
  formMessage.value = "";
  formDraft.value = {
    name: "",
    category: "general",
    description: "",
    duration: 30,
    price: 0,
    currency: "VND",
    status: "active"
  };
  showForm.value = true;
}

function openEdit(service: ClinicService) {
  editingService.value = { ...service };
  formMessage.value = "";
  formDraft.value = {
    name: service.name,
    category: service.category,
    description: service.description,
    duration: service.duration,
    price: service.price,
    currency: service.currency,
    status: service.status
  };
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
  formMessage.value = "";
}

async function saveService() {
  const name = formDraft.value.name.trim();
  if (!name) {
    formMessage.value = "Ten dich vu la bat buoc.";
    return;
  }

  savingService.value = true;
  formMessage.value = "";
  try {
    const saved = editingService.value
      ? await clinicOperationsClient.updateService(editingService.value.id, { ...formDraft.value, name })
      : await clinicOperationsClient.createService({ ...formDraft.value, name });
    services.value = editingService.value
      ? services.value.map((item) => item.id === saved.id ? saved : item)
      : [saved, ...services.value];
    closeForm();
  } catch (error) {
    formMessage.value = error instanceof Error ? error.message : "Khong luu duoc dich vu.";
  } finally {
    savingService.value = false;
  }
}

async function loadServices() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.listServices();
    services.value = result.items;
    dataSource.value = result.source;
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Khong tai duoc danh sach dich vu.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadServices);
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
        <StatusPill :label="dataSourceLabel" tone="info" />
      </div>

      <form v-if="showForm" class="service-form" @submit.prevent="saveService">
        <div class="form-header">
          <div>
            <h2>{{ editingService ? "Sua dich vu" : "Them dich vu" }}</h2>
            <p>
              {{ editingService ? "Cap nhat thong tin hien thi trong danh sach dich vu." : "Them dich vu moi vao danh muc phong kham." }}
            </p>
          </div>
          <StatusPill :label="dataSourceLabel" tone="info" />
        </div>
        <StatePanel v-if="formMessage" :title="formMessage" tone="danger" />
        <div class="form-grid">
          <label class="field">
            <span>Ten dich vu</span>
            <input v-model="formDraft.name" type="text" required />
          </label>
          <label class="field">
            <span>Danh muc</span>
            <select v-model="formDraft.category">
              <option v-for="cat in categories.filter((c) => c.value !== 'all')" :key="cat.value" :value="cat.value">
                {{ cat.label }}
              </option>
            </select>
          </label>
          <label class="field">
            <span>Thoi luong phut</span>
            <input v-model.number="formDraft.duration" type="number" min="1" required />
          </label>
          <label class="field">
            <span>Gia</span>
            <input v-model.number="formDraft.price" type="number" min="0" required />
          </label>
          <label class="field field-wide">
            <span>Mo ta</span>
            <textarea v-model="formDraft.description" rows="3" />
          </label>
        </div>
        <div class="form-actions">
          <AppButton label="Huy" variant="secondary" :disabled="savingService" @click="closeForm" />
          <AppButton :label="editingService ? 'Luu dich vu' : 'Tao dich vu'" type="submit" :loading="savingService" />
        </div>
      </form>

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

.service-form {
  display: grid;
  gap: 16px;
  border: 1px solid #d9e2ec;
  border-radius: 10px;
  padding: 18px;
  background: #ffffff;
}

.form-header {
  display: flex;
  justify-content: space-between;
  gap: 16px;
}

.form-header h2 {
  margin: 0;
  font-size: 16px;
  color: #102a43;
}

.form-header p {
  margin: 6px 0 0;
  font-size: 13px;
  color: #486581;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.field {
  display: grid;
  gap: 6px;
  font-size: 12px;
  font-weight: 800;
  color: #486581;
}

.field input,
.field select,
.field textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 9px 10px;
  font: inherit;
  font-size: 13px;
  color: #102a43;
  background: #ffffff;
}

.field textarea {
  resize: vertical;
}

.field-wide {
  grid-column: 1 / -1;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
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

  .form-header,
  .form-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
