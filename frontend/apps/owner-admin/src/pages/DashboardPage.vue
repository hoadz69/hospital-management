<script setup lang="ts">
// Trang Tổng quan vận hành Quản trị Nền tảng: hiển thị KPI đa phòng khám, biểu đồ doanh thu định kỳ và cảnh báo ưu tiên.
import type { TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { AlertTriangle, Building2, Globe, Plus, ShieldAlert } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import DomainDnsRetryState from "../components/DomainDnsRetryState.vue";
import SslPendingState from "../components/SslPendingState.vue";
import { formatDomainStatus, formatTenantStatus, formatVnd } from "../services/labels";
import { tenantClient } from "../services/tenantClient";

const tenants = ref<TenantSummary[]>([]);
const loading = ref(false);
const error = ref<string | null>(null);
const selectedRange = ref<"3m" | "6m" | "12m">("6m");

const totalCount = computed(() => tenants.value.length);
const activeCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Active").length);
const suspendedCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Suspended").length);
const supportCount = computed(() =>
  tenants.value.filter((tenant) => tenant.domainStatus === "failed" || tenant.status === "Draft").length
);
const domainPendingCount = computed(() => tenants.value.filter((tenant) => tenant.domainStatus === "pending").length);
const newTenantCount = computed(() => {
  const now = new Date();
  return tenants.value.filter((tenant) => {
    const createdAt = new Date(tenant.createdAt);
    return createdAt.getFullYear() === now.getFullYear() && createdAt.getMonth() === now.getMonth();
  }).length;
});
const estimatedMrr = computed(() =>
  tenants.value.reduce((total, tenant) => {
    if (tenant.status === "Archived") {
      return total;
    }

    const planPrice = tenant.planCode === "premium" ? 299 : tenant.planCode === "growth" ? 129 : 49;
    return total + planPrice;
  }, 0)
);
const activeRate = computed(() => {
  if (totalCount.value === 0) {
    return "0% tỷ lệ hoạt động";
  }

  return `${((activeCount.value / totalCount.value) * 100).toFixed(1)}% đang hoạt động`;
});
const recentTenants = computed(() =>
  [...tenants.value]
    .sort((left, right) => new Date(right.createdAt).getTime() - new Date(left.createdAt).getTime())
    .slice(0, 8)
);
const attentionItems = computed(() => [
  {
    key: "dns",
    icon: ShieldAlert,
    label: `${tenants.value.filter((tenant) => tenant.domainStatus === "failed").length} tên miền lỗi xác minh`,
    helper: "Cần rà soát lại bản ghi DNS",
    tone: "danger"
  },
  {
    key: "ssl",
    icon: Globe,
    label: `${domainPendingCount.value} tên miền đang chờ kích hoạt`,
    helper: "Theo dõi tiến trình xác minh DNS và cấp chứng chỉ SSL",
    tone: "warning"
  },
  {
    key: "clinic",
    icon: Building2,
    label: `${suspendedCount.value} phòng khám đang tạm ngưng`,
    helper: "Kiểm tra trạng thái vận hành và gia hạn gói",
    tone: "neutral"
  }
]);
const mrrBars = computed(() => {
  const base = Math.max(estimatedMrr.value, 1);
  if (selectedRange.value === "3m") {
    return [
      { label: "10/26", value: Math.round(base * 0.84) },
      { label: "11/26", value: Math.round(base * 0.92) },
      { label: "12/26", value: base }
    ];
  }

  return [
    { label: "07/26", value: Math.round(base * 0.58) },
    { label: "08/26", value: Math.round(base * 0.66) },
    { label: "09/26", value: Math.round(base * 0.75) },
    { label: "10/26", value: Math.round(base * 0.84) },
    { label: "11/26", value: Math.round(base * 0.92) },
    { label: "12/26", value: base }
  ];
});

function statusTone(status: TenantSummary["status"]) {
  if (status === "Active") {
    return "success";
  }

  if (status === "Suspended") {
    return "danger";
  }

  return "warning";
}

function formatCompactVnd(value: number) {
  const vnd = value < 10_000 ? Math.round(value * 25_000) : Math.round(value);
  if (vnd >= 1_000_000) {
    return `${(vnd / 1_000_000).toFixed(1).replace(".", ",")} tr`;
  }
  return formatVnd(value);
}

async function loadDashboard() {
  loading.value = true;
  error.value = null;

  try {
    tenants.value = await tenantClient.listTenants();
  } catch (loadError) {
    error.value = loadError instanceof Error ? loadError.message : "Không tải được dữ liệu tổng quan.";
  } finally {
    loading.value = false;
  }
}

onMounted(loadDashboard);
</script>

<template>
  <div class="dashboard-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị viên Nền tảng</p>
        <h2>Tổng quan vận hành đa phòng khám</h2>
        <p class="heading-copy">
          Theo dõi toàn bộ phòng khám trên hệ thống, doanh thu định kỳ hàng tháng và các cảnh báo tên miền cần xử lý.
        </p>
      </div>
      <RouterLink to="/owner/tenants/onboard">
        <AppButton label="Thêm phòng khám" pill>
          <template #icon>
            <Plus :size="16" :stroke-width="2.2" />
          </template>
        </AppButton>
      </RouterLink>
    </section>

    <div class="metrics-grid">
      <KPITile label="Tổng phòng khám" :value="totalCount" meta="Toàn bộ cơ sở trên nền tảng" tone="info" />
      <KPITile label="Đang hoạt động" :value="activeCount" :meta="activeRate" tone="success" />
      <KPITile label="Doanh thu định kỳ (MRR)" :value="formatVnd(estimatedMrr)" meta="Ước tính từ các gói đang hoạt động" tone="primary" />
      <KPITile label="Rủi ro rời bỏ" value="1,2%" meta="Mục tiêu dưới 2% mỗi quý" tone="warning" />
      <KPITile label="Phòng khám mới" :value="newTenantCount" meta="Đăng ký trong tháng hiện tại" tone="success" />
      <KPITile label="Tên miền chờ duyệt" :value="domainPendingCount" meta="Cần kiểm tra DNS & SSL" tone="warning" />
    </div>

    <StatePanel
      v-if="loading && tenants.length === 0"
      title="Đang tải dữ liệu tổng quan"
      description="Hệ thống đang đồng bộ danh sách phòng khám và các chỉ số vận hành."
      tone="loading"
      busy
    />

    <StatePanel v-else-if="error" title="Không tải được dữ liệu tổng quan" :description="error" tone="danger">
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadDashboard" />
      </template>
    </StatePanel>

    <EmptyState
      v-else-if="!loading && tenants.length === 0"
      label="Chưa có phòng khám nào trong hệ thống."
      helper="Thêm phòng khám đầu tiên để bắt đầu quản trị vận hành nền tảng."
    >
      <template #action>
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="Thêm phòng khám đầu tiên" />
        </RouterLink>
      </template>
    </EmptyState>

    <div v-else class="dashboard-grid">
      <AppCard class="chart-card">
        <div class="operations-header">
          <div>
            <h3>Tăng trưởng doanh thu định kỳ</h3>
            <p>{{ loading ? "Đang cập nhật dữ liệu..." : "Ước tính theo gói dịch vụ của các phòng khám đang hoạt động." }}</p>
          </div>
          <div class="range-toggle" aria-label="Khoảng thời gian thống kê">
            <button type="button" :class="{ active: selectedRange === '3m' }" @click="selectedRange = '3m'">3 tháng</button>
            <button type="button" :class="{ active: selectedRange === '6m' }" @click="selectedRange = '6m'">6 tháng</button>
            <button type="button" :class="{ active: selectedRange === '12m' }" @click="selectedRange = '12m'">12 tháng</button>
          </div>
        </div>

        <div class="mrr-chart" role="img" aria-label="Biểu đồ tăng trưởng doanh thu định kỳ">
          <div v-for="bar in mrrBars" :key="bar.label" class="mrr-bar">
            <span class="mrr-bar-value">{{ formatCompactVnd(bar.value) }}</span>
            <div
              class="mrr-bar-fill"
              :style="{ height: `${Math.max((bar.value / Math.max(estimatedMrr, 1)) * 78, 22)}%` }"
            />
            <small>{{ bar.label }}</small>
          </div>
        </div>
      </AppCard>

      <AppCard class="attention-card">
        <div class="operations-header">
          <div>
            <h3>Cảnh báo cần xử lý</h3>
            <p>Tên miền, vòng đời phòng khám và hàng đợi hỗ trợ.</p>
          </div>
          <span class="alert-count" :title="`${supportCount + domainPendingCount} mục cần chú ý`">
            <AlertTriangle :size="13" :stroke-width="2.2" aria-hidden="true" />
            {{ supportCount + domainPendingCount }}
          </span>
        </div>

        <div class="attention-list">
          <article v-for="item in attentionItems" :key="item.key" :class="['attention-item', item.tone]">
            <span class="attention-icon" aria-hidden="true">
              <component :is="item.icon" :size="17" :stroke-width="2" />
            </span>
            <div>
              <strong>{{ item.label }}</strong>
              <small>{{ item.helper }}</small>
            </div>
          </article>
        </div>
      </AppCard>

      <AppCard class="tenant-card">
        <div class="operations-header">
          <div>
            <h3>Phòng khám gần đây ({{ recentTenants.length }}/{{ totalCount }})</h3>
            <p>{{ loading ? "Đang tải danh sách phòng khám..." : "Sắp xếp theo thời gian khởi tạo mới nhất." }}</p>
          </div>
          <RouterLink to="/clinics">
            <AppButton label="Xem tất cả phòng khám" variant="secondary" />
          </RouterLink>
        </div>

        <div class="tenant-table" role="table" aria-label="Danh sách phòng khám gần đây">
          <div class="tenant-row tenant-row--head" role="row">
            <span>Phòng khám</span>
            <span>Mã định danh</span>
            <span>Gói dịch vụ</span>
            <span>Tên miền</span>
            <span>Trạng thái</span>
          </div>
          <RouterLink
            v-for="tenant in recentTenants"
            :key="tenant.id"
            class="tenant-row"
            :to="`/clinics/${tenant.id}`"
            role="row"
          >
            <span>
              <strong>{{ tenant.displayName }}</strong>
              <small>{{ tenant.clinicName }}</small>
            </span>
            <span class="mono-cell">{{ tenant.slug }}</span>
            <span>{{ tenant.planDisplayName }}</span>
            <span>{{ formatDomainStatus(tenant.domainStatus) }}</span>
            <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
          </RouterLink>
        </div>
      </AppCard>

      <AppCard class="state-card">
        <DomainDnsRetryState />
      </AppCard>

      <AppCard class="state-card">
        <SslPendingState />
      </AppCard>
    </div>
  </div>
</template>

<style scoped>
.dashboard-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading,
.operations-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
}

