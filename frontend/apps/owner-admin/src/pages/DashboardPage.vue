<script setup lang="ts">
// Trang Tổng quan vận hành Quản trị Nền tảng: hiển thị KPI đa phòng khám, biểu đồ doanh thu định kỳ và cảnh báo ưu tiên.
import type { TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { AlertTriangle, ArrowRight, Building2, Clock, Globe, ShieldAlert } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { useRouter } from "vue-router";
import DomainDnsRetryState, { type DomainDnsRetryRow } from "../components/DomainDnsRetryState.vue";
import SslPendingState, { type SslPendingRow } from "../components/SslPendingState.vue";
import {
  formatDateVi,
  formatFriendlyApiError,
  formatPlanLabel,
  formatTenantStatus,
  formatVnd,
  resolveTenantDomain
} from "../services/labels";
import { hydrateTenantSummaries, tenantClient } from "../services/tenantClient";

const router = useRouter();
const tenants = ref<TenantSummary[]>([]);
const loading = ref(false);
const error = ref<string | null>(null);
const selectedRange = ref<"3m" | "6m" | "12m">("6m");
let hydrateRunId = 0;

const totalCount = computed(() => tenants.value.length);
const activeCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Active").length);
const suspendedCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Suspended").length);
const draftCount = computed(() => tenants.value.filter((tenant) => tenant.status === "Draft").length);
const failedDomainCount = computed(() => tenants.value.filter((tenant) => tenant.domainStatus === "failed").length);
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
    return "0,0% tỷ lệ hoạt động";
  }

  return `${((activeCount.value / totalCount.value) * 100).toFixed(1).replace(".", ",")}% đang hoạt động`;
});
const recentTenants = computed(() =>
  [...tenants.value]
    .sort((left, right) => new Date(right.createdAt).getTime() - new Date(left.createdAt).getTime())
    .slice(0, 8)
);

const dnsRetryRows = computed<DomainDnsRetryRow[]>(() =>
  tenants.value
    .filter((tenant) => tenant.domainStatus === "failed" || tenant.domainStatus === "pending")
    .map((tenant) => {
      const domainName = resolveTenantDomain(tenant);
      const isFailed = tenant.domainStatus === "failed";
      return {
        id: tenant.id,
        domainName,
        tenantSlug: tenant.slug,
        recordType: isFailed ? "TXT" : "CNAME",
        host: isFailed ? `_clinicos.${domainName}` : domainName,
        issue: isFailed ? "Bản ghi DNS chưa khớp cấu hình" : "Đang chờ xác minh bản ghi DNS",
        lastCheck: formatDateVi(tenant.createdAt),
        status: isFailed ? "failed" : "pending",
        selected: true,
        expanded: false,
        expected: isFailed ? `clinicos-tenant-verify=${tenant.slug}` : "edge.clinicos.vn",
        actual: isFailed ? "Chưa khớp bản ghi yêu cầu" : "Đang chờ máy chủ DNS phản hồi"
      };
    })
);

const sslPendingRows = computed<SslPendingRow[]>(() =>
  tenants.value
    .filter((tenant) => tenant.domainStatus === "pending" || tenant.domainStatus === "failed")
    .map((tenant, index) => ({
      id: tenant.id,
      domainName: resolveTenantDomain(tenant),
      tenantSlug: tenant.slug,
      orderId: `ssl-${tenant.id.slice(0, 8)}`,
      status:
        tenant.domainStatus === "failed"
          ? "Chờ khắc phục bản ghi DNS trước khi cấp SSL"
          : "Đang chờ xác thực tự động",
      eta: tenant.domainStatus === "failed" ? "Cần rà soát DNS" : "Dự kiến 1–3 phút",
      progress: tenant.domainStatus === "failed" ? 25 : index % 2 === 0 ? 58 : 72
    }))
);

const previewDnsRows = computed(() => dnsRetryRows.value.slice(0, 5));
const previewSslRows = computed(() => sslPendingRows.value.slice(0, 5));

const dnsSurfaceState = computed(() => {
  if (loading.value) {
    return "loading" as const;
  }
  return dnsRetryRows.value.length === 0 ? ("empty" as const) : ("ready" as const);
});

const sslSurfaceState = computed(() => {
  if (loading.value) {
    return "loading" as const;
  }
  return sslPendingRows.value.length === 0 ? ("empty" as const) : ("ready" as const);
});

function openDomainsConsole() {
  void router.push("/domains");
}

const attentionItems = computed(() => [
  {
    key: "dns-failed",
    icon: ShieldAlert,
    count: failedDomainCount.value,
    label: `${failedDomainCount.value} tên miền lỗi xác minh`,
    helper: "Cần rà soát lại bản ghi DNS",
    tone: "danger",
    to: "/domains"
  },
  {
    key: "domain-pending",
    icon: Globe,
    count: domainPendingCount.value,
    label: `${domainPendingCount.value} tên miền chờ kích hoạt`,
    helper: "Theo dõi tiến trình xác minh DNS và cấp chứng chỉ SSL",
    tone: "warning",
    to: "/domains"
  },
  {
    key: "clinic-suspended",
    icon: Building2,
    count: suspendedCount.value,
    label: `${suspendedCount.value} phòng khám đang tạm ngưng`,
    helper: "Kiểm tra trạng thái vận hành và gia hạn gói",
    tone: "neutral",
    to: "/clinics"
  },
  {
    key: "clinic-draft",
    icon: Clock,
    count: draftCount.value,
    label: `${draftCount.value} phòng khám bản nháp chờ kích hoạt`,
    helper: "Hoàn tất rà soát hồ sơ để đưa vào vận hành",
    tone: "info",
    to: "/clinics"
  }
]);

