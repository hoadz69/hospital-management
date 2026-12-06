<script setup lang="ts">
// Trang chính Owner Admin Tenant Slice. Bám frame Figma `V2 - Owner Admin Tenant Operations`.
// Trách nhiệm:
//  - Load list tenant qua tenantClient (real hoặc mock fallback).
//  - Quản lý filter theo status/plan/domain/module và metric tổng hợp.
//  - Mở drawer detail và cho phép cập nhật trạng thái suspend/activate.
//  - Hiển thị placeholder cho conflict 409 và CTA mở wizard tạo tenant ở footer page.
import type { DomainDnsSslState, TenantDetail, TenantStatus, TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel } from "@clinic-saas/ui";
import { computed, onMounted, reactive, ref } from "vue";
import TenantDetailDrawer from "../components/TenantDetailDrawer.vue";
import TenantFilterBar, { type TenantFilters } from "../components/TenantFilterBar.vue";
import TenantTable from "../components/TenantTable.vue";
import { buildOwnerTenantListCsv, buildOwnerTenantListExportFileName } from "../components/tenantListExportModel";
import { tenantClient } from "../services/tenantClient";

const tenants = ref<TenantSummary[]>([]);
const selectedTenant = ref<TenantDetail | undefined>();
const selectedTenantId = ref<string | undefined>();
const selectedDomainStates = ref<DomainDnsSslState[]>([]);
const loading = ref(false);
const detailLoading = ref(false);
const domainOperationsLoading = ref(false);
const drawerOpen = ref(false);
const error = ref<string | null>(null);
const domainOperationsError = ref<string | null>(null);
const exportStatus = ref<string | null>(null);
const retryingDomainId = ref<string | null>(null);

const filters = reactive<TenantFilters>({
  status: "all",
  plan: "all",
  domainStatus: "all",
  moduleCode: "all"
});

const filteredTenants = computed(() =>
  tenants.value.filter((tenant) => {
    const statusMatch = filters.status === "all" || tenant.status === filters.status;
    const planMatch = filters.plan === "all" || tenant.planCode === filters.plan;
    const domainMatch = filters.domainStatus === "all" || tenant.domainStatus === filters.domainStatus;
    const moduleMatch = filters.moduleCode === "all" || tenant.moduleCodes.includes(filters.moduleCode);

    return statusMatch && planMatch && domainMatch && moduleMatch;
  })
);

const activeCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Active").length);
const verifiedDomains = computed(() => tenants.value.filter((tenant) => tenant.domainStatus === "verified").length);
const suspendedCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Suspended").length);
const supportCount = computed(() =>
  tenants.value.filter((tenant) => tenant.domainStatus === "failed" || tenant.status === "Draft").length
);

const isEmpty = computed(() => !loading.value && !error.value && tenants.value.length === 0);
const isFiltered = computed(
  () =>
    filters.status !== "all" ||
    filters.plan !== "all" ||
    filters.domainStatus !== "all" ||
    filters.moduleCode !== "all"
);
const isFilterEmpty = computed(
  () => !loading.value && !error.value && tenants.value.length > 0 && filteredTenants.value.length === 0 && isFiltered.value
);

function resetFilters() {
  filters.status = "all";
  filters.plan = "all";
  filters.domainStatus = "all";
  filters.moduleCode = "all";
  exportStatus.value = null;
}

