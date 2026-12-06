<script setup lang="ts">
// Trang Thanh toán nền tảng (Owner Billing Overview) bám Figma V3 126:612.
// Nối trực tiếp listTenants() và ownerBillingClient.getTenantBillingDetail(tenantId); không bịa MRR/hóa đơn từ bảng giá cứng hay index.
import type {
  OwnerBillingInvoice,
  OwnerBillingInvoiceStatus,
  OwnerTenantBillingDetail,
  TenantSummary
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import { formatVnd } from "../services/labels";
import { ownerBillingClient } from "../services/ownerBillingClient";
import { tenantClient } from "../services/tenantClient";

type BillingPlanTier = "starter" | "growth" | "premium" | "enterprise";
type InvoicePaymentStatus = "paid" | "pending" | "overdue" | "refunding" | "unavailable";
type BillingDataSource = "api" | "partial" | "mock";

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
  starter: { label: "Starter", tone: "info" },
  growth: { label: "Growth", tone: "neutral" },
  premium: { label: "Premium", tone: "warning" },
  enterprise: { label: "Enterprise", tone: "specialty" }
};

// Dữ liệu mẫu offline CHỈ dùng khi listTenants() lỗi hoặc TẤT CẢ lời gọi getTenantBillingDetail thất bại (vd thiếu VITE_API_BASE_URL).
const fallbackBillingRows: TenantBillingSummaryRow[] = [
  {
    tenantId: "tenant-medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    tenantSlug: "medicare-demo",
    planTier: "enterprise",
    planLabel: "Enterprise",
    monthlyAmount: 349,
    hasBillingData: true,
    invoiceCode: "INV-DEMO-001",
    billingCycle: "Kỳ mẫu hiện tại",
    invoiceStatus: "paid",
    dueDateLabel: "02/05/2026"
  },
  {
    tenantId: "tenant-mat-saigon",
    tenantName: "Bệnh viện Mắt Sài Gòn Clinic",
    tenantSlug: "mat-saigon",
    planTier: "premium",
    planLabel: "Premium",
    monthlyAmount: 149,
    hasBillingData: true,
    invoiceCode: "INV-DEMO-002",
    billingCycle: "Kỳ mẫu hiện tại",
    invoiceStatus: "paid",
    dueDateLabel: "03/05/2026"
  },
  {
    tenantId: "tenant-rhm-hadong",
    tenantName: "Nha khoa Răng Hàm Mặt Hà Đông",
    tenantSlug: "rhm-hadong",
    planTier: "growth",
    planLabel: "Growth",
    monthlyAmount: 79,
    hasBillingData: true,
    invoiceCode: "INV-DEMO-003",
    billingCycle: "Kỳ mẫu hiện tại",
    invoiceStatus: "pending",
    dueDateLabel: "15/05/2026"
  },
  {
    tenantId: "tenant-saigon-q1",
    tenantName: "Phòng khám Sài Gòn Quận 1",
    tenantSlug: "clinic-saigon-q1",
    planTier: "premium",
    planLabel: "Premium",
    monthlyAmount: 149,
    hasBillingData: true,
    invoiceCode: "INV-DEMO-004",
    billingCycle: "Kỳ mẫu hiện tại",
    invoiceStatus: "overdue",
    dueDateLabel: "01/05/2026"
  },
  {
    tenantId: "tenant-tamduc-derm",
    tenantName: "Phòng khám Da liễu Tâm Đức",
    tenantSlug: "tamduc-derm",
    planTier: "starter",
    planLabel: "Starter",
    monthlyAmount: 29,
    hasBillingData: true,
    invoiceCode: "INV-DEMO-005",
    billingCycle: "Kỳ mẫu hiện tại",
    invoiceStatus: "refunding",
    dueDateLabel: "05/05/2026"
  }
];

const rows = ref<TenantBillingSummaryRow[]>([]);
const loading = ref(false);
const dataSource = ref<BillingDataSource>("api");
const unavailableTenantCount = ref(0);
const loadNotice = ref<string | null>(null);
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

