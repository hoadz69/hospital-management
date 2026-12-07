<script setup lang="ts">
import type { TenantBillingTab } from "../components/tenantBillingDetailModel";
import type {
  OwnerBillingOperation,
  OwnerBillingOperationMetadata,
  OwnerBillingOperationSummary,
  OwnerBillingOperationType,
  OwnerBillingInvoiceDetail,
  OwnerBillingInvoiceStatus,
  OwnerBillingPaymentDetail,
  OwnerBillingPaymentStatus,
  OwnerBillingPlanChangeDetail,
  OwnerBillingRefundProviderOutbox,
  OwnerBillingRefundProviderOutboxDetail,
  OwnerBillingRefundProviderOutboxSummary,
  OwnerBillingRefundLedger,
  OwnerBillingRefundLedgerSummary,
  OwnerBillingUsageDetail,
  TenantDetail,
  TenantPlanCode
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { ArrowLeft, ArrowRight, ChevronRight, CreditCard, RefreshCw } from "lucide-vue-next";
import { computed, onMounted, ref, watch } from "vue";
import {
  buildTenantBillingDetailFromContract,
  tenantBillingTabs,
  type TenantBillingDetail,
  type TenantInvoiceStatus
} from "../components/tenantBillingDetailModel";
import { formatActorLabel, formatFriendlyApiError, formatPlanLabel, formatVnd } from "../services/labels";
import { ownerBillingClient } from "../services/ownerBillingClient";
import { tenantClient } from "../services/tenantClient";

const props = defineProps<{
  tenantId: string;
}>();

const activeTab = ref<TenantBillingTab>("Invoices");
const loading = ref(false);
const error = ref<string | null>(null);
const tenantInfo = ref<TenantDetail | null>(null);
const billingNotInitialized = ref(false);
const tenantBilling = ref<TenantBillingDetail>();
const actionStatus = ref("Đang tải dữ liệu hóa đơn và lịch sử thanh toán của phòng khám...");
const actionLoading = ref<OwnerBillingOperationType | null>(null);
const operationCount = ref<number | null>(null);
const operations = ref<OwnerBillingOperation[]>([]);
const operationLoading = ref(false);
const operationError = ref<string | null>(null);
const operationSummary = ref<OwnerBillingOperationSummary | null>(null);
const operationSummaryLoading = ref(false);
const operationSummaryError = ref<string | null>(null);
const operationSummarySyncing = ref(false);
const operationStatusFilter = ref<OwnerBillingOperation["status"] | "all">("all");
const operationTypeFilter = ref<OwnerBillingOperationType | "all">("all");
const selectedOperation = ref<OwnerBillingOperation | null>(null);
const selectedOperationLoading = ref(false);
const selectedOperationError = ref<string | null>(null);
const selectedOperationMetadata = ref<OwnerBillingOperationMetadata | null>(null);
const selectedOperationMetadataLoading = ref(false);
const selectedOperationMetadataError = ref<string | null>(null);
const cancellingOperationId = ref<string | null>(null);
const retryingOperationId = ref<string | null>(null);
const selectedInvoiceDetail = ref<OwnerBillingInvoiceDetail | null>(null);
const selectedInvoiceDetailLoading = ref(false);
const selectedInvoiceDetailError = ref<string | null>(null);
const invoiceStatusFilter = ref<OwnerBillingInvoiceStatus | "all">("all");
const invoiceDueStateFilter = ref<"all" | "past-due" | "due-soon" | "future-due">("all");
const invoiceIssuedWindowFilter = ref<"all" | "last-30-days" | "days-31-90" | "older-than-90-days">("all");
const invoiceAmountBandFilter = ref<"all" | "under-1m" | "1m-5m" | "over-5m">("all");
const selectedPaymentDetail = ref<OwnerBillingPaymentDetail | null>(null);
const selectedPaymentDetailLoading = ref(false);
const selectedPaymentDetailError = ref<string | null>(null);
const paymentStatusFilter = ref<OwnerBillingPaymentStatus | "all">("all");
const paymentMethodFilter = ref<"all" | "bank_transfer" | "card" | "cash" | "wallet">("all");
const paymentWindowFilter = ref<"all" | "last-30-days" | "days-31-90" | "older-than-90-days">("all");
const paymentAmountBandFilter = ref<"all" | "under-1m" | "1m-5m" | "over-5m">("all");
const selectedPlanChangeDetail = ref<OwnerBillingPlanChangeDetail | null>(null);
const selectedPlanChangeDetailLoading = ref(false);
const selectedPlanChangeDetailError = ref<string | null>(null);
const planChangeToPlanFilter = ref<"all" | "starter" | "growth" | "premium" | "enterprise">("all");
const planChangeFromPlanFilter = ref<"all" | "initial" | "starter" | "growth" | "premium" | "enterprise">("all");
const planChangeReasonFilter = ref<"all" | "manual_upgrade" | "manual_downgrade" | "owner_request" | "billing_correction">("all");
const planChangeDirectionFilter = ref<"all" | "initial" | "upgrade" | "downgrade" | "same-plan">("all");
const planChangeWindowFilter = ref<"all" | "last-30-days" | "days-31-90" | "older-than-90-days">("all");
const selectedUsageDetail = ref<OwnerBillingUsageDetail | null>(null);
const selectedUsageDetailLoading = ref(false);
const selectedUsageDetailError = ref<string | null>(null);
const usageMetricFilter = ref<"all" | "active_staff" | "api_calls" | "storage_gb" | "bandwidth_gb" | "modules_enabled">("all");
const usageLimitStateFilter = ref<"all" | "over-limit" | "within-limit" | "unlimited">("all");
const usageUnitFilter = ref<"all" | "users" | "calls" | "gb" | "modules">("all");
const refundLedger = ref<OwnerBillingRefundLedger[]>([]);
const refundLedgerLoading = ref(false);
const refundLedgerError = ref<string | null>(null);
const refundLedgerSummary = ref<OwnerBillingRefundLedgerSummary | null>(null);
const refundLedgerSummaryLoading = ref(false);
const refundLedgerSummaryError = ref<string | null>(null);
const refundLedgerSummarySyncing = ref(false);
const refundLedgerStatusFilter = ref<OwnerBillingRefundLedger["status"] | "all">("all");
const selectedRefundLedger = ref<OwnerBillingRefundLedger | null>(null);
const selectedRefundLedgerLoading = ref(false);
const selectedRefundLedgerError = ref<string | null>(null);
const refundProviderOutbox = ref<OwnerBillingRefundProviderOutbox[]>([]);
const refundProviderOutboxLoading = ref(false);
const refundProviderOutboxError = ref<string | null>(null);
const refundProviderOutboxStatusFilter = ref<OwnerBillingRefundProviderOutbox["status"] | "all">("all");
const refundProviderOutboxSummary = ref<OwnerBillingRefundProviderOutboxSummary | null>(null);
const refundProviderOutboxSummaryLoading = ref(false);
const refundProviderOutboxSummaryError = ref<string | null>(null);
const refundProviderOutboxSummarySyncing = ref(false);
const selectedRefundProviderOutbox = ref<OwnerBillingRefundProviderOutboxDetail | null>(null);
const selectedRefundProviderOutboxLoading = ref(false);
const selectedRefundProviderOutboxError = ref<string | null>(null);
const retryingRefundProviderOutboxId = ref<string | null>(null);
const cancellingRefundProviderOutboxId = ref<string | null>(null);

const billing = computed(() => tenantBilling.value);
const hasAdvancedSyncing = computed(
  () =>
    operationSummarySyncing.value ||
    refundLedgerSummarySyncing.value ||
    refundProviderOutboxSummarySyncing.value
);
const displayTenantName = computed(() => {
  if (tenantBilling.value?.tenantName) {
    return tenantBilling.value.tenantName;
  }
  if (tenantInfo.value?.displayName || tenantInfo.value?.clinicName) {
    return tenantInfo.value.displayName || tenantInfo.value.clinicName;
  }
  return loading.value ? "Đang tải hồ sơ phòng khám..." : "Hồ sơ phòng khám";
});

function extractErrorText(caught: unknown): string {
  if (caught instanceof Error) return caught.message;
  if (typeof caught === "string") return caught;
  if (typeof caught === "object" && caught !== null && "message" in caught) {
    return String((caught as { message?: unknown }).message ?? "");
  }
  return "";
}

function isHttp404Error(caught: unknown): boolean {
  const text = extractErrorText(caught).toLowerCase();
  if (typeof caught === "object" && caught !== null && "status" in caught && (caught as { status?: unknown }).status === 404) {
    return true;
  }
  return text.includes("404") || text.includes("not found");
}

function isHttp5xxError(caught: unknown): boolean {
  const text = extractErrorText(caught).toLowerCase();
  if (typeof caught === "object" && caught !== null && "status" in caught) {
    const status = Number((caught as { status?: unknown }).status);
    if (status >= 500 && status < 600) return true;
  }
  return (
    text.includes("500") ||
    text.includes("502") ||
    text.includes("503") ||
    text.includes("504") ||
    text.includes("internal server error")
  );
}
const canCreateInvoiceOperation = computed(() => Boolean(findActionableInvoiceId()));
const latestOperations = computed(() =>
  [...operations.value]
    .sort((left, right) => new Date(right.createdAtUtc).getTime() - new Date(left.createdAtUtc).getTime())
    .slice(0, 4)
);
const latestRefundLedger = computed(() =>
  [...refundLedger.value]
    .sort((left, right) => new Date(right.createdAtUtc).getTime() - new Date(left.createdAtUtc).getTime())
    .slice(0, 4)
);
const latestRefundProviderOutbox = computed(() =>
  [...refundProviderOutbox.value]
    .sort((left, right) => new Date(right.createdAtUtc).getTime() - new Date(left.createdAtUtc).getTime())
    .slice(0, 4)
);
const refundProviderBacklogCount = computed(() => {
  const summary = refundProviderOutboxSummary.value;
  return summary ? summary.queuedProviderFree + summary.claimed + summary.failed : latestRefundProviderOutbox.value.length;
});
const operationBacklogCount = computed(() => {
  const summary = operationSummary.value;
  return summary ? summary.queued + summary.processing + summary.failed : latestOperations.value.length;
});
const refundLedgerBacklogCount = computed(() => {
  const summary = refundLedgerSummary.value;
  return summary ? summary.requested + summary.processing + summary.failed : latestRefundLedger.value.length;
});

function formatCurrency(value: number) {
  return formatVnd(value);
}

function tabDisplayLabel(tab: TenantBillingTab): string {
  switch (tab) {
    case "Invoices":
      return "Hóa đơn";
    case "Payment history":
      return "Lịch sử thanh toán";
    case "Plan changes":
      return "Thay đổi gói";
    case "Usage":
      return "Mức sử dụng";
  }
}

function invoiceStatusLabel(status: TenantInvoiceStatus): string {
  switch (status) {
    case "Paid":
      return "Đã thanh toán";
    case "Pending":
      return "Chờ thanh toán";
    case "Overdue":
      return "Quá hạn";
    case "Failed":
      return "Thất bại";
    default:
      return status;
  }
}

function paymentStatusLabel(status: "Succeeded" | "Pending" | "Failed"): string {
  if (status === "Succeeded") return "Thành công";
  if (status === "Pending") return "Đang chờ";
  return "Thất bại";
}

function operationStatusLabel(status: OwnerBillingOperation["status"]): string {
  switch (status) {
    case "queued":
      return "Đang chờ";
    case "processing":
      return "Đang xử lý";
    case "completed":
      return "Hoàn tất";
    case "failed":
      return "Thất bại";
    case "cancelled":
      return "Đã hủy";
    default:
      return status;
  }
}

function refundStatusLabel(status: OwnerBillingRefundLedger["status"]): string {
  switch (status) {
    case "requested":
      return "Đã yêu cầu";
    case "processing":
      return "Đang xử lý";
    case "settled":
      return "Đã hoàn tất";
    case "failed":
      return "Thất bại";
    case "cancelled":
      return "Đã hủy";
    default:
      return status;
  }
}

function outboxStatusLabel(status: OwnerBillingRefundProviderOutbox["status"]): string {
  switch (status) {
    case "queued-provider-free":
      return "Trong hàng đợi";
    case "claimed":
      return "Đang xử lý";
    case "sent":
      return "Đã gửi";
    case "failed":
      return "Thất bại";
    case "cancelled":
      return "Đã hủy";
    default:
      return status;
  }
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric"
  }).format(new Date(value));
}

