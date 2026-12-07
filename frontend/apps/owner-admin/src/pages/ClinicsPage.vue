<script setup lang="ts">
// Trang Quản lý danh sách phòng khám cho Quản trị viên Nền tảng.
import type { DomainDnsSslState, TenantDetail, TenantStatus, TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel } from "@clinic-saas/ui";
import { RefreshCw } from "lucide-vue-next";
import { computed, onMounted, reactive, ref } from "vue";
import TenantDetailDrawer from "../components/TenantDetailDrawer.vue";
import TenantFilterBar, { type TenantFilters } from "../components/TenantFilterBar.vue";
import TenantTable from "../components/TenantTable.vue";
import {
  buildLocalizedOwnerTenantListCsv,
  buildOwnerTenantListExportFileName
} from "../components/tenantListExportModel";
import { formatFriendlyApiError, hasTenantModule, resolveTenantModules } from "../services/labels";
import {
  cacheTenantDetail,
  getCachedTenantDetail,
  hydrateTenantSummaries,
  mergeTenantDetailIntoList,
  tenantClient
} from "../services/tenantClient";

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
    const moduleMatch =
      filters.moduleCode === "all" || hasTenantModule(resolveTenantModules(tenant), filters.moduleCode);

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
  const csv = buildLocalizedOwnerTenantListCsv(rows);
  downloadTextFile(fileName, csv, "text/csv;charset=utf-8");
  exportStatus.value = `Đã xuất ${rows.length} phòng khám đang hiển thị vào tệp ${fileName}.`;
}

let hydrateRunId = 0;

async function loadTenants() {
  loading.value = true;
  error.value = null;
  const runId = ++hydrateRunId;

  try {
    const summaries = await tenantClient.listTenants();
    tenants.value = summaries;
    loading.value = false;

    // Bổ sung tên miền, trạng thái DNS và danh sách tính năng thật từ hồ sơ chi tiết để Bảng & Drawer khớp 100%.
    void hydrateTenantSummaries(summaries, (updated) => {
      if (runId === hydrateRunId) {
        tenants.value = updated;
      }
    });
  } catch (loadError) {
    error.value = formatFriendlyApiError(loadError, "Không tải được danh sách phòng khám.");
    loading.value = false;
  }
}

async function selectTenant(tenantId: string) {
  selectedTenantId.value = tenantId;
  drawerOpen.value = true;
  selectedDomainStates.value = [];
  domainOperationsError.value = null;

  const cached = getCachedTenantDetail(tenantId);
  if (cached) {
    selectedTenant.value = cached;
    tenants.value = mergeTenantDetailIntoList(tenants.value, cached);
    detailLoading.value = false;
  } else {
    detailLoading.value = true;
  }

  try {
    // Hiển thị trực tiếp trạng thái tên miền từ hồ sơ phòng khám để tránh gọi dư endpoint gây lỗi 403.
    const detail = await tenantClient.getTenant(tenantId);
    cacheTenantDetail(detail);
    if (selectedTenantId.value === tenantId) {
      selectedTenant.value = detail;
    }
    tenants.value = mergeTenantDetailIntoList(tenants.value, detail);
  } catch (loadError) {
    if (!cached) {
      error.value = formatFriendlyApiError(loadError, "Không tải được hồ sơ phòng khám.");
    }
  } finally {
    detailLoading.value = false;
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
    domainOperationsError.value = formatFriendlyApiError(
      retryError,
      "Chưa thể gửi yêu cầu xác minh lại DNS lúc này. Vui lòng thử lại sau."
    );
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
    const updated = await tenantClient.updateTenantStatus(selectedTenant.value.id, { status });
    selectedTenant.value = updated;
    tenants.value = mergeTenantDetailIntoList(tenants.value, updated);
  } catch (updateError) {
    error.value = formatFriendlyApiError(updateError, "Không cập nhật được trạng thái phòng khám.");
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
        >
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </section>

    <div class="metrics-grid">
      <KPITile label="Phòng khám đang hoạt động" :value="activeCount" meta="Phòng khám đang vận hành" tone="success" />
      <KPITile label="Tên miền đã xác minh" :value="verifiedDomains" meta="DNS và tên miền đã sẵn sàng" tone="info" />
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
        helper="Thêm phòng khám đầu tiên để bắt đầu vận hành nền tảng ClinicOS."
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
            <span class="status-tag">Bảo vệ dữ liệu</span>
          </div>
          <p>
            Khi khởi tạo phòng khám bị trùng mã định danh, tên miền hoặc email chủ sở hữu, hệ thống sẽ cảnh báo và giữ nguyên dữ liệu đã nhập
            để bạn điều chỉnh ngay mà không cần điền lại.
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
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-5);
  min-width: 0;
  max-width: 100%;
}

.clinics-page :deep(.app-card) {
  min-width: 0;
  max-width: 100%;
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
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), rgba(240, 253, 250, 0.5) 48%, transparent),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2 {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.page-heading h2 {
  max-width: 100%;
  overflow-wrap: anywhere;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 700;
  line-height: 32px;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
  min-width: 0;
}

.metrics-grid :deep(.kpi-tile) {
  min-height: 104px;
  gap: var(--space-1);
  padding: var(--space-4);
}

.table-state-panel.table-state-panel {
  border: 0;
  border-bottom: 1px solid color-mix(in srgb, var(--color-status-danger) 24%, var(--color-border-subtle));
  border-radius: 0;
}

.export-status {
  margin: var(--space-3) 0 0;
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 600;
}

.clinics-empty-state {
  border: 0;
  border-radius: 0;
  padding: var(--space-8) var(--space-5);
  box-shadow: none;
}

.clinics-empty-state--compact {
  padding: var(--space-7) var(--space-5);
}

.footer-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
  gap: var(--space-4);
  min-width: 0;
}

.footer-card {
  display: grid;
  gap: 10px;
  min-height: 124px;
  align-content: start;
}

.footer-card p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.footer-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.footer-card-head strong {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 700;
}

.conflict-card {
  border-color: color-mix(in srgb, var(--color-status-warning) 26%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-warning) 7%, var(--color-surface-elevated));
  box-shadow: none;
}

.conflict-card .status-tag {
  background: color-mix(in srgb, var(--color-status-warning) 14%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.status-tag {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 4px 12px;
  background: color-mix(in srgb, var(--color-status-danger) 12%, var(--color-surface-elevated));
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 700;
}

.status-tag.info {
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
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

  .heading-actions {
    display: grid;
    grid-template-columns: 1fr;
  }

  .heading-actions :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
