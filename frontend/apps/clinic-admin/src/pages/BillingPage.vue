<script setup lang="ts">
import { computed, ref } from "vue";
import { AppButton, MetricCard, StatePanel, StatusPill } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type MetricTone = "primary" | "success" | "warning" | "danger" | "neutral";
type InvoiceStatus = "paid" | "pending" | "overdue" | "cancelled";

type BillingMetric = {
  label: string;
  value: string;
  meta: string;
  tone: MetricTone;
};

type Invoice = {
  id: string;
  patient: string;
  service: string;
  issuedAt: string;
  dueAt: string;
  amount: number;
  method: string;
  status: InvoiceStatus;
};

type PaymentMethod = {
  label: string;
  amount: string;
  transactions: string;
  variance: string;
  tone: PillTone;
};

type AgingBucket = {
  label: string;
  value: string;
  detail: string;
  tone: PillTone;
};

const searchTerm = ref("");
const statusFilter = ref<"all" | InvoiceStatus>("all");
const actionInvoiceId = ref("");
const actionMessage = ref("");
const actionError = ref("");
const isActionPending = computed(() => actionInvoiceId.value.length > 0);

const invoices = ref<Invoice[]>([
  {
    id: "INV-2405-018",
    patient: "Nguyen Minh Anh",
    service: "Kham tong quat",
    issuedAt: "18/05/2026",
    dueAt: "18/05/2026",
    amount: 1250000,
    method: "The noi dia",
    status: "paid"
  },
  {
    id: "INV-2405-019",
    patient: "Tran Quoc Bao",
    service: "Tai kham tim mach",
    issuedAt: "18/05/2026",
    dueAt: "20/05/2026",
    amount: 940000,
    method: "Chuyen khoan",
    status: "pending"
  },
  {
    id: "INV-2405-020",
    patient: "Le Hoang Yen",
    service: "Xet nghiem mau",
    issuedAt: "17/05/2026",
    dueAt: "17/05/2026",
    amount: 680000,
    method: "Tien mat",
    status: "overdue"
  },
  {
    id: "INV-2405-021",
    patient: "Pham Gia Han",
    service: "Tu van dinh duong",
    issuedAt: "17/05/2026",
    dueAt: "17/05/2026",
    amount: 420000,
    method: "Vi dien tu",
    status: "paid"
  },
  {
    id: "INV-2405-022",
    patient: "Do Minh Khang",
    service: "Kham nhi",
    issuedAt: "16/05/2026",
    dueAt: "16/05/2026",
    amount: 510000,
    method: "The tin dung",
    status: "cancelled"
  }
]);

const paymentMethods: PaymentMethod[] = [
  { label: "The noi dia", amount: "18,4 tr", transactions: "24 giao dich", variance: "Khop POS", tone: "success" },
  { label: "Chuyen khoan", amount: "12,8 tr", transactions: "17 giao dich", variance: "Cho doi soat 2", tone: "warning" },
  { label: "Tien mat", amount: "7,6 tr", transactions: "13 giao dich", variance: "Da nop quy", tone: "success" },
  { label: "Vi dien tu", amount: "4,2 tr", transactions: "8 giao dich", variance: "Khong lech", tone: "info" }
];

const agingBuckets: AgingBucket[] = [
  { label: "Trong ngay", value: "2,1 tr", detail: "4 hoa don dang cho", tone: "info" },
  { label: "1-3 ngay", value: "680k", detail: "1 hoa don qua han", tone: "warning" },
  { label: "4-7 ngay", value: "0", detail: "Khong co cong no", tone: "success" },
  { label: "Tren 7 ngay", value: "0", detail: "Khong co cong no xau", tone: "success" }
];

