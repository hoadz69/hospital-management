<script setup lang="ts">
// Trang Thanh toán & Doanh thu nền tảng — chỉ truy vấn hồ sơ thanh toán cho phòng khám đang hoạt động (tránh 404 vô nghĩa).
import type {
  OwnerBillingInvoice,
  OwnerBillingInvoiceStatus,
  OwnerTenantBillingDetail,
  TenantSummary
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { ArrowRight, RefreshCw } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { formatFriendlyApiError, formatPlanLabel, formatVnd } from "../services/labels";
import { ownerBillingClient } from "../services/ownerBillingClient";
import { tenantClient } from "../services/tenantClient";

type BillingPlanTier = "starter" | "growth" | "premium" | "enterprise";
type InvoicePaymentStatus = "paid" | "pending" | "overdue" | "refunding" | "uninitialized";
type BillingDataSource = "api" | "error";

type TenantBillingSummaryRow = {
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  planTier: BillingPlanTier;
  planLabel: string;
  monthlyAmount: number;
  hasBillingData: boolean;
  invoiceCode: string;
  billingCycle: string;
  invoiceStatus: InvoicePaymentStatus;
  dueDateLabel: string;
};

const MAX_TENANTS_FETCH = 50;

const planMeta: Record<BillingPlanTier, { label: string; tone: "info" | "neutral" | "warning" | "specialty" }> = {
  starter: { label: "Gói Khởi đầu", tone: "info" },
  growth: { label: "Gói Tăng trưởng", tone: "neutral" },
  premium: { label: "Gói Chuyên nghiệp", tone: "warning" },
  enterprise: { label: "Gói Doanh nghiệp", tone: "specialty" }
};

const rows = ref<TenantBillingSummaryRow[]>([]);
const loading = ref(false);
const dataSource = ref<BillingDataSource>("api");
const loadError = ref<string | null>(null);
const searchQuery = ref("");
const planFilter = ref<"all" | BillingPlanTier>("all");
const statusFilter = ref<"all" | InvoicePaymentStatus>("all");

function normalizePlanTier(planCode: string | undefined): BillingPlanTier {
  const normalized = (planCode ?? "").trim().toLowerCase();
  if (normalized === "enterprise") return "enterprise";
  if (normalized === "premium") return "premium";
  if (normalized === "growth") return "growth";
  return "starter";
}

function mapInvoiceStatus(
  status: OwnerBillingInvoiceStatus
): Exclude<InvoicePaymentStatus, "refunding" | "uninitialized"> {
  if (status === "Paid") return "paid";
  if (status === "Pending") return "pending";
  return "overdue";
}

function formatDueDate(value: string | undefined): string {
  if (!value) {
    return "—";
  }
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric"
  }).format(parsed);
}

function pickLatestInvoice(invoices: OwnerBillingInvoice[]): OwnerBillingInvoice | undefined {
  if (invoices.length === 0) {
    return undefined;
  }

  return [...invoices].sort(
    (left, right) => new Date(right.dueDate).getTime() - new Date(left.dueDate).getTime()
  )[0];
}

function mapBillingDetailToRow(tenant: TenantSummary, detail: OwnerTenantBillingDetail): TenantBillingSummaryRow {
  const tier = normalizePlanTier(detail.planCode);
  const latestInvoice = pickLatestInvoice(detail.invoices);

  return {
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    planTier: tier,
    planLabel: formatPlanLabel(detail.planCode, detail.planName),
    monthlyAmount: Number.isFinite(detail.mrr) ? detail.mrr : 0,
    hasBillingData: true,
    invoiceCode: latestInvoice?.invoiceNumber ?? "Chưa có hóa đơn",
    billingCycle: latestInvoice?.period ?? "Chu kỳ hiện tại",
    invoiceStatus: latestInvoice ? mapInvoiceStatus(latestInvoice.status) : "uninitialized",
    dueDateLabel: latestInvoice
      ? `Hạn ${formatDueDate(latestInvoice.dueDate)}`
      : detail.nextInvoiceDate
        ? `Kỳ kế ${formatDueDate(detail.nextInvoiceDate)}`
        : "Chưa phát sinh hóa đơn"
  };
}

function mapUninitializedBillingRow(tenant: TenantSummary): TenantBillingSummaryRow {
  const tier = normalizePlanTier(tenant.planCode);
  return {
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    planTier: tier,
    planLabel: formatPlanLabel(tenant.planCode, tenant.planDisplayName),
    monthlyAmount: 0,
    hasBillingData: false,
    invoiceCode: "—",
    billingCycle: "—",
    invoiceStatus: "uninitialized",
    dueDateLabel: "Chưa phát sinh hóa đơn"
  };
}