function formatDateTime(value: string) {
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit"
  }).format(new Date(value));
}

function formatProviderPayload(value: string) {
  try {
    return JSON.stringify(JSON.parse(value), null, 2);
  } catch {
    return value;
  }
}

function invoiceTone(status: TenantInvoiceStatus) {
  if (status === "Paid") {
    return "success";
  }

  if (status === "Overdue" || status === "Failed") {
    return "danger";
  }

  return "warning";
}

function operationStatusTone(status: OwnerBillingOperation["status"]) {
  if (status === "completed") {
    return "success";
  }

  if (status === "failed" || status === "cancelled") {
    return "danger";
  }

  if (status === "processing") {
    return "warning";
  }

  return "info";
}

function refundStatusTone(status: OwnerBillingRefundLedger["status"]) {
  if (status === "settled") {
    return "success";
  }

  if (status === "failed" || status === "cancelled") {
    return "danger";
  }

  if (status === "processing") {
    return "warning";
  }

  return "info";
}

function refundProviderOutboxTone(status: OwnerBillingRefundProviderOutbox["status"]) {
  if (status === "sent") {
    return "success";
  }

  if (status === "failed" || status === "cancelled") {
    return "danger";
  }

  if (status === "claimed") {
    return "warning";
  }

  return "info";
}

function canRetryRefundProviderOutbox(status: OwnerBillingRefundProviderOutbox["status"]) {
  return status === "failed" || status === "cancelled";
}

function canCancelRefundProviderOutbox(status: OwnerBillingRefundProviderOutbox["status"]) {
  return status === "queued-provider-free" || status === "failed";
}

function canCancelOperation(operation: OwnerBillingOperation) {
  return operation.operationType !== "refund" && (operation.status === "queued" || operation.status === "failed");
}

function canRetryOperation(operation: OwnerBillingOperation) {
  return operation.operationType !== "refund" && (operation.status === "failed" || operation.status === "cancelled");
}

function clearSelectedOperationMetadata() {
  selectedOperationMetadata.value = null;
  selectedOperationMetadataError.value = null;
}

function isUuid(value: string | undefined) {
  return Boolean(value?.match(/^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i));
}

function findActionableInvoiceId() {
  return billing.value?.invoices.find((invoice) => isUuid(invoice.id))?.id;
}

async function inspectInvoiceDetail(invoiceId: string) {
  selectedInvoiceDetailLoading.value = true;
  selectedInvoiceDetailError.value = null;

  try {
    selectedInvoiceDetail.value = await ownerBillingClient.getTenantBillingInvoiceDetail(props.tenantId, invoiceId);
    actionStatus.value = `Đã tải chi tiết hóa đơn ${selectedInvoiceDetail.value.invoiceNumber}.`;
  } catch (caught) {
    selectedInvoiceDetailError.value = formatFriendlyApiError(caught, "Không tải được chi tiết hóa đơn.");
  } finally {
    selectedInvoiceDetailLoading.value = false;
  }
}

async function inspectPaymentReceipt(paymentId: string) {
  selectedPaymentDetailLoading.value = true;
  selectedPaymentDetailError.value = null;

  try {
    selectedPaymentDetail.value = await ownerBillingClient.getTenantBillingPaymentDetail(props.tenantId, paymentId);
    actionStatus.value = `Đã tải biên lai thanh toán ${selectedPaymentDetail.value.receiptReference}.`;
  } catch (caught) {
    selectedPaymentDetailError.value = formatFriendlyApiError(caught, "Không tải được biên lai thanh toán.");
  } finally {
    selectedPaymentDetailLoading.value = false;
  }
}

async function inspectPlanChangeDetail(planChangeId: string) {
  selectedPlanChangeDetailLoading.value = true;
  selectedPlanChangeDetailError.value = null;

  try {
    selectedPlanChangeDetail.value = await ownerBillingClient.getTenantBillingPlanChangeDetail(
      props.tenantId,
      planChangeId
    );
    actionStatus.value = `Đã tải chi tiết chuyển sang ${formatPlanLabel(selectedPlanChangeDetail.value.toPlanCode)}.`;
  } catch (caught) {
    selectedPlanChangeDetailError.value = formatFriendlyApiError(caught, "Không tải được chi tiết thay đổi gói.");
  } finally {
    selectedPlanChangeDetailLoading.value = false;
  }
}

async function inspectUsageDetail(usageId: string) {
  selectedUsageDetailLoading.value = true;
  selectedUsageDetailError.value = null;

  try {
    selectedUsageDetail.value = await ownerBillingClient.getTenantBillingUsageDetail(props.tenantId, usageId);
    actionStatus.value = `Đã tải chi tiết chỉ số sử dụng ${selectedUsageDetail.value.metric}.`;
  } catch (caught) {
    selectedUsageDetailError.value = formatFriendlyApiError(caught, "Không tải được chi tiết mức sử dụng.");
  } finally {
    selectedUsageDetailLoading.value = false;
  }
}

function nextPlanCode(planCode: TenantPlanCode) {
  if (planCode === "starter") {
    return "growth";
  }

  if (planCode === "growth") {
    return "premium";
  }

  return "growth";
}

function requestedBy() {
  return "Quản trị viên Nền tảng";
}

function operationLabel(type: OwnerBillingOperationType) {
  return {
    export: "Xuất hóa đơn",
    reminder: "Gửi nhắc thanh toán",
    refund: "Yêu cầu hoàn tiền",
    "plan-change": "Chuyển đổi gói",
    "suspension-review": "Xem xét tạm ngưng"
  }[type];
}

const operationStatusFilters: Array<{ label: string; value: OwnerBillingOperation["status"] | "all" }> = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Đang chờ", value: "queued" },
  { label: "Đang xử lý", value: "processing" },
  { label: "Hoàn tất", value: "completed" },
  { label: "Thất bại", value: "failed" },
  { label: "Đã hủy", value: "cancelled" }
];

const operationTypeFilters: Array<{ label: string; value: OwnerBillingOperationType | "all" }> = [
  { label: "Tất cả nghiệp vụ", value: "all" },
  { label: "Xuất hóa đơn", value: "export" },
  { label: "Gửi nhắc thanh toán", value: "reminder" },
  { label: "Yêu cầu hoàn tiền", value: "refund" },
  { label: "Chuyển đổi gói", value: "plan-change" },
  { label: "Xem xét tạm ngưng", value: "suspension-review" }
];
const refundLedgerStatusFilters: Array<{ label: string; value: OwnerBillingRefundLedger["status"] | "all" }> = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Đã yêu cầu", value: "requested" },
  { label: "Đang xử lý", value: "processing" },
  { label: "Đã hoàn tất", value: "settled" },
  { label: "Thất bại", value: "failed" },
  { label: "Đã hủy", value: "cancelled" }
];
const refundProviderOutboxStatusFilters: Array<{ label: string; value: OwnerBillingRefundProviderOutbox["status"] | "all" }> = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Trong hàng đợi", value: "queued-provider-free" },
  { label: "Đang xử lý", value: "claimed" },
  { label: "Thất bại", value: "failed" },
  { label: "Đã gửi", value: "sent" },
  { label: "Đã hủy", value: "cancelled" }
];
const paymentStatusFilters: Array<{ label: string; value: OwnerBillingPaymentStatus | "all"; query?: string }> = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Thành công", value: "Succeeded", query: "succeeded" },
  { label: "Đang chờ", value: "Pending", query: "pending" },
  { label: "Thất bại", value: "Failed", query: "failed" }
];
const paymentMethodFilters: Array<{
  label: string;
  value: "all" | "bank_transfer" | "card" | "cash" | "wallet";
  query?: string;
}> = [
  { label: "Tất cả phương thức", value: "all" },
  { label: "Chuyển khoản", value: "bank_transfer", query: "bank_transfer" },
  { label: "Thẻ thanh toán", value: "card", query: "card" },
  { label: "Tiền mặt", value: "cash", query: "cash" },
  { label: "Ví điện tử", value: "wallet", query: "wallet" }
];
const paymentWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "Mọi thời gian", value: "all" },
  { label: "30 ngày gần đây", value: "last-30-days", query: "last-30-days" },
  { label: "Từ 31–90 ngày", value: "days-31-90", query: "days-31-90" },
  { label: "Trên 90 ngày", value: "older-than-90-days", query: "older-than-90-days" }
];
const paymentAmountBandFilters: Array<{
  label: string;
  value: "all" | "under-1m" | "1m-5m" | "over-5m";
  query?: string;
}> = [
  { label: "Mọi mức tiền", value: "all" },
  { label: "Dưới 1 triệu", value: "under-1m", query: "under-1m" },
  { label: "1 – 5 triệu", value: "1m-5m", query: "1m-5m" },
  { label: "Trên 5 triệu", value: "over-5m", query: "over-5m" }
];
const invoiceStatusFilters: Array<{ label: string; value: OwnerBillingInvoiceStatus | "all"; query?: string }> = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Đã thanh toán", value: "Paid", query: "paid" },
  { label: "Chờ thanh toán", value: "Pending", query: "pending" },
  { label: "Quá hạn", value: "Overdue", query: "overdue" },
  { label: "Thất bại", value: "Failed", query: "failed" }
];
const invoiceDueStateFilters: Array<{
  label: string;
  value: "all" | "past-due" | "due-soon" | "future-due";
  query?: string;
}> = [
  { label: "Tất cả hạn thanh toán", value: "all" },
  { label: "Đã quá hạn", value: "past-due", query: "past-due" },
  { label: "Sắp đến hạn", value: "due-soon", query: "due-soon" },
  { label: "Chưa đến hạn", value: "future-due", query: "future-due" }
];
const invoiceIssuedWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "Mọi ngày phát hành", value: "all" },
  { label: "30 ngày gần đây", value: "last-30-days", query: "last-30-days" },
  { label: "Từ 31–90 ngày", value: "days-31-90", query: "days-31-90" },
  { label: "Trên 90 ngày", value: "older-than-90-days", query: "older-than-90-days" }
];
const invoiceAmountBandFilters: Array<{
  label: string;
  value: "all" | "under-1m" | "1m-5m" | "over-5m";
  query?: string;
}> = [
  { label: "Mọi mức tiền", value: "all" },
  { label: "Dưới 1 triệu", value: "under-1m", query: "under-1m" },
  { label: "1 – 5 triệu", value: "1m-5m", query: "1m-5m" },
  { label: "Trên 5 triệu", value: "over-5m", query: "over-5m" }
];
const planChangeToPlanFilters: Array<{
  label: string;
  value: "all" | "starter" | "growth" | "premium" | "enterprise";
  query?: string;
}> = [
  { label: "Tất cả gói đích", value: "all" },
  { label: "Gói Khởi đầu", value: "starter", query: "starter" },
  { label: "Gói Tăng trưởng", value: "growth", query: "growth" },
  { label: "Gói Chuyên nghiệp", value: "premium", query: "premium" },
  { label: "Gói Doanh nghiệp", value: "enterprise", query: "enterprise" }
];
const planChangeFromPlanFilters: Array<{
  label: string;
  value: "all" | "initial" | "starter" | "growth" | "premium" | "enterprise";
  query?: string;
}> = [
  { label: "Tất cả gói cũ", value: "all" },
  { label: "Khởi tạo ban đầu", value: "initial", query: "initial" },
  { label: "Gói Khởi đầu", value: "starter", query: "starter" },
  { label: "Gói Tăng trưởng", value: "growth", query: "growth" },
  { label: "Gói Chuyên nghiệp", value: "premium", query: "premium" },
  { label: "Gói Doanh nghiệp", value: "enterprise", query: "enterprise" }
];
const planChangeReasonFilters: Array<{
  label: string;
  value: "all" | "manual_upgrade" | "manual_downgrade" | "owner_request" | "billing_correction";
  query?: string;
}> = [
  { label: "Tất cả lý do", value: "all" },
  { label: "Nâng cấp thủ công", value: "manual_upgrade", query: "manual_upgrade" },
  { label: "Hạ gói thủ công", value: "manual_downgrade", query: "manual_downgrade" },
  { label: "Yêu cầu chủ phòng khám", value: "owner_request", query: "owner_request" },
  { label: "Điều chỉnh đối soát", value: "billing_correction", query: "billing_correction" }
];
const planChangeDirectionFilters: Array<{
  label: string;
  value: "all" | "initial" | "upgrade" | "downgrade" | "same-plan";
  query?: string;
}> = [
  { label: "Tất cả chiều đổi", value: "all" },
  { label: "Khởi tạo", value: "initial", query: "initial" },
  { label: "Nâng gói", value: "upgrade", query: "upgrade" },
  { label: "Hạ gói", value: "downgrade", query: "downgrade" },
  { label: "Giữ nguyên gói", value: "same-plan", query: "same-plan" }
];
const planChangeWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "Mọi thời điểm", value: "all" },
  { label: "30 ngày gần đây", value: "last-30-days", query: "last-30-days" },
  { label: "Từ 31–90 ngày", value: "days-31-90", query: "days-31-90" },
  { label: "Trên 90 ngày", value: "older-than-90-days", query: "older-than-90-days" }
];
const usageMetricFilters: Array<{
  label: string;
  value: "all" | "active_staff" | "api_calls" | "storage_gb" | "bandwidth_gb" | "modules_enabled";
  query?: string;
}> = [
  { label: "Tất cả chỉ số", value: "all" },
  { label: "Nhân sự hoạt động", value: "active_staff", query: "active_staff" },
  { label: "Lượt gọi API", value: "api_calls", query: "api_calls" },
  { label: "Dung lượng lưu trữ", value: "storage_gb", query: "storage_gb" },
  { label: "Băng thông", value: "bandwidth_gb", query: "bandwidth_gb" },
  { label: "Tính năng bật", value: "modules_enabled", query: "modules_enabled" }
];
const usageLimitStateFilters: Array<{
  label: string;
  value: "all" | "over-limit" | "within-limit" | "unlimited";
  query?: string;
}> = [
  { label: "Mọi trạng thái hạn mức", value: "all" },
  { label: "Vượt hạn mức", value: "over-limit", query: "over-limit" },
  { label: "Trong hạn mức", value: "within-limit", query: "within-limit" },
  { label: "Không giới hạn", value: "unlimited", query: "unlimited" }
];
const usageUnitFilters: Array<{
  label: string;
  value: "all" | "users" | "calls" | "gb" | "modules";
  query?: string;
}> = [
  { label: "Tất cả đơn vị", value: "all" },
  { label: "Người dùng", value: "users", query: "users" },
  { label: "Lượt gọi", value: "calls", query: "calls" },
  { label: "GB", value: "gb", query: "gb" },
  { label: "Tính năng", value: "modules", query: "modules" }
];

