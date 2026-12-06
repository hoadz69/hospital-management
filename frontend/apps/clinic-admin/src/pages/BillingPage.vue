<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { X } from "lucide-vue-next";
import type {
  ClinicInvoice,
  ClinicInvoiceLineItem,
  ClinicInvoiceStatus,
  ClinicPayment,
  ClinicPaymentMethod,
  ClinicPaymentStatus,
  ClinicRevenueRange,
  ClinicRevenueSummaryResponse,
  Patient
} from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import { paymentChartRanges } from "../components/paymentInvoicesModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(true);
const saving = ref(false);
const errorMessage = ref("");
const billingActionStatus = ref("");
const billingActionError = ref("");

const activeTab = ref<"invoices" | "payments">("invoices");
const selectedRange = ref<ClinicRevenueRange>("30d");
const dataSource = ref<ClinicOperationsSource>("mock");

const invoiceSearch = ref("");
const invoiceStatusFilter = ref<ClinicInvoiceStatus | "all">("all");
const paymentStatusFilter = ref<ClinicPaymentStatus | "all">("all");

const invoices = ref<ClinicInvoice[]>([]);
const payments = ref<ClinicPayment[]>([]);
const patients = ref<Patient[]>([]);
const revenueSummary = ref<ClinicRevenueSummaryResponse | null>(null);

const selectedInvoice = ref<ClinicInvoice | null>(null);
const selectedPayment = ref<ClinicPayment | null>(null);

const showCreateInvoiceForm = ref(false);
const invoiceForm = ref<{
  patientId: string;
  patientName: string;
  issuedDate: string;
  dueDate: string;
  discountVnd: number;
  notes: string;
  lineItems: ClinicInvoiceLineItem[];
}>({
  patientId: "",
  patientName: "",
  issuedDate: new Date().toISOString().slice(0, 10),
  dueDate: "",
  discountVnd: 0,
  notes: "",
  lineItems: [{ description: "Khám chuyên khoa", quantity: 1, unitPriceVnd: 350000, lineTotalVnd: 350000 }]
});

const collectPaymentInvoice = ref<ClinicInvoice | null>(null);
const collectPaymentForm = ref<{
  method: ClinicPaymentMethod;
  amountVnd: number;
  referenceCode: string;
  note: string;
}>({
  method: "Cash",
  amountVnd: 0,
  referenceCode: "",
  note: ""
});

const refundPaymentTarget = ref<ClinicPayment | null>(null);
const refundReasonInput = ref("");

const invoiceDraftSubtotal = computed(() =>
  invoiceForm.value.lineItems.reduce(
    (sum, item) => sum + Math.max(1, Number(item.quantity) || 1) * Math.max(0, Number(item.unitPriceVnd) || 0),
    0
  )
);
const invoiceDraftTotal = computed(() =>
  Math.max(0, invoiceDraftSubtotal.value - Math.max(0, Number(invoiceForm.value.discountVnd) || 0))
);

const revenueChartBars = computed(() => {
  const bars = revenueSummary.value?.bars ?? [];
  if (bars.length === 0) {
    return [];
  }
  const maxVal = Math.max(...bars.map((b) => b.revenueVnd), 1);
  return bars.map((bar) => ({
    id: bar.bucketKey,
    label: bar.label,
    revenueVnd: bar.revenueVnd,
    height: Math.max(16, Math.round((bar.revenueVnd / maxVal) * 144))
  }));
});

function formatVnd(amount: number): string {
  return `${new Intl.NumberFormat("vi-VN").format(Math.round(amount || 0))} ₫`;
}

function formatPaymentMethod(method: string): string {
  switch (method) {
    case "Cash":
      return "Tiền mặt";
    case "Card":
      return "Thẻ ngân hàng";
    case "Insurance":
      return "Bảo hiểm";
    default:
      return method;
  }
}

function formatDate(value: string | null | undefined): string {
  if (!value) {
    return "—";
  }
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString("vi-VN");
}

function invoiceStatusLabel(status: ClinicInvoiceStatus): string {
  const labels: Record<ClinicInvoiceStatus, string> = {
    pending: "Chờ thu",
    paid: "Đã thanh toán",
    partially_paid: "Thu một phần",
    overdue: "Quá hạn",
    refunded: "Đã hoàn tiền",
    void: "Đã hủy"
  };
  return labels[status];
}

function invoiceStatusTone(status: ClinicInvoiceStatus): PillTone {
  const tones: Record<ClinicInvoiceStatus, PillTone> = {
    paid: "success",
    pending: "warning",
    partially_paid: "info",
    refunded: "info",
    overdue: "danger",
    void: "neutral"
  };
  return tones[status];
}

function paymentStatusLabel(status: ClinicPaymentStatus): string {
  const labels: Record<ClinicPaymentStatus, string> = {
    matched: "Đã đối soát",
    pending: "Chờ xử lý",
    refund_requested: "Chờ hoàn tiền",
    refunded: "Đã hoàn tiền"
  };
  return labels[status];
}