const billedRows = computed(() => rows.value.filter((row) => row.hasBillingData));
const totalMonthlyRevenue = computed(() =>
  billedRows.value.reduce((total, row) => total + row.monthlyAmount, 0)
);
const estimatedYearlyRevenue = computed(() => totalMonthlyRevenue.value * 12);

const invoicedRows = computed(() =>
  rows.value.filter((row) => row.hasBillingData && row.invoiceStatus !== "uninitialized")
);
const paidCount = computed(() => invoicedRows.value.filter((row) => row.invoiceStatus === "paid").length);
const collectionRate = computed(() => {
  if (invoicedRows.value.length === 0) return "—";
  return `${Math.round((paidCount.value / invoicedRows.value.length) * 100)}%`;
});
const overdueCount = computed(() => rows.value.filter((row) => row.invoiceStatus === "overdue").length);

const planRevenueBreakdown = computed(() => {
  const tiers: BillingPlanTier[] = ["starter", "growth", "premium", "enterprise"];
  const grandTotal = Math.max(totalMonthlyRevenue.value, 1);

  return tiers.map((tier) => {
    const matched = billedRows.value.filter((row) => row.planTier === tier);
    const revenue = matched.reduce((sum, row) => sum + row.monthlyAmount, 0);
    return {
      tier,
      label: planMeta[tier].label,
      tone: planMeta[tier].tone,
      tenantCount: matched.length,
      revenue,
      sharePercent: totalMonthlyRevenue.value > 0 ? Math.round((revenue / grandTotal) * 100) : 0
    };
  });
});

const filteredRows = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return rows.value.filter((row) => {
    if (planFilter.value !== "all" && row.planTier !== planFilter.value) {
      return false;
    }
    if (statusFilter.value !== "all" && row.invoiceStatus !== statusFilter.value) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return [row.tenantName, row.tenantSlug, row.invoiceCode].some((value) =>
      value.toLowerCase().includes(keyword)
    );
  });
});

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Đã đồng bộ doanh thu" : "Đang chờ kết nối lại"
);

const dataSourceTone = computed(() =>
  dataSource.value === "api" ? ("success" as const) : ("warning" as const)
);

function formatCurrency(value: number) {
  return formatVnd(value);
}

function invoiceStatusLabel(status: InvoicePaymentStatus) {
  switch (status) {
    case "paid":
      return "Đã thanh toán";
    case "pending":
      return "Chờ thanh toán";
    case "overdue":
      return "Quá hạn";
    case "refunding":
      return "Đang hoàn tiền";
    case "uninitialized":
      return "Chưa khởi tạo gói thanh toán";
  }
}

function invoiceStatusTone(status: InvoicePaymentStatus) {
  if (status === "paid") return "success";
  if (status === "overdue") return "danger";
  if (status === "refunding") return "info";
  if (status === "uninitialized") return "neutral";
  return "warning";
}

function resetFilters() {
  searchQuery.value = "";
  planFilter.value = "all";
  statusFilter.value = "all";
}

async function loadBillingOverview() {
  loading.value = true;
  loadError.value = null;

  try {
    const tenants = (await tenantClient.listTenants()).slice(0, MAX_TENANTS_FETCH);

    if (tenants.length === 0) {
      rows.value = [];
      dataSource.value = "api";
      return;
    }

    // Chỉ gọi hồ sơ thanh toán cho các phòng khám đang hoạt động để tránh 404 vô nghĩa trên bản nháp / tạm ngưng / lưu trữ.
    const activeTenants = tenants.filter((tenant) => tenant.status === "Active");
    const activeDetailMap = new Map<string, OwnerTenantBillingDetail>();

    if (activeTenants.length > 0) {
      const settled = await Promise.allSettled(
        activeTenants.map((tenant) => ownerBillingClient.getTenantBillingDetail(tenant.id))
      );

      settled.forEach((result, index) => {
        const tenant = activeTenants[index];
        if (result.status === "fulfilled") {
          activeDetailMap.set(tenant.id, result.value);
        }
      });
    }

    rows.value = tenants.map((tenant) => {
      const detail = activeDetailMap.get(tenant.id);
      return detail ? mapBillingDetailToRow(tenant, detail) : mapUninitializedBillingRow(tenant);
    });
    dataSource.value = "api";
  } catch (err) {
    rows.value = [];
    dataSource.value = "error";
    loadError.value = formatFriendlyApiError(
      err,
      "Chưa thể đồng bộ danh sách doanh thu phòng khám. Vui lòng thử lại sau."
    );
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadBillingOverview();
});
</script>

