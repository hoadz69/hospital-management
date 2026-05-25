<script setup lang="ts">
import { computed, ref } from "vue";
import { AppButton, StatusPill } from "@clinic-saas/ui";
import {
  buildPaymentInvoiceRows,
  buildPaymentReconciliationDraft,
  buildRevenueChartBarsForRange,
  createPaymentInvoicePdfDraft,
  findPaymentInvoiceById,
  paymentChartRanges,
  recordPaymentRefundRequest,
  selectPaymentReconciliationRow,
  type PaymentChartRange,
  type PaymentInvoicePdfDraft,
  type PaymentInvoiceRow,
  type PaymentInvoiceStatus,
  type PaymentReconciliationRow,
  type PaymentReconciliationStatus
} from "../components/paymentInvoicesModel";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type BillingLocalActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const activeTab = ref<"invoices" | "payments">("invoices");
const selectedRange = ref<PaymentChartRange["value"]>("30d");
const billingActionStatus = ref("");
const invoices = buildPaymentInvoiceRows();
const selectedInvoice = ref<PaymentInvoiceRow | null>(null);
const invoicePdfDraft = ref<PaymentInvoicePdfDraft | null>(null);
const billingLocalActionDraft = ref<BillingLocalActionDraft | null>(null);
const paymentDraft = ref(buildPaymentReconciliationDraft());
const selectedRevenueChartBars = computed(() => buildRevenueChartBarsForRange(selectedRange.value));
const selectedPayment = computed(
  () => paymentDraft.value.rows.find((row) => row.id === paymentDraft.value.selectedPaymentId) ?? null
);

function statusTone(status: PaymentInvoiceStatus): PillTone {
  const tones: Record<PaymentInvoiceStatus, PillTone> = {
    paid: "success",
    pending: "warning",
    refunded: "info",
    overdue: "danger"
  };

  return tones[status];
}

function reconciliationTone(status: PaymentReconciliationStatus): PillTone {
  const tones: Record<PaymentReconciliationStatus, PillTone> = {
    matched: "success",
    pending: "warning",
    refund_requested: "info"
  };

  return tones[status];
}

function recordInvoiceAction(invoice: PaymentInvoiceRow, action: "view" | "export") {
  if (action === "view") {
    selectedInvoice.value = findPaymentInvoiceById(invoice.id);
    invoicePdfDraft.value = null;
    billingActionStatus.value =
      selectedInvoice.value === null
        ? `Không tìm thấy invoice ${invoice.id} trong snapshot local.`
        : `Đang xem invoice ${invoice.id} trong snapshot local; billing detail API vẫn là slice backend sau.`;
    return;
  }

  invoicePdfDraft.value = createPaymentInvoicePdfDraft(invoice);
  billingActionStatus.value =
    `${invoicePdfDraft.value.fileName}: dựng PDF draft local cho ${invoice.patient}; billing PDF export API vẫn là scope sau.`;
}

function selectBillingTab(tab: "invoices" | "payments") {
  activeTab.value = tab;
  billingLocalActionDraft.value = {
    label: tab === "invoices" ? "Local invoice workspace" : "Local payment workspace",
    title: tab === "invoices" ? "Invoices" : "Payments reconciliation",
    detail:
      tab === "invoices"
        ? "Đang xem invoice snapshot local theo Figma frame 123:251."
        : "Đang xem payment reconciliation draft local với refund request state.",
    backendScope:
      tab === "invoices"
        ? "Billing invoice API, PDF persistence và email delivery vẫn là backend/provider slice sau."
        : "Billing payment ledger, refund API và reconciliation worker vẫn là backend/provider slice sau."
  };
  billingActionStatus.value =
    tab === "invoices"
      ? "UI-only: xem Invoices theo Figma frame 123:251; dữ liệu vẫn là Figma local tới khi billing API sẵn sàng."
      : "Payments reconciliation draft local active; billing payment/refund API vẫn là slice backend sau.";
}

function selectRevenueRange(range: PaymentChartRange["value"]) {
  selectedRange.value = range;
  billingLocalActionDraft.value = {
    label: "Local revenue range",
    title: range,
    detail: `Chart local đã đổi sang khoảng ${range}.`,
    backendScope: "Billing analytics API với filter thật và read-model persistence vẫn là backend slice sau."
  };
  billingActionStatus.value =
    `Đã đổi revenue range ${range} trong chart local; billing analytics API có filter thật vẫn là slice backend sau.`;
}

