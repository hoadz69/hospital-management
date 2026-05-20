<script setup lang="ts">
import { ref } from "vue";
import { AppButton, StatusPill } from "@clinic-saas/ui";
import {
  buildPaymentInvoiceRows,
  paymentChartRanges,
  revenueChartBars,
  type PaymentChartRange,
  type PaymentInvoiceRow,
  type PaymentInvoiceStatus
} from "../components/paymentInvoicesModel";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const activeTab = ref<"invoices" | "payments">("invoices");
const selectedRange = ref<PaymentChartRange["value"]>("30d");
const billingActionStatus = ref("");
const invoices = buildPaymentInvoiceRows();

function statusTone(status: PaymentInvoiceStatus): PillTone {
  const tones: Record<PaymentInvoiceStatus, PillTone> = {
    paid: "success",
    pending: "warning",
    refunded: "info",
    overdue: "danger"
  };

  return tones[status];
}

function recordInvoiceAction(invoice: PaymentInvoiceRow, action: "view" | "export") {
  const actionLabel = action === "view" ? "View invoice" : "Export PDF";
  const contractLabel = action === "view" ? "billing detail API" : "billing PDF export API";
  billingActionStatus.value =
    `UI-only: ${actionLabel} ${invoice.id} cho ${invoice.patient} chờ ${contractLabel}; chưa gọi persistence/export.`;
}
</script>

<template>
  <section class="payments-page">
    <div class="tabs" role="tablist" aria-label="Payments views">
      <button type="button" :class="{ active: activeTab === 'invoices' }" @click="activeTab = 'invoices'">
        Invoices
      </button>
      <button type="button" :class="{ active: activeTab === 'payments' }" @click="activeTab = 'payments'">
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
            @click="selectedRange = range.value"
          >
            {{ range.label }}
          </button>
        </div>
      </div>

      <div class="chart-shell" aria-label="Bieu do doanh thu">
        <div class="chart-bars">
          <span
            v-for="bar in revenueChartBars"
            :key="bar.id"
            class="chart-bar"
            :style="{ height: `${bar.height}px` }"
          />
        </div>
      </div>
    </section>

    <section class="invoice-panel" aria-labelledby="payments-invoice-title">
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

    <p v-if="billingActionStatus" class="billing-action-status" role="status" aria-live="polite">
      {{ billingActionStatus }}
    </p>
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
.invoice-panel {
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

@media (max-width: 920px) {
  .invoice-panel {
    overflow-x: auto;
  }

  .invoice-row {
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
}
</style>
