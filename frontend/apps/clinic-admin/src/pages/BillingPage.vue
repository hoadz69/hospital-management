<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import {
  AlertCircle,
  Banknote,
  Building2,
  CheckCircle2,
  CreditCard,
  Download,
  FileText,
  Plus,
  Printer,
  Receipt,
  RefreshCw,
  RotateCcw,
  Search,
  Trash2,
  X
} from "lucide-vue-next";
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
const activeChartIndex = ref<number | null>(null);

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

const paymentMethodChoices: ReadonlyArray<{ value: ClinicPaymentMethod; label: string }> = [
  { value: "Cash", label: "Tiền mặt" },
  { value: "VietQR", label: "VietQR" },
  { value: "VNPay", label: "VNPay" },
  { value: "MoMo", label: "Ví MoMo" },
  { value: "Card", label: "Thẻ ngân hàng" },
  { value: "Insurance", label: "Bảo hiểm y tế" }
];

const invoiceDraftSubtotal = computed(() =>
  invoiceForm.value.lineItems.reduce(
    (sum, item) => sum + Math.max(1, Number(item.quantity) || 1) * Math.max(0, Number(item.unitPriceVnd) || 0),
    0
  )
);

const invoiceDraftTotal = computed(() =>
  Math.max(0, invoiceDraftSubtotal.value - Math.max(0, Number(invoiceForm.value.discountVnd) || 0))
);

const selectedRangeLabel = computed(
  () => paymentChartRanges.find((item) => item.value === selectedRange.value)?.label ?? "30 ngày"
);

// SVG chart geometry for viewBox="0 0 840 248"
const CHART_WIDTH = 840;
const CHART_HEIGHT = 248;
const CHART_PAD_LEFT = 84;
const CHART_PAD_RIGHT = 26;
const CHART_PAD_TOP = 18;
const CHART_PAD_BOTTOM = 38;
const PLOT_WIDTH = CHART_WIDTH - CHART_PAD_LEFT - CHART_PAD_RIGHT;
const PLOT_HEIGHT = CHART_HEIGHT - CHART_PAD_TOP - CHART_PAD_BOTTOM;
const PLOT_BOTTOM_Y = CHART_PAD_TOP + PLOT_HEIGHT;

function formatCompactVnd(amount: number): string {
  if (amount <= 0) {
    return "0 ₫";
  }
  if (amount >= 1_000_000) {
    const millions = amount / 1_000_000;
    const formatted = Number.isInteger(millions) ? millions.toString() : millions.toFixed(1).replace(".", ",");
    return `${formatted} tr ₫`;
  }
  if (amount >= 1_000) {
    return `${Math.round(amount / 1_000)}N ₫`;
  }
  return `${Math.round(amount)} ₫`;
}

function niceAxisCeiling(maxRaw: number): number {
  if (maxRaw <= 0) {
    return 1_000_000;
  }
  const rawStep = maxRaw / 4;
  const magnitude = Math.pow(10, Math.floor(Math.log10(rawStep)));
  const normalized = rawStep / magnitude;
  const candidates = [1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10];
  const stepFactor = candidates.find((c) => normalized <= c) ?? 10;
  return Math.round(stepFactor * magnitude * 4);
}

const revenueChartData = computed(() => {
  const rawBars = revenueSummary.value?.bars ?? [];
  if (rawBars.length === 0) {
    return {
      maxY: 1_000_000,
      yTicks: [] as Array<{ value: number; label: string; y: number }>,
      bars: [] as Array<{
        id: string;
        index: number;
        label: string;
        revenueVnd: number;
        x: number;
        y: number;
        width: number;
        height: number;
        centerX: number;
        isZero: boolean;
        showXLabel: boolean;
      }>
    };
  }

  const maxRaw = Math.max(...rawBars.map((b) => Math.max(0, b.revenueVnd)), 0);
  const maxY = niceAxisCeiling(maxRaw);

  const yTicks = [0, 1, 2, 3, 4].map((step) => {
    const ratio = step / 4;
    const value = Math.round(maxY * ratio);
    const y = PLOT_BOTTOM_Y - ratio * PLOT_HEIGHT;
    return {
      value,
      label: formatCompactVnd(value),
      y
    };
  });

  const count = rawBars.length;
  const slotWidth = PLOT_WIDTH / count;
  const barWidth = Math.max(10, Math.min(34, slotWidth * 0.64));

  // Choose evenly spaced X-axis labels (5 clear milestones for 30d, guaranteed first & last)
  const visibleLabelIndices = new Set<number>();
  if (count <= 12) {
    for (let i = 0; i < count; i += 1) {
      visibleLabelIndices.add(i);
    }
  } else {
    const milestones = count > 20 ? 4 : 5;
    for (let i = 0; i <= milestones; i += 1) {
      visibleLabelIndices.add(Math.round((i * (count - 1)) / milestones));
    }
  }

  const bars = rawBars.map((bar, index) => {
    const val = Math.max(0, bar.revenueVnd);
    const isZero = val <= 0;
    const height = isZero ? 4 : Math.max(8, (val / maxY) * PLOT_HEIGHT);
    const x = CHART_PAD_LEFT + index * slotWidth + (slotWidth - barWidth) / 2;
    const y = PLOT_BOTTOM_Y - height;
    const centerX = x + barWidth / 2;
    const showXLabel = visibleLabelIndices.has(index);

    return {
      id: bar.bucketKey || `bar-${index}`,
      index,
      label: bar.label,
      revenueVnd: val,
      x,
      y,
      width: barWidth,
      height,
      centerX,
      isZero,
      showXLabel
    };
  });

  return { maxY, yTicks, bars };
});

const activeChartBar = computed(() => {
  if (activeChartIndex.value === null) {
    return null;
  }
  return revenueChartData.value.bars[activeChartIndex.value] ?? null;
});

const activeTooltipBox = computed(() => {
  const bar = activeChartBar.value;
  if (!bar) {
    return null;
  }
  const boxWidth = 176;
  const boxHeight = 46;
  const clampedX = Math.min(
    Math.max(bar.centerX - boxWidth / 2, CHART_PAD_LEFT + 4),
    CHART_WIDTH - CHART_PAD_RIGHT - boxWidth
  );
  const preferredY = bar.y - boxHeight - 10;
  const y = preferredY < 6 ? Math.min(PLOT_BOTTOM_Y - boxHeight - 6, bar.y + 12) : preferredY;
  return {
    x: clampedX,
    y,
    width: boxWidth,
    height: boxHeight,
    label: bar.label,
    amount: formatVnd(bar.revenueVnd)
  };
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
      return "Bảo hiểm y tế";
    case "VietQR":
      return "Chuyển khoản VietQR";
    case "VNPay":
      return "VNPay";
    case "MoMo":
      return "Ví MoMo";
    default:
      return method;
  }
}