const totalAttentionCount = computed(() =>
  attentionItems.value.reduce((sum, item) => sum + item.count, 0)
);

const mrrBars = computed(() => {
  const base = Math.max(estimatedMrr.value, 1);
  if (selectedRange.value === "3m") {
    return [
      { label: "10/26", value: Math.round(base * 0.84) },
      { label: "11/26", value: Math.round(base * 0.92) },
      { label: "12/26", value: base }
    ];
  }

  if (selectedRange.value === "12m") {
    const factors = [0.34, 0.39, 0.44, 0.48, 0.52, 0.55, 0.58, 0.66, 0.75, 0.84, 0.92, 1];
    return factors.map((factor, idx) => ({
      label: `${String(idx + 1).padStart(2, "0")}/26`,
      value: Math.round(base * factor)
    }));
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

  if (status === "Archived") {
    return "neutral";
  }

  return "warning";
}

function tenantSecondaryLabel(tenant: TenantSummary): string {
  const display = tenant.displayName?.trim() ?? "";
  const clinic = tenant.clinicName?.trim() ?? "";
  if (clinic && clinic.toLowerCase() !== display.toLowerCase()) {
    return clinic;
  }
  return `Tạo ngày ${formatDateVi(tenant.createdAt)}`;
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
  const runId = ++hydrateRunId;

  try {
    const summaries = await tenantClient.listTenants();
    tenants.value = summaries;
    loading.value = false;

    // Bổ sung trạng thái tên miền thật từ hồ sơ phòng khám để KPI, Cảnh báo và 2 khối DNS/SSL khớp 100%.
    void hydrateTenantSummaries(summaries, (updated) => {
      if (runId === hydrateRunId) {
        tenants.value = updated;
      }
    });
  } catch (loadError) {
    error.value = formatFriendlyApiError(loadError, "Không tải được dữ liệu tổng quan vận hành.");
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
      <RouterLink to="/clinics" class="heading-cta">
        <AppButton label="Quản lý phòng khám" variant="secondary">
          <template #icon>
            <ArrowRight :size="16" :stroke-width="2" />
          </template>
        </AppButton>
      </RouterLink>
    </section>

    <div class="metrics-grid">
      <KPITile label="Tổng phòng khám" :value="totalCount" meta="Toàn bộ cơ sở trên nền tảng" tone="info" />
      <KPITile label="Đang hoạt động" :value="activeCount" :meta="activeRate" tone="success" />
      <KPITile
        label="Doanh thu định kỳ hàng tháng"
        :value="formatVnd(estimatedMrr)"
        meta="Ước tính từ các gói đang hoạt động"
        tone="primary"
      />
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
            <p>Tên miền, vòng đời phòng khám và hồ sơ chờ kích hoạt.</p>
          </div>
          <span
            class="alert-count"
            :class="{ 'alert-count--clear': totalAttentionCount === 0 }"
            :title="`${totalAttentionCount} mục cần chú ý`"
          >
            <AlertTriangle :size="13" :stroke-width="2.2" aria-hidden="true" />
            {{ totalAttentionCount }}
          </span>
        </div>

        <div class="attention-list">
          <RouterLink
            v-for="item in attentionItems"
            :key="item.key"
            :to="item.to"
            :class="['attention-item', item.tone]"
          >
            <span class="attention-icon" aria-hidden="true">
              <component :is="item.icon" :size="17" :stroke-width="2" />
            </span>
            <div class="attention-copy">
              <strong>{{ item.label }}</strong>
              <small>{{ item.helper }}</small>
            </div>
            <ArrowRight :size="15" :stroke-width="2" class="attention-arrow" aria-hidden="true" />
          </RouterLink>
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
            <span class="tenant-name-cell">
              <strong>{{ tenant.displayName }}</strong>
              <small>{{ tenantSecondaryLabel(tenant) }}</small>
            </span>
            <span class="mono-cell">{{ tenant.slug }}</span>
            <span class="plan-cell">{{ formatPlanLabel(tenant.planCode, tenant.planDisplayName) }}</span>
            <span class="mono-cell domain-value">{{ resolveTenantDomain(tenant) }}</span>
            <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
          </RouterLink>
        </div>
      </AppCard>

      <AppCard class="state-card">
        <div class="operations-header state-card-header">
          <div>
            <p class="eyebrow">Vận hành tên miền</p>
            <h3>Hàng đợi xác minh lại DNS</h3>
            <p v-if="dnsRetryRows.length > 0">
              Hiển thị {{ previewDnsRows.length }}/{{ dnsRetryRows.length }} tên miền ưu tiên cần kiểm tra.
            </p>
          </div>
          <RouterLink v-if="dnsRetryRows.length > 0" to="/domains" class="view-all-link">
            <span>Xem toàn bộ {{ dnsRetryRows.length }} tên miền</span>
            <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
          </RouterLink>
        </div>
        <DomainDnsRetryState
          :rows="previewDnsRows"
          :state="dnsSurfaceState"
          hide-header
          @retry="openDomainsConsole"
          @bulk-retry="openDomainsConsole"
          @diagnostic="openDomainsConsole"
        />
      </AppCard>

      <AppCard class="state-card">
        <div class="operations-header state-card-header">
          <div>
            <p class="eyebrow">Quy trình chứng chỉ SSL</p>
            <h3>Tiến trình cấp phát chứng chỉ SSL</h3>
            <p v-if="sslPendingRows.length > 0">
              Hiển thị {{ previewSslRows.length }}/{{ sslPendingRows.length }} chứng chỉ đang chờ cấp phát.
            </p>
          </div>
          <RouterLink v-if="sslPendingRows.length > 0" to="/domains" class="view-all-link">
            <span>Xem toàn bộ {{ sslPendingRows.length }} tên miền</span>
            <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
          </RouterLink>
        </div>
        <SslPendingState
          :rows="previewSslRows"
          :state="sslSurfaceState"
          hide-header
          @reissue="openDomainsConsole"
        />
      </AppCard>
    </div>
  </div>
</template>

<style scoped>
.dashboard-page {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-5);
  min-width: 0;
  max-width: 100%;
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

.heading-cta {
  flex-shrink: 0;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
  min-width: 0;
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
  min-width: 0;
  max-width: 100%;
}

.chart-card,
.attention-card {
  min-width: 0;
  max-width: 100%;
}

.tenant-card,
.state-card {
  grid-column: 1 / -1;
  min-width: 0;
  max-width: 100%;
}

.state-card-header {
  margin-bottom: var(--space-4);
}

.state-card-header h3 {
  margin-top: 2px;
}

.view-all-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 36px;
  padding: 0 12px;
  border: 1px solid rgba(13, 148, 136, 0.28);
  border-radius: 10px;
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
  flex-shrink: 0;
  transition: background 150ms ease, border-color 150ms ease;
}

.view-all-link:hover {
  background: var(--color-surface-teal-soft, #ccfbf1);
  border-color: var(--color-brand-primary, #0d9488);
}

.range-toggle {
  display: inline-flex;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  padding: 3px;
  background: var(--color-surface-muted);
  flex-shrink: 0;
}

.range-toggle button {
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 var(--space-3);
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  transition: background 150ms ease, color 150ms ease;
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
  grid-template-columns: repeat(auto-fit, minmax(46px, 1fr));
  align-items: end;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  margin-top: var(--space-4);
  padding: var(--space-4);
  overflow-x: auto;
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
  min-width: 36px;
}

.mrr-bar-value {
  font-size: 11px;
  font-weight: 700;
  color: var(--color-brand-primary-strong, #0f766e);
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.mrr-bar-fill {
  width: min(40px, 76%);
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
  gap: var(--space-2);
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
  text-decoration: none;
  transition: border-color 150ms ease, background 150ms ease, transform 150ms ease;
}

.attention-item:hover,
.attention-item:focus-visible {
  border-color: var(--color-brand-primary);
  background: var(--color-surface-hero-mint, #f0fdfa);
  transform: translateY(-1px);
  outline: none;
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

.attention-item.info .attention-icon {
  background: rgba(2, 132, 199, 0.12);
  color: var(--color-status-info, #0284c7);
}

.attention-item.neutral .attention-icon {
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
}

.attention-copy {
  flex: 1 1 auto;
  min-width: 0;
}

.attention-arrow {
  flex-shrink: 0;
  color: var(--color-text-muted);
  transition: transform 150ms ease, color 150ms ease;
}

.attention-item:hover .attention-arrow {
  transform: translateX(2px);
  color: var(--color-brand-primary);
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
  flex-shrink: 0;
}

.alert-count--clear {
  background: rgba(5, 150, 105, 0.12);
  color: var(--color-status-success);
}

.tenant-table {
  display: grid;
  gap: var(--space-2);
  margin-top: var(--space-4);
}

.tenant-row {
  display: grid;
  grid-template-columns: minmax(190px, 1.4fr) minmax(130px, 0.9fr) minmax(120px, 0.8fr) minmax(180px, 1.1fr) minmax(120px, 0.75fr);
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  padding: var(--space-3) var(--space-4);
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
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.tenant-name-cell {
  min-width: 0;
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

.plan-cell {
  color: var(--color-text-primary);
  font-weight: 600;
}

.mono-cell {
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 12px;
  overflow-wrap: anywhere;
}

.domain-value {
  color: var(--color-brand-primary-strong, #0f766e);
  font-weight: 600;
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
    gap: var(--space-2);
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

  .page-heading a :deep(.app-button) {
    width: 100%;
  }
}
</style>