function paymentStatusTone(status: ClinicPaymentStatus): PillTone {
  const tones: Record<ClinicPaymentStatus, PillTone> = {
    matched: "success",
    pending: "warning",
    refund_requested: "info",
    refunded: "neutral"
  };
  return tones[status];
}

async function loadInvoicesAndRevenue() {
  const [invoicesRes, revenueRes] = await Promise.all([
    clinicOperationsClient.listClinicInvoices({
      status: invoiceStatusFilter.value,
      search: invoiceSearch.value.trim() || undefined,
      limit: 50
    }),
    clinicOperationsClient.getClinicBillingRevenue(selectedRange.value)
  ]);
  invoices.value = invoicesRes.items;
  revenueSummary.value = revenueRes.items;
  dataSource.value = invoicesRes.source === "api" || revenueRes.source === "api" ? "api" : "mock";
}

async function loadPayments() {
  const paymentsRes = await clinicOperationsClient.listClinicPayments({
    status: paymentStatusFilter.value,
    limit: 50
  });
  payments.value = paymentsRes.items;
  if (paymentsRes.source === "api") {
    dataSource.value = "api";
  }
}

async function refreshAllBilling() {
  await Promise.all([loadInvoicesAndRevenue(), loadPayments()]);
}

async function initializePage() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const [invoicesRes, paymentsRes, revenueRes, patientsRes] = await Promise.all([
      clinicOperationsClient.listClinicInvoices({ status: invoiceStatusFilter.value, limit: 50 }),
      clinicOperationsClient.listClinicPayments({ status: paymentStatusFilter.value, limit: 50 }),
      clinicOperationsClient.getClinicBillingRevenue(selectedRange.value),
      clinicOperationsClient.listPatients()
    ]);

    invoices.value = invoicesRes.items;
    payments.value = paymentsRes.items;
    revenueSummary.value = revenueRes.items;
    patients.value = patientsRes.items;
    dataSource.value =
      invoicesRes.source === "api" || paymentsRes.source === "api" || revenueRes.source === "api"
        ? "api"
        : "mock";
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu thu ngân.";
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void initializePage();
});

async function selectRevenueRange(range: ClinicRevenueRange) {
  selectedRange.value = range;
  billingActionError.value = "";
  const revenueRes = await clinicOperationsClient.getClinicBillingRevenue(range);
  revenueSummary.value = revenueRes.items;
  billingActionStatus.value = `Đã cập nhật biểu đồ doanh thu ${range}.`;
}

async function applyInvoiceFilters() {
  billingActionError.value = "";
  await loadInvoicesAndRevenue();
}

async function applyPaymentFilters() {
  billingActionError.value = "";
  await loadPayments();
}

async function viewInvoiceDetail(invoice: ClinicInvoice) {
  billingActionError.value = "";
  try {
    const detail = await clinicOperationsClient.getClinicInvoice(invoice.id);
    selectedInvoice.value = detail.items;
    billingActionStatus.value = `Đang xem chi tiết hóa đơn ${detail.items.invoiceNumber}.`;
  } catch (error) {
    billingActionError.value = error instanceof Error ? error.message : "Không tải được chi tiết hóa đơn.";
  }
}

function handleInvoicePatientSelect() {
  const matched = patients.value.find((item) => item.id === invoiceForm.value.patientId);
  if (matched) {
    invoiceForm.value.patientName = matched.fullName;
  }
}

function addInvoiceLineItem() {
  invoiceForm.value.lineItems.push({
    description: "",
    quantity: 1,
    unitPriceVnd: 200000,
    lineTotalVnd: 200000
  });
}

function removeInvoiceLineItem(index: number) {
  if (invoiceForm.value.lineItems.length <= 1) {
    return;
  }
  invoiceForm.value.lineItems.splice(index, 1);
}