function selectPaymentRow(payment: PaymentReconciliationRow) {
  paymentDraft.value = selectPaymentReconciliationRow(paymentDraft.value, payment.id);
  billingLocalActionDraft.value = {
    label: "Local payment detail",
    title: payment.id,
    detail: `${payment.invoiceId} · ${payment.method} · ${payment.amount}.`,
    backendScope: "Payment ledger detail API, settlement audit và provider reconciliation vẫn là backend slice sau."
  };
  billingActionStatus.value =
    `${payment.id}: đang xem payment reconciliation local; chưa gọi payment ledger hoặc refund API.`;
}

function requestRefund(payment: PaymentReconciliationRow) {
  paymentDraft.value = recordPaymentRefundRequest(paymentDraft.value, payment.id);
  billingLocalActionDraft.value = {
    label: "Local refund request",
    title: payment.id,
    detail: `${payment.invoiceId}: refund request được ghi nhận trong draft local.`,
    backendScope: "Refund API, payment provider reversal, webhook/audit persistence vẫn là backend/provider slice sau."
  };
  billingActionStatus.value =
    `${payment.id}: đã ghi nhận refund request trong draft local; billing refund API vẫn là backend slice sau.`;
}
</script>

<template>
  <section class="payments-page">
    <div class="tabs" role="tablist" aria-label="Payments views">
      <button
        type="button"
        role="tab"
        :aria-selected="activeTab === 'invoices'"
        :class="{ active: activeTab === 'invoices' }"
        @click="selectBillingTab('invoices')"
      >
        Invoices
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="activeTab === 'payments'"
        :class="{ active: activeTab === 'payments' }"
        @click="selectBillingTab('payments')"
      >
        Payments
      </button>
    </div>

    <section class="revenue-card" aria-labelledby="revenue-title">
      <div class="card-heading">
        <h2 id="revenue-title">Doanh thu</h2>
        <div class="range-tabs" role="tablist" aria-label="Revenue range">
          <button
            v-for="range in paymentChartRanges"
            :key="range.value"
            type="button"
            :class="{ active: selectedRange === range.value }"
            @click="selectRevenueRange(range.value)"
          >
            {{ range.label }}
          </button>
        </div>
      </div>

      <div class="chart-shell" aria-label="Bieu do doanh thu">
        <div class="chart-bars">
          <span
            v-for="bar in selectedRevenueChartBars"
            :key="bar.id"
            class="chart-bar"
            :style="{ height: `${bar.height}px` }"
          />
        </div>
      </div>
    </section>

    <section v-if="activeTab === 'invoices'" class="invoice-panel" aria-labelledby="payments-invoice-title">
      <div class="invoice-row invoice-row--head" role="row">
        <span role="columnheader">Invoice #</span>
        <span role="columnheader">Patient</span>
        <span role="columnheader">Date</span>
        <span role="columnheader">Amount</span>
        <span role="columnheader">Status</span>
        <span role="columnheader" aria-label="Actions" />
      </div>

      <article v-for="invoice in invoices" :key="invoice.id" class="invoice-row" role="row">
        <strong role="cell">{{ invoice.id }}</strong>
        <span role="cell">{{ invoice.patient }}</span>
        <span role="cell">{{ invoice.date }}</span>
        <strong role="cell">{{ invoice.amount }}</strong>
        <div role="cell">
          <StatusPill :label="invoice.statusLabel" :tone="statusTone(invoice.status)" />
        </div>
        <div class="row-actions" role="cell">
          <AppButton label="View" variant="secondary" @click="recordInvoiceAction(invoice, 'view')" />
          <AppButton label="Export PDF" variant="secondary" @click="recordInvoiceAction(invoice, 'export')" />
        </div>
      </article>
    </section>

    <section
      v-if="activeTab === 'invoices' && selectedInvoice"
      class="invoice-detail-panel"
      aria-labelledby="invoice-detail-title"
    >
      <p>Invoice detail local</p>
      <h2 id="invoice-detail-title">{{ selectedInvoice.id }} · {{ selectedInvoice.patient }}</h2>
      <dl>
        <div>
          <dt>Ngày</dt>
          <dd>{{ selectedInvoice.date }}</dd>
        </div>
        <div>
          <dt>Số tiền</dt>
          <dd>{{ selectedInvoice.amount }}</dd>
        </div>
        <div>
          <dt>Trạng thái</dt>
          <dd>{{ selectedInvoice.statusLabel }}</dd>
        </div>
      </dl>
    </section>

    <section
      v-if="activeTab === 'invoices' && invoicePdfDraft"
      class="invoice-detail-panel"
      aria-labelledby="invoice-pdf-draft-title"
    >
      <p>Invoice PDF draft local</p>
      <h2 id="invoice-pdf-draft-title">{{ invoicePdfDraft.fileName }}</h2>
      <dl>
        <div>
          <dt>Invoice</dt>
          <dd>{{ invoicePdfDraft.invoiceId }}</dd>
        </div>
        <div>
          <dt>Bệnh nhân</dt>
          <dd>{{ invoicePdfDraft.patient }}</dd>
        </div>
        <div>
          <dt>Số tiền</dt>
          <dd>{{ invoicePdfDraft.amount }}</dd>
        </div>
        <div>
          <dt>Trạng thái</dt>
          <dd>{{ invoicePdfDraft.statusLabel }}</dd>
        </div>
      </dl>
      <span>{{ invoicePdfDraft.exportedAtLabel }}; chưa gọi billing PDF export API.</span>
    </section>

    <section v-if="activeTab === 'payments'" class="payment-reconciliation-panel" aria-labelledby="payments-recon-title">
      <div class="payment-reconciliation-heading">
        <div>
          <p>Payment reconciliation local</p>
          <h2 id="payments-recon-title">Payment ledger draft</h2>
        </div>
        <span>Billing payment/refund API chưa wired; thao tác chỉ cập nhật draft local.</span>
      </div>

      <div class="payment-row payment-row--head" role="row">
        <span role="columnheader">Payment #</span>
        <span role="columnheader">Invoice</span>
        <span role="columnheader">Method</span>
        <span role="columnheader">Collected</span>
        <span role="columnheader">Amount</span>
        <span role="columnheader">Status</span>
        <span role="columnheader" aria-label="Actions" />
      </div>

      <article
        v-for="payment in paymentDraft.rows"
        :key="payment.id"
        class="payment-row"
        :class="{ 'payment-row--selected': selectedPayment?.id === payment.id }"
        role="row"
      >
        <strong role="cell">{{ payment.id }}</strong>
        <span role="cell">{{ payment.invoiceId }}</span>
        <span role="cell">{{ payment.method }}</span>
        <span role="cell">{{ payment.collectedAt }}</span>
        <strong role="cell">{{ payment.amount }}</strong>
        <div role="cell">
          <StatusPill :label="payment.statusLabel" :tone="reconciliationTone(payment.status)" />
        </div>
        <div class="row-actions" role="cell">
          <AppButton label="View" variant="secondary" @click="selectPaymentRow(payment)" />
          <AppButton
            label="Request refund"
            variant="secondary"
            :disabled="payment.status === 'refund_requested'"
            @click="requestRefund(payment)"
          />
        </div>
      </article>

      <aside v-if="selectedPayment" class="payment-detail-panel" aria-label="Payment reconciliation detail local">
        <p>{{ selectedPayment.id }} · {{ selectedPayment.patient }}</p>
        <span>{{ selectedPayment.note }}</span>
      </aside>
    </section>

    <p v-if="billingActionStatus" class="billing-action-status" role="status" aria-live="polite">
      {{ billingActionStatus }}
    </p>

    <section v-if="billingLocalActionDraft" class="billing-local-action-card" aria-labelledby="billing-local-action-title">
      <p>{{ billingLocalActionDraft.label }}</p>
      <h2 id="billing-local-action-title">{{ billingLocalActionDraft.title }}</h2>
      <span>{{ billingLocalActionDraft.detail }}</span>
      <small>{{ billingLocalActionDraft.backendScope }}</small>
    </section>
  </section>