const metrics = computed<BillingMetric[]>(() => {
  const paidTotal = invoices.value.filter((invoice) => invoice.status === "paid").reduce((sum, invoice) => sum + invoice.amount, 0);
  const pendingTotal = invoices.value
    .filter((invoice) => invoice.status === "pending" || invoice.status === "overdue")
    .reduce((sum, invoice) => sum + invoice.amount, 0);
  const paidCount = invoices.value.filter((invoice) => invoice.status === "paid").length;
  const activeCount = invoices.value.filter((invoice) => invoice.status !== "cancelled").length;
  const successRate = activeCount === 0 ? 0 : Math.round((paidCount / activeCount) * 100);
  const cancelledCount = invoices.value.filter((invoice) => invoice.status === "cancelled").length;

  return [
    { label: "Doanh thu da thu", value: formatMoney(paidTotal), meta: `${paidCount} hoa don da thanh toan`, tone: "success" },
    { label: "Cong no dang cho", value: formatMoney(pendingTotal), meta: "Can nhac thu ngan theo doi", tone: "warning" },
    { label: "Ty le thu thanh cong", value: `${successRate}%`, meta: "Tinh tren hoa don hoat dong", tone: "primary" },
    { label: "Huy/hoan", value: `${cancelledCount}`, meta: "Can doi soat ly do huy", tone: "neutral" }
  ];
});

const filteredInvoices = computed(() => {
  const keyword = searchTerm.value.trim().toLowerCase();

  return invoices.value.filter((invoice) => {
    const matchesStatus = statusFilter.value === "all" || invoice.status === statusFilter.value;
    const matchesKeyword =
      keyword.length === 0 ||
      invoice.id.toLowerCase().includes(keyword) ||
      invoice.patient.toLowerCase().includes(keyword) ||
      invoice.service.toLowerCase().includes(keyword);

    return matchesStatus && matchesKeyword;
  });
});

function formatMoney(value: number) {
  if (value >= 1000000) {
    return `${(value / 1000000).toFixed(value % 1000000 === 0 ? 0 : 1)} tr`;
  }

  return `${Math.round(value / 1000)}k`;
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0
  }).format(value);
}

function statusLabel(status: InvoiceStatus) {
  const labels: Record<InvoiceStatus, string> = {
    paid: "Da thanh toan",
    pending: "Cho thanh toan",
    overdue: "Qua han",
    cancelled: "Da huy"
  };

  return labels[status];
}

function statusTone(status: InvoiceStatus): PillTone {
  const tones: Record<InvoiceStatus, PillTone> = {
    paid: "success",
    pending: "info",
    overdue: "warning",
    cancelled: "neutral"
  };

  return tones[status];
}

function runInvoiceAction(invoiceId: string, action: "paid" | "remind" | "cancel") {
  if (isActionPending.value) {
    return;
  }

  actionInvoiceId.value = invoiceId;
  actionMessage.value = "";
  actionError.value = "";

  window.setTimeout(() => {
    const invoice = invoices.value.find((item) => item.id === invoiceId);

    if (!invoice) {
      actionError.value = "Khong tim thay hoa don trong mock data.";
      actionInvoiceId.value = "";
      return;
    }

    if (action === "paid") {
      invoice.status = "paid";
      actionMessage.value = `${invoice.id} da duoc danh dau thanh toan.`;
    }

    if (action === "remind") {
      actionMessage.value = `Da dua ${invoice.id} vao hang doi nhac thanh toan.`;
    }

    if (action === "cancel") {
      invoice.status = "cancelled";
      actionMessage.value = `${invoice.id} da chuyen sang trang thai huy.`;
    }

    actionInvoiceId.value = "";
  }, 260);
}
</script>