async function submitCreateInvoice() {
  billingActionError.value = "";
  billingActionStatus.value = "";
  const validItems = invoiceForm.value.lineItems
    .filter((item) => item.description.trim() !== "")
    .map((item) => {
      const quantity = Math.max(1, Number(item.quantity) || 1);
      const unitPriceVnd = Math.max(0, Number(item.unitPriceVnd) || 0);
      return {
        description: item.description.trim(),
        quantity,
        unitPriceVnd,
        lineTotalVnd: quantity * unitPriceVnd
      };
    });

  if (!invoiceForm.value.patientName.trim() || validItems.length === 0) {
    billingActionError.value = "Vui lòng nhập tên bệnh nhân và ít nhất 1 dịch vụ thu phí.";
    return;
  }

  saving.value = true;
  try {
    const created = await clinicOperationsClient.createClinicInvoice({
      patientId: invoiceForm.value.patientId || null,
      patientName: invoiceForm.value.patientName.trim(),
      issuedDate: invoiceForm.value.issuedDate || null,
      dueDate: invoiceForm.value.dueDate || null,
      discountVnd: Math.max(0, Number(invoiceForm.value.discountVnd) || 0),
      lineItems: validItems,
      notes: invoiceForm.value.notes.trim() || null
    });
    showCreateInvoiceForm.value = false;
    invoiceForm.value.patientId = "";
    invoiceForm.value.patientName = "";
    invoiceForm.value.discountVnd = 0;
    invoiceForm.value.notes = "";
    invoiceForm.value.lineItems = [
      { description: "Khám chuyên khoa", quantity: 1, unitPriceVnd: 350000, lineTotalVnd: 350000 }
    ];
    selectedInvoice.value = created.items;
    billingActionStatus.value = `Đã tạo hóa đơn ${created.items.invoiceNumber} (${formatVnd(created.items.totalVnd)}).`;
    await refreshAllBilling();
  } catch (error) {
    billingActionError.value = error instanceof Error ? error.message : "Không tạo được hóa đơn.";
  } finally {
    saving.value = false;
  }
}

function openCollectPaymentModal(invoice: ClinicInvoice) {
  collectPaymentInvoice.value = invoice;
  const remaining = Math.max(0, invoice.totalVnd - invoice.paidVnd);
  collectPaymentForm.value = {
    method: "Cash",
    amountVnd: remaining > 0 ? remaining : invoice.totalVnd,
    referenceCode: "",
    note: `Thu tiền cho hóa đơn ${invoice.invoiceNumber}`
  };
  billingActionError.value = "";
}

async function submitCollectPayment() {
  if (!collectPaymentInvoice.value) {
    return;
  }
  billingActionError.value = "";
  billingActionStatus.value = "";
  const amount = Math.round(Number(collectPaymentForm.value.amountVnd) || 0);
  if (amount <= 0) {
    billingActionError.value = "Số tiền thu phải lớn hơn 0đ.";
    return;
  }

  saving.value = true;
  try {
    const settlement = await clinicOperationsClient.collectClinicPayment(collectPaymentInvoice.value.id, {
      method: collectPaymentForm.value.method,
      amountVnd: amount,
      referenceCode: collectPaymentForm.value.referenceCode.trim() || null,
      note: collectPaymentForm.value.note.trim() || null
    });
    const invoiceNum = collectPaymentInvoice.value.invoiceNumber;
    collectPaymentInvoice.value = null;
    billingActionStatus.value = `Đã thu ${formatVnd(amount)} cho ${invoiceNum} · Trạng thái hóa đơn: ${invoiceStatusLabel(settlement.items.invoiceStatus)}.`;
    await refreshAllBilling();
    if (selectedInvoice.value?.id === settlement.items.invoiceId) {
      await viewInvoiceDetail(selectedInvoice.value);
    }
  } catch (error) {
    billingActionError.value = error instanceof Error ? error.message : "Không ghi nhận được giao dịch thu tiền.";
  } finally {
    saving.value = false;
  }
}

function openRefundRequestForm(payment: ClinicPayment) {
  refundPaymentTarget.value = payment;
  refundReasonInput.value = "";
  billingActionError.value = "";
}

async function submitRefundRequest() {
  if (!refundPaymentTarget.value) {
    return;
  }
  billingActionError.value = "";
  billingActionStatus.value = "";
  if (!refundReasonInput.value.trim()) {
    billingActionError.value = "Vui lòng nhập lý do yêu cầu hoàn tiền.";
    return;
  }

  saving.value = true;
  try {
    const updated = await clinicOperationsClient.requestClinicPaymentRefund(refundPaymentTarget.value.id, {
      reason: refundReasonInput.value.trim(),
      requestedBy: "clinic-admin"
    });
    refundPaymentTarget.value = null;
    refundReasonInput.value = "";
    selectedPayment.value = updated.items;
    billingActionStatus.value = `Đã gửi yêu cầu hoàn tiền cho giao dịch ${updated.items.paymentNumber}.`;
    await refreshAllBilling();
  } catch (error) {
    billingActionError.value = error instanceof Error ? error.message : "Không gửi được yêu cầu hoàn tiền.";
  } finally {
    saving.value = false;
  }
}

async function handleCompleteRefund(payment: ClinicPayment) {
  billingActionError.value = "";
  billingActionStatus.value = "";
  saving.value = true;
  try {
    const settlement = await clinicOperationsClient.completeClinicPaymentRefund(payment.id, {
      note: "Hoàn tiền đã xác nhận bởi thu ngân",
      completedBy: "clinic-admin",
      auditReason: "clinic-admin.billing.refund_complete"
    });
    selectedPayment.value = settlement.items.payment;
    billingActionStatus.value = `Đã hoàn tất hoàn tiền ${payment.paymentNumber}; hóa đơn cập nhật trạng thái ${invoiceStatusLabel(settlement.items.invoiceStatus)}.`;
    await refreshAllBilling();
  } catch (error) {
    billingActionError.value = error instanceof Error ? error.message : "Không hoàn tất được hoàn tiền.";
  } finally {
    saving.value = false;
  }
}