function downloadTextFile(fileName: string, content: string, mimeType: string) {
  const blob = new Blob([content], { type: mimeType });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

function exportFilteredTenants() {
  const rows = filteredTenants.value;

  if (rows.length === 0) {
    exportStatus.value = "Không có phòng khám phù hợp để xuất tệp.";
    return;
  }

  const fileName = buildOwnerTenantListExportFileName();
  const csv = buildOwnerTenantListCsv(rows);
  downloadTextFile(fileName, csv, "text/csv;charset=utf-8");
  exportStatus.value = `Đã xuất ${rows.length} phòng khám đang hiển thị vào tệp ${fileName}.`;
}

async function loadTenants() {
  loading.value = true;
  error.value = null;

  try {
    tenants.value = await tenantClient.listTenants();
  } catch (loadError) {
    error.value = loadError instanceof Error ? loadError.message : "Không tải được danh sách phòng khám.";
  } finally {
    loading.value = false;
  }
}

async function selectTenant(tenantId: string) {
  selectedTenantId.value = tenantId;
  drawerOpen.value = true;
  detailLoading.value = true;
  selectedDomainStates.value = [];
  domainOperationsError.value = null;

  try {
    selectedTenant.value = await tenantClient.getTenant(tenantId);
    await loadSelectedTenantDomainStates(tenantId);
  } catch (loadError) {
    error.value = loadError instanceof Error ? loadError.message : "Không tải được hồ sơ phòng khám.";
  } finally {
    detailLoading.value = false;
  }
}

async function loadSelectedTenantDomainStates(tenantId: string) {
  domainOperationsLoading.value = true;
  domainOperationsError.value = null;

  try {
    selectedDomainStates.value = await tenantClient.listTenantDomainDnsSslStates(tenantId);
  } catch (loadError) {
    selectedDomainStates.value = [];
    domainOperationsError.value =
      loadError instanceof Error ? loadError.message : "Không tải được trạng thái DNS/SSL từ hệ thống tên miền.";
  } finally {
    domainOperationsLoading.value = false;
  }
}

function upsertSelectedDomainState(nextState: DomainDnsSslState) {
  const exists = selectedDomainStates.value.some((item) => item.domainId === nextState.domainId);
  selectedDomainStates.value = exists
    ? selectedDomainStates.value.map((item) => (item.domainId === nextState.domainId ? nextState : item))
    : [...selectedDomainStates.value, nextState];
}

async function retrySelectedDomainDns(domainId: string) {
  if (!selectedTenant.value) {
    return;
  }

  retryingDomainId.value = domainId;
  domainOperationsError.value = null;

  try {
    const nextState = await tenantClient.retryTenantDomainDns(selectedTenant.value.id, domainId);
    upsertSelectedDomainState(nextState);
  } catch (retryError) {
    domainOperationsError.value =
      retryError instanceof Error ? retryError.message : "Không gửi được yêu cầu xác minh lại DNS.";
  } finally {
    retryingDomainId.value = null;
  }
}

async function updateStatus(status: TenantStatus) {
  if (!selectedTenant.value) {
    return;
  }

  detailLoading.value = true;

  try {
    selectedTenant.value = await tenantClient.updateTenantStatus(selectedTenant.value.id, { status });
    tenants.value = tenants.value.map((tenant) =>
      tenant.id === selectedTenant.value?.id ? { ...tenant, status } : tenant
    );
  } catch (updateError) {
    error.value = updateError instanceof Error ? updateError.message : "Không cập nhật được trạng thái phòng khám.";
  } finally {
    detailLoading.value = false;
  }
}

onMounted(loadTenants);
</script>

<template>
  <div class="clinics-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Danh mục phòng khám</p>
        <h2>Danh sách phòng khám</h2>
      </div>
      <div class="heading-actions">
        <AppButton
          label="Tải lại"
          variant="secondary"
          :disabled="loading"
          :loading="loading"
          @click="loadTenants"
        />
      </div>
    </section>

    <div class="metrics-grid">
      <KPITile label="Phòng khám đang hoạt động" :value="activeCount" meta="Phòng khám đang vận hành" tone="success" />
      <KPITile label="Tên miền đã xác minh" :value="verifiedDomains" meta="DNS và routing đã sẵn sàng" tone="info" />
      <KPITile label="Đã tạm ngưng" :value="suspendedCount" meta="Cần rà soát vòng đời" tone="danger" />
      <KPITile label="Cần hỗ trợ" :value="supportCount" meta="Bản nháp hoặc tên miền lỗi" tone="warning" />
    </div>

    <AppCard>
      <TenantFilterBar
        v-model="filters"
        :export-disabled="loading || filteredTenants.length === 0"
        @export="exportFilteredTenants"
        @reset="resetFilters"
      />
      <p v-if="exportStatus" class="export-status">{{ exportStatus }}</p>
    </AppCard>

    <AppCard :padded="false">
      <StatePanel v-if="error" class="table-state-panel" title="Không tải được danh sách phòng khám" :description="error" tone="danger">
        <template #action>
          <AppButton label="Thử lại" variant="secondary" @click="loadTenants" />
        </template>
      </StatePanel>

      <TenantTable
        v-else-if="!isEmpty && !isFilterEmpty"
        :loading="loading"
        :selected-tenant-id="selectedTenantId"
        :tenants="filteredTenants"
        @select="selectTenant"
      />

      <EmptyState
        v-else-if="isEmpty"
        class="clinics-empty-state"
        label="Chưa có phòng khám nào trong hệ thống."
        helper="Thêm phòng khám đầu tiên để bắt đầu vận hành nền tảng Clinic SaaS."
      >
        <template #action>
          <RouterLink to="/owner/tenants/onboard">
            <AppButton label="Thêm phòng khám đầu tiên" />
          </RouterLink>
        </template>
      </EmptyState>

      <EmptyState
        v-else-if="isFilterEmpty"
        class="clinics-empty-state clinics-empty-state--compact"
        tone="neutral"
        label="Không có phòng khám phù hợp"
        helper="Thử nới bộ lọc để xem lại danh sách phòng khám đang vận hành."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>
    </AppCard>

    <div class="footer-grid">
      <AppCard class="conflict-card" tone="muted">
        <div class="footer-card">
          <div class="footer-card-head">
            <strong>Kiểm tra trùng mã định danh hoặc tên miền</strong>
            <span class="status-tag">Mã 409</span>
          </div>
          <p>
            Khi khởi tạo phòng khám bị trùng mã định danh, tên miền hoặc email chủ sở hữu, hệ thống sẽ cảnh báo và giữ nguyên dữ liệu đã nhập.
            Con trỏ sẽ tự động di chuyển đến trường dữ liệu cần điều chỉnh đầu tiên.
          </p>
        </div>
      </AppCard>

      <AppCard>
        <div class="footer-card">
          <div class="footer-card-head">
            <strong>Trình khởi tạo phòng khám 5 bước</strong>
            <span class="status-tag info">Sẵn sàng</span>
          </div>
          <p>5 bước: thông tin phòng khám, chọn gói dịch vụ, mẫu giao diện, tên miền và xác nhận kích hoạt.</p>
          <RouterLink to="/owner/tenants/onboard" class="footer-cta">
            <AppButton label="Mở trình khởi tạo phòng khám" />
          </RouterLink>
        </div>
      </AppCard>
    </div>

    <TenantDetailDrawer
      :open="drawerOpen"
      :tenant="selectedTenant"
      :loading="detailLoading"
      :domain-states="selectedDomainStates"
      :domain-operations-loading="domainOperationsLoading"
      :domain-operations-error="domainOperationsError"
      :retrying-domain-id="retryingDomainId"
      @close="drawerOpen = false"
      @update-status="updateStatus"
      @retry-domain-dns="retrySelectedDomainDns"
    />
  </div>
</template>

<style scoped>
.clinics-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading,
.heading-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.page-heading {
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-brand-accent) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2 {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.page-heading h2 {
  max-width: 100%;
  overflow-wrap: anywhere;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.metrics-grid :deep(.kpi-tile) {
  min-height: 104px;
  gap: var(--space-1);
  padding: var(--space-4);
  border-color: color-mix(in srgb, var(--color-border-subtle) 82%, var(--color-brand-primary));
  box-shadow: 0 8px 18px color-mix(in srgb, var(--color-text-primary) 6%, transparent);
}

.metrics-grid :deep(.kpi-tile__label) {
  max-width: 168px;
  font-size: 11px;
  font-weight: 800;
  line-height: 15px;
}

.metrics-grid :deep(.kpi-tile__value) {
  margin-top: var(--space-1);
  font-size: 30px;
  line-height: 34px;
}

.metrics-grid :deep(.kpi-tile__footer) {
  align-items: flex-start;
}

.metrics-grid :deep(.kpi-tile__meta) {
  font-size: 12px;
  line-height: 16px;
}

.table-state-panel.table-state-panel {
  border: 0;
  border-bottom: 1px solid color-mix(in srgb, var(--color-status-danger) 24%, var(--color-border-subtle));
  border-radius: 0;
}

.export-status {
  margin: var(--space-3) 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.clinics-empty-state {
  border: 0;
  border-radius: 0;
  padding: var(--space-8) var(--space-5);
  box-shadow: none;
}

.clinics-empty-state :deep(.empty-state__icon) {
  width: 72px;
  height: 72px;
}

.clinics-empty-state :deep(.empty-state__icon span) {
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background:
    linear-gradient(var(--empty-color, var(--color-brand-primary)), var(--empty-color, var(--color-brand-primary))) 8px 10px / 18px 2px no-repeat,
    linear-gradient(var(--empty-color, var(--color-brand-primary)), var(--empty-color, var(--color-brand-primary))) 8px 18px / 14px 2px no-repeat,
    transparent;
}

.clinics-empty-state--compact {
  padding: var(--space-7) var(--space-5);
}

.footer-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
  gap: var(--space-4);
}

.footer-card {
  display: grid;
  gap: 10px;
  min-height: 132px;
  align-content: start;
}

.footer-card p {
  margin: 0;
  color: var(--color-text-secondary);
}

.footer-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.footer-card-head strong {
  color: var(--color-text-primary);
}

.conflict-card {
  border-color: color-mix(in srgb, var(--color-status-warning) 26%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-warning) 7%, var(--color-surface-elevated));
  box-shadow: none;
}

.conflict-card .footer-card {
  gap: var(--space-2);
}

.conflict-card .status-tag {
  background: color-mix(in srgb, var(--color-status-warning) 14%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.status-tag {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: var(--space-1) var(--space-3);
  background: color-mix(in srgb, var(--color-status-danger) 12%, var(--color-surface-elevated));
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 800;
}

.status-tag.info {
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-accent);
}

.footer-cta {
  display: inline-block;
  text-decoration: none;
}

@media (max-width: 980px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .footer-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .page-heading,
  .heading-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .metrics-grid {
    grid-template-columns: 1fr;
  }

  .page-heading {
    gap: var(--space-3);
  }

  .heading-actions {
    display: grid;
    grid-template-columns: 1fr;
  }

  .heading-actions :deep(.app-button) {
    width: 100%;
  }
}
</style>