<template>
  <section class="billing-page">
    <section class="billing-hero" aria-labelledby="billing-title">
      <div>
        <p>Cash desk</p>
        <h2 id="billing-title">Thanh toan va doi soat</h2>
        <span>Mock-first view cho thu ngan, cong no va payment reconciliation trong tenant hien tai.</span>
      </div>
      <div class="hero-actions">
        <AppButton label="Tao hoa don" />
        <AppButton label="Xuat bao cao" variant="secondary" />
      </div>
    </section>

    <section class="metric-grid" aria-label="Chi so thanh toan">
      <MetricCard
        v-for="metric in metrics"
        :key="metric.label"
        :label="metric.label"
        :value="metric.value"
        :meta="metric.meta"
        :tone="metric.tone"
      />
    </section>

    <StatePanel
      v-if="actionMessage"
      :title="actionMessage"
      description="Trang thai nay chi duoc cap nhat trong mock state cua trinh duyet."
      tone="success"
    />

    <StatePanel
      v-if="actionError"
      title="Khong xu ly duoc hoa don"
      :description="actionError"
      tone="danger"
    />

    <div class="billing-grid">
      <section class="invoice-panel" aria-labelledby="invoice-title">
        <div class="panel-heading">
          <div>
            <p>Invoices</p>
            <h2 id="invoice-title">Hoa don gan day</h2>
          </div>
          <StatusPill label="Mock data" tone="neutral" />
        </div>

        <div class="billing-toolbar">
          <label>
            <span>Tim kiem</span>
            <input v-model="searchTerm" type="search" placeholder="Ma hoa don, benh nhan, dich vu" />
          </label>

          <label>
            <span>Trang thai</span>
            <select v-model="statusFilter">
              <option value="all">Tat ca</option>
              <option value="paid">Da thanh toan</option>
              <option value="pending">Cho thanh toan</option>
              <option value="overdue">Qua han</option>
              <option value="cancelled">Da huy</option>
            </select>
          </label>
        </div>

        <StatePanel
          v-if="filteredInvoices.length === 0"
          title="Khong co hoa don phu hop"
          description="Thu lai tu khoa hoac bo loc khac de xem danh sach thanh toan."
          tone="neutral"
        />

        <div v-else class="invoice-table" role="table" aria-label="Danh sach hoa don">
          <div class="invoice-row invoice-row--head" role="row">
            <span role="columnheader">Hoa don</span>
            <span role="columnheader">Benh nhan</span>
            <span role="columnheader">Han thu</span>
            <span role="columnheader">So tien</span>
            <span role="columnheader">Trang thai</span>
            <span role="columnheader">Tac vu</span>
          </div>

          <article v-for="invoice in filteredInvoices" :key="invoice.id" class="invoice-row" role="row">
            <div role="cell">
              <strong>{{ invoice.id }}</strong>
              <small>{{ invoice.service }} - {{ invoice.method }}</small>
            </div>
            <span role="cell">{{ invoice.patient }}</span>
            <span role="cell">{{ invoice.dueAt }}</span>
            <strong role="cell">{{ formatCurrency(invoice.amount) }}</strong>
            <StatusPill role="cell" :label="statusLabel(invoice.status)" :tone="statusTone(invoice.status)" />
            <div class="row-actions" role="cell">
              <AppButton
                label="Da thu"
                variant="ghost"
                :loading="actionInvoiceId === invoice.id"
                :disabled="isActionPending || invoice.status === 'paid' || invoice.status === 'cancelled'"
                @click="runInvoiceAction(invoice.id, 'paid')"
              />
              <AppButton
                label="Nhac"
                variant="secondary"
                :loading="actionInvoiceId === invoice.id"
                :disabled="isActionPending || invoice.status === 'paid' || invoice.status === 'cancelled'"
                @click="runInvoiceAction(invoice.id, 'remind')"
              />
              <AppButton
                label="Huy"
                variant="danger"
                :loading="actionInvoiceId === invoice.id"
                :disabled="isActionPending || invoice.status === 'paid' || invoice.status === 'cancelled'"
                @click="runInvoiceAction(invoice.id, 'cancel')"
              />
            </div>
          </article>
        </div>
      </section>

      <aside class="side-panels" aria-label="Doi soat thanh toan">
        <section class="side-panel">
          <div class="panel-heading">
            <div>
              <p>Reconcile</p>
              <h2>Phuong thuc thu</h2>
            </div>
            <StatusPill label="Today" tone="info" />
          </div>

          <div class="method-list">
            <article v-for="method in paymentMethods" :key="method.label" class="method-row">
              <div>
                <strong>{{ method.label }}</strong>
                <span>{{ method.transactions }}</span>
              </div>
              <div>
                <b>{{ method.amount }}</b>
                <StatusPill :label="method.variance" :tone="method.tone" />
              </div>
            </article>
          </div>
        </section>

        <section class="side-panel">
          <div class="panel-heading">
            <div>
              <p>Aging</p>
              <h2>Cong no theo tuoi no</h2>
            </div>
          </div>

          <div class="aging-list">
            <article v-for="bucket in agingBuckets" :key="bucket.label" class="aging-row">
              <div>
                <strong>{{ bucket.label }}</strong>
                <span>{{ bucket.detail }}</span>
              </div>
              <div>
                <b>{{ bucket.value }}</b>
                <StatusPill label="Theo doi" :tone="bucket.tone" />
              </div>
            </article>
          </div>
        </section>
      </aside>
    </div>
  </section>