function printSelectedInvoice() {
  if (typeof window !== "undefined" && typeof window.print === "function") {
    window.print();
  }
}

function downloadInvoiceSummary(invoice: ClinicInvoice) {
  const lines = [
    `HÓA ĐƠN KHÁM BỆNH: ${invoice.invoiceNumber}`,
    `Bệnh nhân: ${invoice.patientName}`,
    `Ngày lập: ${invoice.issuedDate}`,
    `Trạng thái: ${invoiceStatusLabel(invoice.status)}`,
    `----------------------------------------`,
    ...invoice.lineItems.map(
      (item) => `- ${item.description} x${item.quantity}: ${formatVnd(item.lineTotalVnd || item.quantity * item.unitPriceVnd)}`
    ),
    `----------------------------------------`,
    `Tạm tính: ${formatVnd(invoice.subtotalVnd)}`,
    `Giảm giá: ${formatVnd(invoice.discountVnd)}`,
    `Tổng cộng: ${formatVnd(invoice.totalVnd)}`,
    `Đã thu: ${formatVnd(invoice.paidVnd)}`,
    `Còn lại: ${formatVnd(Math.max(0, invoice.totalVnd - invoice.paidVnd))}`
  ].join("\n");

  const blob = new Blob([lines], { type: "text/plain;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `${invoice.invoiceNumber}.txt`;
  anchor.click();
  URL.revokeObjectURL(url);
  billingActionStatus.value = `Đã tải tóm tắt hóa đơn ${invoice.invoiceNumber}.txt.`;
}
</script>

<template>
  <section class="payments-page">
    <div class="billing-topbar">
      <div class="tabs" role="tablist" aria-label="Chế độ xem thu ngân">
        <button
          type="button"
          role="tab"
          :aria-selected="activeTab === 'invoices'"
          :class="{ active: activeTab === 'invoices' }"
          @click="activeTab = 'invoices'"
        >
          Hóa đơn ({{ invoices.length }})
        </button>
        <button
          type="button"
          role="tab"
          :aria-selected="activeTab === 'payments'"
          :class="{ active: activeTab === 'payments' }"
          @click="activeTab = 'payments'"
        >
          Giao dịch thanh toán ({{ payments.length }})
        </button>
      </div>

      <div class="billing-topbar-actions">
        <AppButton
          :label="showCreateInvoiceForm ? 'Đóng biểu mẫu hóa đơn' : '+ Tạo hóa đơn'"
          @click="showCreateInvoiceForm = !showCreateInvoiceForm"
        />
      </div>
    </div>

    <StatePanel
      v-if="loading"
      title="Đang tải dữ liệu thu ngân..."
      description="Đang đồng bộ hóa đơn, giao dịch thanh toán và doanh thu phòng khám."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được dữ liệu thu ngân"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section v-if="showCreateInvoiceForm" class="billing-form-card" aria-labelledby="create-invoice-title">
        <div class="form-card-header">
          <h2 id="create-invoice-title">Tạo hóa đơn khám bệnh mới</h2>
          <AppButton label="Hủy" variant="secondary" @click="showCreateInvoiceForm = false" />
        </div>

        <div class="form-grid-3">
          <label class="form-field">
            <span>Chọn bệnh nhân có sẵn</span>
            <select v-model="invoiceForm.patientId" @change="handleInvoicePatientSelect">
              <option value="">-- Nhập tay hoặc chọn --</option>
              <option v-for="patient in patients" :key="patient.id" :value="patient.id">
                {{ patient.fullName }} · {{ patient.phone }}
              </option>
            </select>
          </label>
          <label class="form-field">
            <span>Tên bệnh nhân *</span>
            <input v-model="invoiceForm.patientName" type="text" placeholder="Nguyễn Văn A" />
          </label>
          <label class="form-field">
            <span>Ngày xuất hóa đơn</span>
            <input v-model="invoiceForm.issuedDate" type="date" />
          </label>
        </div>

        <div class="line-items-block">
          <span class="block-label">Chi tiết dịch vụ / thuốc</span>
          <div v-for="(item, idx) in invoiceForm.lineItems" :key="idx" class="line-item-row">
            <input v-model="item.description" type="text" placeholder="Tên dịch vụ / thủ thuật *" />
            <input v-model.number="item.quantity" type="number" min="1" placeholder="SL" />
            <input v-model.number="item.unitPriceVnd" type="number" min="0" step="1000" placeholder="Đơn giá (VNĐ)" />
            <strong>{{ formatVnd((Number(item.quantity) || 1) * (Number(item.unitPriceVnd) || 0)) }}</strong>
            <button
              type="button"
              class="remove-item-btn"
              aria-label="Xóa dòng dịch vụ"
              :disabled="invoiceForm.lineItems.length <= 1"
              @click="removeInvoiceLineItem(idx)"
            >
              <X :size="14" />
            </button>
          </div>
          <AppButton label="+ Thêm dòng dịch vụ" variant="secondary" @click="addInvoiceLineItem" />
        </div>

        <div class="form-grid-3">
          <label class="form-field">
            <span>Giảm giá (VNĐ)</span>
            <input v-model.number="invoiceForm.discountVnd" type="number" min="0" step="1000" />
          </label>
          <label class="form-field">
            <span>Hạn thanh toán</span>
            <input v-model="invoiceForm.dueDate" type="date" />
          </label>
          <label class="form-field">
            <span>Ghi chú</span>
            <input v-model="invoiceForm.notes" type="text" placeholder="Thanh toán tại quầy / BHYT..." />
          </label>
        </div>

        <div class="invoice-draft-summary">
          <span>Tạm tính: {{ formatVnd(invoiceDraftSubtotal) }}</span>
          <span>Giảm giá: {{ formatVnd(invoiceForm.discountVnd) }}</span>
          <strong>Tổng thanh toán: {{ formatVnd(invoiceDraftTotal) }}</strong>
          <AppButton :label="saving ? 'Đang tạo...' : 'Xuất hóa đơn'" :disabled="saving" @click="submitCreateInvoice" />
        </div>
      </section>

      <section class="revenue-card" aria-labelledby="revenue-title">
        <div class="card-heading">
          <div>
            <h2 id="revenue-title">Doanh thu phòng khám</h2>
            <div v-if="revenueSummary" class="revenue-kpis">
              <span>Tổng phát hành: <strong>{{ formatVnd(revenueSummary.totalRevenueVnd) }}</strong></span>
              <span>Đã thu: <strong>{{ formatVnd(revenueSummary.collectedVnd) }}</strong></span>
              <span>Còn phải thu: <strong>{{ formatVnd(revenueSummary.outstandingVnd) }}</strong></span>
              <span>Đã hoàn: <strong>{{ formatVnd(revenueSummary.refundedVnd) }}</strong></span>
            </div>
          </div>
          <div class="range-tabs" role="tablist" aria-label="Khoảng thời gian doanh thu">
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

        <div class="chart-shell" aria-label="Biểu đồ doanh thu">
          <div v-if="revenueChartBars.length > 0" class="chart-bars">
            <div v-for="bar in revenueChartBars" :key="bar.id" class="chart-bar-col" :title="`${bar.label}: ${formatVnd(bar.revenueVnd)}`">
              <span class="chart-bar" :style="{ height: `${bar.height}px` }" />
              <small>{{ bar.label }}</small>
            </div>
          </div>
          <p v-else class="chart-empty">Chưa có dữ liệu doanh thu trong khoảng {{ selectedRange }}.</p>
        </div>
      </section>

      <p v-if="billingActionError" class="billing-action-status billing-action-status--error" role="alert">
        {{ billingActionError }}
      </p>
      <p v-else-if="billingActionStatus" class="billing-action-status" role="status" aria-live="polite">
        {{ billingActionStatus }}
      </p>

      <section v-if="activeTab === 'invoices'" class="invoice-panel" aria-labelledby="payments-invoice-title">
        <div class="panel-filter-bar">
          <h2 id="payments-invoice-title">Danh sách hóa đơn</h2>
          <div class="filter-controls">
            <input
              v-model="invoiceSearch"
              type="search"
              placeholder="Tìm mã hóa đơn hoặc bệnh nhân..."
              @keyup.enter="applyInvoiceFilters"
            />
            <select v-model="invoiceStatusFilter" @change="applyInvoiceFilters">
              <option value="all">Tất cả trạng thái</option>
              <option value="pending">Chờ thu</option>
              <option value="partially_paid">Thu một phần</option>
              <option value="paid">Đã thanh toán</option>
              <option value="overdue">Quá hạn</option>
              <option value="refunded">Đã hoàn tiền</option>
              <option value="void">Đã hủy</option>
            </select>
            <AppButton label="Lọc" variant="secondary" @click="applyInvoiceFilters" />
          </div>
        </div>

        <EmptyState
          v-if="invoices.length === 0"
          label="Chưa có hóa đơn phù hợp"
          helper="Thử thay đổi bộ lọc hoặc bấm '+ Tạo hóa đơn' để lập hóa đơn mới."
        />

        <template v-else>
          <div class="invoice-row invoice-row--head" role="row">
            <span role="columnheader">Mã hóa đơn</span>
            <span role="columnheader">Bệnh nhân</span>
            <span role="columnheader">Ngày lập</span>
            <span role="columnheader">Tổng tiền / Đã thu</span>
            <span role="columnheader">Trạng thái</span>
            <span role="columnheader" aria-label="Thao tác" />
          </div>

          <article v-for="invoice in invoices" :key="invoice.id" class="invoice-row" role="row">
            <strong role="cell">{{ invoice.invoiceNumber }}</strong>
            <span role="cell">{{ invoice.patientName }}</span>
            <span role="cell">{{ formatDate(invoice.issuedDate) }}</span>
            <div role="cell" class="amount-cell">
              <strong>{{ formatVnd(invoice.totalVnd) }}</strong>
              <small v-if="invoice.paidVnd > 0 && invoice.paidVnd < invoice.totalVnd">
                Đã thu: {{ formatVnd(invoice.paidVnd) }}
              </small>
            </div>
            <div role="cell">
              <StatusPill :label="invoiceStatusLabel(invoice.status)" :tone="invoiceStatusTone(invoice.status)" />
            </div>
            <div class="row-actions" role="cell">
              <AppButton label="Xem chi tiết" variant="secondary" @click="viewInvoiceDetail(invoice)" />
              <AppButton
                v-if="invoice.status !== 'paid' && invoice.status !== 'refunded' && invoice.status !== 'void'"
                label="Thu tiền"
                @click="openCollectPaymentModal(invoice)"
              />
            </div>
          </article>
        </template>
      </section>

      <section
        v-if="collectPaymentInvoice"
        class="billing-form-card collect-payment-card"
        aria-labelledby="collect-payment-title"
      >
        <div class="form-card-header">
          <h2 id="collect-payment-title">
            Thu tiền hóa đơn {{ collectPaymentInvoice.invoiceNumber }} · {{ collectPaymentInvoice.patientName }}
          </h2>
          <AppButton label="Đóng" variant="secondary" @click="collectPaymentInvoice = null" />
        </div>
        <div class="form-grid-3">
          <label class="form-field">
            <span>Phương thức thanh toán</span>
            <select v-model="collectPaymentForm.method">
              <option value="Cash">Tiền mặt</option>
              <option value="VietQR">Chuyển khoản VietQR</option>
              <option value="VNPay">VNPay</option>
              <option value="MoMo">Ví MoMo</option>
              <option value="Card">Thẻ ngân hàng</option>
              <option value="Insurance">Bảo hiểm y tế</option>
            </select>
          </label>
          <label class="form-field">
            <span>Số tiền thu (VNĐ) *</span>
            <input v-model.number="collectPaymentForm.amountVnd" type="number" min="1000" step="1000" />
          </label>
          <label class="form-field">
            <span>Mã tham chiếu giao dịch</span>
            <input v-model="collectPaymentForm.referenceCode" type="text" placeholder="VNP-..., QR-..." />
          </label>
        </div>
        <label class="form-field">
          <span>Ghi chú thu ngân</span>
          <input v-model="collectPaymentForm.note" type="text" />
        </label>
        <div class="form-actions">
          <AppButton :label="saving ? 'Đang ghi nhận...' : 'Xác nhận thu tiền'" :disabled="saving" @click="submitCollectPayment" />
        </div>
      </section>

      <section
        v-if="activeTab === 'invoices' && selectedInvoice"
        class="invoice-detail-panel"
        aria-labelledby="invoice-detail-title"
      >
        <div class="form-card-header">
          <div>
            <p>Chi tiết & bản in hóa đơn</p>
            <h2 id="invoice-detail-title">{{ selectedInvoice.invoiceNumber }} · {{ selectedInvoice.patientName }}</h2>
          </div>
          <div class="row-actions">
            <AppButton label="In hóa đơn" variant="secondary" @click="printSelectedInvoice" />
            <AppButton label="Tải tóm tắt (.txt)" variant="secondary" @click="downloadInvoiceSummary(selectedInvoice)" />
            <AppButton label="Đóng" variant="secondary" @click="selectedInvoice = null" />
          </div>
        </div>
        <dl>
          <div>
            <dt>Ngày lập</dt>
            <dd>{{ formatDate(selectedInvoice.issuedDate) }}</dd>
          </div>
          <div>
            <dt>Tổng cộng / Đã thu</dt>
            <dd>{{ formatVnd(selectedInvoice.totalVnd) }} / {{ formatVnd(selectedInvoice.paidVnd) }}</dd>
          </div>
          <div>
            <dt>Trạng thái</dt>
            <dd>{{ invoiceStatusLabel(selectedInvoice.status) }}</dd>
          </div>
        </dl>
        <ul v-if="selectedInvoice.lineItems.length > 0" class="invoice-lines-list">
          <li v-for="(item, idx) in selectedInvoice.lineItems" :key="idx">
            <span>{{ item.description }} × {{ item.quantity }}</span>
            <strong>{{ formatVnd(item.lineTotalVnd || item.quantity * item.unitPriceVnd) }}</strong>
          </li>
        </ul>
        <small v-if="selectedInvoice.notes">Ghi chú: {{ selectedInvoice.notes }}</small>
      </section>

      <section v-if="activeTab === 'payments'" class="payment-reconciliation-panel" aria-labelledby="payments-recon-title">
        <div class="payment-reconciliation-heading">
          <div>
            <p>Đối soát giao dịch thu ngân</p>
            <h2 id="payments-recon-title">Lịch sử thanh toán & hoàn tiền</h2>
          </div>
          <div class="filter-controls">
            <select v-model="paymentStatusFilter" @change="applyPaymentFilters">
              <option value="all">Tất cả trạng thái</option>
              <option value="matched">Đã đối soát</option>
              <option value="pending">Chờ xử lý</option>
              <option value="refund_requested">Chờ hoàn tiền</option>
              <option value="refunded">Đã hoàn tiền</option>
            </select>
            <AppButton label="Làm mới" variant="secondary" @click="applyPaymentFilters" />
          </div>
        </div>

        <EmptyState
          v-if="payments.length === 0"
          label="Chưa có giao dịch thanh toán"
          helper="Thu tiền trên hóa đơn ở mục Hóa đơn để ghi nhận giao dịch mới."
        />

        <template v-else>
          <div class="payment-row payment-row--head" role="row">
            <span role="columnheader">Mã giao dịch</span>
            <span role="columnheader">Mã hóa đơn</span>
            <span role="columnheader">Phương thức</span>
            <span role="columnheader">Thời gian thu</span>
            <span role="columnheader">Số tiền</span>
            <span role="columnheader">Trạng thái</span>
            <span role="columnheader" aria-label="Thao tác" />
          </div>

          <article
            v-for="payment in payments"
            :key="payment.id"
            class="payment-row"
            :class="{ 'payment-row--selected': selectedPayment?.id === payment.id }"
            role="row"
          >
            <strong role="cell">{{ payment.paymentNumber }}</strong>
            <span role="cell">{{ payment.invoiceNumber || payment.invoiceId }}</span>
            <span role="cell">{{ formatPaymentMethod(payment.method) }}</span>
            <span role="cell">{{ formatDate(payment.collectedAtUtc) }}</span>
            <strong role="cell">{{ formatVnd(payment.amountVnd) }}</strong>
            <div role="cell">
              <StatusPill :label="paymentStatusLabel(payment.status)" :tone="paymentStatusTone(payment.status)" />
            </div>
            <div class="row-actions" role="cell">
              <AppButton label="Xem chi tiết" variant="secondary" @click="selectedPayment = payment" />
              <AppButton
                v-if="payment.status === 'matched' || payment.status === 'pending'"
                label="Yêu cầu hoàn"
                variant="secondary"
                @click="openRefundRequestForm(payment)"
              />
              <AppButton
                v-if="payment.status === 'refund_requested'"
                label="Hoàn tất hoàn tiền"
                :disabled="saving"
                @click="handleCompleteRefund(payment)"
              />
            </div>
          </article>
        </template>

        <section v-if="refundPaymentTarget" class="refund-reason-box" aria-label="Yêu cầu hoàn tiền">
          <strong>Yêu cầu hoàn tiền cho {{ refundPaymentTarget.paymentNumber }} ({{ formatVnd(refundPaymentTarget.amountVnd) }})</strong>
          <div class="filter-controls">
            <input
              v-model="refundReasonInput"
              type="text"
              placeholder="Nhập lý do hoàn tiền (bắt buộc)..."
            />
            <AppButton :label="saving ? 'Đang gửi...' : 'Xác nhận yêu cầu hoàn'" :disabled="saving" @click="submitRefundRequest" />
            <AppButton label="Hủy" variant="secondary" @click="refundPaymentTarget = null" />
          </div>
        </section>

        <aside v-if="selectedPayment" class="payment-detail-panel" aria-label="Chi tiết giao dịch">
          <p>{{ selectedPayment.paymentNumber }} · {{ selectedPayment.patientName }}</p>
          <span>
            {{ selectedPayment.note || "Không có ghi chú" }}
            <template v-if="selectedPayment.referenceCode"> · Mã tham chiếu: {{ selectedPayment.referenceCode }}</template>
            <template v-if="selectedPayment.refundReason"> · Lý do hoàn: {{ selectedPayment.refundReason }}</template>
          </span>
        </aside>
      </section>
    </template>
  </section>
</template>

<style scoped>
.payments-page {
  display: grid;
  gap: var(--space-4);
}

.billing-topbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.billing-topbar-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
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
.payment-reconciliation-panel,
.billing-form-card {
  overflow: hidden;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.billing-form-card {
  display: grid;
  gap: var(--space-3);
  padding: 18px 20px;
}

.collect-payment-card {
  border-color: color-mix(in srgb, var(--color-brand-primary) 40%, var(--color-border-subtle));
}

.form-card-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.form-card-header h2 {
  margin: 0;
  font-size: 15px;
  font-weight: 900;
  color: var(--color-text-primary);
}

.form-grid-3 {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
}

.form-field {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.form-field span,
.block-label {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.form-field input,
.form-field select,
.filter-controls input,
.filter-controls select,
.line-item-row input {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 8px 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.line-items-block {
  display: grid;
  gap: var(--space-2);
}

.line-item-row {
  display: grid;
  grid-template-columns: 2fr 0.6fr 1fr auto auto;
  align-items: center;
  gap: var(--space-2);
}

.remove-item-btn {
  width: 30px;
  height: 30px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  background: var(--color-surface-elevated);
  color: var(--color-status-danger);
  font-weight: 900;
  cursor: pointer;
}

.invoice-draft-summary,
.form-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: var(--space-3);
  font-size: 12px;
}

.revenue-card {
  display: grid;
  gap: var(--space-3);
  padding: 18px 20px;
}

.card-heading {
  display: flex;
  flex-wrap: wrap;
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

.revenue-kpis {
  display: flex;
  flex-wrap: wrap;
  gap: 14px;
  margin-top: 6px;
  color: var(--color-text-secondary);
  font-size: 12px;
}

.revenue-kpis strong {
  color: var(--color-text-primary);
}

.chart-shell {
  min-height: 200px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: var(--space-4);
  background: color-mix(in srgb, var(--color-surface-muted) 78%, var(--color-surface-elevated));
  display: flex;
  align-items: stretch;
}

.chart-bars {
  display: flex;
  width: 100%;
  min-height: 168px;
  align-items: flex-end;
  justify-content: space-between;
  gap: var(--space-3);
}

.chart-bar-col {
  flex: 1 1 0;
  display: grid;
  justify-items: center;
  gap: 4px;
}

.chart-bar-col small {
  color: var(--color-text-muted);
  font-size: 10px;
}

.chart-bar {
  width: 20px;
  border-radius: 2px;
  background: var(--color-brand-primary);
}

.chart-empty {
  margin: auto;
  color: var(--color-text-muted);
  font-size: 12px;
}

.panel-filter-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 14px 16px;
  border-bottom: 1px solid var(--color-border-subtle);
}

.panel-filter-bar h2 {
  margin: 0;
  font-size: 15px;
  font-weight: 800;
}

.filter-controls {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-2);
}

.invoice-panel,
.payment-reconciliation-panel {
  display: grid;
}

.invoice-detail-panel {
  display: grid;
  gap: 12px;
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

.invoice-detail-panel dl {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.invoice-detail-panel dl div {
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

.invoice-lines-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 6px;
}

.invoice-lines-list li {
  display: flex;
  justify-content: space-between;
  border-bottom: 1px dashed var(--color-border-subtle);
  padding: 6px 0;
  font-size: 12px;
}

.invoice-row {
  display: grid;
  grid-template-columns: minmax(130px, 1fr) minmax(160px, 1.8fr) minmax(88px, 0.9fr) minmax(120px, 1fr) minmax(120px, 1fr) minmax(180px, 1.2fr);
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-4);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.invoice-row--head {
  min-height: 42px;
  border-top: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.amount-cell {
  display: grid;
  gap: 2px;
}

.amount-cell small {
  color: var(--color-text-muted);
  font-size: 10px;
}

.invoice-row strong,
.payment-row strong {
  color: var(--color-text-primary);
  font-weight: 800;
}

.payment-reconciliation-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  padding: 16px 20px;
  border-bottom: 1px solid var(--color-border-subtle);
}

.payment-reconciliation-heading div {
  display: grid;
  gap: 4px;
}

.payment-reconciliation-heading p,
.payment-reconciliation-heading h2,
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

.payment-row {
  display: grid;
  grid-template-columns: minmax(120px, 1fr) minmax(120px, 1fr) minmax(88px, 0.8fr) minmax(100px, 0.9fr) minmax(110px, 1fr) minmax(120px, 1fr) minmax(200px, 1.3fr);
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-4);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.payment-row--head {
  min-height: 42px;
  border-top: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.payment-row--selected {
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
}

.refund-reason-box {
  display: grid;
  gap: 8px;
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px 20px;
  background: color-mix(in srgb, var(--color-status-warning) 8%, var(--color-surface-elevated));
  font-size: 12px;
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

.billing-action-status--error {
  border-color: color-mix(in srgb, var(--color-status-danger) 40%, var(--color-border-subtle));
  color: var(--color-status-danger);
}

@media (max-width: 920px) {
  .form-grid-3,
  .line-item-row,
  .invoice-detail-panel dl {
    grid-template-columns: minmax(0, 1fr);
  }

  .invoice-panel,
  .payment-reconciliation-panel {
    overflow-x: auto;
  }

  .invoice-row,
  .payment-row {
    min-width: 860px;
  }
}
</style>