const selectedPaymentStatusQuery = computed(() =>
  paymentStatusFilters.find((option) => option.value === paymentStatusFilter.value)?.query
);
const selectedPaymentMethodQuery = computed(() =>
  paymentMethodFilters.find((option) => option.value === paymentMethodFilter.value)?.query
);
const selectedPaymentWindowQuery = computed(() =>
  paymentWindowFilters.find((option) => option.value === paymentWindowFilter.value)?.query
);
const selectedPaymentAmountBandQuery = computed(() =>
  paymentAmountBandFilters.find((option) => option.value === paymentAmountBandFilter.value)?.query
);
const selectedInvoiceStatusQuery = computed(() =>
  invoiceStatusFilters.find((option) => option.value === invoiceStatusFilter.value)?.query
);
const selectedInvoiceDueStateQuery = computed(() =>
  invoiceDueStateFilters.find((option) => option.value === invoiceDueStateFilter.value)?.query
);
const selectedInvoiceIssuedWindowQuery = computed(() =>
  invoiceIssuedWindowFilters.find((option) => option.value === invoiceIssuedWindowFilter.value)?.query
);
const selectedInvoiceAmountBandQuery = computed(() =>
  invoiceAmountBandFilters.find((option) => option.value === invoiceAmountBandFilter.value)?.query
);
const selectedPlanChangeToPlanQuery = computed(() =>
  planChangeToPlanFilters.find((option) => option.value === planChangeToPlanFilter.value)?.query
);
const selectedPlanChangeFromPlanQuery = computed(() =>
  planChangeFromPlanFilters.find((option) => option.value === planChangeFromPlanFilter.value)?.query
);
const selectedPlanChangeReasonQuery = computed(() =>
  planChangeReasonFilters.find((option) => option.value === planChangeReasonFilter.value)?.query
);
const selectedPlanChangeDirectionQuery = computed(() =>
  planChangeDirectionFilters.find((option) => option.value === planChangeDirectionFilter.value)?.query
);
const selectedPlanChangeWindowQuery = computed(() =>
  planChangeWindowFilters.find((option) => option.value === planChangeWindowFilter.value)?.query
);
const selectedUsageMetricQuery = computed(() =>
  usageMetricFilters.find((option) => option.value === usageMetricFilter.value)?.query
);
const selectedUsageLimitStateQuery = computed(() =>
  usageLimitStateFilters.find((option) => option.value === usageLimitStateFilter.value)?.query
);
const selectedUsageUnitQuery = computed(() =>
  usageUnitFilters.find((option) => option.value === usageUnitFilter.value)?.query
);

function actionPending(label: string) {
  actionStatus.value = `${label}: thao tác này hiện chỉ hỗ trợ xem; các nghiệp vụ hỗ trợ gồm xuất hóa đơn, nhắc thanh toán, hoàn tiền, chuyển đổi gói và xem xét tạm ngưng.`;
}

async function refreshOperationCount() {
  operationLoading.value = true;
  operationError.value = null;

  try {
    const list = await ownerBillingClient.listBillingOperations(props.tenantId, {
      limit: 10,
      status: operationStatusFilter.value === "all" ? undefined : operationStatusFilter.value,
      operationType: operationTypeFilter.value === "all" ? undefined : operationTypeFilter.value
    });
    operations.value = list.items;
    operationCount.value = list.items.length;
    if (
      selectedOperation.value &&
      !list.items.some((entry) => entry.operationId === selectedOperation.value?.operationId)
    ) {
      selectedOperation.value = null;
      clearSelectedOperationMetadata();
    }
    if (
      selectedOperationMetadata.value &&
      !list.items.some((entry) => entry.operationId === selectedOperationMetadata.value?.operationId)
    ) {
      clearSelectedOperationMetadata();
    }
  } catch (caught) {
    if (!isHttp5xxError(caught)) {
      operationError.value = formatFriendlyApiError(caught, "Không tải được danh sách yêu cầu nghiệp vụ thanh toán.");
    }
  } finally {
    operationLoading.value = false;
  }
}

async function refreshOperationSummary() {
  operationSummaryLoading.value = true;
  operationSummaryError.value = null;
  operationSummarySyncing.value = false;

  try {
    operationSummary.value = await ownerBillingClient.getBillingOperationSummary(props.tenantId);
  } catch (caught) {
    if (isHttp5xxError(caught)) {
      operationSummarySyncing.value = true;
      operationSummaryError.value = null;
    } else {
      operationSummaryError.value = formatFriendlyApiError(
        caught,
        "Không tải được tổng hợp yêu cầu nghiệp vụ thanh toán."
      );
    }
  } finally {
    operationSummaryLoading.value = false;
  }
}

async function refreshOperations() {
  await Promise.all([
    refreshOperationCount(),
    refreshOperationSummary()
  ]);
}

async function inspectOperation(operationId: string) {
  selectedOperationLoading.value = true;
  selectedOperationError.value = null;
  if (selectedOperationMetadata.value?.operationId !== operationId) {
    clearSelectedOperationMetadata();
  }

  try {
    selectedOperation.value = await ownerBillingClient.getBillingOperationDetail(props.tenantId, operationId);
  } catch (caught) {
    selectedOperationError.value = formatFriendlyApiError(
      caught,
      "Không tải được chi tiết yêu cầu nghiệp vụ thanh toán."
    );
  } finally {
    selectedOperationLoading.value = false;
  }
}

async function inspectOperationMetadata(operationId: string) {
  selectedOperationMetadataLoading.value = true;
  selectedOperationMetadataError.value = null;
  selectedOperationMetadata.value = null;

  try {
    selectedOperationMetadata.value = await ownerBillingClient.getBillingOperationMetadata(props.tenantId, operationId);
  } catch (caught) {
    selectedOperationMetadataError.value = formatFriendlyApiError(
      caught,
      "Không tải được dữ liệu đính kèm của yêu cầu nghiệp vụ."
    );
  } finally {
    selectedOperationMetadataLoading.value = false;
  }
}

async function cancelOperation(operation: OwnerBillingOperation) {
  cancellingOperationId.value = operation.operationId;
  selectedOperationError.value = null;

  try {
    const cancelled = await ownerBillingClient.cancelBillingOperation(props.tenantId, operation.operationId, {
      reason: `Hủy yêu cầu ${operationLabel(operation.operationType)} từ trang chi tiết thanh toán`,
      requestedBy: requestedBy()
    });
    operations.value = operations.value.map((item) =>
      item.operationId === cancelled.operationId ? cancelled : item
    );
    if (selectedOperation.value?.operationId === cancelled.operationId) {
      selectedOperation.value = cancelled;
    }
    if (selectedOperationMetadata.value?.operationId === cancelled.operationId) {
      clearSelectedOperationMetadata();
    }
    actionStatus.value = `Đã hủy yêu cầu ${operationLabel(cancelled.operationType)} (${cancelled.operationId}).`;
    await refreshOperations();
  } catch (caught) {
    selectedOperationError.value = formatFriendlyApiError(
      caught,
      "Không thể hủy yêu cầu nghiệp vụ thanh toán."
    );
  } finally {
    cancellingOperationId.value = null;
  }
}