<template>
  <div class="billing-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng · Tài chính &amp; Thanh toán</p>
        <h2>Thanh toán &amp; Doanh thu nền tảng</h2>
        <p class="heading-copy">
          Tổng hợp doanh thu định kỳ theo từng gói dịch vụ và theo dõi trạng thái hóa đơn mới nhất của toàn bộ phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton label="Đồng bộ doanh thu" variant="secondary" :loading="loading" @click="loadBillingOverview">
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </section>

    <StatePanel
      v-if="loadError"
      title="Không thể tải dữ liệu doanh thu"
      :description="loadError"
      tone="warning"
    >
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadBillingOverview" />
      </template>
    </StatePanel>

    <section class="kpi-grid" aria-label="Chỉ số doanh thu nền tảng">
      <KPITile
        label="Doanh thu định kỳ hàng tháng"
        :value="formatCurrency(totalMonthlyRevenue)"
        :meta="`Tổng hợp từ ${billedRows.length} phòng khám đã kích hoạt thanh toán`"
        tone="primary"
      />
      <KPITile
        label="Doanh thu ước tính hàng năm"
        :value="formatCurrency(estimatedYearlyRevenue)"
        meta="Quy đổi 12 tháng từ doanh thu hiện tại"
        tone="success"
      />
      <KPITile
        label="Tỷ lệ thu đúng hạn"
        :value="collectionRate"
        :meta="`${paidCount}/${invoicedRows.length} hóa đơn mới nhất đã thu`"
        tone="info"
      />
      <KPITile
        label="Hóa đơn quá hạn"
        :value="overdueCount"
        meta="Cần nhắc thanh toán hoặc xem xét tạm ngưng"
        tone="danger"
      />
    </section>

    <AppCard>
      <header class="section-header">
        <div>
          <h3>Doanh thu theo gói dịch vụ</h3>
          <p>Phân bổ doanh thu định kỳ trên 4 phân khúc Gói Khởi đầu, Gói Tăng trưởng, Gói Chuyên nghiệp và Gói Doanh nghiệp.</p>
        </div>
        <RouterLink to="/plans">
          <AppButton label="Quản lý gói & tính năng" variant="ghost">
            <template #icon>
              <ArrowRight :size="15" :stroke-width="2" />
            </template>
          </AppButton>
        </RouterLink>
      </header>

      <div class="plan-breakdown-grid">
        <article v-for="tier in planRevenueBreakdown" :key="tier.tier" class="tier-card">
          <div class="tier-top">
            <PlanBadge :label="tier.label" :tone="tier.tone" />
            <span class="tier-share tabular">{{ tier.sharePercent }}%</span>
          </div>
          <strong class="tier-revenue tabular nowrap">{{ formatCurrency(tier.revenue) }}</strong>
          <small>{{ tier.tenantCount }} phòng khám đang hoạt động</small>
          <div class="tier-bar" aria-hidden="true">
            <span :style="{ width: tier.sharePercent > 0 ? `${Math.max(tier.sharePercent, 6)}%` : '0%' }"></span>
          </div>
        </article>
      </div>
    </AppCard>

    <AppCard>
      <header class="section-header">
        <div>
          <h3>Danh sách hóa đơn phòng khám</h3>
          <p>Nhấn "Chi tiết thanh toán" để xem đầy đủ hóa đơn, lịch sử thanh toán và đối soát hoàn tiền của từng phòng khám.</p>
        </div>
      </header>

      <div class="filter-bar">
        <input
          v-model="searchQuery"
          type="search"
          class="filter-input"
          placeholder="Tìm theo tên phòng khám hoặc mã hóa đơn..."
          aria-label="Tìm hóa đơn phòng khám"
        />
        <select v-model="planFilter" class="filter-select" aria-label="Lọc theo gói dịch vụ">
          <option value="all">Tất cả gói dịch vụ</option>
          <option value="starter">Gói Khởi đầu</option>
          <option value="growth">Gói Tăng trưởng</option>
          <option value="premium">Gói Chuyên nghiệp</option>
          <option value="enterprise">Gói Doanh nghiệp</option>
        </select>
        <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái hóa đơn">
          <option value="all">Tất cả trạng thái</option>
          <option value="paid">Đã thanh toán</option>
          <option value="pending">Chờ thanh toán</option>
          <option value="overdue">Quá hạn</option>
          <option value="refunding">Đang hoàn tiền</option>
          <option value="uninitialized">Chưa khởi tạo gói thanh toán</option>
        </select>
        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <StatePanel
        v-if="loading && rows.length === 0"
        title="Đang tổng hợp dữ liệu thanh toán"
        description="Hệ thống đang đồng bộ danh sách phòng khám và trạng thái hóa đơn mới nhất."
        tone="loading"
        busy
      />

      <EmptyState
        v-else-if="filteredRows.length === 0"
        label="Không có hóa đơn phù hợp bộ lọc."
        helper="Hãy thử chọn gói dịch vụ hoặc trạng thái hóa đơn khác."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else class="billing-table" role="table" aria-label="Hóa đơn thanh toán theo phòng khám">
        <div class="billing-row billing-row--head" role="row">
          <span>Phòng khám</span>
          <span>Gói dịch vụ</span>
          <span>Hóa đơn mới nhất</span>
          <span>Doanh thu/tháng</span>
          <span>Trạng thái</span>
          <span>Thao tác</span>
        </div>

        <article v-for="row in filteredRows" :key="row.tenantId" class="billing-row" role="row">
          <div class="tenant-cell">
            <strong>{{ row.tenantName }}</strong>
            <small>{{ row.tenantSlug }}</small>
          </div>
          <div>
            <PlanBadge :label="formatPlanLabel(row.planTier, row.planLabel)" :tone="planMeta[row.planTier].tone" />
          </div>
          <div class="invoice-cell">
            <code>{{ row.invoiceCode }}</code>
            <small>{{ row.billingCycle === "—" ? row.dueDateLabel : `${row.billingCycle} · ${row.dueDateLabel}` }}</small>
          </div>
          <strong class="amount tabular nowrap">{{ row.hasBillingData ? formatCurrency(row.monthlyAmount) : "—" }}</strong>
          <div>
            <StatusPill :label="invoiceStatusLabel(row.invoiceStatus)" :tone="invoiceStatusTone(row.invoiceStatus)" />
          </div>
          <div class="action-cell">
            <RouterLink :to="`/clinics/${row.tenantId}/billing`" class="action-link">
              <AppButton label="Chi tiết thanh toán" variant="secondary" />
            </RouterLink>
          </div>
        </article>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.billing-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 46%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading > div:first-child {
  flex: 1 1 380px;
  min-width: 0;
}