function mapInvoiceStatus(status: OwnerBillingInvoiceStatus): Exclude<InvoicePaymentStatus, "refunding" | "unavailable"> {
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
    planLabel: detail.planName || planMeta[tier].label,
    monthlyAmount: Number.isFinite(detail.mrr) ? detail.mrr : 0,
    hasBillingData: true,
    invoiceCode: latestInvoice?.invoiceNumber ?? "Chưa có hóa đơn",
    billingCycle: latestInvoice?.period ?? "—",
    invoiceStatus: latestInvoice ? mapInvoiceStatus(latestInvoice.status) : "unavailable",
    dueDateLabel: latestInvoice
      ? `Hạn ${formatDueDate(latestInvoice.dueDate)}`
      : detail.nextInvoiceDate
        ? `Kỳ kế ${formatDueDate(detail.nextInvoiceDate)}`
        : "—"
  };
}

function mapUnavailableBillingRow(tenant: TenantSummary): TenantBillingSummaryRow {
  const tier = normalizePlanTier(tenant.planCode);
  return {
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    planTier: tier,
    planLabel: tenant.planDisplayName || planMeta[tier].label,
    monthlyAmount: 0,
    hasBillingData: false,
    invoiceCode: "—",
    billingCycle: "—",
    invoiceStatus: "unavailable",
    dueDateLabel: "Chưa tải được dữ liệu billing"
  };
}

// Chỉ cộng MRR từ những phòng khám có dữ liệu billing hợp lệ (bỏ qua các tenant unavailable).
const billedRows = computed(() => rows.value.filter((row) => row.hasBillingData));
const totalMrr = computed(() => billedRows.value.reduce((total, row) => total + row.monthlyAmount, 0));
const estimatedArr = computed(() => totalMrr.value * 12);

const invoicedRows = computed(() =>
  rows.value.filter((row) => row.hasBillingData && row.invoiceStatus !== "unavailable")
);
const paidCount = computed(() => invoicedRows.value.filter((row) => row.invoiceStatus === "paid").length);
const collectionRate = computed(() => {
  if (invoicedRows.value.length === 0) return "—";
  return `${Math.round((paidCount.value / invoicedRows.value.length) * 100)}%`;
});
const overdueCount = computed(() => rows.value.filter((row) => row.invoiceStatus === "overdue").length);