async function retryOperation(operation: OwnerBillingOperation) {
  retryingOperationId.value = operation.operationId;
  selectedOperationError.value = null;

  try {
    const retried = await ownerBillingClient.retryBillingOperation(props.tenantId, operation.operationId, {
      reason: `Thử lại yêu cầu ${operationLabel(operation.operationType)} từ trang chi tiết thanh toán`,
      requestedBy: requestedBy()
    });
    operations.value = operations.value.map((item) =>
      item.operationId === retried.operationId ? retried : item
    );
    if (selectedOperation.value?.operationId === retried.operationId) {
      selectedOperation.value = retried;
    }
    if (selectedOperationMetadata.value?.operationId === retried.operationId) {
      clearSelectedOperationMetadata();
    }
    actionStatus.value = `Đã xếp lại hàng đợi xử lý cho ${operationLabel(retried.operationType)} (${retried.operationId}).`;
    await refreshOperations();
  } catch (caught) {
    selectedOperationError.value = formatFriendlyApiError(
      caught,
      "Không thể thử lại yêu cầu nghiệp vụ thanh toán."
    );
  } finally {
    retryingOperationId.value = null;
  }
}

async function refreshRefundLedger() {
  refundLedgerLoading.value = true;
  refundLedgerError.value = null;

  try {
    const list = await ownerBillingClient.listRefundLedger(props.tenantId, {
      limit: 10,
      status: refundLedgerStatusFilter.value === "all" ? undefined : refundLedgerStatusFilter.value
    });
    refundLedger.value = list.items;
    if (
      selectedRefundLedger.value &&
      !list.items.some((entry) => entry.refundLedgerId === selectedRefundLedger.value?.refundLedgerId)
    ) {
      selectedRefundLedger.value = null;
    }
  } catch (caught) {
    if (!isHttp5xxError(caught)) {
      refundLedgerError.value = formatFriendlyApiError(caught, "Không tải được danh sách sổ hoàn tiền.");
    }
  } finally {
    refundLedgerLoading.value = false;
  }
}

async function refreshRefundLedgerSummary() {
  refundLedgerSummaryLoading.value = true;
  refundLedgerSummaryError.value = null;
  refundLedgerSummarySyncing.value = false;

  try {
    refundLedgerSummary.value = await ownerBillingClient.getRefundLedgerSummary(props.tenantId);
  } catch (caught) {
    if (isHttp5xxError(caught)) {
      refundLedgerSummarySyncing.value = true;
      refundLedgerSummaryError.value = null;
    } else {
      refundLedgerSummaryError.value = formatFriendlyApiError(caught, "Không tải được tổng hợp sổ hoàn tiền.");
    }
  } finally {
    refundLedgerSummaryLoading.value = false;
  }
}

async function refreshRefunds() {
  await Promise.all([
    refreshRefundLedger(),
    refreshRefundLedgerSummary()
  ]);
}

async function inspectRefundLedger(refundLedgerId: string) {
  selectedRefundLedgerLoading.value = true;
  selectedRefundLedgerError.value = null;

  try {
    selectedRefundLedger.value = await ownerBillingClient.getRefundLedgerDetail(props.tenantId, refundLedgerId);
  } catch (caught) {
    selectedRefundLedgerError.value = formatFriendlyApiError(caught, "Không tải được chi tiết giao dịch hoàn tiền.");
  } finally {
    selectedRefundLedgerLoading.value = false;
  }
}

async function refreshRefundProviderOutbox() {
  refundProviderOutboxLoading.value = true;
  refundProviderOutboxError.value = null;

  try {
    const list = await ownerBillingClient.listRefundProviderOutbox(props.tenantId, {
      limit: 10,
      status: refundProviderOutboxStatusFilter.value === "all" ? undefined : refundProviderOutboxStatusFilter.value
    });
    refundProviderOutbox.value = list.items;
    if (
      selectedRefundProviderOutbox.value &&
      !list.items.some((entry) => entry.outboxId === selectedRefundProviderOutbox.value?.outboxId)
    ) {
      selectedRefundProviderOutbox.value = null;
    }
  } catch (caught) {
    if (!isHttp5xxError(caught)) {
      refundProviderOutboxError.value = formatFriendlyApiError(
        caught,
        "Không tải được hàng đợi chuyển lệnh hoàn tiền."
      );
    }
  } finally {
    refundProviderOutboxLoading.value = false;
  }
}

async function refreshRefundProviderOutboxSummary() {
  refundProviderOutboxSummaryLoading.value = true;
  refundProviderOutboxSummaryError.value = null;
  refundProviderOutboxSummarySyncing.value = false;

  try {
    refundProviderOutboxSummary.value = await ownerBillingClient.getRefundProviderOutboxSummary(props.tenantId);
  } catch (caught) {
    if (isHttp5xxError(caught)) {
      refundProviderOutboxSummarySyncing.value = true;
      refundProviderOutboxSummaryError.value = null;
    } else {
      refundProviderOutboxSummaryError.value = formatFriendlyApiError(
        caught,
        "Không tải được tổng hợp hàng đợi chuyển lệnh hoàn tiền."
      );
    }
  } finally {
    refundProviderOutboxSummaryLoading.value = false;
  }
}

async function refreshRefundProviderQueue() {
  await Promise.all([
    refreshRefundProviderOutbox(),
    refreshRefundProviderOutboxSummary()
  ]);
}

async function inspectRefundProviderOutbox(outboxId: string) {
  selectedRefundProviderOutboxLoading.value = true;
  selectedRefundProviderOutboxError.value = null;

  try {
    selectedRefundProviderOutbox.value = await ownerBillingClient.getRefundProviderOutboxDetail(props.tenantId, outboxId);
  } catch (caught) {
    selectedRefundProviderOutboxError.value = formatFriendlyApiError(
      caught,
      "Không tải được gói dữ liệu đối soát hoàn tiền."
    );
  } finally {
    selectedRefundProviderOutboxLoading.value = false;
  }
}

async function retryRefundProviderOutbox(entry: OwnerBillingRefundProviderOutbox) {
  retryingRefundProviderOutboxId.value = entry.outboxId;
  selectedRefundProviderOutboxError.value = null;

  try {
    const retried = await ownerBillingClient.retryRefundProviderOutbox(props.tenantId, entry.outboxId, {
      reason: `Thử gửi lại lệnh hoàn tiền cho hóa đơn ${entry.invoiceId}`,
      requestedBy: requestedBy()
    });
    selectedRefundProviderOutbox.value = retried;
    refundProviderOutbox.value = refundProviderOutbox.value.map((item) =>
      item.outboxId === retried.outboxId ? retried : item
    );
    actionStatus.value = `Đã đưa lệnh chuyển hoàn tiền ${retried.outboxId} vào hàng đợi xử lý lại (${outboxStatusLabel(retried.status)}).`;
    await refreshRefundProviderQueue();
  } catch (caught) {
    selectedRefundProviderOutboxError.value = formatFriendlyApiError(
      caught,
      "Không thể gửi lại lệnh chuyển hoàn tiền."
    );
  } finally {
    retryingRefundProviderOutboxId.value = null;
  }
}

async function cancelRefundProviderOutbox(entry: OwnerBillingRefundProviderOutbox) {
  cancellingRefundProviderOutboxId.value = entry.outboxId;
  selectedRefundProviderOutboxError.value = null;

  try {
    const cancelled = await ownerBillingClient.cancelRefundProviderOutbox(props.tenantId, entry.outboxId, {
      reason: `Hủy lệnh chuyển hoàn tiền cho hóa đơn ${entry.invoiceId}`,
      requestedBy: requestedBy()
    });
    selectedRefundProviderOutbox.value = cancelled;
    refundProviderOutbox.value = refundProviderOutbox.value.map((item) =>
      item.outboxId === cancelled.outboxId ? cancelled : item
    );
    actionStatus.value = `Đã hủy lệnh chuyển hoàn tiền ${cancelled.outboxId} (${outboxStatusLabel(cancelled.status)}).`;
    await refreshRefundProviderQueue();
  } catch (caught) {
    selectedRefundProviderOutboxError.value = formatFriendlyApiError(
      caught,
      "Không thể hủy lệnh chuyển hoàn tiền."
    );
  } finally {
    cancellingRefundProviderOutboxId.value = null;
  }
}

async function requestBillingOperation(type: OwnerBillingOperationType, selectedInvoiceId?: string) {
  if (!billing.value) {
    return;
  }

  const invoiceId = selectedInvoiceId ?? findActionableInvoiceId();
  if ((type === "export" || type === "reminder" || type === "refund") && !invoiceId) {
    actionStatus.value = `${operationLabel(type)}: Phòng khám chưa có hóa đơn hợp lệ để thực hiện thao tác này.`;
    return;
  }

  actionLoading.value = type;
  error.value = null;

  try {
    const request = {
      invoiceId: type === "export" || type === "reminder" || type === "refund" ? invoiceId : undefined,
      targetPlanCode: type === "plan-change" ? nextPlanCode(billing.value.planCode) : undefined,
      reason: `${operationLabel(type)} từ cổng Quản trị viên Nền tảng`,
      requestedBy: requestedBy()
    };
    const operation =
      type === "export"
        ? await ownerBillingClient.requestInvoiceExport(props.tenantId, request)
        : type === "reminder"
          ? await ownerBillingClient.requestPaymentReminder(props.tenantId, request)
          : type === "refund"
            ? await ownerBillingClient.requestRefund(props.tenantId, request)
          : type === "plan-change"
            ? await ownerBillingClient.requestPlanChange(props.tenantId, request)
            : await ownerBillingClient.requestSuspensionReview(props.tenantId, request);

    await refreshOperations();
    if (type === "refund") {
      await refreshRefunds();
      await refreshRefundProviderQueue();
    }
    actionStatus.value = `Đã tiếp nhận yêu cầu ${operationLabel(type)} (${operation.operationId}) · ${operationStatusLabel(operation.status)}.`;
  } catch (caught) {
    actionStatus.value = formatFriendlyApiError(
      caught,
      `Không thể tạo yêu cầu ${operationLabel(type)}. Vui lòng thử lại.`
    );
  } finally {
    actionLoading.value = null;
  }
}

function billingSourceLabel(source: string) {
  if (source === "read-model") {
    return "Đã đồng bộ";
  }

  if (source === "contract-stub") {
    return "Chế độ chỉ đọc";
  }

  return "Đã kết nối";
}

function billingSourceTone(source: string): "success" | "warning" | "info" {
  if (source === "read-model") {
    return "success";
  }

  if (source === "contract-stub") {
    return "warning";
  }

  return "info";
}

function billingSourceMessage(source: string) {
  if (source === "read-model") {
    return "Dữ liệu hóa đơn đã đồng bộ từ hệ thống thanh toán; mọi thao tác xuất hóa đơn, nhắc phí, đổi gói và tạm ngưng đều được ghi nhận đầy đủ.";
  }

  if (source === "contract-stub") {
    return "Đang xem ở chế độ chỉ đọc do dữ liệu hóa đơn chưa hoàn tất đồng bộ.";
  }

  return "Đã đồng bộ dữ liệu thanh toán mới nhất của phòng khám.";
}

function tabId(tab: TenantBillingTab) {
  return `tenant-billing-tab-${tab.toLowerCase().replace(/\s+/g, "-")}`;
}