</template>

<style scoped>
.payments-page {
  display: grid;
  gap: var(--space-4);
}

.tabs,
.range-tabs {
  display: flex;
  width: max-content;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.tabs button,
.range-tabs button {
  border: 0;
  border-radius: 6px;
  padding: 6px 14px;
  color: var(--color-text-secondary);
  background: transparent;
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.range-tabs button {
  padding: 4px 10px;
  font-size: 11px;
}

.tabs button.active,
.range-tabs button.active {
  color: var(--color-on-brand);
  background: var(--color-brand-primary);
}

.revenue-card,
.invoice-panel,
.invoice-detail-panel,
.payment-reconciliation-panel {
  overflow: hidden;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.revenue-card {
  display: grid;
  gap: var(--space-3);
  padding: 18px 20px;
}

.card-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.card-heading h2 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 800;
}

.chart-shell {
  height: 200px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: var(--space-4);
  background: color-mix(in srgb, var(--color-surface-muted) 78%, var(--color-surface-elevated));
}

.chart-bars {
  display: flex;
  height: 100%;
  align-items: end;
  justify-content: space-between;
  gap: var(--space-4);
}

.chart-bar {
  width: 20px;
  border-radius: 2px;
  background: var(--color-brand-primary);
}

.invoice-panel {
  display: grid;
}

.invoice-detail-panel {
  display: grid;
  gap: 8px;
  padding: 20px;
}

.invoice-detail-panel p,
.invoice-detail-panel h2,
.invoice-detail-panel dl,
.invoice-detail-panel dd {
  margin: 0;
}

.invoice-detail-panel p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
}

.invoice-detail-panel h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 22px;
}