const planRevenueBreakdown = computed(() => {
  const tiers: BillingPlanTier[] = ["starter", "growth", "premium", "enterprise"];
  const grandTotal = Math.max(totalMrr.value, 1);

  return tiers.map((tier) => {
    const matched = billedRows.value.filter((row) => row.planTier === tier);
    const revenue = matched.reduce((sum, row) => sum + row.monthlyAmount, 0);
    return {
      tier,
      label: planMeta[tier].label,
      tone: planMeta[tier].tone,
      tenantCount: matched.length,
      revenue,
      sharePercent: totalMrr.value > 0 ? Math.round((revenue / grandTotal) * 100) : 0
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

const dataSourceLabel = computed(() => {
  if (dataSource.value === "mock") {
    return "Chế độ dữ liệu mẫu";
  }
  if (dataSource.value === "partial") {
    return `Đã đồng bộ · ${unavailableTenantCount.value} phòng khám chưa có hóa đơn`;
  }
  return "Đã đồng bộ doanh thu";
});

const dataSourceTone = computed(() => {
  if (dataSource.value === "api") {
    return "success" as const;
  }
  return "warning" as const;
});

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
    case "unavailable":
      return "Chưa có dữ liệu hóa đơn";
  }
}

function invoiceStatusTone(status: InvoicePaymentStatus) {
  if (status === "paid") return "success";
  if (status === "overdue") return "danger";
  if (status === "refunding") return "info";
  if (status === "unavailable") return "neutral";
  return "warning";
}

function resetFilters() {
  searchQuery.value = "";
  planFilter.value = "all";
  statusFilter.value = "all";
}

async function loadBillingOverview() {
  loading.value = true;
  loadNotice.value = null;
  unavailableTenantCount.value = 0;

  try {
    const tenants = (await tenantClient.listTenants()).slice(0, MAX_TENANTS_FETCH);

    if (tenants.length === 0) {
      rows.value = [];
      dataSource.value = "api";
      return;
    }

    const settled = await Promise.allSettled(
      tenants.map((tenant) => ownerBillingClient.getTenantBillingDetail(tenant.id))
    );

    const mappedRows: TenantBillingSummaryRow[] = [];
    let succeededCount = 0;
    let failedCount = 0;

    settled.forEach((result, index) => {
      const tenant = tenants[index];
      if (result.status === "fulfilled") {
        succeededCount += 1;
        mappedRows.push(mapBillingDetailToRow(tenant, result.value));
      } else {
        failedCount += 1;
        mappedRows.push(mapUnavailableBillingRow(tenant));
      }
    });

    // Nếu TẤT CẢ lời gọi getTenantBillingDetail đều thất bại (vd thiếu VITE_API_BASE_URL) -> dùng dữ liệu mẫu offline rõ ràng.
    if (succeededCount === 0) {
      rows.value = fallbackBillingRows;
      dataSource.value = "mock";
      loadNotice.value =
        "Chưa kết nối được Owner Billing API (kiểm tra biến VITE_API_BASE_URL hoặc dịch vụ billing-service). Đang hiển thị dữ liệu mẫu offline.";
      return;
    }

    rows.value = mappedRows;
    unavailableTenantCount.value = failedCount;

    if (failedCount > 0) {
      dataSource.value = "partial";
      loadNotice.value = `Đã tải billing của ${succeededCount}/${tenants.length} phòng khám. ${failedCount} phòng khám chưa có dữ liệu billing (không tính vào tổng MRR).`;
    } else {
      dataSource.value = "api";
    }
  } catch (loadError) {
    rows.value = fallbackBillingRows;
    dataSource.value = "mock";
    loadNotice.value =
      loadError instanceof Error
        ? `Không tải được danh sách phòng khám (${loadError.message}). Đang hiển thị dữ liệu mẫu offline.`
        : "Không tải được danh sách phòng khám. Đang hiển thị dữ liệu mẫu offline.";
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
          Tổng hợp doanh thu định kỳ theo từng gói dịch vụ Starter, Growth, Premium, Enterprise và theo dõi hóa đơn mới nhất của từng phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton label="Đồng bộ doanh thu" variant="secondary" :loading="loading" @click="loadBillingOverview" />
      </div>
    </section>

    <StatePanel
      v-if="loadNotice"
      title="Trạng thái kết nối Billing API"
      :description="loadNotice"
      tone="warning"
    >
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadBillingOverview" />
      </template>
    </StatePanel>

    <section class="kpi-grid" aria-label="KPI thanh toán nền tảng">
      <KPITile
        label="Tổng doanh thu tháng (MRR)"
        :value="formatCurrency(totalMrr)"
        :meta="`Tổng hợp từ ${billedRows.length} phòng khám có dữ liệu`"
        tone="primary"
      />
      <KPITile label="Doanh thu năm ước tính (ARR)" :value="formatCurrency(estimatedArr)" meta="Quy đổi 12 tháng từ doanh thu thực" tone="success" />
      <KPITile
        label="Tỷ lệ thu đúng hạn"
        :value="collectionRate"
        :meta="`${paidCount}/${invoicedRows.length} hóa đơn mới nhất đã thu`"
        tone="info"
      />
      <KPITile label="Hóa đơn quá hạn" :value="overdueCount" meta="Cần nhắc phí hoặc xem xét tạm ngưng" tone="danger" />
    </section>

    <AppCard>
      <header class="section-header">
        <div>
          <h3>Doanh thu theo gói dịch vụ</h3>
          <p>Phân bổ MRR thực tế trên 4 phân khúc Starter / Growth / Premium / Enterprise.</p>
        </div>
        <RouterLink to="/plans">
          <AppButton label="Quản lý gói & module →" variant="ghost" />
        </RouterLink>
      </header>

      <div class="plan-breakdown-grid">
        <article v-for="tier in planRevenueBreakdown" :key="tier.tier" class="tier-card">
          <div class="tier-top">
            <PlanBadge :label="tier.label" :tone="tier.tone" />
            <span class="tier-share">{{ tier.sharePercent }}%</span>
          </div>
          <strong class="tier-revenue">{{ formatCurrency(tier.revenue) }}</strong>
          <small>{{ tier.tenantCount }} phòng khám có dữ liệu</small>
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
          placeholder="Tìm phòng khám, mã định danh hoặc mã hóa đơn..."
          aria-label="Tìm hóa đơn phòng khám"
        />
        <select v-model="planFilter" class="filter-select" aria-label="Lọc theo gói dịch vụ">
          <option value="all">Tất cả gói dịch vụ</option>
          <option value="starter">Starter</option>
          <option value="growth">Growth</option>
          <option value="premium">Premium</option>
          <option value="enterprise">Enterprise</option>
        </select>
        <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái hóa đơn">
          <option value="all">Tất cả trạng thái</option>
          <option value="paid">Đã thanh toán</option>
          <option value="pending">Chờ thanh toán</option>
          <option value="overdue">Quá hạn</option>
          <option value="refunding">Đang hoàn tiền</option>
          <option value="unavailable">Chưa có dữ liệu hóa đơn</option>
        </select>
        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <StatePanel
        v-if="loading && rows.length === 0"
        title="Đang tổng hợp dữ liệu thanh toán"
        description="Hệ thống đang đọc danh sách phòng khám và trạng thái hóa đơn từ Owner Billing API."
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
          <span>Gói</span>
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
            <PlanBadge :label="row.planLabel" :tone="planMeta[row.planTier].tone" />
          </div>
          <div class="invoice-cell">
            <code>{{ row.invoiceCode }}</code>
            <small>{{ row.billingCycle }} · {{ row.dueDateLabel }}</small>
          </div>
          <strong class="amount">{{ row.hasBillingData ? formatCurrency(row.monthlyAmount) : "—" }}</strong>
          <div>
            <StatusPill :label="invoiceStatusLabel(row.invoiceStatus)" :tone="invoiceStatusTone(row.invoiceStatus)" />
          </div>
          <div class="action-cell">
            <RouterLink :to="`/clinics/${row.tenantId}/billing`">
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
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-status-success));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-status-success) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading h2,
.page-heading p,
.section-header h3,
.section-header p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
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
}

.tier-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.tier-share {
  font-size: 12px;
  font-weight: 800;
  color: var(--color-text-secondary);
}

.tier-revenue {
  font-size: 22px;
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
  grid-template-columns: minmax(220px, 1.4fr) repeat(2, minmax(150px, 0.7fr)) auto;
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.filter-input,
.filter-select {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.billing-table {
  display: grid;
  gap: var(--space-2);
}

.billing-row {
  display: grid;
  grid-template-columns: minmax(190px, 1.3fr) 115px minmax(170px, 1.1fr) 90px 156px auto;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-elevated);
}

.billing-row--head {
  border: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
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
}

.tenant-cell small,
.invoice-cell small {
  margin-top: 2px;
  color: var(--color-text-secondary);
  font-size: 11px;
}

.invoice-cell code {
  font-family: var(--font-family-mono);
  font-size: 12px;
  color: var(--color-brand-primary);
}

.amount {
  font-size: 14px;
  color: var(--color-text-primary);
}

a {
  text-decoration: none;
}

@media (max-width: 1140px) {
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