function panelId(tab: TenantBillingTab) {
  return `tenant-billing-panel-${tab.toLowerCase().replace(/\s+/g, "-")}`;
}

async function loadTenantBilling() {
  loading.value = true;
  error.value = null;
  billingNotInitialized.value = false;
  selectedOperation.value = null;
  selectedInvoiceDetail.value = null;
  selectedInvoiceDetailError.value = null;
  selectedPaymentDetail.value = null;
  selectedPaymentDetailError.value = null;
  selectedPlanChangeDetail.value = null;
  selectedPlanChangeDetailError.value = null;
  selectedUsageDetail.value = null;
  selectedUsageDetailError.value = null;
  clearSelectedOperationMetadata();

  try {
    const [tenantSettled, billingSettled] = await Promise.allSettled([
      tenantClient.getTenant(props.tenantId),
      ownerBillingClient.getTenantBillingDetail(props.tenantId, {
        invoiceStatus: selectedInvoiceStatusQuery.value,
        invoiceDueState: selectedInvoiceDueStateQuery.value,
        invoiceIssuedWindow: selectedInvoiceIssuedWindowQuery.value,
        invoiceAmountBand: selectedInvoiceAmountBandQuery.value,
        paymentStatus: selectedPaymentStatusQuery.value,
        paymentMethod: selectedPaymentMethodQuery.value,
        paymentWindow: selectedPaymentWindowQuery.value,
        paymentAmountBand: selectedPaymentAmountBandQuery.value,
        planChangeToPlan: selectedPlanChangeToPlanQuery.value,
        planChangeFromPlan: selectedPlanChangeFromPlanQuery.value,
        planChangeReason: selectedPlanChangeReasonQuery.value,
        planChangeDirection: selectedPlanChangeDirectionQuery.value,
        planChangeWindow: selectedPlanChangeWindowQuery.value,
        usageMetric: selectedUsageMetricQuery.value,
        usageLimitState: selectedUsageLimitStateQuery.value,
        usageUnit: selectedUsageUnitQuery.value
      })
    ]);

    const resolvedTenant = tenantSettled.status === "fulfilled" ? tenantSettled.value : undefined;
    if (resolvedTenant) {
      tenantInfo.value = resolvedTenant;
    }

    if (billingSettled.status === "fulfilled") {
      const billingDetail = billingSettled.value;
      tenantBilling.value = buildTenantBillingDetailFromContract(resolvedTenant ?? tenantInfo.value ?? undefined, billingDetail);
      if (
        selectedPaymentDetail.value &&
        !tenantBilling.value.payments.some((payment) => payment.id === selectedPaymentDetail.value?.paymentId)
      ) {
        selectedPaymentDetail.value = null;
      }
      actionStatus.value = billingSourceMessage(billingDetail.source);
      await Promise.all([
        refreshOperations(),
        refreshRefunds(),
        refreshRefundProviderQueue()
      ]);
    } else if (isHttp404Error(billingSettled.reason)) {
      tenantBilling.value = undefined;
      billingNotInitialized.value = true;
      error.value = null;
    } else {
      tenantBilling.value = undefined;
      error.value = formatFriendlyApiError(
        billingSettled.reason,
        "Không tải được chi tiết thanh toán của phòng khám. Vui lòng thử lại."
      );
    }
  } catch (caught) {
    error.value = formatFriendlyApiError(
      caught,
      "Không tải được chi tiết thanh toán của phòng khám. Vui lòng thử lại."
    );
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadTenantBilling();
});

watch(() => props.tenantId, loadTenantBilling);
</script>