.invoice-detail-panel dl {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.invoice-detail-panel div {
  display: grid;
  gap: 4px;
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
}

.invoice-detail-panel dt {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.invoice-detail-panel dd {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 800;
}

.invoice-row {
  display: grid;
  grid-template-columns: minmax(130px, 1fr) minmax(180px, 2fr) minmax(84px, 1fr) minmax(110px, 1fr) minmax(110px, 1fr) minmax(180px, 1fr);
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-4);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.invoice-row:first-child {
  border-top: 0;
}

.invoice-row--head {
  min-height: 42px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0;
}

.invoice-row strong {
  color: var(--color-text-primary);
  font-weight: 800;
}

.payment-reconciliation-panel {
  display: grid;
}

.payment-reconciliation-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  padding: 18px 20px;
}

.payment-reconciliation-heading div {
  display: grid;
  gap: 4px;
}

.payment-reconciliation-heading p,
.payment-reconciliation-heading h2,
.payment-reconciliation-heading span,
.payment-detail-panel p,
.payment-detail-panel span {
  margin: 0;
}

.payment-reconciliation-heading p,
.payment-detail-panel p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
}

.payment-reconciliation-heading h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 22px;
}

.payment-reconciliation-heading span,
.payment-detail-panel span {
  max-width: 420px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.payment-row {
  display: grid;
  grid-template-columns: minmax(130px, 1fr) minmax(120px, 1fr) minmax(92px, 0.8fr) minmax(112px, 1fr) minmax(110px, 1fr) minmax(130px, 1fr) minmax(190px, 1fr);
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-4);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.payment-row--head {
  min-height: 42px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.payment-row--selected {
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
}

.payment-row strong {
  color: var(--color-text-primary);
  font-weight: 800;
}

.payment-detail-panel {
  display: grid;
  gap: 6px;
  border-top: 1px solid var(--color-border-subtle);
  padding: 16px 20px;
  background: var(--color-surface-muted);
}

.row-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-start;
  gap: 6px;
}

.row-actions :deep(.app-button) {
  min-height: 26px;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 10px;
}

.billing-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.billing-local-action-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.billing-local-action-card p,
.billing-local-action-card h2,
.billing-local-action-card span,
.billing-local-action-card small {
  margin: 0;
}

.billing-local-action-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.billing-local-action-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.billing-local-action-card span,
.billing-local-action-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

@media (max-width: 920px) {
  .invoice-panel,
  .payment-reconciliation-panel {
    overflow-x: auto;
  }

  .invoice-row,
  .payment-row {
    min-width: 860px;
  }
}

@media (max-width: 640px) {
  .card-heading {
    align-items: flex-start;
    flex-direction: column;
  }

  .tabs,
  .range-tabs {
    width: 100%;
    overflow-x: auto;
  }

  .tabs button,
  .range-tabs button {
    flex: 1 0 auto;
  }

  .chart-bars {
    gap: var(--space-2);
  }

  .chart-bar {
    width: 14px;
  }

  .payment-reconciliation-heading {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
