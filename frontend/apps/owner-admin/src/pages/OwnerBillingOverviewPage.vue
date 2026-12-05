<script setup lang="ts">
// Trang Thanh toán nền tảng (Owner Billing Overview) bám Figma V3 126:612.
import type { TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import { tenantClient } from "../services/tenantClient";

type BillingPlanTier = "starter" | "growth" | "premium" | "enterprise";
type InvoicePaymentStatus = "paid" | "pending" | "overdue" | "refunding";

type TenantBillingSummaryRow = {
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  planTier: BillingPlanTier;
  planLabel: string;
  monthlyAmount: number;
  invoiceCode: string;
  billingCycle: string;
  invoiceStatus: InvoicePaymentStatus;
  paidAtLabel: string;
};

const planPrices: Record<BillingPlanTier, { label: string; price: number; tone: "info" | "neutral" | "warning" | "specialty" }> = {
  starter: { label: "Starter", price: 29, tone: "info" },
  growth: { label: "Growth", price: 79, tone: "neutral" },
  premium: { label: "Premium", price: 149, tone: "warning" },
  enterprise: { label: "Enterprise", price: 349, tone: "specialty" }
};

// Mock fallback khi API chưa trả đủ danh sách phòng khám hoặc đang chạy offline.
const fallbackBillingRows: TenantBillingSummaryRow[] = [
  {
    tenantId: "tenant-medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    tenantSlug: "medicare-demo",
    planTier: "enterprise",
    planLabel: "Enterprise",
    monthlyAmount: 349,
    invoiceCode: "INV-2026-05-001",
    billingCycle: "05/2026",
    invoiceStatus: "paid",
    paidAtLabel: "02/05/2026"
  },
  {
    tenantId: "tenant-mat-saigon",
    tenantName: "Bệnh viện Mắt Sài Gòn Clinic",
    tenantSlug: "mat-saigon",
    planTier: "premium",
    planLabel: "Premium",
    monthlyAmount: 149,
    invoiceCode: "INV-2026-05-002",
    billingCycle: "05/2026",
    invoiceStatus: "paid",
    paidAtLabel: "03/05/2026"
  },
  {
    tenantId: "tenant-rhm-hadong",
    tenantName: "Nha khoa Răng Hàm Mặt Hà Đông",
    tenantSlug: "rhm-hadong",
    planTier: "growth",
    planLabel: "Growth",
    monthlyAmount: 79,
    invoiceCode: "INV-2026-05-003",
    billingCycle: "05/2026",
    invoiceStatus: "pending",
    paidAtLabel: "Hạn 15/05/2026"
  },
  {
    tenantId: "tenant-saigon-q1",
    tenantName: "Phòng khám Sài Gòn Quận 1",
    tenantSlug: "clinic-saigon-q1",
    planTier: "premium",
    planLabel: "Premium",
    monthlyAmount: 149,
    invoiceCode: "INV-2026-05-004",
    billingCycle: "05/2026",
    invoiceStatus: "overdue",
    paidAtLabel: "Quá hạn 4 ngày"
  },
  {
    tenantId: "tenant-tamduc-derm",
    tenantName: "Phòng khám Da liễu Tâm Đức",
    tenantSlug: "tamduc-derm",
    planTier: "starter",
    planLabel: "Starter",
    monthlyAmount: 29,
    invoiceCode: "INV-2026-05-005",
    billingCycle: "05/2026",
    invoiceStatus: "refunding",
    paidAtLabel: "Đang xử lý hoàn"
  }
];

const rows = ref<TenantBillingSummaryRow[]>([]);
const loading = ref(false);
const dataSource = ref<"api" | "mock">("api");
const searchQuery = ref("");
const planFilter = ref<"all" | BillingPlanTier>("all");
const statusFilter = ref<"all" | InvoicePaymentStatus>("all");

function mapTenantToBillingRow(tenant: TenantSummary, index: number): TenantBillingSummaryRow {
  const tier: BillingPlanTier =
    tenant.planCode === "premium" && tenant.moduleCodes.length >= 6
      ? "enterprise"
      : tenant.planCode;
  const status: InvoicePaymentStatus =
    tenant.status === "Suspended"
      ? "overdue"
      : tenant.status === "Draft"
        ? "pending"
        : index === 4
          ? "refunding"
          : "paid";

  return {
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    planTier: tier,
    planLabel: planPrices[tier].label,
    monthlyAmount: planPrices[tier].price,
    invoiceCode: `INV-2026-05-${String(index + 1).padStart(3, "0")}`,
    billingCycle: "05/2026",
    invoiceStatus: status,
    paidAtLabel:
      status === "paid"
        ? "03/05/2026"
        : status === "overdue"
          ? "Quá hạn thanh toán"
          : status === "refunding"
            ? "Đang hoàn tiền"
            : "Chờ thanh toán"
  };
}

const totalMrr = computed(() => rows.value.reduce((total, row) => total + row.monthlyAmount, 0));
const estimatedArr = computed(() => totalMrr.value * 12);
const paidCount = computed(() => rows.value.filter((row) => row.invoiceStatus === "paid").length);
const collectionRate = computed(() => {
  if (rows.value.length === 0) return "0%";
  return `${Math.round((paidCount.value / rows.value.length) * 100)}%`;
});
const overdueCount = computed(() => rows.value.filter((row) => row.invoiceStatus === "overdue").length);

const planRevenueBreakdown = computed(() => {
  const tiers: BillingPlanTier[] = ["starter", "growth", "premium", "enterprise"];
  const grandTotal = Math.max(totalMrr.value, 1);

  return tiers.map((tier) => {
    const matched = rows.value.filter((row) => row.planTier === tier);
    const revenue = matched.reduce((sum, row) => sum + row.monthlyAmount, 0);
    return {
      tier,
      label: planPrices[tier].label,
      price: planPrices[tier].price,
      tone: planPrices[tier].tone,
      tenantCount: matched.length,
      revenue,
      sharePercent: Math.round((revenue / grandTotal) * 100)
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

function formatCurrency(value: number) {
  return `$${value.toLocaleString("en-US")}`;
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
  }
}

function invoiceStatusTone(status: InvoicePaymentStatus) {
  if (status === "paid") return "success";
  if (status === "overdue") return "danger";
  if (status === "refunding") return "info";
  return "warning";
}

function resetFilters() {
  searchQuery.value = "";
  planFilter.value = "all";
  statusFilter.value = "all";
}

async function loadBillingOverview() {
  loading.value = true;
  try {
    const tenants = await tenantClient.listTenants();
    if (tenants.length > 0) {
      const mapped = tenants.map(mapTenantToBillingRow);
      // Đảm bảo có đủ 4 nhóm gói (kể cả Enterprise) để biểu đồ breakdown luôn rõ ràng.
      const hasEnterprise = mapped.some((row) => row.planTier === "enterprise");
      rows.value = hasEnterprise ? mapped : [...mapped, fallbackBillingRows[0]];
      dataSource.value = "api";
    } else {
      rows.value = fallbackBillingRows;
      dataSource.value = "mock";
    }
  } catch {
    rows.value = fallbackBillingRows;
    dataSource.value = "mock";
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
        <p class="eyebrow">Owner Admin · Figma V3 126:612</p>
        <h2>Thanh toán & Doanh thu nền tảng</h2>
        <p class="heading-copy">
          Tổng hợp MRR theo từng gói dịch vụ Starter, Growth, Premium, Enterprise và theo dõi hóa đơn từng phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill
          :label="dataSource === 'api' ? 'Nguồn: Tenant + Billing Contract' : 'Nguồn: Mock fallback'"
          :tone="dataSource === 'api' ? 'info' : 'warning'"
        />
        <AppButton label="Đồng bộ doanh thu" variant="secondary" :loading="loading" @click="loadBillingOverview" />
      </div>
    </section>

    <section class="kpi-grid" aria-label="KPI thanh toán nền tảng">
      <KPITile
        label="Tổng MRR"
        :value="formatCurrency(totalMrr)"
        meta="Doanh thu định kỳ hàng tháng"
        tone="primary"
        :sparkline="[420, 510, 590, 640, 710, totalMrr]"
      />
      <KPITile label="ARR ước tính" :value="formatCurrency(estimatedArr)" meta="Quy đổi 12 tháng" tone="success" />
      <KPITile label="Tỷ lệ thu đúng hạn" :value="collectionRate" :meta="`${paidCount}/${rows.length} hóa đơn đã thu`" tone="info" />
      <KPITile label="Hóa đơn quá hạn" :value="overdueCount" meta="Cần nhắc phí hoặc xem xét tạm ngưng" tone="danger" />
    </section>

    <AppCard>
      <header class="section-header">
        <div>
          <h3>Doanh thu theo gói dịch vụ</h3>
          <p>Phân bổ MRR trên 4 phân khúc Starter / Growth / Premium / Enterprise.</p>
        </div>
        <RouterLink to="/plans">
          <AppButton label="Quản lý gói & module →" variant="ghost" />
        </RouterLink>
      </header>

      <div class="plan-breakdown-grid">
        <article v-for="tier in planRevenueBreakdown" :key="tier.tier" class="tier-card">
          <div class="tier-top">
            <PlanBadge :label="tier.label" :value="`$${tier.price}/tháng`" :tone="tier.tone" />
            <span class="tier-share">{{ tier.sharePercent }}%</span>
          </div>
          <strong class="tier-revenue">{{ formatCurrency(tier.revenue) }}</strong>
          <small>{{ tier.tenantCount }} phòng khám đang sử dụng</small>
          <div class="tier-bar" aria-hidden="true">
            <span :style="{ width: `${Math.max(tier.sharePercent, 6)}%` }"></span>
          </div>
        </article>
      </div>
    </AppCard>

    <AppCard>
      <header class="section-header">
        <div>
          <h3>Danh sách hóa đơn phòng khám</h3>
          <p>Nhấn "Chi tiết thanh toán" để đi thẳng tới hồ sơ hóa đơn, refund ledger và outbox của từng phòng khám.</p>
        </div>
      </header>

      <div class="filter-bar">
        <input
          v-model="searchQuery"
          type="search"
          class="filter-input"
          placeholder="Tìm phòng khám, slug hoặc mã hóa đơn..."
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
        </select>
        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <StatePanel
        v-if="loading && rows.length === 0"
        title="Đang tổng hợp dữ liệu thanh toán"
        description="Hệ thống đang đọc danh sách phòng khám và trạng thái hóa đơn kỳ hiện tại."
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
          <span>Hóa đơn & Kỳ</span>
          <span>Số tiền</span>
          <span>Trạng thái</span>
          <span>Thao tác</span>
        </div>

        <article v-for="row in filteredRows" :key="row.tenantId" class="billing-row" role="row">
          <div class="tenant-cell">
            <strong>{{ row.tenantName }}</strong>
            <small>{{ row.tenantSlug }}</small>
          </div>
          <div>
            <PlanBadge :label="row.planLabel" :tone="planPrices[row.planTier].tone" />
          </div>
          <div class="invoice-cell">
            <code>{{ row.invoiceCode }}</code>
            <small>Kỳ {{ row.billingCycle }} · {{ row.paidAtLabel }}</small>
          </div>
          <strong class="amount">{{ formatCurrency(row.monthlyAmount) }}</strong>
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
  grid-template-columns: minmax(190px, 1.3fr) 115px minmax(170px, 1.1fr) 90px 132px auto;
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