function formatDate(value: string | null | undefined): string {
  if (!value) {
    return "—";
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  return `${dd}/${mm}/${yyyy}`;
}

function formatDateTime(value: string | null | undefined): string {
  if (!value) {
    return "—";
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  const hh = String(date.getHours()).padStart(2, "0");
  const min = String(date.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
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

function canCollectInvoice(invoice: ClinicInvoice): boolean {
  return invoice.status !== "paid" && invoice.status !== "refunded" && invoice.status !== "void";
}

function closeActiveOverlays() {
  if (refundPaymentTarget.value) {
    refundPaymentTarget.value = null;
    return;
  }
  if (collectPaymentInvoice.value) {
    collectPaymentInvoice.value = null;
    return;
  }
  if (showCreateInvoiceForm.value) {
    showCreateInvoiceForm.value = false;
    return;
  }
  if (selectedInvoice.value) {
    selectedInvoice.value = null;
    return;
  }
  if (selectedPayment.value) {
    selectedPayment.value = null;
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape") {
    closeActiveOverlays();
  }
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
  window.addEventListener("keydown", handleKeydown);
});

onUnmounted(() => {
  window.removeEventListener("keydown", handleKeydown);
});

async function selectRevenueRange(range: ClinicRevenueRange) {
  selectedRange.value = range;
  activeChartIndex.value = null;
  billingActionError.value = "";
  const revenueRes = await clinicOperationsClient.getClinicBillingRevenue(range);
  revenueSummary.value = revenueRes.items;
  const label = paymentChartRanges.find((item) => item.value === range)?.label ?? range;
  billingActionStatus.value = `Đã cập nhật biểu đồ doanh thu trong ${label.toLowerCase()}.`;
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
  } catch (error) {
    selectedInvoice.value = invoice;
    billingActionError.value = error instanceof Error ? error.message : "Không tải được chi tiết hóa đơn mới nhất.";
  }
}

function openCreateInvoiceModal() {
  billingActionError.value = "";
  showCreateInvoiceForm.value = true;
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
    invoiceForm.value.dueDate = "";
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
    billingActionError.value = "Số tiền thu phải lớn hơn 0 ₫.";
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
    "PHÒNG KHÁM CHUYÊN KHOA MẮT ÁNH SÁNG",
    "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh · Hotline: 1900 8668 · lienhe@thucphamthuytrang.site",
    "========================================",
    `PHIẾU THU / HÓA ĐƠN KHÁM BỆNH: ${invoice.invoiceNumber}`,
    `Bệnh nhân: ${invoice.patientName}`,
    `Ngày lập: ${formatDate(invoice.issuedDate)}`,
    `Trạng thái: ${invoiceStatusLabel(invoice.status)}`,
    "----------------------------------------",
    ...invoice.lineItems.map(
      (item) =>
        `- ${item.description} × ${item.quantity}: ${formatVnd(item.lineTotalVnd || item.quantity * item.unitPriceVnd)}`
    ),
    "----------------------------------------",
    `Tạm tính: ${formatVnd(invoice.subtotalVnd)}`,
    `Giảm giá: ${formatVnd(invoice.discountVnd)}`,
    `Tổng cộng: ${formatVnd(invoice.totalVnd)}`,
    `Đã thu: ${formatVnd(invoice.paidVnd)}`,
    `Còn phải thu: ${formatVnd(Math.max(0, invoice.totalVnd - invoice.paidVnd))}`
  ].join("\n");

  const blob = new Blob(["\uFEFF", lines], { type: "text/plain;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `${invoice.invoiceNumber}.txt`;
  anchor.click();
  URL.revokeObjectURL(url);
  billingActionStatus.value = `Đã tải phiếu hóa đơn ${invoice.invoiceNumber}.txt.`;
}
</script>

<template>
  <section class="billing-page">
    <div class="billing-topbar no-print">
      <div class="segmented-tabs" role="tablist" aria-label="Chế độ xem thu ngân">
        <button
          type="button"
          role="tab"
          :aria-selected="activeTab === 'invoices'"
          :class="{ active: activeTab === 'invoices' }"
          @click="activeTab = 'invoices'"
        >
          <Receipt :size="15" aria-hidden="true" />
          <span>Hóa đơn ({{ invoices.length }})</span>
        </button>
        <button
          type="button"
          role="tab"
          :aria-selected="activeTab === 'payments'"
          :class="{ active: activeTab === 'payments' }"
          @click="activeTab = 'payments'"
        >
          <CreditCard :size="15" aria-hidden="true" />
          <span class="tab-label-desktop">Giao dịch thanh toán ({{ payments.length }})</span>
          <span class="tab-label-mobile">Thanh toán ({{ payments.length }})</span>
        </button>
      </div>

      <div class="billing-topbar-actions">
        <button type="button" class="btn-primary-action" @click="openCreateInvoiceModal">
          <Plus :size="16" aria-hidden="true" />
          <span>Tạo hóa đơn</span>
        </button>
      </div>
    </div>

    <StatePanel
      v-if="loading"
      class="no-print"
      title="Đang tải dữ liệu thu ngân..."
      description="Đang đồng bộ hóa đơn, giao dịch thanh toán và doanh thu phòng khám."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      class="no-print"
      title="Không tải được dữ liệu thu ngân"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <p
        v-if="billingActionError"
        class="billing-banner billing-banner--error no-print"
        role="alert"
      >
        <AlertCircle :size="16" aria-hidden="true" />
        <span>{{ billingActionError }}</span>
      </p>
      <p
        v-else-if="billingActionStatus"
        class="billing-banner billing-banner--success no-print"
        role="status"
        aria-live="polite"
      >
        <CheckCircle2 :size="16" aria-hidden="true" />
        <span>{{ billingActionStatus }}</span>
      </p>

      <!-- Khối Doanh thu phòng khám -->
      <section class="revenue-card no-print" aria-labelledby="revenue-title">
        <div class="revenue-header-row">
          <div class="revenue-title-block">
            <h2 id="revenue-title">Doanh thu phòng khám</h2>
            <p>Tổng hợp phát hành, thực thu và công nợ trong {{ selectedRangeLabel.toLowerCase() }}</p>
          </div>
          <div class="range-tabs" role="tablist" aria-label="Khoảng thời gian doanh thu">
            <button
              v-for="range in paymentChartRanges"
              :key="range.value"
              type="button"
              role="tab"
              :aria-selected="selectedRange === range.value"
              :class="{ active: selectedRange === range.value }"
              @click="selectRevenueRange(range.value)"
            >
              {{ range.label }}
            </button>
          </div>
        </div>

        <div v-if="revenueSummary" class="revenue-kpi-grid">
          <article class="kpi-mini-card">
            <span class="kpi-mini-label">Tổng phát hành</span>
            <strong class="kpi-mini-value kpi-mini-value--primary">{{ formatVnd(revenueSummary.totalRevenueVnd) }}</strong>
          </article>
          <article class="kpi-mini-card">
            <span class="kpi-mini-label">Đã thu</span>
            <strong class="kpi-mini-value kpi-mini-value--success">{{ formatVnd(revenueSummary.collectedVnd) }}</strong>
          </article>
          <article class="kpi-mini-card">
            <span class="kpi-mini-label">Còn phải thu</span>
            <strong class="kpi-mini-value kpi-mini-value--warning">{{ formatVnd(revenueSummary.outstandingVnd) }}</strong>
          </article>
          <article class="kpi-mini-card">
            <span class="kpi-mini-label">Đã hoàn tiền</span>
            <strong class="kpi-mini-value kpi-mini-value--muted">{{ formatVnd(revenueSummary.refundedVnd) }}</strong>
          </article>
        </div>

        <div class="chart-scroll-wrap" @mouseleave="activeChartIndex = null">
          <div v-if="revenueChartData.bars.length > 0" class="chart-svg-frame">
            <svg
              class="revenue-svg-chart"
              viewBox="0 0 840 248"
              role="img"
              :aria-label="`Biểu đồ doanh thu phòng khám trong ${selectedRangeLabel}`"
            >
              <defs>
                <linearGradient id="billingTealGradient" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stop-color="#14B8A6" />
                  <stop offset="100%" stop-color="#0D9488" />
                </linearGradient>
                <linearGradient id="billingTealGradientActive" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stop-color="#0D9488" />
                  <stop offset="100%" stop-color="#0F766E" />
                </linearGradient>
              </defs>

              <!-- Trục Y & lưới ngang mờ -->
              <g v-for="tick in revenueChartData.yTicks" :key="tick.value">
                <line
                  :x1="CHART_PAD_LEFT"
                  :x2="CHART_WIDTH - CHART_PAD_RIGHT"
                  :y1="tick.y"
                  :y2="tick.y"
                  stroke="#E2E8F0"
                  stroke-width="1"
                  :stroke-dasharray="tick.value === 0 ? 'none' : '3 3'"
                />
                <text
                  :x="CHART_PAD_LEFT - 10"
                  :y="tick.y + 4"
                  text-anchor="end"
                  class="chart-axis-text"
                >
                  {{ tick.label }}
                </text>
              </g>

              <!-- Các cột doanh thu -->
              <g
                v-for="bar in revenueChartData.bars"
                :key="bar.id"
                class="chart-bar-group"
                tabindex="0"
                :aria-label="`${bar.label}: ${formatVnd(bar.revenueVnd)}`"
                @mouseenter="activeChartIndex = bar.index"
                @focus="activeChartIndex = bar.index"
                @click="activeChartIndex = activeChartIndex === bar.index ? null : bar.index"
              >
                <!-- Hit target rộng dễ chạm trên Mobile & Desktop -->
                <rect
                  :x="bar.x - 4"
                  :y="CHART_PAD_TOP"
                  :width="bar.width + 8"
                  :height="PLOT_HEIGHT"
                  fill="transparent"
                />

                <!-- Ngày doanh thu = 0 chỉ hiện vạch nền mảnh 4px màu #E2E8F0 -->
                <rect
                  v-if="bar.isZero"
                  :x="bar.x"
                  :y="PLOT_BOTTOM_Y - 4"
                  :width="bar.width"
                  height="4"
                  rx="2"
                  :fill="activeChartIndex === bar.index ? '#94A3B8' : '#E2E8F0'"
                />

                <!-- Ngày doanh thu > 0 hiện cột bo đỉnh gradient Medical Teal -->
                <rect
                  v-else
                  :x="bar.x"
                  :y="bar.y"
                  :width="bar.width"
                  :height="bar.height"
                  rx="4"
                  :fill="activeChartIndex === bar.index ? 'url(#billingTealGradientActive)' : 'url(#billingTealGradient)'"
                />

                <!-- Nhãn trục X thông minh -->
                <text
                  v-if="bar.showXLabel"
                  :x="bar.centerX"
                  :y="CHART_HEIGHT - 12"
                  text-anchor="middle"
                  class="chart-axis-text"
                  :class="{ 'chart-axis-text--active': activeChartIndex === bar.index }"
                >
                  {{ bar.label }}
                </text>
              </g>

              <!-- Tooltip SVG tương tác -->
              <g v-if="activeTooltipBox" class="chart-tooltip" pointer-events="none">
                <rect
                  :x="activeTooltipBox.x"
                  :y="activeTooltipBox.y"
                  :width="activeTooltipBox.width"
                  :height="activeTooltipBox.height"
                  rx="8"
                  fill="#0F172A"
                  fill-opacity="0.95"
                />
                <text
                  :x="activeTooltipBox.x + 12"
                  :y="activeTooltipBox.y + 18"
                  class="chart-tooltip-label"
                >
                  Kỳ {{ activeTooltipBox.label }}
                </text>
                <text
                  :x="activeTooltipBox.x + 12"
                  :y="activeTooltipBox.y + 36"
                  class="chart-tooltip-value"
                >
                  {{ activeTooltipBox.amount }}
                </text>
              </g>
            </svg>
          </div>
          <p v-else class="chart-empty">Chưa có dữ liệu doanh thu trong {{ selectedRangeLabel.toLowerCase() }}.</p>
        </div>
      </section>

      <!-- TAB 1: DANH SÁCH HÓA ĐƠN -->
      <section v-if="activeTab === 'invoices'" class="invoice-panel no-print" aria-labelledby="payments-invoice-title">
        <div class="panel-filter-bar">
          <div class="panel-heading">
            <h2 id="payments-invoice-title">Danh sách hóa đơn</h2>
            <span class="panel-count">{{ invoices.length }} hóa đơn</span>
          </div>

          <div class="filter-controls">
            <div class="search-field">
              <Search :size="15" class="search-icon" aria-hidden="true" />
              <input
                v-model="invoiceSearch"
                type="search"
                placeholder="Tìm mã hóa đơn, tên bệnh nhân..."
                aria-label="Tìm mã hóa đơn hoặc tên bệnh nhân"
                @keyup.enter="applyInvoiceFilters"
              />
            </div>

            <select
              v-model="invoiceStatusFilter"
              class="select-control"
              aria-label="Lọc trạng thái hóa đơn"
              @change="applyInvoiceFilters"
            >
              <option value="all">Tất cả trạng thái</option>
              <option value="pending">Chờ thu</option>
              <option value="partially_paid">Thu một phần</option>
              <option value="paid">Đã thanh toán</option>
              <option value="overdue">Quá hạn</option>
              <option value="refunded">Đã hoàn tiền</option>
              <option value="void">Đã hủy</option>
            </select>

            <button type="button" class="btn-filter" @click="applyInvoiceFilters">
              Lọc
            </button>
          </div>
        </div>

        <EmptyState
          v-if="invoices.length === 0"
          label="Chưa có hóa đơn phù hợp"
          helper="Thử thay đổi từ khóa, bộ lọc trạng thái hoặc bấm 'Tạo hóa đơn' để lập hóa đơn mới."
        />

        <template v-else>
          <!-- Bảng Desktop (> 768px) -->
          <div class="desktop-table-view">
            <div class="table-scroll-wrap">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Mã hóa đơn</th>
                    <th>Bệnh nhân</th>
                    <th>Ngày lập</th>
                    <th class="col-num">Tổng tiền / Đã thu</th>
                    <th>Trạng thái</th>
                    <th class="col-actions">Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="invoice in invoices" :key="invoice.id">
                    <td>
                      <span class="mono-code">{{ invoice.invoiceNumber }}</span>
                    </td>
                    <td>
                      <strong class="patient-name">{{ invoice.patientName }}</strong>
                    </td>
                    <td class="date-cell">{{ formatDate(invoice.issuedDate) }}</td>
                    <td class="col-num">
                      <div class="amount-cell">
                        <strong class="tabular-amount">{{ formatVnd(invoice.totalVnd) }}</strong>
                        <small v-if="invoice.paidVnd > 0 && invoice.paidVnd < invoice.totalVnd" class="tabular-amount">
                          Đã thu: {{ formatVnd(invoice.paidVnd) }}
                        </small>
                      </div>
                    </td>
                    <td>
                      <StatusPill :label="invoiceStatusLabel(invoice.status)" :tone="invoiceStatusTone(invoice.status)" />
                    </td>
                    <td class="col-actions">
                      <div class="row-actions">
                        <button type="button" class="btn-row btn-row--secondary" @click="viewInvoiceDetail(invoice)">
                          <FileText :size="14" aria-hidden="true" />
                          <span>Xem chi tiết</span>
                        </button>
                        <button
                          v-if="canCollectInvoice(invoice)"
                          type="button"
                          class="btn-row btn-row--primary"
                          @click="openCollectPaymentModal(invoice)"
                        >
                          <Banknote :size="14" aria-hidden="true" />
                          <span>Thu tiền</span>
                        </button>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          <!-- Thẻ dọc Mobile (<= 768px) -->
          <div class="mobile-card-stack">
            <article v-for="invoice in invoices" :key="invoice.id" class="mobile-billing-card">
              <div class="mobile-card-top">
                <span class="mono-code">{{ invoice.invoiceNumber }}</span>
                <StatusPill :label="invoiceStatusLabel(invoice.status)" :tone="invoiceStatusTone(invoice.status)" />
              </div>

              <div class="mobile-card-patient">
                <strong>{{ invoice.patientName }}</strong>
                <span>Ngày lập: {{ formatDate(invoice.issuedDate) }}</span>
              </div>

              <div class="mobile-amount-box">
                <div>
                  <span class="mobile-amount-label">Tổng hóa đơn</span>
                  <strong class="tabular-amount">{{ formatVnd(invoice.totalVnd) }}</strong>
                </div>
                <div v-if="invoice.paidVnd > 0 && invoice.paidVnd < invoice.totalVnd" class="mobile-amount-sub">
                  <span class="mobile-amount-label">Đã thu</span>
                  <strong class="tabular-amount">{{ formatVnd(invoice.paidVnd) }}</strong>
                </div>
              </div>

              <div class="mobile-card-actions">
                <button type="button" class="btn-mobile btn-mobile--secondary" @click="viewInvoiceDetail(invoice)">
                  <FileText :size="15" aria-hidden="true" />
                  <span>Xem chi tiết</span>
                </button>
                <button
                  v-if="canCollectInvoice(invoice)"
                  type="button"
                  class="btn-mobile btn-mobile--primary"
                  @click="openCollectPaymentModal(invoice)"
                >
                  <Banknote :size="15" aria-hidden="true" />
                  <span>Thu tiền</span>
                </button>
              </div>
            </article>
          </div>
        </template>
      </section>

      <!-- TAB 2: GIAO DỊCH THANH TOÁN -->
      <section v-if="activeTab === 'payments'" class="invoice-panel no-print" aria-labelledby="payments-recon-title">
        <div class="panel-filter-bar">
          <div class="panel-heading">
            <h2 id="payments-recon-title">Lịch sử thanh toán & hoàn tiền</h2>
            <span class="panel-count">{{ payments.length }} giao dịch</span>
          </div>

          <div class="filter-controls">
            <select
              v-model="paymentStatusFilter"
              class="select-control"
              aria-label="Lọc trạng thái giao dịch"
              @change="applyPaymentFilters"
            >
              <option value="all">Tất cả trạng thái</option>
              <option value="matched">Đã đối soát</option>
              <option value="pending">Chờ xử lý</option>
              <option value="refund_requested">Chờ hoàn tiền</option>
              <option value="refunded">Đã hoàn tiền</option>
            </select>

            <button type="button" class="btn-filter" @click="applyPaymentFilters">
              <RefreshCw :size="14" aria-hidden="true" />
              <span>Làm mới</span>
            </button>
          </div>
        </div>

        <EmptyState
          v-if="payments.length === 0"
          label="Chưa có giao dịch thanh toán"
          helper="Thu tiền trên hóa đơn ở mục Hóa đơn để ghi nhận giao dịch mới."
        />

        <template v-else>
          <!-- Bảng Desktop (> 768px) -->
          <div class="desktop-table-view">
            <div class="table-scroll-wrap">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Mã giao dịch</th>
                    <th>Mã hóa đơn</th>
                    <th>Phương thức</th>
                    <th>Thời gian thu</th>
                    <th class="col-num">Số tiền</th>
                    <th>Trạng thái</th>
                    <th class="col-actions">Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  <tr
                    v-for="payment in payments"
                    :key="payment.id"
                    :class="{ 'row-selected': selectedPayment?.id === payment.id }"
                  >
                    <td>
                      <span class="mono-code">{{ payment.paymentNumber }}</span>
                    </td>
                    <td>
                      <span class="mono-code mono-code--muted">{{ payment.invoiceNumber || payment.invoiceId }}</span>
                    </td>
                    <td>{{ formatPaymentMethod(payment.method) }}</td>
                    <td class="date-cell">{{ formatDateTime(payment.collectedAtUtc) }}</td>
                    <td class="col-num">
                      <strong class="tabular-amount">{{ formatVnd(payment.amountVnd) }}</strong>
                    </td>
                    <td>
                      <StatusPill :label="paymentStatusLabel(payment.status)" :tone="paymentStatusTone(payment.status)" />
                    </td>
                    <td class="col-actions">
                      <div class="row-actions">
                        <button type="button" class="btn-row btn-row--secondary" @click="selectedPayment = payment">
                          <FileText :size="14" aria-hidden="true" />
                          <span>Xem chi tiết</span>
                        </button>
                        <button
                          v-if="payment.status === 'matched' || payment.status === 'pending'"
                          type="button"
                          class="btn-row btn-row--secondary"
                          @click="openRefundRequestForm(payment)"
                        >
                          <RotateCcw :size="14" aria-hidden="true" />
                          <span>Yêu cầu hoàn</span>
                        </button>
                        <button
                          v-if="payment.status === 'refund_requested'"
                          type="button"
                          class="btn-row btn-row--primary"
                          :disabled="saving"
                          @click="handleCompleteRefund(payment)"
                        >
                          <CheckCircle2 :size="14" aria-hidden="true" />
                          <span>Hoàn tất hoàn tiền</span>
                        </button>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          <!-- Thẻ dọc Mobile (<= 768px) -->
          <div class="mobile-card-stack">
            <article v-for="payment in payments" :key="payment.id" class="mobile-billing-card">
              <div class="mobile-card-top">
                <span class="mono-code">{{ payment.paymentNumber }}</span>
                <StatusPill :label="paymentStatusLabel(payment.status)" :tone="paymentStatusTone(payment.status)" />
              </div>

              <div class="mobile-card-patient">
                <strong>{{ payment.patientName || "Khách khám bệnh" }}</strong>
                <span>Hóa đơn {{ payment.invoiceNumber || payment.invoiceId }} · {{ formatPaymentMethod(payment.method) }}</span>
                <span>{{ formatDateTime(payment.collectedAtUtc) }}</span>
              </div>

              <div class="mobile-amount-box">
                <div>
                  <span class="mobile-amount-label">Số tiền giao dịch</span>
                  <strong class="tabular-amount">{{ formatVnd(payment.amountVnd) }}</strong>
                </div>
              </div>

              <div class="mobile-card-actions">
                <button type="button" class="btn-mobile btn-mobile--secondary" @click="selectedPayment = payment">
                  <FileText :size="15" aria-hidden="true" />
                  <span>Xem chi tiết</span>
                </button>
                <button
                  v-if="payment.status === 'matched' || payment.status === 'pending'"
                  type="button"
                  class="btn-mobile btn-mobile--secondary"
                  @click="openRefundRequestForm(payment)"
                >
                  <RotateCcw :size="15" aria-hidden="true" />
                  <span>Yêu cầu hoàn</span>
                </button>
                <button
                  v-if="payment.status === 'refund_requested'"
                  type="button"
                  class="btn-mobile btn-mobile--primary"
                  :disabled="saving"
                  @click="handleCompleteRefund(payment)"
                >
                  <CheckCircle2 :size="15" aria-hidden="true" />
                  <span>Hoàn tất hoàn</span>
                </button>
              </div>
            </article>
          </div>
        </template>
      </section>
    </template>

    <!-- MODAL 1: TẠO HÓA ĐƠN MỚI -->
    <div
      v-if="showCreateInvoiceForm"
      class="overlay-backdrop no-print"
      role="dialog"
      aria-modal="true"
      aria-labelledby="create-invoice-title"
      @click.self="showCreateInvoiceForm = false"
    >
      <div class="modal-dialog modal-dialog--wide">
        <header class="modal-header">
          <div>
            <h2 id="create-invoice-title">Tạo hóa đơn khám bệnh mới</h2>
            <p>Chọn bệnh nhân và kê chi tiết dịch vụ / thuốc để lập hóa đơn thu ngân.</p>
          </div>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng biểu mẫu tạo hóa đơn"
            @click="showCreateInvoiceForm = false"
          >
            <X :size="18" />
          </button>
        </header>

        <div class="modal-body">
          <div class="form-grid-2">
            <label class="form-field">
              <span>Chọn bệnh nhân trong hệ thống</span>
              <select v-model="invoiceForm.patientId" class="select-control" @change="handleInvoicePatientSelect">
                <option value="">-- Nhập tay hoặc chọn bệnh nhân --</option>
                <option v-for="patient in patients" :key="patient.id" :value="patient.id">
                  {{ patient.fullName }} · {{ patient.phone }}
                </option>
              </select>
            </label>
            <label class="form-field">
              <span>Tên bệnh nhân <em class="req">*</em></span>
              <input v-model="invoiceForm.patientName" type="text" placeholder="Ví dụ: Lê Thị Hồng Nhung" />
            </label>
            <label class="form-field">
              <span>Ngày lập hóa đơn</span>
              <input v-model="invoiceForm.issuedDate" type="date" />
            </label>
            <label class="form-field">
              <span>Hạn thanh toán</span>
              <input v-model="invoiceForm.dueDate" type="date" />
            </label>
          </div>

          <div class="line-items-section">
            <div class="line-items-header">
              <span>Chi tiết dịch vụ / thủ thuật / thuốc</span>
              <button type="button" class="btn-add-line" @click="addInvoiceLineItem">
                <Plus :size="14" aria-hidden="true" />
                <span>Thêm dòng</span>
              </button>
            </div>

            <div class="line-items-list">
              <div v-for="(item, idx) in invoiceForm.lineItems" :key="idx" class="line-item-row">
                <input
                  v-model="item.description"
                  type="text"
                  placeholder="Tên dịch vụ / thủ thuật *"
                  aria-label="Tên dịch vụ"
                />
                <input
                  v-model.number="item.quantity"
                  type="number"
                  min="1"
                  placeholder="SL"
                  aria-label="Số lượng"
                />
                <input
                  v-model.number="item.unitPriceVnd"
                  type="number"
                  min="0"
                  step="1000"
                  placeholder="Đơn giá (VNĐ)"
                  aria-label="Đơn giá"
                />
                <strong class="line-item-total tabular-amount">
                  {{ formatVnd((Number(item.quantity) || 1) * (Number(item.unitPriceVnd) || 0)) }}
                </strong>
                <button
                  type="button"
                  class="remove-item-btn"
                  aria-label="Xóa dòng dịch vụ"
                  :disabled="invoiceForm.lineItems.length <= 1"
                  @click="removeInvoiceLineItem(idx)"
                >
                  <Trash2 :size="15" />
                </button>
              </div>
            </div>
          </div>

          <div class="form-grid-2">
            <label class="form-field">
              <span>Giảm giá / Miễn giảm (VNĐ)</span>
              <input v-model.number="invoiceForm.discountVnd" type="number" min="0" step="1000" />
            </label>
            <label class="form-field">
              <span>Ghi chú hóa đơn</span>
              <input v-model="invoiceForm.notes" type="text" placeholder="Thanh toán tại quầy, BHYT, gói ưu đãi..." />
            </label>
          </div>

          <div class="draft-summary-box">
            <div>
              <span>Tạm tính</span>
              <strong class="tabular-amount">{{ formatVnd(invoiceDraftSubtotal) }}</strong>
            </div>
            <div>
              <span>Giảm giá</span>
              <strong class="tabular-amount">{{ formatVnd(invoiceForm.discountVnd) }}</strong>
            </div>
            <div class="draft-summary-grand">
              <span>Tổng thanh toán</span>
              <strong class="tabular-amount">{{ formatVnd(invoiceDraftTotal) }}</strong>
            </div>
          </div>
        </div>

        <footer class="modal-footer">
          <AppButton label="Hủy" variant="secondary" @click="showCreateInvoiceForm = false" />
          <AppButton :label="saving ? 'Đang tạo...' : 'Xuất hóa đơn'" :disabled="saving" @click="submitCreateInvoice" />
        </footer>
      </div>
    </div>

    <!-- MODAL 2: THU TIỀN HÓA ĐƠN -->
    <div
      v-if="collectPaymentInvoice"
      class="overlay-backdrop no-print"
      role="dialog"
      aria-modal="true"
      aria-labelledby="collect-payment-title"
      @click.self="collectPaymentInvoice = null"
    >
      <div class="modal-dialog">
        <header class="modal-header">
          <div>
            <h2 id="collect-payment-title">Thu tiền hóa đơn {{ collectPaymentInvoice.invoiceNumber }}</h2>
            <p>Bệnh nhân: {{ collectPaymentInvoice.patientName }}</p>
          </div>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng hộp thoại thu tiền"
            @click="collectPaymentInvoice = null"
          >
            <X :size="18" />
          </button>
        </header>

        <div class="modal-body">
          <div class="collect-summary-strip">
            <div>
              <span>Tổng hóa đơn</span>
              <strong class="tabular-amount">{{ formatVnd(collectPaymentInvoice.totalVnd) }}</strong>
            </div>
            <div>
              <span>Đã thu</span>
              <strong class="tabular-amount collect-paid">{{ formatVnd(collectPaymentInvoice.paidVnd) }}</strong>
            </div>
            <div>
              <span>Còn phải thu</span>
              <strong class="tabular-amount collect-remaining">
                {{ formatVnd(Math.max(0, collectPaymentInvoice.totalVnd - collectPaymentInvoice.paidVnd)) }}
              </strong>
            </div>
          </div>

          <div class="method-picker-group">
            <span class="field-group-label">Chọn phương thức thanh toán</span>
            <div class="method-pill-grid" role="radiogroup" aria-label="Phương thức thanh toán">
              <button
                v-for="choice in paymentMethodChoices"
                :key="choice.value"
                type="button"
                role="radio"
                :aria-checked="collectPaymentForm.method === choice.value"
                class="method-pill"
                :class="{ 'method-pill--active': collectPaymentForm.method === choice.value }"
                @click="collectPaymentForm.method = choice.value"
              >
                {{ choice.label }}
              </button>
            </div>
          </div>

          <div class="form-grid-2">
            <label class="form-field">
              <span>Số tiền thu (VNĐ) <em class="req">*</em></span>
              <input v-model.number="collectPaymentForm.amountVnd" type="number" min="1000" step="1000" />
            </label>
            <label class="form-field">
              <span>Mã tham chiếu giao dịch</span>
              <input v-model="collectPaymentForm.referenceCode" type="text" placeholder="Ví dụ: VNP-2026..., QR-..." />
            </label>
          </div>

          <label class="form-field">
            <span>Ghi chú thu ngân</span>
            <input v-model="collectPaymentForm.note" type="text" />
          </label>
        </div>

        <footer class="modal-footer">
          <AppButton label="Hủy" variant="secondary" @click="collectPaymentInvoice = null" />
          <AppButton
            :label="saving ? 'Đang ghi nhận...' : 'Xác nhận thu tiền'"
            :disabled="saving"
            @click="submitCollectPayment"
          />
        </footer>
      </div>
    </div>

    <!-- MODAL 3: YÊU CẦU HOÀN TIỀN -->
    <div
      v-if="refundPaymentTarget"
      class="overlay-backdrop no-print"
      role="dialog"
      aria-modal="true"
      aria-labelledby="refund-modal-title"
      @click.self="refundPaymentTarget = null"
    >
      <div class="modal-dialog">
        <header class="modal-header">
          <div>
            <h2 id="refund-modal-title">Yêu cầu hoàn tiền {{ refundPaymentTarget.paymentNumber }}</h2>
            <p>Số tiền giao dịch: {{ formatVnd(refundPaymentTarget.amountVnd) }}</p>
          </div>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng hộp thoại hoàn tiền"
            @click="refundPaymentTarget = null"
          >
            <X :size="18" />
          </button>
        </header>

        <div class="modal-body">
          <label class="form-field">
            <span>Lý do yêu cầu hoàn tiền <em class="req">*</em></span>
            <input
              v-model="refundReasonInput"
              type="text"
              placeholder="Nhập lý do hoàn tiền cho bệnh nhân..."
            />
          </label>
        </div>

        <footer class="modal-footer">
          <AppButton label="Hủy" variant="secondary" @click="refundPaymentTarget = null" />
          <AppButton
            :label="saving ? 'Đang gửi...' : 'Xác nhận yêu cầu hoàn'"
            :disabled="saving"
            @click="submitRefundRequest"
          />
        </footer>
      </div>
    </div>

    <!-- DRAWER 1: CHI TIẾT & BẢN IN PHIẾU THU / HÓA ĐƠN -->
    <div
      v-if="selectedInvoice"
      class="drawer-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="invoice-drawer-title"
      @click.self="selectedInvoice = null"
    >
      <aside class="drawer-panel">
        <header class="drawer-header no-print">
          <div>
            <span class="drawer-eyebrow">Chi tiết & bản in hóa đơn</span>
            <h2 id="invoice-drawer-title">{{ selectedInvoice.invoiceNumber }}</h2>
          </div>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng chi tiết hóa đơn"
            @click="selectedInvoice = null"
          >
            <X :size="18" />
          </button>
        </header>

        <div class="drawer-body">
          <article class="invoice-print-sheet">
            <div class="print-clinic-header">
              <div class="print-clinic-brand">
                <span class="print-clinic-mark" aria-hidden="true">
                  <Building2 :size="18" />
                </span>
                <div>
                  <strong>Phòng Khám Chuyên Khoa Mắt Ánh Sáng</strong>
                  <p>268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh</p>
                  <p>Hotline: 1900 8668 · lienhe@thucphamthuytrang.site</p>
                </div>
              </div>
              <StatusPill
                :label="invoiceStatusLabel(selectedInvoice.status)"
                :tone="invoiceStatusTone(selectedInvoice.status)"
              />
            </div>

            <div class="print-title-block">
              <h3>PHIẾU THU / HÓA ĐƠN KHÁM BỆNH</h3>
              <span class="mono-code">{{ selectedInvoice.invoiceNumber }}</span>
            </div>

            <dl class="print-meta-grid">
              <div>
                <dt>Bệnh nhân</dt>
                <dd>{{ selectedInvoice.patientName }}</dd>
              </div>
              <div>
                <dt>Ngày lập</dt>
                <dd>{{ formatDate(selectedInvoice.issuedDate) }}</dd>
              </div>
              <div v-if="selectedInvoice.dueDate">
                <dt>Hạn thanh toán</dt>
                <dd>{{ formatDate(selectedInvoice.dueDate) }}</dd>
              </div>
            </dl>

            <div class="print-table-wrap">
              <table class="print-items-table">
                <thead>
                  <tr>
                    <th>Dịch vụ / Thủ thuật</th>
                    <th class="col-center">SL</th>
                    <th class="col-num">Đơn giá</th>
                    <th class="col-num">Thành tiền</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(item, idx) in selectedInvoice.lineItems" :key="idx">
                    <td>{{ item.description }}</td>
                    <td class="col-center tabular-amount">{{ item.quantity }}</td>
                    <td class="col-num tabular-amount">{{ formatVnd(item.unitPriceVnd) }}</td>
                    <td class="col-num tabular-amount">
                      <strong>{{ formatVnd(item.lineTotalVnd || item.quantity * item.unitPriceVnd) }}</strong>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="print-totals">
              <div>
                <span>Tạm tính</span>
                <strong class="tabular-amount">{{ formatVnd(selectedInvoice.subtotalVnd) }}</strong>
              </div>
              <div>
                <span>Giảm giá</span>
                <strong class="tabular-amount">{{ formatVnd(selectedInvoice.discountVnd) }}</strong>
              </div>
              <div class="print-totals-grand">
                <span>Tổng thanh toán</span>
                <strong class="tabular-amount">{{ formatVnd(selectedInvoice.totalVnd) }}</strong>
              </div>
              <div>
                <span>Đã thu</span>
                <strong class="tabular-amount text-success">{{ formatVnd(selectedInvoice.paidVnd) }}</strong>
              </div>
              <div>
                <span>Còn phải thu</span>
                <strong class="tabular-amount text-warning">
                  {{ formatVnd(Math.max(0, selectedInvoice.totalVnd - selectedInvoice.paidVnd)) }}
                </strong>
              </div>
            </div>

            <p v-if="selectedInvoice.notes" class="print-notes">
              <strong>Ghi chú:</strong> {{ selectedInvoice.notes }}
            </p>
          </article>
        </div>

        <footer class="drawer-footer no-print">
          <button type="button" class="btn-drawer btn-drawer--secondary" @click="printSelectedInvoice">
            <Printer :size="15" aria-hidden="true" />
            <span>In hóa đơn</span>
          </button>
          <button type="button" class="btn-drawer btn-drawer--secondary" @click="downloadInvoiceSummary(selectedInvoice)">
            <Download :size="15" aria-hidden="true" />
            <span>Tải phiếu (.txt)</span>
          </button>
          <button
            v-if="canCollectInvoice(selectedInvoice)"
            type="button"
            class="btn-drawer btn-drawer--primary"
            @click="openCollectPaymentModal(selectedInvoice)"
          >
            <Banknote :size="15" aria-hidden="true" />
            <span>Thu tiền ngay</span>
          </button>
          <button type="button" class="btn-drawer btn-drawer--ghost" @click="selectedInvoice = null">
            <span>Đóng</span>
          </button>
        </footer>
      </aside>
    </div>

    <!-- DRAWER 2: CHI TIẾT GIAO DỊCH THANH TOÁN -->
    <div
      v-if="selectedPayment"
      class="drawer-backdrop no-print"
      role="dialog"
      aria-modal="true"
      aria-labelledby="payment-drawer-title"
      @click.self="selectedPayment = null"
    >
      <aside class="drawer-panel drawer-panel--narrow">
        <header class="drawer-header">
          <div>
            <span class="drawer-eyebrow">Chi tiết giao dịch thu ngân</span>
            <h2 id="payment-drawer-title">{{ selectedPayment.paymentNumber }}</h2>
          </div>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng chi tiết giao dịch"
            @click="selectedPayment = null"
          >
            <X :size="18" />
          </button>
        </header>

        <div class="drawer-body">
          <div class="payment-summary-card">
            <div class="payment-summary-head">
              <StatusPill
                :label="paymentStatusLabel(selectedPayment.status)"
                :tone="paymentStatusTone(selectedPayment.status)"
              />
              <strong class="payment-amount-lg tabular-amount">{{ formatVnd(selectedPayment.amountVnd) }}</strong>
            </div>

            <dl class="payment-detail-list">
              <div>
                <dt>Mã hóa đơn</dt>
                <dd class="mono-code">{{ selectedPayment.invoiceNumber || selectedPayment.invoiceId }}</dd>
              </div>
              <div>
                <dt>Bệnh nhân</dt>
                <dd>{{ selectedPayment.patientName || "—" }}</dd>
              </div>
              <div>
                <dt>Phương thức</dt>
                <dd>{{ formatPaymentMethod(selectedPayment.method) }}</dd>
              </div>
              <div>
                <dt>Thời gian thu</dt>
                <dd>{{ formatDateTime(selectedPayment.collectedAtUtc) }}</dd>
              </div>
              <div v-if="selectedPayment.referenceCode">
                <dt>Mã tham chiếu</dt>
                <dd class="mono-code">{{ selectedPayment.referenceCode }}</dd>
              </div>
              <div>
                <dt>Ghi chú</dt>
                <dd>{{ selectedPayment.note || "Không có ghi chú" }}</dd>
              </div>
              <div v-if="selectedPayment.refundReason">
                <dt>Lý do hoàn tiền</dt>
                <dd>{{ selectedPayment.refundReason }}</dd>
              </div>
            </dl>
          </div>
        </div>

        <footer class="drawer-footer">
          <button
            v-if="selectedPayment.status === 'matched' || selectedPayment.status === 'pending'"
            type="button"
            class="btn-drawer btn-drawer--secondary"
            @click="openRefundRequestForm(selectedPayment)"
          >
            <RotateCcw :size="15" aria-hidden="true" />
            <span>Yêu cầu hoàn tiền</span>
          </button>
          <button
            v-if="selectedPayment.status === 'refund_requested'"
            type="button"
            class="btn-drawer btn-drawer--primary"
            :disabled="saving"
            @click="handleCompleteRefund(selectedPayment)"
          >
            <CheckCircle2 :size="15" aria-hidden="true" />
            <span>Hoàn tất hoàn tiền</span>
          </button>
          <button type="button" class="btn-drawer btn-drawer--ghost" @click="selectedPayment = null">
            <span>Đóng</span>
          </button>
        </footer>
      </aside>
    </div>
  </section>
</template>

<style scoped>
.billing-page {
  min-width: 0;
  max-width: 100%;
  display: grid;
  gap: 18px;
}

.billing-topbar {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.segmented-tabs {
  min-width: 0;
  display: inline-flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 4px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.segmented-tabs button {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 0;
  border-radius: 9px;
  padding: 0 14px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease, color 140ms ease;
}

.segmented-tabs button svg {
  flex-shrink: 0;
}

.tab-label-desktop {
  display: inline;
}

.tab-label-mobile {
  display: none;
}

.segmented-tabs button:hover:not(.active) {
  background: #F8FAFC;
  color: #0F172A;
}

.segmented-tabs button.active {
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
}

.billing-topbar-actions {
  display: flex;
  align-items: center;
  gap: 10px;
}

.btn-primary-action {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.24);
  transition: transform 120ms ease, box-shadow 140ms ease, filter 140ms ease;
}

.btn-primary-action:hover {
  filter: brightness(1.04);
  box-shadow: 0 4px 10px rgba(13, 148, 136, 0.3);
}

.billing-banner {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border-radius: 12px;
  padding: 11px 14px;
  font-size: 13px;
  font-weight: 600;
  line-height: 19px;
}

.billing-banner--success {
  border: 1px solid #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.billing-banner--error {
  border: 1px solid #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

/* Khối doanh thu */
.revenue-card,
.invoice-panel {
  min-width: 0;
  max-width: 100%;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.revenue-card {
  display: grid;
  gap: 16px;
  padding: 20px;
}

.revenue-header-row {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.revenue-title-block h2 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
  line-height: 22px;
}

.revenue-title-block p {
  margin: 2px 0 0;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.range-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 3px;
  background: #F8FAFC;
  max-width: 100%;
}

.range-tabs button {
  min-height: 32px;
  border: 0;
  border-radius: 7px;
  padding: 0 11px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.range-tabs button:hover:not(.active) {
  color: #0F172A;
  background: #FFFFFF;
}

.range-tabs button.active {
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
}

.revenue-kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.kpi-mini-card {
  min-width: 0;
  display: grid;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #F8FAFC;
}

.kpi-mini-label {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.kpi-mini-value {
  font-size: 18px;
  font-weight: 700;
  line-height: 24px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.kpi-mini-value--primary {
  color: #0F172A;
}

.kpi-mini-value--success {
  color: #059669;
}

.kpi-mini-value--warning {
  color: #D97706;
}

.kpi-mini-value--muted {
  color: #475569;
}

.chart-scroll-wrap {
  width: 100%;
  max-width: 100%;
  overflow-x: auto;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  background: #FCFDFE;
  padding: 12px 10px 6px;
}

.chart-svg-frame {
  min-width: 560px;
}

.revenue-svg-chart {
  display: block;
  width: 100%;
  height: auto;
}

.chart-axis-text {
  fill: #64748B;
  font-size: 12.5px;
  font-weight: 500;
  font-variant-numeric: tabular-nums;
}

.chart-axis-text--active {
  fill: #0F766E;
  font-weight: 700;
}

.chart-bar-group {
  cursor: pointer;
  outline: none;
}

.chart-tooltip-label {
  fill: #94A3B8;
  font-size: 11px;
  font-weight: 600;
}

.chart-tooltip-value {
  fill: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.chart-empty {
  margin: 0;
  padding: 48px 16px;
  text-align: center;
  color: #64748B;
  font-size: 13px;
}

/* Bộ lọc & Danh sách */
.panel-filter-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 16px 20px;
  border-bottom: 1px solid #E2E8F0;
}

.panel-heading {
  display: flex;
  align-items: baseline;
  gap: 10px;
}

.panel-heading h2 {
  margin: 0;
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
}

.panel-count {
  border-radius: 999px;
  padding: 2px 9px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.filter-controls {
  flex: 1 1 380px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  min-width: 0;
}

.search-field {
  position: relative;
  flex: 1 1 260px;
  min-width: 0;
  max-width: 380px;
}

.search-icon {
  position: absolute;
  left: 12px;
  top: 50%;
  transform: translateY(-50%);
  color: #64748B;
  pointer-events: none;
}

.search-field input {
  width: 100%;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px 0 36px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.search-field input:focus,
.select-control:focus,
.form-field input:focus,
.line-item-row input:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.select-control {
  min-height: 40px;
  min-width: 170px;
  appearance: none;
  -webkit-appearance: none;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 34px 0 12px;
  background-color: #FFFFFF;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%2364748B' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 10px center;
  background-size: 16px 16px;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.btn-filter {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 16px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.btn-filter:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

/* Bảng Desktop */
.table-scroll-wrap {
  width: 100%;
  overflow-x: auto;
  min-width: 0;
}

.data-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
}

.data-table thead th {
  padding: 12px 16px;
  background: #F8FAFC;
  border-bottom: 1px solid #E2E8F0;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
  text-align: left;
  white-space: nowrap;
}

.data-table tbody td {
  padding: 14px 16px;
  border-bottom: 1px solid #F1F5F9;
  color: #334155;
  vertical-align: middle;
}

.data-table tbody tr:last-child td {
  border-bottom: 0;
}

.data-table tbody tr:hover {
  background: #F8FAFC;
}

.data-table tbody tr.row-selected {
  background: #F0FDFA;
}

.col-num {
  text-align: right !important;
}

.col-center {
  text-align: center !important;
}

.col-actions {
  text-align: right !important;
  white-space: nowrap;
}

.mono-code {
  font-family: "JetBrains Mono", ui-monospace, SFMono-Regular, monospace;
  font-size: 12.5px;
  font-weight: 600;
  color: #0F172A;
  white-space: nowrap;
}

.mono-code--muted {
  color: #475569;
  font-weight: 500;
}

.patient-name {
  color: #0F172A;
  font-weight: 600;
}

.date-cell {
  color: #475569;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.amount-cell {
  display: grid;
  justify-items: end;
  gap: 2px;
}

.amount-cell small {
  color: #059669;
  font-size: 11.5px;
  font-weight: 600;
}

.tabular-amount {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.row-actions {
  display: inline-flex;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
}

.btn-row {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 8px;
  padding: 0 11px;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.btn-row--secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.btn-row--secondary:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-row--primary {
  border: 0;
  background: #0D9488;
  color: #FFFFFF;
}

.btn-row--primary:hover:not(:disabled) {
  background: #0F766E;
}

.btn-row:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

/* Mobile Card Stack */
.mobile-card-stack {
  display: none;
  padding: 14px;
  gap: 12px;
}

.mobile-billing-card {
  display: grid;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px;
  background: #FFFFFF;
}

.mobile-card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.mobile-card-patient {
  display: grid;
  gap: 3px;
}

.mobile-card-patient strong {
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.mobile-card-patient span {
  color: #64748B;
  font-size: 12.5px;
}

.mobile-amount-box {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border-radius: 10px;
  padding: 10px 12px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.mobile-amount-box > div {
  display: grid;
  gap: 2px;
}

.mobile-amount-label {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.mobile-amount-box strong {
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
}

.mobile-amount-sub strong {
  color: #059669;
}

.mobile-card-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
}

.btn-mobile {
  min-height: 44px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 12px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
}

.btn-mobile--secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.btn-mobile--primary {
  border: 0;
  background: #0D9488;
  color: #FFFFFF;
}

/* Modal & Drawer */
.overlay-backdrop,
.drawer-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  background: rgba(15, 23, 42, 0.52);
  backdrop-filter: blur(2px);
}

.overlay-backdrop {
  display: grid;
  place-items: center;
  padding: 20px;
  overflow-y: auto;
}

.modal-dialog {
  width: min(560px, 100%);
  max-height: calc(100vh - 40px);
  display: flex;
  flex-direction: column;
  border-radius: 16px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  box-shadow: 0 20px 50px rgba(15, 23, 42, 0.24);
  overflow: hidden;
}

.modal-dialog--wide {
  width: min(740px, 100%);
}

.modal-header,
.drawer-header {
  flex: 0 0 auto;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding: 18px 20px;
  border-bottom: 1px solid #E2E8F0;
  background: #FFFFFF;
}

.modal-header h2,
.drawer-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 700;
  line-height: 24px;
}

.modal-header p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12.5px;
}

.drawer-eyebrow {
  display: block;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  margin-bottom: 2px;
}

.icon-close-btn {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 9px;
  background: #FFFFFF;
  color: #475569;
  cursor: pointer;
}

.icon-close-btn:hover {
  border-color: #CBD5E1;
  background: #F8FAFC;
  color: #0F172A;
}

.modal-body,
.drawer-body {
  flex: 1 1 auto;
  min-height: 0;
  overflow-y: auto;
  padding: 20px;
  display: grid;
  gap: 16px;
  align-content: start;
}

.modal-footer,
.drawer-footer {
  flex: 0 0 auto;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  padding: 14px 20px;
  border-top: 1px solid #E2E8F0;
  background: #F8FAFC;
}

.form-grid-2 {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.form-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.form-field span,
.field-group-label {
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
}

.req {
  color: #DC2626;
  font-style: normal;
}

.form-field input,
.line-item-row input {
  width: 100%;
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
}

.line-items-section {
  display: grid;
  gap: 10px;
}

.line-items-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.line-items-header span {
  color: #334155;
  font-size: 12.5px;
  font-weight: 700;
}

.btn-add-line {
  min-height: 32px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #99F6E4;
  border-radius: 8px;
  padding: 0 10px;
  background: #F0FDFA;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.line-items-list {
  display: grid;
  gap: 8px;
}

.line-item-row {
  display: grid;
  grid-template-columns: minmax(0, 2fr) 74px minmax(110px, 1fr) minmax(96px, auto) 36px;
  align-items: center;
  gap: 8px;
}

.line-item-total {
  text-align: right;
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.remove-item-btn {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 8px;
  background: #FFFFFF;
  color: #DC2626;
  cursor: pointer;
}

.remove-item-btn:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.draft-summary-box {
  display: grid;
  gap: 6px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F8FAFC;
}

.draft-summary-box > div {
  display: flex;
  align-items: center;
  justify-content: space-between;
  font-size: 13px;
  color: #475569;
}

.draft-summary-grand {
  border-top: 1px solid #E2E8F0;
  padding-top: 8px;
  margin-top: 2px;
  color: #0F172A !important;
  font-size: 15px !important;
  font-weight: 700;
}

.draft-summary-grand strong {
  color: #0D9488;
}

.collect-summary-strip {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

.collect-summary-strip > div {
  display: grid;
  gap: 3px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #F8FAFC;
}

.collect-summary-strip span {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.collect-summary-strip strong {
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.collect-paid {
  color: #059669 !important;
}

.collect-remaining {
  color: #D97706 !important;
}

.method-picker-group {
  display: grid;
  gap: 8px;
}

.method-pill-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.method-pill {
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 10px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.method-pill--active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

/* Drawer slide */
.drawer-backdrop {
  display: flex;
  justify-content: flex-end;
}

.drawer-panel {
  width: min(580px, 100%);
  height: 100vh;
  display: flex;
  flex-direction: column;
  background: #FFFFFF;
  box-shadow: -12px 0 36px rgba(15, 23, 42, 0.18);
}

.drawer-panel--narrow {
  width: min(460px, 100%);
}

/* Bản in Phiếu thu / Hóa đơn */
.invoice-print-sheet {
  display: grid;
  gap: 16px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 20px;
  background: #FFFFFF;
}

.print-clinic-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 14px;
  border-bottom: 1px solid #E2E8F0;
}

.print-clinic-brand {
  display: flex;
  align-items: flex-start;
  gap: 10px;
}

.print-clinic-mark {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: #F0FDFA;
  color: #0D9488;
}

.print-clinic-brand strong {
  display: block;
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.print-clinic-brand p {
  margin: 2px 0 0;
  color: #64748B;
  font-size: 12px;
  line-height: 17px;
}

.print-title-block {
  text-align: center;
  display: grid;
  gap: 4px;
}

.print-title-block h3 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 800;
  letter-spacing: 0.02em;
}

.print-meta-grid {
  margin: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
  border-radius: 10px;
  padding: 12px 14px;
  background: #F8FAFC;
}

.print-meta-grid dt {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.print-meta-grid dd {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
}

.print-table-wrap {
  overflow-x: auto;
}

.print-items-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 12.5px;
}

.print-items-table th {
  padding: 9px 10px;
  background: #F8FAFC;
  border-bottom: 1px solid #E2E8F0;
  color: #475569;
  font-weight: 700;
  text-align: left;
}

.print-items-table td {
  padding: 10px;
  border-bottom: 1px solid #F1F5F9;
  color: #0F172A;
}

.print-totals {
  display: grid;
  gap: 6px;
  padding-top: 8px;
}

.print-totals > div {
  display: flex;
  justify-content: space-between;
  font-size: 13px;
  color: #475569;
}

.print-totals-grand {
  border-top: 1px solid #E2E8F0;
  padding-top: 8px;
  margin-top: 2px;
  color: #0F172A !important;
  font-size: 15px !important;
  font-weight: 700;
}

.text-success {
  color: #059669;
}

.text-warning {
  color: #D97706;
}

.print-notes {
  margin: 0;
  border-top: 1px dashed #CBD5E1;
  padding-top: 10px;
  color: #475569;
  font-size: 12.5px;
}

.btn-drawer {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.btn-drawer--primary {
  border: 0;
  background: #0D9488;
  color: #FFFFFF;
}

.btn-drawer--primary:hover:not(:disabled) {
  background: #0F766E;
}

.btn-drawer--secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.btn-drawer--secondary:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-drawer--ghost {
  border: 0;
  background: transparent;
  color: #475569;
}

.btn-drawer--ghost:hover {
  background: #E2E8F0;
  color: #0F172A;
}

.payment-summary-card {
  display: grid;
  gap: 16px;
}

.payment-summary-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
}

.payment-amount-lg {
  color: #0F766E;
  font-size: 20px;
  font-weight: 800;
}

.payment-detail-list {
  margin: 0;
  display: grid;
  gap: 10px;
}

.payment-detail-list > div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 10px;
  border-bottom: 1px solid #F1F5F9;
}

.payment-detail-list dt {
  color: #64748B;
  font-size: 12.5px;
  font-weight: 600;
}

.payment-detail-list dd {
  margin: 0;
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
  text-align: right;
}

@media (max-width: 1024px) {
  .revenue-kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 768px) {
  .desktop-table-view {
    display: none;
  }

  .mobile-card-stack {
    display: grid;
  }

  .panel-filter-bar {
    padding: 14px;
  }

  .filter-controls {
    width: 100%;
    justify-content: stretch;
  }

  .search-field {
    flex: 1 1 100%;
    max-width: none;
  }

  .select-control {
    flex: 1 1 160px;
    min-width: 0;
  }

  .form-grid-2,
  .collect-summary-strip {
    grid-template-columns: minmax(0, 1fr);
  }

  .line-item-row {
    grid-template-columns: minmax(0, 1fr) 72px;
  }

  .line-item-row input:first-child {
    grid-column: 1 / -1;
  }

  .method-pill-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .billing-topbar {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .segmented-tabs {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .segmented-tabs button {
    min-height: 44px;
    padding: 0 12px;
    font-size: 13px;
  }

  .tab-label-desktop {
    display: none;
  }

  .tab-label-mobile {
    display: inline;
  }

  .chart-scroll-wrap {
    overflow-x: hidden;
    padding: 10px 6px 6px;
  }

  .chart-svg-frame {
    min-width: 0;
    width: 100%;
  }

  .billing-topbar-actions,
  .btn-primary-action {
    width: 100%;
    min-height: 44px;
  }

  .revenue-card {
    padding: 14px;
  }

  .revenue-kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
  }

  .kpi-mini-value {
    font-size: 15px;
  }

  .drawer-footer {
    justify-content: stretch;
  }

  .btn-drawer {
    flex: 1 1 calc(50% - 6px);
    min-height: 44px;
  }
}

@media print {
  .no-print {
    display: none !important;
  }

  .drawer-backdrop {
    position: static !important;
    background: transparent !important;
    backdrop-filter: none !important;
    display: block !important;
  }

  .drawer-panel {
    width: 100% !important;
    height: auto !important;
    box-shadow: none !important;
  }

  .drawer-body {
    overflow: visible !important;
    padding: 0 !important;
  }

  .invoice-print-sheet {
    border: 0 !important;
    padding: 0 !important;
  }
}
</style>