<template>
  <div class="tenant-billing-page">
    <nav class="page-breadcrumb" aria-label="Đường dẫn điều hướng">
      <RouterLink to="/dashboard">Quản trị Nền tảng</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <RouterLink to="/clinics">Phòng khám</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <RouterLink :to="`/clinics/${tenantId}`">{{ displayTenantName }}</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <span aria-current="page">Thanh toán &amp; Hóa đơn</span>
    </nav>

    <section class="page-heading">
      <div>
        <p class="eyebrow">Thanh toán &amp; Hóa đơn phòng khám</p>
        <h2>{{ displayTenantName }}</h2>
        <p>Quản lý hóa đơn, lịch sử thanh toán, thay đổi gói dịch vụ và mức sử dụng tài nguyên của phòng khám.</p>
      </div>
      <div class="heading-actions">
        <RouterLink :to="`/clinics/${tenantId}`">
          <AppButton label="Quay lại Chi tiết phòng khám" variant="secondary">
            <template #icon>
              <ArrowLeft :size="16" :stroke-width="2" />
            </template>
          </AppButton>
        </RouterLink>
        <AppButton
          v-if="billing"
          label="Xuất hóa đơn"
          variant="secondary"
          :loading="actionLoading === 'export'"
          :disabled="!canCreateInvoiceOperation || actionLoading !== null"
          @click="requestBillingOperation('export')"
        />
        <AppButton
          v-if="billing"
          label="Gửi nhắc thanh toán"
          :loading="actionLoading === 'reminder'"
          :disabled="!canCreateInvoiceOperation || actionLoading !== null"
          @click="requestBillingOperation('reminder')"
        />
      </div>
    </section>

    <AppCard v-if="billingNotInitialized" class="empty-billing-card">
      <div class="empty-billing-inner">
        <div class="empty-billing-icon" aria-hidden="true">
          <CreditCard :size="28" :stroke-width="1.8" />
        </div>
        <div class="empty-billing-copy">
          <h3>Phòng khám chưa khởi tạo gói thanh toán</h3>
          <p>
            <strong>{{ displayTenantName }}</strong> hiện chưa phát sinh hồ sơ thanh toán hoặc chu kỳ hóa đơn trên hệ thống.
          </p>
          <div v-if="tenantInfo" class="empty-billing-meta">
            <span>Gói đăng ký hiện tại:</span>
            <PlanBadge
              :label="formatPlanLabel(tenantInfo.planCode, tenantInfo.planDisplayName)"
              :tone="tenantInfo.planCode === 'premium' ? 'warning' : 'info'"
            />
          </div>
        </div>
        <div class="empty-billing-actions">
          <RouterLink to="/plans">
            <AppButton label="Khởi tạo gói thanh toán" />
          </RouterLink>
          <RouterLink :to="`/clinics/${tenantId}`">
            <AppButton label="Quay lại Chi tiết phòng khám" variant="secondary">
              <template #icon>
                <ArrowLeft :size="15" :stroke-width="2" />
              </template>
            </AppButton>
          </RouterLink>
        </div>
      </div>
    </AppCard>

    <StatePanel v-else-if="error" title="Không tải được chi tiết thanh toán" :description="error" tone="danger">
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadTenantBilling" />
      </template>
    </StatePanel>

    <StatePanel
      v-else-if="loading && !billing"
      title="Đang tải dữ liệu thanh toán"
      description="Hệ thống đang đồng bộ hóa đơn, giao dịch và mức sử dụng của phòng khám."
      tone="loading"
      busy
    />

    <template v-else-if="billing">
      <div class="kpi-grid">
        <KPITile
          label="Doanh thu định kỳ hàng tháng"
          :value="formatCurrency(billing.mrr)"
          :meta="formatPlanLabel(billing.planCode, billing.planName)"
          tone="primary"
        />
        <KPITile
          label="Công nợ chưa thanh toán"
          :value="formatCurrency(billing.outstanding)"
          meta="Hóa đơn quá hạn và thanh toán lỗi"
          :tone="billing.outstanding > 0 ? 'danger' : 'success'"
        />
        <KPITile label="Kỳ hóa đơn tiếp theo" :value="formatDate(billing.nextInvoiceDate)" meta="Theo chu kỳ đăng ký" tone="info" />
        <KPITile label="Chỉ số tài nguyên" :value="billing.usage.length" meta="Hạng mục đang đo lường" tone="specialty" />
      </div>

      <AppCard class="summary-card">
        <div class="tenant-summary">
          <div>
            <span class="summary-label">Phòng khám</span>
            <strong>{{ billing.tenantName }}</strong>
          </div>
          <PlanBadge
            :label="formatPlanLabel(billing.planCode, billing.planName)"
            :tone="billing.planCode === 'premium' ? 'warning' : 'info'"
          />
          <StatusPill :label="billingSourceLabel(billing.source)" :tone="billingSourceTone(billing.source)" />
        </div>
        <p class="action-status" aria-live="polite">{{ actionStatus }}</p>
        <p v-if="hasAdvancedSyncing" class="sync-soft-note" role="status" aria-live="polite">
          <RefreshCw :size="14" :stroke-width="2" aria-hidden="true" />
          <span>Dịch vụ đối soát nâng cao đang đồng bộ...</span>
        </p>
        <div class="operation-header">
          <p class="operation-count">
            Yêu cầu nghiệp vụ đang chờ: {{ operationBacklogCount }}
            <span v-if="operationCount !== null"> · hiển thị {{ operationCount }}</span>
          </p>
          <div class="operation-controls">
            <label>
              <span>Trạng thái</span>
              <select v-model="operationStatusFilter" @change="refreshOperations">
                <option v-for="filter in operationStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <label>
              <span>Loại nghiệp vụ</span>
              <select v-model="operationTypeFilter" @change="refreshOperations">
                <option v-for="filter in operationTypeFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Làm mới hàng đợi"
              variant="secondary"
              :loading="operationLoading || operationSummaryLoading"
              :disabled="operationLoading || operationSummaryLoading"
              @click="refreshOperations"
            />
          </div>
        </div>
        <div v-if="operationSummary" class="queue-summary" aria-label="Tổng hợp yêu cầu nghiệp vụ thanh toán">
          <span>Tổng cộng {{ operationSummary.total }}</span>
          <span>Đang chờ {{ operationSummary.queued }}</span>
          <span>Đang xử lý {{ operationSummary.processing }}</span>
          <span>Hoàn tất {{ operationSummary.completed }}</span>
          <span>Thất bại {{ operationSummary.failed }}</span>
          <span>Đã hủy {{ operationSummary.cancelled }}</span>
          <small v-if="operationSummary.oldestQueuedAtUtc">
            Chờ lâu nhất: {{ formatDateTime(operationSummary.oldestQueuedAtUtc) }}
          </small>
          <small v-if="operationSummary.latestFailedAtUtc">
            Lỗi gần nhất: {{ formatDateTime(operationSummary.latestFailedAtUtc) }}
          </small>
          <small v-if="operationSummary.latestCompletedAtUtc">
            Hoàn tất gần nhất: {{ formatDateTime(operationSummary.latestCompletedAtUtc) }}
          </small>
        </div>
        <p v-if="operationSummaryError" class="operation-error" role="status" aria-live="polite">
          {{ operationSummaryError }}
        </p>
        <p v-if="operationError" class="operation-error" role="status" aria-live="polite">
          {{ operationError }}
        </p>
        <div v-if="latestOperations.length > 0" class="operation-list" aria-label="Danh sách yêu cầu nghiệp vụ">
          <article v-for="operation in latestOperations" :key="operation.operationId" class="operation-item">
            <div>
              <strong>{{ operationLabel(operation.operationType) }}</strong>
              <span>{{ operation.invoiceId ?? (operation.targetPlanCode ? formatPlanLabel(operation.targetPlanCode) : operation.operationId) }}</span>
              <small>{{ formatActorLabel(operation.requestedBy) }} · {{ operation.reason }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedOperationLoading"
                @click="inspectOperation(operation.operationId)"
              >
                Xem chi tiết
              </button>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedOperationMetadataLoading"
                @click="inspectOperationMetadata(operation.operationId)"
              >
                Xem dữ liệu kèm theo
              </button>
              <button
                v-if="canCancelOperation(operation)"
                type="button"
                class="inline-action inline-action--danger"
                :disabled="cancellingOperationId === operation.operationId"
                @click="cancelOperation(operation)"
              >
                Hủy yêu cầu
              </button>
              <button
                v-if="canRetryOperation(operation)"
                type="button"
                class="inline-action"
                :disabled="retryingOperationId === operation.operationId"
                @click="retryOperation(operation)"
              >
                Thử lại
              </button>
            </div>
            <StatusPill :label="operationStatusLabel(operation.status)" :tone="operationStatusTone(operation.status)" />
            <time :datetime="operation.createdAtUtc">{{ formatDateTime(operation.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedOperationError" class="operation-error" role="status" aria-live="polite">
          {{ selectedOperationError }}
        </p>
        <p v-if="selectedOperationMetadataError" class="operation-error" role="status" aria-live="polite">
          {{ selectedOperationMetadataError }}
        </p>
        <div v-if="selectedOperation" class="provider-detail" aria-label="Chi tiết yêu cầu nghiệp vụ thanh toán">
          <div class="provider-detail__header">
            <div>
              <strong>Chi tiết yêu cầu nghiệp vụ</strong>
              <span>{{ selectedOperation.operationId }}</span>
            </div>
            <StatusPill :label="operationStatusLabel(selectedOperation.status)" :tone="operationStatusTone(selectedOperation.status)" />
          </div>
          <div class="detail-grid">
            <span>Loại nghiệp vụ</span>
            <strong>{{ operationLabel(selectedOperation.operationType) }}</strong>
            <span v-if="selectedOperation.invoiceId">Mã hóa đơn</span>
            <strong v-if="selectedOperation.invoiceId">{{ selectedOperation.invoiceId }}</strong>
            <span v-if="selectedOperation.targetPlanCode">Gói đích</span>
            <strong v-if="selectedOperation.targetPlanCode">{{ formatPlanLabel(selectedOperation.targetPlanCode) }}</strong>
            <span>Người yêu cầu</span>
            <strong>{{ formatActorLabel(selectedOperation.requestedBy) }}</strong>
            <span>Lý do</span>
            <strong>{{ selectedOperation.reason }}</strong>
            <span>Thời gian tạo</span>
            <strong>{{ formatDateTime(selectedOperation.createdAtUtc) }}</strong>
          </div>
        </div>
        <div v-if="selectedOperationMetadata" class="provider-detail" aria-label="Dữ liệu đính kèm yêu cầu nghiệp vụ">
          <div class="provider-detail__header">
            <div>
              <strong>Dữ liệu đính kèm yêu cầu</strong>
              <span>{{ selectedOperationMetadata.operationId }}</span>
            </div>
          </div>
          <pre>{{ formatProviderPayload(selectedOperationMetadata.metadataJson) }}</pre>
        </div>
        <div class="operation-header">
          <p class="operation-count">
            Sổ hoàn tiền đang chờ xử lý: {{ refundLedgerBacklogCount }}
          </p>
          <div class="operation-controls">
            <label>
              <span>Trạng thái</span>
              <select v-model="refundLedgerStatusFilter" @change="refreshRefundLedger">
                <option v-for="filter in refundLedgerStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Làm mới sổ hoàn tiền"
              variant="secondary"
              :loading="refundLedgerLoading || refundLedgerSummaryLoading"
              :disabled="refundLedgerLoading || refundLedgerSummaryLoading"
              @click="refreshRefunds"
            />
          </div>
        </div>
        <div v-if="refundLedgerSummary" class="queue-summary" aria-label="Tổng hợp sổ hoàn tiền">
          <span>Tổng cộng {{ refundLedgerSummary.total }}</span>
          <span>Đã yêu cầu {{ refundLedgerSummary.requested }}</span>
          <span>Đang xử lý {{ refundLedgerSummary.processing }}</span>
          <span>Đã hoàn tất {{ refundLedgerSummary.settled }}</span>
          <span>Thất bại {{ refundLedgerSummary.failed }}</span>
          <span>Đã hủy {{ refundLedgerSummary.cancelled }}</span>
          <small>Tổng yêu cầu hoàn: {{ formatCurrency(refundLedgerSummary.requestedAmountTotal) }}</small>
          <small>Tổng đã hoàn: {{ formatCurrency(refundLedgerSummary.settledAmountTotal) }}</small>
          <small v-if="refundLedgerSummary.oldestRequestedAtUtc">
            Yêu cầu cũ nhất: {{ formatDateTime(refundLedgerSummary.oldestRequestedAtUtc) }}
          </small>
          <small v-if="refundLedgerSummary.latestFailedAtUtc">
            Lỗi gần nhất: {{ formatDateTime(refundLedgerSummary.latestFailedAtUtc) }}
          </small>
          <small v-if="refundLedgerSummary.latestSettledAtUtc">
            Hoàn tất gần nhất: {{ formatDateTime(refundLedgerSummary.latestSettledAtUtc) }}
          </small>
        </div>
        <p v-if="refundLedgerSummaryError" class="operation-error" role="status" aria-live="polite">
          {{ refundLedgerSummaryError }}
        </p>
        <p v-if="refundLedgerError" class="operation-error" role="status" aria-live="polite">
          {{ refundLedgerError }}
        </p>
        <div v-if="latestRefundLedger.length > 0" class="operation-list" aria-label="Danh sách sổ hoàn tiền">
          <article v-for="entry in latestRefundLedger" :key="entry.refundLedgerId" class="operation-item">
            <div>
              <strong>Yêu cầu hoàn tiền</strong>
              <span>{{ entry.invoiceId }} · {{ entry.requestedAmount === undefined ? "Đang chờ xác định số tiền" : formatCurrency(entry.requestedAmount) }}</span>
              <small>{{ formatActorLabel(entry.requestedBy) }} · {{ entry.reason }}</small>
              <small v-if="entry.providerReference">Mã tham chiếu đối soát: {{ entry.providerReference }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedRefundLedgerLoading"
                @click="inspectRefundLedger(entry.refundLedgerId)"
              >
                Xem chi tiết hoàn tiền
              </button>
            </div>
            <StatusPill :label="refundStatusLabel(entry.status)" :tone="refundStatusTone(entry.status)" />
            <time :datetime="entry.createdAtUtc">{{ formatDateTime(entry.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedRefundLedgerError" class="operation-error" role="status" aria-live="polite">
          {{ selectedRefundLedgerError }}
        </p>
        <div v-if="selectedRefundLedger" class="provider-detail" aria-label="Chi tiết sổ hoàn tiền">
          <div class="provider-detail__header">
            <div>
              <strong>Chi tiết giao dịch hoàn tiền</strong>
              <span>{{ selectedRefundLedger.refundLedgerId }}</span>
            </div>
            <StatusPill :label="refundStatusLabel(selectedRefundLedger.status)" :tone="refundStatusTone(selectedRefundLedger.status)" />
          </div>
          <div class="detail-grid">
            <span>Hóa đơn</span>
            <strong>{{ selectedRefundLedger.invoiceId }}</strong>
            <span>Mã yêu cầu</span>
            <strong>{{ selectedRefundLedger.operationId }}</strong>
            <span>Số tiền</span>
            <strong>{{ selectedRefundLedger.requestedAmount === undefined ? "Đang chờ xác định" : formatCurrency(selectedRefundLedger.requestedAmount) }}</strong>
            <span>Người yêu cầu</span>
            <strong>{{ formatActorLabel(selectedRefundLedger.requestedBy) }}</strong>
            <span>Lý do</span>
            <strong>{{ selectedRefundLedger.reason }}</strong>
            <span>Cập nhật lúc</span>
            <strong>{{ formatDateTime(selectedRefundLedger.updatedAtUtc) }}</strong>
            <span v-if="selectedRefundLedger.providerReference">Mã đối soát</span>
            <strong v-if="selectedRefundLedger.providerReference">{{ selectedRefundLedger.providerReference }}</strong>
          </div>
        </div>
        <div class="operation-header">
          <p class="operation-count">
            Hàng đợi chuyển lệnh hoàn tiền: {{ refundProviderBacklogCount }}
          </p>
          <div class="operation-controls">
            <label>
              <span>Trạng thái</span>
              <select v-model="refundProviderOutboxStatusFilter" @change="refreshRefundProviderOutbox">
                <option v-for="filter in refundProviderOutboxStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Làm mới hàng đợi chuyển lệnh"
              variant="secondary"
              :loading="refundProviderOutboxLoading || refundProviderOutboxSummaryLoading"
              :disabled="refundProviderOutboxLoading || refundProviderOutboxSummaryLoading"
              @click="refreshRefundProviderQueue"
            />
          </div>
        </div>
        <div v-if="refundProviderOutboxSummary" class="queue-summary" aria-label="Tổng hợp hàng đợi chuyển lệnh hoàn tiền">
          <span>Tổng cộng {{ refundProviderOutboxSummary.total }}</span>
          <span>Trong hàng đợi {{ refundProviderOutboxSummary.queuedProviderFree }}</span>
          <span>Đang xử lý {{ refundProviderOutboxSummary.claimed }}</span>
          <span>Thất bại {{ refundProviderOutboxSummary.failed }}</span>
          <span>Đã gửi {{ refundProviderOutboxSummary.sent }}</span>
          <span>Đã hủy {{ refundProviderOutboxSummary.cancelled }}</span>
          <small v-if="refundProviderOutboxSummary.oldestQueuedAtUtc">
            Chờ lâu nhất: {{ formatDateTime(refundProviderOutboxSummary.oldestQueuedAtUtc) }}
          </small>
          <small v-if="refundProviderOutboxSummary.latestFailedAtUtc">
            Lỗi gần nhất: {{ formatDateTime(refundProviderOutboxSummary.latestFailedAtUtc) }}
          </small>
        </div>
        <p v-if="refundProviderOutboxSummaryError" class="operation-error" role="status" aria-live="polite">
          {{ refundProviderOutboxSummaryError }}
        </p>
        <p v-if="refundProviderOutboxError" class="operation-error" role="status" aria-live="polite">
          {{ refundProviderOutboxError }}
        </p>
        <div
          v-if="latestRefundProviderOutbox.length > 0"
          class="operation-list"
          aria-label="Danh sách hàng đợi chuyển lệnh hoàn tiền"
        >
          <article v-for="entry in latestRefundProviderOutbox" :key="entry.outboxId" class="operation-item">
            <div>
              <strong>Lệnh chuyển hoàn tiền</strong>
              <span>{{ entry.invoiceId }} · lần thử {{ entry.attemptCount }}</span>
              <small>Sổ hoàn tiền {{ entry.refundLedgerId }} · mã yêu cầu {{ entry.operationId }}</small>
              <small v-if="entry.providerReference">Mã đối soát: {{ entry.providerReference }}</small>
              <small v-if="entry.nextAttemptAtUtc">Lần thử tiếp theo: {{ formatDateTime(entry.nextAttemptAtUtc) }}</small>
              <small v-if="entry.lastError">Lỗi gần nhất: {{ entry.lastError }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedRefundProviderOutboxLoading"
                @click="inspectRefundProviderOutbox(entry.outboxId)"
              >
                Xem gói dữ liệu
              </button>
              <button
                v-if="canRetryRefundProviderOutbox(entry.status)"
                type="button"
                class="inline-action"
                :disabled="retryingRefundProviderOutboxId === entry.outboxId"
                @click="retryRefundProviderOutbox(entry)"
              >
                Thử gửi lại
              </button>
              <button
                v-if="canCancelRefundProviderOutbox(entry.status)"
                type="button"
                class="inline-action inline-action--danger"
                :disabled="cancellingRefundProviderOutboxId === entry.outboxId"
                @click="cancelRefundProviderOutbox(entry)"
              >
                Hủy lệnh
              </button>
            </div>
            <StatusPill :label="outboxStatusLabel(entry.status)" :tone="refundProviderOutboxTone(entry.status)" />
            <time :datetime="entry.createdAtUtc">{{ formatDateTime(entry.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedRefundProviderOutboxError" class="operation-error" role="status" aria-live="polite">
          {{ selectedRefundProviderOutboxError }}
        </p>
        <div v-if="selectedRefundProviderOutbox" class="provider-detail" aria-label="Chi tiết gói dữ liệu hoàn tiền">
          <div class="provider-detail__header">
            <div>
              <strong>Gói dữ liệu đối soát hoàn tiền</strong>
              <span>{{ selectedRefundProviderOutbox.outboxId }}</span>
            </div>
            <StatusPill
              :label="outboxStatusLabel(selectedRefundProviderOutbox.status)"
              :tone="refundProviderOutboxTone(selectedRefundProviderOutbox.status)"
            />
          </div>
          <pre>{{ formatProviderPayload(selectedRefundProviderOutbox.providerPayloadJson) }}</pre>
        </div>
      </AppCard>

      <AppCard class="billing-card" :padded="false">
        <div class="tabs" role="tablist" aria-label="Các mục thanh toán của phòng khám">
          <button
            v-for="tab in tenantBillingTabs"
            :key="tab"
            type="button"
            role="tab"
            :id="tabId(tab)"
            :data-active="activeTab === tab"
            :aria-selected="activeTab === tab"
            :aria-controls="panelId(tab)"
            :tabindex="activeTab === tab ? 0 : -1"
            @click="activeTab = tab"
          >
            {{ tabDisplayLabel(tab) }}
          </button>
        </div>

        <div
          v-if="activeTab === 'Invoices'"
          class="tab-panel"
          role="tabpanel"
          :id="panelId('Invoices')"
          :aria-labelledby="tabId('Invoices')"
        >
          <div class="operation-header tab-toolbar">
            <div>
              <strong>Hóa đơn</strong>
              <span class="operation-count">{{ billing.invoices.length }} hóa đơn</span>
            </div>
            <div class="operation-controls">
              <label>
                Trạng thái
                <select v-model="invoiceStatusFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceStatusFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Hạn thanh toán
                <select v-model="invoiceDueStateFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceDueStateFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Ngày phát hành
                <select v-model="invoiceIssuedWindowFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceIssuedWindowFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Mức tiền
                <select v-model="invoiceAmountBandFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceAmountBandFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <div class="table-panel" role="table" aria-label="Danh sách hóa đơn">
            <div class="table-row table-row--head" role="row">
              <span>Kỳ hóa đơn</span>
              <span>Số tiền</span>
              <span>Hạn thanh toán</span>
              <span>Trạng thái</span>
              <span>Thao tác</span>
            </div>
            <div v-for="invoice in billing.invoices" :key="invoice.id" class="table-row" role="row">
              <strong>{{ invoice.period }}</strong>
              <span>{{ formatCurrency(invoice.amount) }}</span>
              <span>{{ formatDate(invoice.dueDate) }}</span>
              <StatusPill :label="invoiceStatusLabel(invoice.status)" :tone="invoiceTone(invoice.status)" />
              <div class="table-actions">
                <button
                  type="button"
                  :disabled="!isUuid(invoice.id) || selectedInvoiceDetailLoading"
                  @click="inspectInvoiceDetail(invoice.id)"
                >
                  Xem
                </button>
                <button
                  type="button"
                  :disabled="!isUuid(invoice.id) || actionLoading !== null"
                  @click="requestBillingOperation('refund', invoice.id)"
                >
                  Hoàn tiền
                </button>
              </div>
            </div>
          </div>
          <p v-if="billing.invoices.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có hóa đơn phù hợp với bộ lọc hiện tại.
          </p>
          <p v-if="selectedInvoiceDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedInvoiceDetailError }}
          </p>
          <div v-if="selectedInvoiceDetail" class="provider-detail" aria-label="Chi tiết hóa đơn">
            <div>
              <strong>{{ selectedInvoiceDetail.invoiceNumber }}</strong>
              <span>{{ selectedInvoiceDetail.invoiceId }}</span>
            </div>
            <StatusPill :label="invoiceStatusLabel(selectedInvoiceDetail.status)" :tone="invoiceTone(selectedInvoiceDetail.status)" />
            <dl>
              <div>
                <dt>Ngày phát hành</dt>
                <dd>{{ formatDate(selectedInvoiceDetail.issuedDate) }}</dd>
              </div>
              <div>
                <dt>Hạn thanh toán</dt>
                <dd>{{ formatDate(selectedInvoiceDetail.dueDate) }}</dd>
              </div>
              <div>
                <dt>Số tiền</dt>
                <dd>{{ formatCurrency(selectedInvoiceDetail.amount) }}</dd>
              </div>
              <div>
                <dt>Trạng thái dữ liệu</dt>
                <dd>{{ billingSourceLabel(selectedInvoiceDetail.source) }}</dd>
              </div>
            </dl>
          </div>
        </div>

        <div
          v-else-if="activeTab === 'Payment history'"
          class="tab-panel"
          role="tabpanel"
          :id="panelId('Payment history')"
          :aria-labelledby="tabId('Payment history')"
        >
          <div class="operation-header tab-toolbar">
            <div>
              <strong>Lịch sử thanh toán</strong>
              <span class="operation-count">{{ billing.payments.length }} giao dịch</span>
            </div>
            <div class="operation-controls">
              <label>
                Trạng thái
                <select v-model="paymentStatusFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentStatusFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Phương thức
                <select v-model="paymentMethodFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentMethodFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Thời điểm thanh toán
                <select v-model="paymentWindowFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentWindowFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Mức tiền
                <select v-model="paymentAmountBandFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentAmountBandFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <div class="table-panel" role="table" aria-label="Lịch sử thanh toán">
            <div class="table-row table-row--head" role="row">
              <span>Ngày thanh toán</span>
              <span>Số tiền</span>
              <span>Phương thức</span>
              <span>Trạng thái</span>
              <span>Biên lai</span>
            </div>
            <div v-for="payment in billing.payments" :key="payment.id" class="table-row" role="row">
              <strong>{{ formatDate(payment.date) }}</strong>
              <span>{{ formatCurrency(payment.amount) }}</span>
              <span>{{ payment.method }}</span>
              <StatusPill :label="paymentStatusLabel(payment.status)" :tone="payment.status === 'Succeeded' ? 'success' : 'warning'" />
              <button
                type="button"
                :disabled="!isUuid(payment.id) || selectedPaymentDetailLoading"
                @click="inspectPaymentReceipt(payment.id)"
              >
                Biên lai
              </button>
            </div>
          </div>
          <p v-if="billing.payments.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có giao dịch thanh toán phù hợp bộ lọc hiện tại.
          </p>
          <p v-if="selectedPaymentDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedPaymentDetailError }}
          </p>
          <div v-if="selectedPaymentDetail" class="provider-detail" aria-label="Chi tiết biên lai thanh toán">
            <div>
              <strong>Biên lai thanh toán</strong>
              <span>{{ selectedPaymentDetail.receiptReference }}</span>
            </div>
            <StatusPill
              :label="paymentStatusLabel(selectedPaymentDetail.status)"
              :tone="selectedPaymentDetail.status === 'Succeeded' ? 'success' : 'warning'"
            />
            <dl>
              <div>
                <dt>Mã giao dịch</dt>
                <dd>{{ selectedPaymentDetail.paymentId }}</dd>
              </div>
              <div>
                <dt>Thanh toán lúc</dt>
                <dd>{{ formatDateTime(selectedPaymentDetail.paidAt) }}</dd>
              </div>
              <div>
                <dt>Số tiền</dt>
                <dd>{{ formatCurrency(selectedPaymentDetail.amount) }}</dd>
              </div>
              <div>
                <dt>Phương thức</dt>
                <dd>{{ selectedPaymentDetail.method }}</dd>
              </div>
              <div>
                <dt>Trạng thái dữ liệu</dt>
                <dd>{{ billingSourceLabel(selectedPaymentDetail.source) }}</dd>
              </div>
            </dl>
          </div>
        </div>

        <div
          v-else-if="activeTab === 'Plan changes'"
          class="timeline-panel"
          role="tabpanel"
          :id="panelId('Plan changes')"
          :aria-labelledby="tabId('Plan changes')"
        >
          <div class="operation-header">
            <div>
              <strong>Lịch sử thay đổi gói dịch vụ</strong>
              <span class="operation-count">{{ billing.planChanges.length }} lượt thay đổi</span>
            </div>
            <div class="operation-controls">
              <label>
                Gói trước đó
                <select v-model="planChangeFromPlanFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeFromPlanFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Gói chuyển đến
                <select v-model="planChangeToPlanFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeToPlanFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Lý do
                <select v-model="planChangeReasonFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeReasonFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Chiều chuyển đổi
                <select v-model="planChangeDirectionFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeDirectionFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Thời điểm thay đổi
                <select v-model="planChangeWindowFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeWindowFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <article v-for="change in billing.planChanges" :key="change.id" class="timeline-item">
            <span>{{ formatDate(change.date) }}</span>
            <strong class="plan-change-flow">
              <span>{{ formatPlanLabel(change.fromPlan, change.fromPlan) }}</span>
              <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              <span>{{ formatPlanLabel(change.toPlan, change.toPlan) }}</span>
            </strong>
            <p>{{ formatActorLabel(change.actor) }}</p>
            <button
              type="button"
              :disabled="!isUuid(change.id) || selectedPlanChangeDetailLoading"
              @click="inspectPlanChangeDetail(change.id)"
            >
              Xem chi tiết
            </button>
          </article>
          <p v-if="billing.planChanges.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Chưa có lịch sử chuyển đổi gói theo bộ lọc hiện tại.
          </p>
          <p v-if="selectedPlanChangeDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedPlanChangeDetailError }}
          </p>
          <div v-if="selectedPlanChangeDetail" class="provider-detail" aria-label="Chi tiết thay đổi gói dịch vụ">
            <div>
              <strong class="plan-change-flow">
                <span>{{ selectedPlanChangeDetail.fromPlanCode ? formatPlanLabel(selectedPlanChangeDetail.fromPlanCode) : "Khởi tạo ban đầu" }}</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                <span>{{ formatPlanLabel(selectedPlanChangeDetail.toPlanCode) }}</span>
              </strong>
              <span>{{ selectedPlanChangeDetail.planChangeId }}</span>
            </div>
            <dl>
              <div>
                <dt>Thời điểm đổi</dt>
                <dd>{{ formatDateTime(selectedPlanChangeDetail.changedAt) }}</dd>
              </div>
              <div>
                <dt>Lý do</dt>
                <dd>{{ selectedPlanChangeDetail.reason }}</dd>
              </div>
              <div>
                <dt>Trạng thái dữ liệu</dt>
                <dd>{{ billingSourceLabel(selectedPlanChangeDetail.source) }}</dd>
              </div>
            </dl>
          </div>
          <AppButton
            label="Chuyển đổi gói dịch vụ"
            variant="secondary"
            :loading="actionLoading === 'plan-change'"
            :disabled="actionLoading !== null"
            @click="requestBillingOperation('plan-change')"
          />
        </div>

        <div
          v-else
          class="usage-grid"
          role="tabpanel"
          :id="panelId('Usage')"
          :aria-labelledby="tabId('Usage')"
        >
          <div class="operation-header">
            <div>
              <strong>Mức sử dụng tài nguyên</strong>
              <span class="operation-count">{{ billing.usage.length }} chỉ số</span>
            </div>
            <div class="operation-controls">
              <label>
                Chỉ số
                <select v-model="usageMetricFilter" @change="loadTenantBilling">
                  <option v-for="option in usageMetricFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Hạn mức
                <select v-model="usageLimitStateFilter" @change="loadTenantBilling">
                  <option v-for="option in usageLimitStateFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Đơn vị
                <select v-model="usageUnitFilter" @change="loadTenantBilling">
                  <option v-for="option in usageUnitFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <article v-for="metric in billing.usage" :key="metric.label" class="usage-card">
            <span>{{ metric.label }}</span>
            <strong>{{ metric.value }}</strong>
            <p>{{ metric.helper }}</p>
            <button
              type="button"
              :disabled="!isUuid(metric.id) || selectedUsageDetailLoading"
              @click="inspectUsageDetail(metric.id)"
            >
              Xem chi tiết
            </button>
          </article>
          <p v-if="billing.usage.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có chỉ số sử dụng phù hợp bộ lọc hiện tại.
          </p>
          <p v-if="selectedUsageDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedUsageDetailError }}
          </p>
          <div v-if="selectedUsageDetail" class="provider-detail" aria-label="Chi tiết mức sử dụng">
            <div>
              <strong>{{ selectedUsageDetail.metric }}</strong>
              <span>{{ selectedUsageDetail.usageId }}</span>
            </div>
            <dl>
              <div>
                <dt>Đã sử dụng</dt>
                <dd>{{ selectedUsageDetail.used.toLocaleString("vi-VN") }} {{ selectedUsageDetail.unit }}</dd>
              </div>
              <div>
                <dt>Hạn mức gói</dt>
                <dd>
                  {{
                    selectedUsageDetail.limit === undefined
                      ? "Không giới hạn"
                      : `${selectedUsageDetail.limit.toLocaleString("vi-VN")} ${selectedUsageDetail.unit}`
                  }}
                </dd>
              </div>
              <div>
                <dt>Trạng thái dữ liệu</dt>
                <dd>{{ billingSourceLabel(selectedUsageDetail.source) }}</dd>
              </div>
            </dl>
          </div>
        </div>
      </AppCard>

      <div class="danger-actions">
        <AppButton
          label="Xem xét tạm ngưng do quá hạn thanh toán"
          variant="danger"
          :loading="actionLoading === 'suspension-review'"
          :disabled="actionLoading !== null"
          @click="requestBillingOperation('suspension-review')"
        />
      </div>
    </template>
  </div>
</template>

<style scoped>
.tenant-billing-page {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-5);
  min-width: 0;
  max-width: 100%;
}

.tenant-billing-page > * {
  min-width: 0;
  max-width: 100%;
}

.billing-card,
.tab-panel {
  min-width: 0;
  max-width: 100%;
  overflow: hidden;
}

.page-breadcrumb {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.page-breadcrumb a {
  color: var(--color-brand-primary);
  text-decoration: none;
}

.page-breadcrumb a:hover {
  text-decoration: underline;
}

.page-heading,
.heading-actions,
.tenant-summary,
.danger-actions {
  display: flex;
  align-items: center;
  gap: var(--space-3);
}

.page-heading {
  justify-content: space-between;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 46%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.empty-billing-card {
  border: 1px dashed #99f6e4;
  background: linear-gradient(135deg, #f0fdfa 0%, #ffffff 100%);
}

.empty-billing-inner {
  display: grid;
  justify-items: center;
  text-align: center;
  gap: var(--space-4);
  padding: var(--space-5) var(--space-4);
  max-width: 560px;
  margin: 0 auto;
}

.empty-billing-icon {
  width: 56px;
  height: 56px;
  border-radius: 999px;
  display: inline-grid;
  place-items: center;
  background: #ccfbf1;
  color: #0f766e;
}

.empty-billing-copy {
  display: grid;
  gap: var(--space-2);
}

.empty-billing-copy h3 {
  margin: 0;
  font-size: 19px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.empty-billing-copy p {
  margin: 0;
  font-size: 14px;
  line-height: 22px;
  color: var(--color-text-secondary);
}

.empty-billing-meta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: var(--space-2);
  flex-wrap: wrap;
  margin-top: var(--space-1);
  font-size: 13px;
  color: var(--color-text-secondary);
}

.empty-billing-actions {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.sync-soft-note {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #ccfbf1;
  border-radius: var(--radius-input, 10px);
  padding: 8px 12px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 12px;
  font-weight: 600;
}

.plan-change-flow {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}

.page-heading p,
.page-heading h2,
.summary-card p,
.usage-card p,
.timeline-item p {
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
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

a {
  text-decoration: none;
}

.kpi-grid,
.usage-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-4);
}

.summary-card {
  display: grid;
  gap: var(--space-3);
}

.tenant-summary {
  flex-wrap: wrap;
}

.tenant-summary strong {
  display: block;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
}

.summary-label {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
}

.action-status {
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-hero-mint, #f0fdfa);
  border: 1px solid #ccfbf1;
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 13px;
  font-weight: 600;
}

.operation-count {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 700;
}

.operation-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.tab-toolbar {
  border-bottom: 1px solid var(--color-border-subtle);
  padding: var(--space-4);
}

.tab-toolbar > div:first-child {
  display: grid;
  gap: 2px;
}

.operation-controls {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: flex-end;
  gap: var(--space-2);
}

.operation-controls label {
  display: grid;
  gap: 4px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 600;
}

.operation-controls select {
  min-height: 36px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.operation-controls select:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
}

.operation-header :deep(.app-button) {
  min-height: 36px;
  padding: 0 var(--space-3);
  border-radius: var(--radius-input, 10px);
  font-size: 12px;
}

.operation-error {
  border: 1px solid color-mix(in srgb, var(--color-status-danger) 34%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-2) var(--space-3);
  background: color-mix(in srgb, var(--color-status-danger) 8%, var(--color-surface-muted));
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 800;
}

.billing-empty-state {
  margin: var(--space-4);
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
}

.operation-list {
  display: grid;
  gap: var(--space-2);
}

.queue-summary {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
}

.queue-summary span,
.queue-summary small {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  padding: 6px var(--space-3);
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 600;
}

.queue-summary small {
  border-color: color-mix(in srgb, var(--color-brand-primary) 24%, var(--color-border-subtle));
  color: var(--color-brand-primary);
}

.operation-item {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto auto;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-muted);
}

.operation-item div {
  display: grid;
  gap: 2px;
  min-width: 0;
}

.operation-item strong,
.operation-item span,
.operation-item small,
.operation-item time {
  overflow-wrap: anywhere;
}

.operation-item strong {
  color: var(--color-text-primary);
  font-size: 12px;
}

.operation-item span,
.operation-item small,
.operation-item time {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
}

.operation-item small {
  font-weight: 700;
  line-height: 16px;
}

.inline-action {
  width: fit-content;
  min-height: 28px;
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 34%, var(--color-border-subtle));
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  cursor: pointer;
  font: inherit;
  font-size: 11px;
  font-weight: 700;
}

.inline-action:disabled {
  cursor: wait;
  opacity: 0.62;
}

.inline-action--danger {
  border-color: color-mix(in srgb, var(--color-status-danger) 38%, var(--color-border-subtle));
  color: var(--color-status-danger);
}

.provider-detail {
  display: grid;
  gap: var(--space-3);
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 28%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-elevated);
}

.provider-detail__header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.provider-detail__header div {
  display: grid;
  gap: 2px;
  min-width: 0;
}

.provider-detail__header strong,
.provider-detail__header span {
  overflow-wrap: anywhere;
}

.provider-detail__header strong {
  color: var(--color-text-primary);
  font-size: 12px;
}

.provider-detail__header span {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
}

.provider-detail pre {
  overflow-x: auto;
  margin: 0;
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
  white-space: pre-wrap;
  word-break: break-word;
}

.detail-grid {
  display: grid;
  grid-template-columns: minmax(96px, auto) minmax(0, 1fr);
  gap: var(--space-2) var(--space-3);
}

.detail-grid span,
.detail-grid strong {
  overflow-wrap: anywhere;
  font-size: 12px;
}

.detail-grid span {
  color: var(--color-text-muted);
  font-weight: 600;
}

.detail-grid strong {
  color: var(--color-text-primary);
  font-weight: 700;
}

.tabs {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
  border-bottom: 1px solid var(--color-border-subtle);
  padding: var(--space-4);
}

.tabs button,
.table-row button {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  cursor: pointer;
  font: inherit;
  font-size: 12px;
  font-weight: 800;
}

.tabs button {
  min-height: 36px;
  padding: 0 var(--space-4);
}

.tabs button[data-active="true"] {
  border-color: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.table-panel {
  display: block;
  width: 100%;
  min-width: 0;
  max-width: 100%;
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
}

.table-row {
  display: grid;
  grid-template-columns: minmax(180px, 1.2fr) minmax(100px, 0.7fr) minmax(120px, 0.7fr) minmax(100px, 0.6fr) minmax(92px, 0.5fr);
  align-items: center;
  gap: var(--space-3);
  min-width: 720px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: var(--space-4);
}

.table-row--head {
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.table-row button {
  min-height: 32px;
  padding: 0 var(--space-3);
}

.table-actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
}

.table-actions button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.timeline-panel,
.usage-grid {
  padding: var(--space-4);
}

.usage-grid > .operation-header {
  grid-column: 1 / -1;
}

.usage-grid > .billing-empty-state,
.usage-grid > .operation-error,
.usage-grid > .provider-detail {
  grid-column: 1 / -1;
}

.timeline-panel {
  display: grid;
  gap: var(--space-4);
}

.timeline-item,
.usage-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4);
  background: var(--color-surface-elevated);
}

.timeline-item span,
.usage-card span {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
}

.timeline-item strong,
.usage-card strong {
  display: block;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
}

.usage-card p,
.timeline-item p {
  margin-top: var(--space-2);
  color: var(--color-text-secondary);
  font-size: 13px;
}

.danger-actions {
  justify-content: flex-end;
}

@media (max-width: 1100px) {
  .kpi-grid,
  .usage-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 720px) {
  .page-heading,
  .heading-actions,
  .danger-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .heading-actions a {
    display: block;
    width: 100%;
  }

  .heading-actions :deep(.app-button),
  .danger-actions :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }

  .kpi-grid,
  .usage-grid {
    grid-template-columns: 1fr;
  }

  .operation-item {
    grid-template-columns: 1fr;
    align-items: flex-start;
  }

  .operation-header {
    align-items: stretch;
    flex-direction: column;
  }

  .operation-controls {
    align-items: stretch;
    justify-content: flex-start;
  }
}
</style>