.page-heading {
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 72%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), rgba(240, 253, 250, 0.5) 48%, transparent),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2,
.operations-header h3,
.operations-header p {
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

.heading-copy {
  margin-top: var(--space-1);
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
}

.metrics-grid :deep(.kpi-tile) {
  min-height: 112px;
}

.operations-header h3 {
  font-size: 17px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.operations-header p {
  margin-top: var(--space-1);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.dashboard-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.25fr) minmax(320px, 0.75fr);
  gap: var(--space-4);
}

.chart-card,
.attention-card,
.state-card {
  min-width: 0;
}

.tenant-card {
  grid-column: 1 / -1;
}

.range-toggle {
  display: inline-flex;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  padding: 3px;
  background: var(--color-surface-muted);
}

.range-toggle button {
  min-height: 28px;
  border: 0;
  border-radius: 7px;
  padding: 0 var(--space-3);
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
}

.range-toggle button.active {
  background: var(--color-brand-primary);
  color: #ffffff;
  box-shadow: var(--shadow-elevation-1);
}

.mrr-chart {
  position: relative;
  min-height: 240px;
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(56px, 1fr));
  align-items: end;
  gap: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  margin-top: var(--space-4);
  padding: var(--space-4);
  background:
    linear-gradient(to top, color-mix(in srgb, var(--color-border-subtle) 45%, transparent) 1px, transparent 1px) 0 0 / 100% 25%,
    var(--color-surface-hero-mint, #f0fdfa);
}

.mrr-bar {
  height: 204px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: flex-end;
  gap: 6px;
}

.mrr-bar-value {
  font-size: 11px;
  font-weight: 700;
  color: var(--color-brand-primary-strong, #0f766e);
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.mrr-bar-fill {
  width: min(44px, 72%);
  border-radius: 8px 8px 4px 4px;
  background: linear-gradient(180deg, #14b8a6 0%, #0d9488 55%, #0f766e 100%);
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.22);
  transition: height var(--motion-duration-md) var(--motion-ease-standard);
}

.mrr-bar small {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.attention-list {
  display: grid;
  gap: var(--space-3);
  margin-top: var(--space-4);
}

.attention-item {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-page);
}

.attention-icon {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  border-radius: 10px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.attention-item.danger .attention-icon {
  background: rgba(220, 38, 38, 0.12);
  color: var(--color-status-danger);
}

.attention-item.warning .attention-icon {
  background: rgba(217, 119, 6, 0.12);
  color: var(--color-status-warning);
}

.attention-item strong,
.attention-item small,
.tenant-row strong,
.tenant-row small {
  display: block;
}

.attention-item strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
}

.attention-item small {
  margin-top: 2px;
  color: var(--color-text-muted);
  font-size: 12px;
}

.alert-count {
  display: inline-flex;
  min-height: 28px;
  align-items: center;
  justify-content: center;
  gap: 5px;
  border-radius: var(--radius-pill);
  padding: 0 10px;
  background: rgba(220, 38, 38, 0.12);
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.tenant-table {
  display: grid;
  gap: var(--space-2);
  margin-top: var(--space-4);
}

.tenant-row {
  display: grid;
  grid-template-columns: minmax(180px, 1.4fr) minmax(120px, 0.85fr) minmax(88px, 0.6fr) minmax(120px, 0.8fr) minmax(110px, 0.7fr);
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  padding: var(--space-3);
  color: var(--color-text-secondary);
  font-size: 13px;
  text-decoration: none;
  transition:
    background var(--motion-duration-xs) var(--motion-ease-standard),
    border-color var(--motion-duration-xs) var(--motion-ease-standard);
}

.tenant-row:hover,
.tenant-row:focus-visible {
  background: var(--color-surface-hero-mint, #f0fdfa);
  border-color: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-border-subtle));
  outline: none;
}

.tenant-row--head {
  border: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
}

.tenant-row strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
}

.tenant-row small {
  margin-top: 2px;
  color: var(--color-text-muted);
  font-size: 11px;
}

.mono-cell {
  font-family: var(--font-family-mono);
  font-size: 12px;
}

a {
  text-decoration: none;
}

@media (max-width: 1200px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 980px) {
  .dashboard-grid {
    grid-template-columns: 1fr;
  }

  .tenant-row--head {
    display: none;
  }

  .tenant-row {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .page-heading,
  .operations-header {
    align-items: stretch;
    flex-direction: column;
  }

  .metrics-grid {
    grid-template-columns: 1fr;
  }

  .mrr-chart {
    overflow-x: auto;
  }

  .page-heading a :deep(.app-button) {
    width: 100%;
  }
}
</style>