.page-heading h2,
.page-heading p,
.section-header h3,
.section-header p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 700;
  line-height: 32px;
}

.heading-copy {
  margin-top: var(--space-2);
  max-width: 720px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.heading-actions {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
  flex-shrink: 0;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
  margin-bottom: var(--space-4);
}

.section-header h3 {
  font-size: 17px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.section-header p {
  margin-top: 4px;
  font-size: 12px;
  color: var(--color-text-secondary);
}

.plan-breakdown-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.tier-card {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
  min-width: 0;
}

.tier-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.tier-share {
  font-size: 12px;
  font-weight: 700;
  color: var(--color-text-secondary);
}

.tier-revenue {
  font-size: 21px;
  font-weight: 800;
  color: var(--color-text-primary);
}

.tier-card small {
  font-size: 12px;
  color: var(--color-text-secondary);
}

.tier-bar {
  height: 6px;
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  overflow: hidden;
}

.tier-bar span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: var(--color-brand-primary);
}

.filter-bar {
  display: grid;
  grid-template-columns: minmax(220px, 1.4fr) repeat(2, minmax(160px, 0.75fr)) auto;
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.filter-input,
.filter-select {
  min-height: 40px;
  width: 100%;
  min-width: 0;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.filter-input:focus,
.filter-select:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
}

.billing-table {
  display: grid;
  gap: var(--space-2);
  min-width: 0;
}

.billing-row {
  display: grid;
  grid-template-columns: minmax(190px, 1.3fr) 142px minmax(170px, 1.1fr) 128px 186px auto;
  align-items: center;
  gap: var(--space-3);
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-elevated);
  transition: border-color 150ms ease, background 150ms ease;
}

.billing-row:not(.billing-row--head):hover {
  border-color: rgba(13, 148, 136, 0.35);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.billing-row--head {
  border: 0;
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.tenant-cell,
.invoice-cell,
.action-cell {
  min-width: 0;
}

.tenant-cell strong,
.tenant-cell small,
.invoice-cell code,
.invoice-cell small {
  display: block;
}

.tenant-cell strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.tenant-cell small,
.invoice-cell small {
  margin-top: 2px;
  color: var(--color-text-secondary);
  font-size: 11px;
  overflow-wrap: anywhere;
}

.invoice-cell code {
  font-family: var(--font-family-mono);
  font-size: 12px;
  color: var(--color-brand-primary-strong, #0f766e);
  overflow-wrap: anywhere;
}

.amount {
  font-size: 14px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.tabular {
  font-variant-numeric: tabular-nums;
}

.nowrap {
  white-space: nowrap;
}

a {
  text-decoration: none;
}

@media (max-width: 1180px) {
  .kpi-grid,
  .plan-breakdown-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .filter-bar {
    grid-template-columns: 1fr 1fr;
  }

  .billing-row--head {
    display: none;
  }

  .billing-row {
    grid-template-columns: 1fr;
    gap: var(--space-3);
    padding: var(--space-4);
  }

  .action-cell,
  .action-link {
    display: block;
    width: 100%;
  }

  .action-cell :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .plan-breakdown-grid,
  .filter-bar {
    grid-template-columns: 1fr;
  }
}
</style>