</template>

<style scoped>
.billing-page {
  display: grid;
  gap: 18px;
}

.billing-hero,
.invoice-panel,
.side-panel {
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  background: #ffffff;
}

.billing-hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  padding: 20px;
}

.billing-hero p,
.billing-hero h2,
.billing-hero span,
.panel-heading p,
.panel-heading h2,
.billing-toolbar span,
.invoice-row strong,
.invoice-row small,
.method-row strong,
.method-row span,
.aging-row strong,
.aging-row span {
  margin: 0;
}

.billing-hero p,
.panel-heading p,
.billing-toolbar span {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.billing-hero h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 26px;
  line-height: 32px;
}

.billing-hero span {
  display: block;
  margin-top: 8px;
  color: #486581;
  font-size: 13px;
  font-weight: 700;
}

.hero-actions,
.row-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 8px;
}

.metric-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
}

.billing-grid {
  display: grid;
  grid-template-columns: 1fr;
  gap: 14px;
  align-items: start;
}

.invoice-panel,
.side-panel {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.panel-heading {
  display: flex;
  align-items: start;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 18px;
  line-height: 24px;
}

.billing-toolbar {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 220px;
  gap: 12px;
}

.billing-toolbar label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.billing-toolbar input,
.billing-toolbar select {
  min-width: 0;
  min-height: 40px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #102a43;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
}

.invoice-table {
  display: grid;
  gap: 8px;
}

.invoice-row {
  display: grid;
  grid-template-columns: minmax(160px, 1.1fr) minmax(130px, 0.9fr) 92px 110px 118px minmax(260px, auto);
  align-items: center;
  gap: 12px;
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 12px;
  background: #f8fafc;
}

.invoice-row--head {
  min-height: 40px;
  background: #edf2f7;
  color: #486581;
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.invoice-row strong,
.method-row strong,
.aging-row strong {
  display: block;
  color: #102a43;
  font-weight: 900;
}

.invoice-row small,
.method-row span,
.aging-row span {
  display: block;
  margin-top: 4px;
  color: #627d98;
  font-size: 12px;
  font-weight: 700;
}

.invoice-row > span {
  color: #334e68;
  font-size: 13px;
  font-weight: 800;
}

.side-panels,
.method-list,
.aging-list {
  display: grid;
  gap: 14px;
}

.method-row,
.aging-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 12px;
  align-items: center;
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 12px;
  background: #f8fafc;
}

.method-row > div:last-child,
.aging-row > div:last-child {
  display: grid;
  justify-items: end;
  gap: 6px;
}

.method-row b,
.aging-row b {
  color: #0e7c86;
  font-size: 14px;
}

@media (min-width: 1760px) {
  .billing-grid {
    grid-template-columns: minmax(0, 1fr) minmax(320px, 0.34fr);
  }
}

@media (max-width: 1240px) {
  .metric-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .invoice-row {
    grid-template-columns: minmax(160px, 1fr) minmax(130px, 0.8fr) 92px 110px 118px;
  }

  .invoice-row > .row-actions {
    grid-column: 1 / -1;
    justify-content: flex-start;
  }
}

@media (max-width: 760px) {
  .billing-hero,
  .billing-toolbar,
  .invoice-row,
  .method-row,
  .aging-row {
    grid-template-columns: 1fr;
  }

  .hero-actions,
  .hero-actions :deep(.app-button),
  .row-actions,
  .row-actions :deep(.app-button) {
    width: 100%;
  }

  .metric-grid {
    grid-template-columns: 1fr;
  }

  .invoice-row--head {
    display: none;
  }

  .method-row > div:last-child,
  .aging-row > div:last-child {
    justify-items: start;
  }
}
</style>
