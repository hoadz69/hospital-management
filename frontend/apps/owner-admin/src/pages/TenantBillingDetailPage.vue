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
  TenantPlanCode
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref, watch } from "vue";
import {
  buildTenantBillingDetailFromContract,
  tenantBillingTabs,
  type TenantBillingDetail,
  type TenantInvoiceStatus
} from "../components/tenantBillingDetailModel";
import { ownerBillingClient } from "../services/ownerBillingClient";
import { tenantClient } from "../services/tenantClient";

const props = defineProps<{
  tenantId: string;
}>();

const activeTab = ref<TenantBillingTab>("Invoices");
const loading = ref(false);
const error = ref<string | null>(null);
const tenantBilling = ref<TenantBillingDetail>();
const actionStatus = ref("Đang tải Billing Service read model và operation intents.");
const actionLoading = ref<OwnerBillingOperationType | null>(null);
const operationCount = ref<number | null>(null);
const operations = ref<OwnerBillingOperation[]>([]);
const operationLoading = ref(false);
const operationError = ref<string | null>(null);
const operationSummary = ref<OwnerBillingOperationSummary | null>(null);
const operationSummaryLoading = ref(false);
const operationSummaryError = ref<string | null>(null);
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
const selectedRefundProviderOutbox = ref<OwnerBillingRefundProviderOutboxDetail | null>(null);
const selectedRefundProviderOutboxLoading = ref(false);
const selectedRefundProviderOutboxError = ref<string | null>(null);
const retryingRefundProviderOutboxId = ref<string | null>(null);
const cancellingRefundProviderOutboxId = ref<string | null>(null);

const billing = computed(() => tenantBilling.value);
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
  return `$${value.toLocaleString("en-US")}`;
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
    actionStatus.value = `Invoice detail loaded: ${selectedInvoiceDetail.value.invoiceNumber}.`;
  } catch (caught) {
    selectedInvoiceDetailError.value = caught instanceof Error ? caught.message : "Không tải được billing invoice detail.";
  } finally {
    selectedInvoiceDetailLoading.value = false;
  }
}

async function inspectPaymentReceipt(paymentId: string) {
  selectedPaymentDetailLoading.value = true;
  selectedPaymentDetailError.value = null;

  try {
    selectedPaymentDetail.value = await ownerBillingClient.getTenantBillingPaymentDetail(props.tenantId, paymentId);
    actionStatus.value = `Payment receipt loaded: ${selectedPaymentDetail.value.receiptReference}.`;
  } catch (caught) {
    selectedPaymentDetailError.value = caught instanceof Error ? caught.message : "Không tải được billing payment receipt.";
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
    actionStatus.value = `Plan change detail loaded: ${selectedPlanChangeDetail.value.toPlanCode}.`;
  } catch (caught) {
    selectedPlanChangeDetailError.value = caught instanceof Error ? caught.message : "Không tải được billing plan change detail.";
  } finally {
    selectedPlanChangeDetailLoading.value = false;
  }
}

async function inspectUsageDetail(usageId: string) {
  selectedUsageDetailLoading.value = true;
  selectedUsageDetailError.value = null;

  try {
    selectedUsageDetail.value = await ownerBillingClient.getTenantBillingUsageDetail(props.tenantId, usageId);
    actionStatus.value = `Usage detail loaded: ${selectedUsageDetail.value.metric}.`;
  } catch (caught) {
    selectedUsageDetailError.value = caught instanceof Error ? caught.message : "Không tải được billing usage detail.";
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
  return "Owner Admin UI";
}

function operationLabel(type: OwnerBillingOperationType) {
  return {
    export: "Export invoice",
    reminder: "Send reminder",
    refund: "Request refund",
    "plan-change": "Change plan",
    "suspension-review": "Suspend review"
  }[type];
}

const operationStatusFilters: Array<{ label: string; value: OwnerBillingOperation["status"] | "all" }> = [
  { label: "All status", value: "all" },
  { label: "Queued", value: "queued" },
  { label: "Processing", value: "processing" },
  { label: "Completed", value: "completed" },
  { label: "Failed", value: "failed" },
  { label: "Cancelled", value: "cancelled" }
];

const operationTypeFilters: Array<{ label: string; value: OwnerBillingOperationType | "all" }> = [
  { label: "All types", value: "all" },
  { label: "Export invoice", value: "export" },
  { label: "Send reminder", value: "reminder" },
  { label: "Request refund", value: "refund" },
  { label: "Change plan", value: "plan-change" },
  { label: "Suspend review", value: "suspension-review" }
];
const refundLedgerStatusFilters: Array<{ label: string; value: OwnerBillingRefundLedger["status"] | "all" }> = [
  { label: "All statuses", value: "all" },
  { label: "Requested", value: "requested" },
  { label: "Processing", value: "processing" },
  { label: "Settled", value: "settled" },
  { label: "Failed", value: "failed" },
  { label: "Cancelled", value: "cancelled" }
];
const refundProviderOutboxStatusFilters: Array<{ label: string; value: OwnerBillingRefundProviderOutbox["status"] | "all" }> = [
  { label: "All statuses", value: "all" },
  { label: "Queued", value: "queued-provider-free" },
  { label: "Claimed", value: "claimed" },
  { label: "Failed", value: "failed" },
  { label: "Sent", value: "sent" },
  { label: "Cancelled", value: "cancelled" }
];
const paymentStatusFilters: Array<{ label: string; value: OwnerBillingPaymentStatus | "all"; query?: string }> = [
  { label: "All statuses", value: "all" },
  { label: "Succeeded", value: "Succeeded", query: "succeeded" },
  { label: "Pending", value: "Pending", query: "pending" },
  { label: "Failed", value: "Failed", query: "failed" }
];
const paymentMethodFilters: Array<{
  label: string;
  value: "all" | "bank_transfer" | "card" | "cash" | "wallet";
  query?: string;
}> = [
  { label: "All methods", value: "all" },
  { label: "Bank transfer", value: "bank_transfer", query: "bank_transfer" },
  { label: "Card", value: "card", query: "card" },
  { label: "Cash", value: "cash", query: "cash" },
  { label: "Wallet", value: "wallet", query: "wallet" }
];
const paymentWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "All dates", value: "all" },
  { label: "Last 30 days", value: "last-30-days", query: "last-30-days" },
  { label: "31-90 days", value: "days-31-90", query: "days-31-90" },
  { label: "Older than 90 days", value: "older-than-90-days", query: "older-than-90-days" }
];
const paymentAmountBandFilters: Array<{
  label: string;
  value: "all" | "under-1m" | "1m-5m" | "over-5m";
  query?: string;
}> = [
  { label: "All amounts", value: "all" },
  { label: "Under 1M", value: "under-1m", query: "under-1m" },
  { label: "1M-5M", value: "1m-5m", query: "1m-5m" },
  { label: "Over 5M", value: "over-5m", query: "over-5m" }
];
const invoiceStatusFilters: Array<{ label: string; value: OwnerBillingInvoiceStatus | "all"; query?: string }> = [
  { label: "All statuses", value: "all" },
  { label: "Paid", value: "Paid", query: "paid" },
  { label: "Pending", value: "Pending", query: "pending" },
  { label: "Overdue", value: "Overdue", query: "overdue" },
  { label: "Failed", value: "Failed", query: "failed" }
];
const invoiceDueStateFilters: Array<{
  label: string;
  value: "all" | "past-due" | "due-soon" | "future-due";
  query?: string;
}> = [
  { label: "All due dates", value: "all" },
  { label: "Past due date", value: "past-due", query: "past-due" },
  { label: "Due soon", value: "due-soon", query: "due-soon" },
  { label: "Future due", value: "future-due", query: "future-due" }
];
const invoiceIssuedWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "All issue dates", value: "all" },
  { label: "Last 30 days", value: "last-30-days", query: "last-30-days" },
  { label: "31-90 days", value: "days-31-90", query: "days-31-90" },
  { label: "Older than 90 days", value: "older-than-90-days", query: "older-than-90-days" }
];
const invoiceAmountBandFilters: Array<{
  label: string;
  value: "all" | "under-1m" | "1m-5m" | "over-5m";
  query?: string;
}> = [
  { label: "All amounts", value: "all" },
  { label: "Under 1M", value: "under-1m", query: "under-1m" },
  { label: "1M-5M", value: "1m-5m", query: "1m-5m" },
  { label: "Over 5M", value: "over-5m", query: "over-5m" }
];
const planChangeToPlanFilters: Array<{
  label: string;
  value: "all" | "starter" | "growth" | "premium" | "enterprise";
  query?: string;
}> = [
  { label: "All target plans", value: "all" },
  { label: "Starter", value: "starter", query: "starter" },
  { label: "Growth", value: "growth", query: "growth" },
  { label: "Premium", value: "premium", query: "premium" },
  { label: "Enterprise", value: "enterprise", query: "enterprise" }
];
const planChangeFromPlanFilters: Array<{
  label: string;
  value: "all" | "initial" | "starter" | "growth" | "premium" | "enterprise";
  query?: string;
}> = [
  { label: "All source plans", value: "all" },
  { label: "Initial", value: "initial", query: "initial" },
  { label: "Starter", value: "starter", query: "starter" },
  { label: "Growth", value: "growth", query: "growth" },
  { label: "Premium", value: "premium", query: "premium" },
  { label: "Enterprise", value: "enterprise", query: "enterprise" }
];
const planChangeReasonFilters: Array<{
  label: string;
  value: "all" | "manual_upgrade" | "manual_downgrade" | "owner_request" | "billing_correction";
  query?: string;
}> = [
  { label: "All reasons", value: "all" },
  { label: "Manual upgrade", value: "manual_upgrade", query: "manual_upgrade" },
  { label: "Manual downgrade", value: "manual_downgrade", query: "manual_downgrade" },
  { label: "Owner request", value: "owner_request", query: "owner_request" },
  { label: "Billing correction", value: "billing_correction", query: "billing_correction" }
];
const planChangeDirectionFilters: Array<{
  label: string;
  value: "all" | "initial" | "upgrade" | "downgrade" | "same-plan";
  query?: string;
}> = [
  { label: "All directions", value: "all" },
  { label: "Initial", value: "initial", query: "initial" },
  { label: "Upgrade", value: "upgrade", query: "upgrade" },
  { label: "Downgrade", value: "downgrade", query: "downgrade" },
  { label: "Same plan", value: "same-plan", query: "same-plan" }
];
const planChangeWindowFilters: Array<{
  label: string;
  value: "all" | "last-30-days" | "days-31-90" | "older-than-90-days";
  query?: string;
}> = [
  { label: "All dates", value: "all" },
  { label: "Last 30 days", value: "last-30-days", query: "last-30-days" },
  { label: "31-90 days", value: "days-31-90", query: "days-31-90" },
  { label: "Older than 90 days", value: "older-than-90-days", query: "older-than-90-days" }
];
const usageMetricFilters: Array<{
  label: string;
  value: "all" | "active_staff" | "api_calls" | "storage_gb" | "bandwidth_gb" | "modules_enabled";
  query?: string;
}> = [
  { label: "All metrics", value: "all" },
  { label: "Active staff", value: "active_staff", query: "active_staff" },
  { label: "API calls", value: "api_calls", query: "api_calls" },
  { label: "Storage", value: "storage_gb", query: "storage_gb" },
  { label: "Bandwidth", value: "bandwidth_gb", query: "bandwidth_gb" },
  { label: "Modules", value: "modules_enabled", query: "modules_enabled" }
];
const usageLimitStateFilters: Array<{
  label: string;
  value: "all" | "over-limit" | "within-limit" | "unlimited";
  query?: string;
}> = [
  { label: "All limits", value: "all" },
  { label: "Over limit", value: "over-limit", query: "over-limit" },
  { label: "Within limit", value: "within-limit", query: "within-limit" },
  { label: "Unlimited", value: "unlimited", query: "unlimited" }
];
const usageUnitFilters: Array<{
  label: string;
  value: "all" | "users" | "calls" | "gb" | "modules";
  query?: string;
}> = [
  { label: "All units", value: "all" },
  { label: "Users", value: "users", query: "users" },
  { label: "Calls", value: "calls", query: "calls" },
  { label: "GB", value: "gb", query: "gb" },
  { label: "Modules", value: "modules", query: "modules" }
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
  actionStatus.value = `${label}: billing detail view vẫn read-only; operation intent chỉ áp dụng cho export/reminder/refund/change-plan/suspend.`;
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
    operationError.value = caught instanceof Error ? caught.message : "Không tải được billing operation intents.";
  } finally {
    operationLoading.value = false;
  }
}

async function refreshOperationSummary() {
  operationSummaryLoading.value = true;
  operationSummaryError.value = null;

  try {
    operationSummary.value = await ownerBillingClient.getBillingOperationSummary(props.tenantId);
  } catch (caught) {
    operationSummaryError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing operation intent summary.";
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
    selectedOperationError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing operation intent detail.";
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
    selectedOperationMetadataError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing operation metadata.";
  } finally {
    selectedOperationMetadataLoading.value = false;
  }
}

async function cancelOperation(operation: OwnerBillingOperation) {
  cancellingOperationId.value = operation.operationId;
  selectedOperationError.value = null;

  try {
    const cancelled = await ownerBillingClient.cancelBillingOperation(props.tenantId, operation.operationId, {
      reason: `Cancel ${operation.operationType} operation from Owner Admin billing detail`,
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
    actionStatus.value = `${operationLabel(cancelled.operationType)} cancelled: ${cancelled.operationId}.`;
    await refreshOperations();
  } catch (caught) {
    selectedOperationError.value = caught instanceof Error
      ? caught.message
      : "Không cancel được billing operation intent.";
  } finally {
    cancellingOperationId.value = null;
  }
}

async function retryOperation(operation: OwnerBillingOperation) {
  retryingOperationId.value = operation.operationId;
  selectedOperationError.value = null;

  try {
    const retried = await ownerBillingClient.retryBillingOperation(props.tenantId, operation.operationId, {
      reason: `Retry ${operation.operationType} operation from Owner Admin billing detail`,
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
    actionStatus.value = `${operationLabel(retried.operationType)} requeued: ${retried.operationId}.`;
    await refreshOperations();
  } catch (caught) {
    selectedOperationError.value = caught instanceof Error
      ? caught.message
      : "Không retry được billing operation intent.";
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
    refundLedgerError.value = caught instanceof Error ? caught.message : "Không tải được billing refund ledger.";
  } finally {
    refundLedgerLoading.value = false;
  }
}

async function refreshRefundLedgerSummary() {
  refundLedgerSummaryLoading.value = true;
  refundLedgerSummaryError.value = null;

  try {
    refundLedgerSummary.value = await ownerBillingClient.getRefundLedgerSummary(props.tenantId);
  } catch (caught) {
    refundLedgerSummaryError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing refund ledger summary.";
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
    selectedRefundLedgerError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing refund ledger detail.";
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
    refundProviderOutboxError.value = caught instanceof Error ? caught.message : "Không tải được billing refund provider outbox.";
  } finally {
    refundProviderOutboxLoading.value = false;
  }
}

async function refreshRefundProviderOutboxSummary() {
  refundProviderOutboxSummaryLoading.value = true;
  refundProviderOutboxSummaryError.value = null;

  try {
    refundProviderOutboxSummary.value = await ownerBillingClient.getRefundProviderOutboxSummary(props.tenantId);
  } catch (caught) {
    refundProviderOutboxSummaryError.value = caught instanceof Error
      ? caught.message
      : "Không tải được billing refund provider outbox summary.";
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
    selectedRefundProviderOutboxError.value = caught instanceof Error
      ? caught.message
      : "Không tải được refund provider outbox detail.";
  } finally {
    selectedRefundProviderOutboxLoading.value = false;
  }
}

async function retryRefundProviderOutbox(entry: OwnerBillingRefundProviderOutbox) {
  retryingRefundProviderOutboxId.value = entry.outboxId;
  selectedRefundProviderOutboxError.value = null;

  try {
    const retried = await ownerBillingClient.retryRefundProviderOutbox(props.tenantId, entry.outboxId, {
      reason: `Retry refund provider queue from Owner Admin billing detail for invoice ${entry.invoiceId}`,
      requestedBy: requestedBy()
    });
    selectedRefundProviderOutbox.value = retried;
    refundProviderOutbox.value = refundProviderOutbox.value.map((item) =>
      item.outboxId === retried.outboxId ? retried : item
    );
    actionStatus.value = `Refund provider queue retry queued: ${retried.outboxId} · ${retried.status}.`;
    await refreshRefundProviderQueue();
  } catch (caught) {
    selectedRefundProviderOutboxError.value = caught instanceof Error
      ? caught.message
      : "Không retry được refund provider outbox.";
  } finally {
    retryingRefundProviderOutboxId.value = null;
  }
}

async function cancelRefundProviderOutbox(entry: OwnerBillingRefundProviderOutbox) {
  cancellingRefundProviderOutboxId.value = entry.outboxId;
  selectedRefundProviderOutboxError.value = null;

  try {
    const cancelled = await ownerBillingClient.cancelRefundProviderOutbox(props.tenantId, entry.outboxId, {
      reason: `Cancel refund provider queue from Owner Admin billing detail for invoice ${entry.invoiceId}`,
      requestedBy: requestedBy()
    });
    selectedRefundProviderOutbox.value = cancelled;
    refundProviderOutbox.value = refundProviderOutbox.value.map((item) =>
      item.outboxId === cancelled.outboxId ? cancelled : item
    );
    actionStatus.value = `Refund provider queue cancelled: ${cancelled.outboxId} · ${cancelled.status}.`;
    await refreshRefundProviderQueue();
  } catch (caught) {
    selectedRefundProviderOutboxError.value = caught instanceof Error
      ? caught.message
      : "Không cancel được refund provider outbox.";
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
    actionStatus.value = `${operationLabel(type)}: Billing Service cần invoiceId UUID từ read-model trước khi tạo operation intent.`;
    return;
  }

  actionLoading.value = type;
  error.value = null;

  try {
    const request = {
      invoiceId: type === "export" || type === "reminder" || type === "refund" ? invoiceId : undefined,
      targetPlanCode: type === "plan-change" ? nextPlanCode(billing.value.planCode) : undefined,
      reason: `${operationLabel(type)} requested from Owner Admin billing detail`,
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
    actionStatus.value = `${operationLabel(type)} queued: ${operation.operationId} · ${operation.status}.`;
  } catch (caught) {
    actionStatus.value = caught instanceof Error ? caught.message : `Không tạo được ${operationLabel(type)} operation intent.`;
  } finally {
    actionLoading.value = null;
  }
}

function billingSourceLabel(source: string) {
  if (source === "read-model") {
    return "SQL read-model";
  }

  if (source === "contract-stub") {
    return "API contract-stub";
  }

  return "API-backed";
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
    return "API-backed: Billing Service đang đọc SQL read-model; export/reminder/change-plan/suspend ghi operation intent thật.";
  }

  if (source === "contract-stub") {
    return "API-backed: Billing Service đang trả read-only contract-stub, chưa có persistence/payment lifecycle.";
  }

  return `API-backed: Billing Service source ${source}.`;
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
    const [tenantResult, billingDetail] = await Promise.all([
      tenantClient.getTenant(props.tenantId).then(
        (tenant) => tenant,
        () => undefined
      ),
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
    tenantBilling.value = buildTenantBillingDetailFromContract(tenantResult, billingDetail);
    if (
      selectedPaymentDetail.value &&
      !tenantBilling.value.payments.some((payment) => payment.id === selectedPaymentDetail.value?.paymentId)
    ) {
      selectedPaymentDetail.value = null;
    }
    actionStatus.value = billingSourceMessage(billingDetail.source);
    await refreshOperations();
    await refreshRefunds();
    await refreshRefundProviderQueue();
  } catch (caught) {
    error.value = caught instanceof Error ? caught.message : "Không tải được billing detail của tenant.";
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
    <section class="page-heading">
      <div>
        <p class="eyebrow">Owner Admin · Tenant Billing Detail</p>
        <h2>{{ billing?.tenantName ?? "Đang tải billing tenant..." }}</h2>
        <p>Invoices, payment history, plan changes và usage cho tenant đang chọn.</p>
      </div>
      <div class="heading-actions">
        <RouterLink :to="`/clinics/${tenantId}`">
          <AppButton label="Quay lại tenant" variant="secondary" />
        </RouterLink>
        <AppButton
          label="Export"
          variant="secondary"
          :loading="actionLoading === 'export'"
          :disabled="!canCreateInvoiceOperation || actionLoading !== null"
          @click="requestBillingOperation('export')"
        />
        <AppButton
          label="Send reminder"
          :loading="actionLoading === 'reminder'"
          :disabled="!canCreateInvoiceOperation || actionLoading !== null"
          @click="requestBillingOperation('reminder')"
        />
      </div>
    </section>

    <StatePanel v-if="error" title="Không tải được billing detail" :description="error" tone="danger">
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadTenantBilling" />
      </template>
    </StatePanel>

    <StatePanel
      v-else-if="loading && !billing"
      title="Đang tải billing detail"
      description="Owner Admin đang gọi Gateway billing contract và tenant detail hiện có."
      tone="loading"
      busy
    />

    <template v-else-if="billing">
      <div class="kpi-grid">
        <KPITile label="MRR" :value="formatCurrency(billing.mrr)" :meta="billing.planName" tone="primary" />
        <KPITile
          label="Outstanding"
          :value="formatCurrency(billing.outstanding)"
          meta="Overdue + failed invoices"
          :tone="billing.outstanding > 0 ? 'danger' : 'success'"
        />
        <KPITile label="Next invoice" :value="formatDate(billing.nextInvoiceDate)" meta="Billing cycle" tone="info" />
        <KPITile label="Usage modules" :value="billing.usage.length" meta="Tracked usage dimensions" tone="specialty" />
      </div>

      <AppCard class="summary-card">
        <div class="tenant-summary">
          <div>
            <span class="summary-label">Tenant</span>
            <strong>{{ billing.tenantName }}</strong>
          </div>
          <PlanBadge :label="billing.planName" :tone="billing.planCode === 'premium' ? 'warning' : 'info'" />
          <StatusPill :label="billingSourceLabel(billing.source)" :tone="billingSourceTone(billing.source)" />
        </div>
        <p class="action-status" aria-live="polite">{{ actionStatus }}</p>
        <div class="operation-header">
          <p class="operation-count">
            Operation intent backlog: {{ operationBacklogCount }}
            <span v-if="operationCount !== null"> · listed {{ operationCount }}</span>
          </p>
          <div class="operation-controls">
            <label>
              <span>Status</span>
              <select v-model="operationStatusFilter" @change="refreshOperations">
                <option v-for="filter in operationStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <label>
              <span>Type</span>
              <select v-model="operationTypeFilter" @change="refreshOperations">
                <option v-for="filter in operationTypeFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Refresh operations"
              variant="secondary"
              :loading="operationLoading || operationSummaryLoading"
              :disabled="operationLoading || operationSummaryLoading"
              @click="refreshOperations"
            />
          </div>
        </div>
        <div v-if="operationSummary" class="queue-summary" aria-label="Billing operation intent summary">
          <span>Total {{ operationSummary.total }}</span>
          <span>Queued {{ operationSummary.queued }}</span>
          <span>Processing {{ operationSummary.processing }}</span>
          <span>Completed {{ operationSummary.completed }}</span>
          <span>Failed {{ operationSummary.failed }}</span>
          <span>Cancelled {{ operationSummary.cancelled }}</span>
          <small v-if="operationSummary.oldestQueuedAtUtc">
            Oldest queued: {{ formatDateTime(operationSummary.oldestQueuedAtUtc) }}
          </small>
          <small v-if="operationSummary.latestFailedAtUtc">
            Latest failed: {{ formatDateTime(operationSummary.latestFailedAtUtc) }}
          </small>
          <small v-if="operationSummary.latestCompletedAtUtc">
            Latest completed: {{ formatDateTime(operationSummary.latestCompletedAtUtc) }}
          </small>
        </div>
        <p v-if="operationSummaryError" class="operation-error" role="status" aria-live="polite">
          {{ operationSummaryError }}
        </p>
        <p v-if="operationError" class="operation-error" role="status" aria-live="polite">
          {{ operationError }}
        </p>
        <div v-if="latestOperations.length > 0" class="operation-list" aria-label="Billing operation intents">
          <article v-for="operation in latestOperations" :key="operation.operationId" class="operation-item">
            <div>
              <strong>{{ operationLabel(operation.operationType) }}</strong>
              <span>{{ operation.invoiceId ?? operation.targetPlanCode ?? operation.operationId }}</span>
              <small>{{ operation.requestedBy }} · {{ operation.reason }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedOperationLoading"
                @click="inspectOperation(operation.operationId)"
              >
                Xem intent
              </button>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedOperationMetadataLoading"
                @click="inspectOperationMetadata(operation.operationId)"
              >
                Xem metadata
              </button>
              <button
                v-if="canCancelOperation(operation)"
                type="button"
                class="inline-action inline-action--danger"
                :disabled="cancellingOperationId === operation.operationId"
                @click="cancelOperation(operation)"
              >
                Cancel intent
              </button>
              <button
                v-if="canRetryOperation(operation)"
                type="button"
                class="inline-action"
                :disabled="retryingOperationId === operation.operationId"
                @click="retryOperation(operation)"
              >
                Retry intent
              </button>
            </div>
            <StatusPill :label="operation.status" :tone="operationStatusTone(operation.status)" />
            <time :datetime="operation.createdAtUtc">{{ formatDateTime(operation.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedOperationError" class="operation-error" role="status" aria-live="polite">
          {{ selectedOperationError }}
        </p>
        <p v-if="selectedOperationMetadataError" class="operation-error" role="status" aria-live="polite">
          {{ selectedOperationMetadataError }}
        </p>
        <div v-if="selectedOperation" class="provider-detail" aria-label="Billing operation intent detail">
          <div class="provider-detail__header">
            <div>
              <strong>Operation intent detail</strong>
              <span>{{ selectedOperation.operationId }}</span>
            </div>
            <StatusPill :label="selectedOperation.status" :tone="operationStatusTone(selectedOperation.status)" />
          </div>
          <div class="detail-grid">
            <span>Type</span>
            <strong>{{ operationLabel(selectedOperation.operationType) }}</strong>
            <span v-if="selectedOperation.invoiceId">Invoice</span>
            <strong v-if="selectedOperation.invoiceId">{{ selectedOperation.invoiceId }}</strong>
            <span v-if="selectedOperation.targetPlanCode">Target plan</span>
            <strong v-if="selectedOperation.targetPlanCode">{{ selectedOperation.targetPlanCode }}</strong>
            <span>Requested by</span>
            <strong>{{ selectedOperation.requestedBy }}</strong>
            <span>Reason</span>
            <strong>{{ selectedOperation.reason }}</strong>
            <span>Created</span>
            <strong>{{ formatDateTime(selectedOperation.createdAtUtc) }}</strong>
          </div>
        </div>
        <div v-if="selectedOperationMetadata" class="provider-detail" aria-label="Billing operation intent metadata">
          <div class="provider-detail__header">
            <div>
              <strong>Operation metadata</strong>
              <span>{{ selectedOperationMetadata.operationId }}</span>
            </div>
          </div>
          <pre>{{ formatProviderPayload(selectedOperationMetadata.metadataJson) }}</pre>
        </div>
        <div class="operation-header">
          <p class="operation-count">
            Refund ledger backlog: {{ refundLedgerBacklogCount }}
          </p>
          <div class="operation-controls">
            <label>
              <span>Status</span>
              <select v-model="refundLedgerStatusFilter" @change="refreshRefundLedger">
                <option v-for="filter in refundLedgerStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Refresh refunds"
              variant="secondary"
              :loading="refundLedgerLoading || refundLedgerSummaryLoading"
              :disabled="refundLedgerLoading || refundLedgerSummaryLoading"
              @click="refreshRefunds"
            />
          </div>
        </div>
        <div v-if="refundLedgerSummary" class="queue-summary" aria-label="Billing refund ledger summary">
          <span>Total {{ refundLedgerSummary.total }}</span>
          <span>Requested {{ refundLedgerSummary.requested }}</span>
          <span>Processing {{ refundLedgerSummary.processing }}</span>
          <span>Settled {{ refundLedgerSummary.settled }}</span>
          <span>Failed {{ refundLedgerSummary.failed }}</span>
          <span>Cancelled {{ refundLedgerSummary.cancelled }}</span>
          <small>Requested amount: {{ formatCurrency(refundLedgerSummary.requestedAmountTotal) }}</small>
          <small>Settled amount: {{ formatCurrency(refundLedgerSummary.settledAmountTotal) }}</small>
          <small v-if="refundLedgerSummary.oldestRequestedAtUtc">
            Oldest requested: {{ formatDateTime(refundLedgerSummary.oldestRequestedAtUtc) }}
          </small>
          <small v-if="refundLedgerSummary.latestFailedAtUtc">
            Latest failed: {{ formatDateTime(refundLedgerSummary.latestFailedAtUtc) }}
          </small>
          <small v-if="refundLedgerSummary.latestSettledAtUtc">
            Latest settled: {{ formatDateTime(refundLedgerSummary.latestSettledAtUtc) }}
          </small>
        </div>
        <p v-if="refundLedgerSummaryError" class="operation-error" role="status" aria-live="polite">
          {{ refundLedgerSummaryError }}
        </p>
        <p v-if="refundLedgerError" class="operation-error" role="status" aria-live="polite">
          {{ refundLedgerError }}
        </p>
        <div v-if="latestRefundLedger.length > 0" class="operation-list" aria-label="Billing refund ledger">
          <article v-for="entry in latestRefundLedger" :key="entry.refundLedgerId" class="operation-item">
            <div>
              <strong>Refund ledger</strong>
              <span>{{ entry.invoiceId }} · {{ entry.requestedAmount === undefined ? "Amount pending" : formatCurrency(entry.requestedAmount) }}</span>
              <small>{{ entry.requestedBy }} · {{ entry.reason }}</small>
              <small v-if="entry.providerReference">Provider: {{ entry.providerReference }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedRefundLedgerLoading"
                @click="inspectRefundLedger(entry.refundLedgerId)"
              >
                Xem ledger
              </button>
            </div>
            <StatusPill :label="entry.status" :tone="refundStatusTone(entry.status)" />
            <time :datetime="entry.createdAtUtc">{{ formatDateTime(entry.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedRefundLedgerError" class="operation-error" role="status" aria-live="polite">
          {{ selectedRefundLedgerError }}
        </p>
        <div v-if="selectedRefundLedger" class="provider-detail" aria-label="Chi tiet refund ledger Billing">
          <div class="provider-detail__header">
            <div>
              <strong>Refund ledger detail</strong>
              <span>{{ selectedRefundLedger.refundLedgerId }}</span>
            </div>
            <StatusPill :label="selectedRefundLedger.status" :tone="refundStatusTone(selectedRefundLedger.status)" />
          </div>
          <div class="detail-grid">
            <span>Invoice</span>
            <strong>{{ selectedRefundLedger.invoiceId }}</strong>
            <span>Operation</span>
            <strong>{{ selectedRefundLedger.operationId }}</strong>
            <span>Amount</span>
            <strong>{{ selectedRefundLedger.requestedAmount === undefined ? "Amount pending" : formatCurrency(selectedRefundLedger.requestedAmount) }}</strong>
            <span>Requested by</span>
            <strong>{{ selectedRefundLedger.requestedBy }}</strong>
            <span>Reason</span>
            <strong>{{ selectedRefundLedger.reason }}</strong>
            <span>Updated</span>
            <strong>{{ formatDateTime(selectedRefundLedger.updatedAtUtc) }}</strong>
            <span v-if="selectedRefundLedger.providerReference">Provider</span>
            <strong v-if="selectedRefundLedger.providerReference">{{ selectedRefundLedger.providerReference }}</strong>
          </div>
        </div>
        <div class="operation-header">
          <p class="operation-count">
            Refund provider queue backlog: {{ refundProviderBacklogCount }}
          </p>
          <div class="operation-controls">
            <label>
              <span>Status</span>
              <select v-model="refundProviderOutboxStatusFilter" @change="refreshRefundProviderOutbox">
                <option v-for="filter in refundProviderOutboxStatusFilters" :key="filter.value" :value="filter.value">
                  {{ filter.label }}
                </option>
              </select>
            </label>
            <AppButton
              label="Refresh provider queue"
              variant="secondary"
              :loading="refundProviderOutboxLoading || refundProviderOutboxSummaryLoading"
              :disabled="refundProviderOutboxLoading || refundProviderOutboxSummaryLoading"
              @click="refreshRefundProviderQueue"
            />
          </div>
        </div>
        <div v-if="refundProviderOutboxSummary" class="queue-summary" aria-label="Billing refund provider queue summary">
          <span>Total {{ refundProviderOutboxSummary.total }}</span>
          <span>Queued {{ refundProviderOutboxSummary.queuedProviderFree }}</span>
          <span>Claimed {{ refundProviderOutboxSummary.claimed }}</span>
          <span>Failed {{ refundProviderOutboxSummary.failed }}</span>
          <span>Sent {{ refundProviderOutboxSummary.sent }}</span>
          <span>Cancelled {{ refundProviderOutboxSummary.cancelled }}</span>
          <small v-if="refundProviderOutboxSummary.oldestQueuedAtUtc">
            Oldest queued: {{ formatDateTime(refundProviderOutboxSummary.oldestQueuedAtUtc) }}
          </small>
          <small v-if="refundProviderOutboxSummary.latestFailedAtUtc">
            Latest failed: {{ formatDateTime(refundProviderOutboxSummary.latestFailedAtUtc) }}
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
          aria-label="Billing refund provider queue"
        >
          <article v-for="entry in latestRefundProviderOutbox" :key="entry.outboxId" class="operation-item">
            <div>
              <strong>Provider queue</strong>
              <span>{{ entry.invoiceId }} · attempt {{ entry.attemptCount }}</span>
              <small>Ledger {{ entry.refundLedgerId }} · operation {{ entry.operationId }}</small>
              <small v-if="entry.providerReference">Provider: {{ entry.providerReference }}</small>
              <small v-if="entry.nextAttemptAtUtc">Next attempt: {{ formatDateTime(entry.nextAttemptAtUtc) }}</small>
              <small v-if="entry.lastError">Last error: {{ entry.lastError }}</small>
              <button
                type="button"
                class="inline-action"
                :disabled="selectedRefundProviderOutboxLoading"
                @click="inspectRefundProviderOutbox(entry.outboxId)"
              >
                Xem payload
              </button>
              <button
                v-if="canRetryRefundProviderOutbox(entry.status)"
                type="button"
                class="inline-action"
                :disabled="retryingRefundProviderOutboxId === entry.outboxId"
                @click="retryRefundProviderOutbox(entry)"
              >
                Retry queue
              </button>
              <button
                v-if="canCancelRefundProviderOutbox(entry.status)"
                type="button"
                class="inline-action inline-action--danger"
                :disabled="cancellingRefundProviderOutboxId === entry.outboxId"
                @click="cancelRefundProviderOutbox(entry)"
              >
                Cancel queue
              </button>
            </div>
            <StatusPill :label="entry.status" :tone="refundProviderOutboxTone(entry.status)" />
            <time :datetime="entry.createdAtUtc">{{ formatDateTime(entry.createdAtUtc) }}</time>
          </article>
        </div>
        <p v-if="selectedRefundProviderOutboxError" class="operation-error" role="status" aria-live="polite">
          {{ selectedRefundProviderOutboxError }}
        </p>
        <div v-if="selectedRefundProviderOutbox" class="provider-detail" aria-label="Payload refund provider Billing">
          <div class="provider-detail__header">
            <div>
              <strong>Payload provider</strong>
              <span>{{ selectedRefundProviderOutbox.outboxId }}</span>
            </div>
            <StatusPill
              :label="selectedRefundProviderOutbox.status"
              :tone="refundProviderOutboxTone(selectedRefundProviderOutbox.status)"
            />
          </div>
          <pre>{{ formatProviderPayload(selectedRefundProviderOutbox.providerPayloadJson) }}</pre>
        </div>
      </AppCard>

      <AppCard class="billing-card" :padded="false">
        <div class="tabs" role="tablist" aria-label="Tenant billing tabs">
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
            {{ tab }}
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
              <strong>Invoices</strong>
              <span class="operation-count">{{ billing.invoices.length }} row(s)</span>
            </div>
            <div class="operation-controls">
              <label>
                Status
                <select v-model="invoiceStatusFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceStatusFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Due date
                <select v-model="invoiceDueStateFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceDueStateFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Issued date
                <select v-model="invoiceIssuedWindowFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceIssuedWindowFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Amount
                <select v-model="invoiceAmountBandFilter" @change="loadTenantBilling">
                  <option v-for="option in invoiceAmountBandFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <div class="table-panel" role="table" aria-label="Invoices">
            <div class="table-row table-row--head" role="row">
              <span>Invoice</span>
              <span>Amount</span>
              <span>Due date</span>
              <span>Status</span>
              <span>Action</span>
            </div>
            <div v-for="invoice in billing.invoices" :key="invoice.id" class="table-row" role="row">
              <strong>{{ invoice.period }}</strong>
              <span>{{ formatCurrency(invoice.amount) }}</span>
              <span>{{ formatDate(invoice.dueDate) }}</span>
              <StatusPill :label="invoice.status" :tone="invoiceTone(invoice.status)" />
              <div class="table-actions">
                <button
                  type="button"
                  :disabled="!isUuid(invoice.id) || selectedInvoiceDetailLoading"
                  @click="inspectInvoiceDetail(invoice.id)"
                >
                  View
                </button>
                <button
                  type="button"
                  :disabled="!isUuid(invoice.id) || actionLoading !== null"
                  @click="requestBillingOperation('refund', invoice.id)"
                >
                  Refund
                </button>
              </div>
            </div>
          </div>
          <p v-if="billing.invoices.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có invoice row theo bộ lọc hiện tại.
          </p>
          <p v-if="selectedInvoiceDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedInvoiceDetailError }}
          </p>
          <div v-if="selectedInvoiceDetail" class="provider-detail" aria-label="Billing invoice detail">
            <div>
              <strong>{{ selectedInvoiceDetail.invoiceNumber }}</strong>
              <span>{{ selectedInvoiceDetail.invoiceId }}</span>
            </div>
            <StatusPill :label="selectedInvoiceDetail.status" :tone="invoiceTone(selectedInvoiceDetail.status)" />
            <dl>
              <div>
                <dt>Issued</dt>
                <dd>{{ formatDate(selectedInvoiceDetail.issuedDate) }}</dd>
              </div>
              <div>
                <dt>Due</dt>
                <dd>{{ formatDate(selectedInvoiceDetail.dueDate) }}</dd>
              </div>
              <div>
                <dt>Amount</dt>
                <dd>{{ formatCurrency(selectedInvoiceDetail.amount) }}</dd>
              </div>
              <div>
                <dt>Source</dt>
                <dd>{{ selectedInvoiceDetail.source }}</dd>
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
              <strong>Payment history</strong>
              <span class="operation-count">{{ billing.payments.length }} row(s)</span>
            </div>
            <div class="operation-controls">
              <label>
                Status
                <select v-model="paymentStatusFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentStatusFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Method
                <select v-model="paymentMethodFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentMethodFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Payment date
                <select v-model="paymentWindowFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentWindowFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Amount
                <select v-model="paymentAmountBandFilter" @change="loadTenantBilling">
                  <option v-for="option in paymentAmountBandFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
            </div>
          </div>
          <div class="table-panel" role="table" aria-label="Payment history">
            <div class="table-row table-row--head" role="row">
              <span>Date</span>
              <span>Amount</span>
              <span>Method</span>
              <span>Status</span>
              <span>Receipt</span>
            </div>
            <div v-for="payment in billing.payments" :key="payment.id" class="table-row" role="row">
              <strong>{{ formatDate(payment.date) }}</strong>
              <span>{{ formatCurrency(payment.amount) }}</span>
              <span>{{ payment.method }}</span>
              <StatusPill :label="payment.status" :tone="payment.status === 'Succeeded' ? 'success' : 'warning'" />
              <button
                type="button"
                :disabled="!isUuid(payment.id) || selectedPaymentDetailLoading"
                @click="inspectPaymentReceipt(payment.id)"
              >
                Receipt
              </button>
            </div>
          </div>
          <p v-if="billing.payments.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có payment row theo bộ lọc hiện tại.
          </p>
          <p v-if="selectedPaymentDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedPaymentDetailError }}
          </p>
          <div v-if="selectedPaymentDetail" class="provider-detail" aria-label="Billing payment receipt detail">
            <div>
              <strong>Payment receipt</strong>
              <span>{{ selectedPaymentDetail.receiptReference }}</span>
            </div>
            <StatusPill
              :label="selectedPaymentDetail.status"
              :tone="selectedPaymentDetail.status === 'Succeeded' ? 'success' : 'warning'"
            />
            <dl>
              <div>
                <dt>Payment</dt>
                <dd>{{ selectedPaymentDetail.paymentId }}</dd>
              </div>
              <div>
                <dt>Paid at</dt>
                <dd>{{ formatDateTime(selectedPaymentDetail.paidAt) }}</dd>
              </div>
              <div>
                <dt>Amount</dt>
                <dd>{{ formatCurrency(selectedPaymentDetail.amount) }}</dd>
              </div>
              <div>
                <dt>Method</dt>
                <dd>{{ selectedPaymentDetail.method }}</dd>
              </div>
              <div>
                <dt>Source</dt>
                <dd>{{ selectedPaymentDetail.source }}</dd>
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
              <strong>Plan changes</strong>
              <span class="operation-count">{{ billing.planChanges.length }} row(s)</span>
            </div>
            <div class="operation-controls">
              <label>
                Source plan
                <select v-model="planChangeFromPlanFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeFromPlanFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Target plan
                <select v-model="planChangeToPlanFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeToPlanFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Reason
                <select v-model="planChangeReasonFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeReasonFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Direction
                <select v-model="planChangeDirectionFilter" @change="loadTenantBilling">
                  <option v-for="option in planChangeDirectionFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Changed date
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
            <strong>{{ change.fromPlan }} -> {{ change.toPlan }}</strong>
            <p>{{ change.actor }}</p>
            <button
              type="button"
              :disabled="!isUuid(change.id) || selectedPlanChangeDetailLoading"
              @click="inspectPlanChangeDetail(change.id)"
            >
              View detail
            </button>
          </article>
          <p v-if="billing.planChanges.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có plan-change row theo bộ lọc hiện tại.
          </p>
          <p v-if="selectedPlanChangeDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedPlanChangeDetailError }}
          </p>
          <div v-if="selectedPlanChangeDetail" class="provider-detail" aria-label="Billing plan change detail">
            <div>
              <strong>{{ selectedPlanChangeDetail.fromPlanCode || 'Initial' }} -> {{ selectedPlanChangeDetail.toPlanCode }}</strong>
              <span>{{ selectedPlanChangeDetail.planChangeId }}</span>
            </div>
            <dl>
              <div>
                <dt>Changed</dt>
                <dd>{{ formatDateTime(selectedPlanChangeDetail.changedAt) }}</dd>
              </div>
              <div>
                <dt>Reason</dt>
                <dd>{{ selectedPlanChangeDetail.reason }}</dd>
              </div>
              <div>
                <dt>Source</dt>
                <dd>{{ selectedPlanChangeDetail.source }}</dd>
              </div>
            </dl>
          </div>
          <AppButton
            label="Change plan"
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
              <strong>Usage</strong>
              <span class="operation-count">{{ billing.usage.length }} metric(s)</span>
            </div>
            <div class="operation-controls">
              <label>
                Metric
                <select v-model="usageMetricFilter" @change="loadTenantBilling">
                  <option v-for="option in usageMetricFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Limit
                <select v-model="usageLimitStateFilter" @change="loadTenantBilling">
                  <option v-for="option in usageLimitStateFilters" :key="option.value" :value="option.value">
                    {{ option.label }}
                  </option>
                </select>
              </label>
              <label>
                Unit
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
              View detail
            </button>
          </article>
          <p v-if="billing.usage.length === 0" class="billing-empty-state" role="status" aria-live="polite">
            Không có usage metric theo bộ lọc hiện tại.
          </p>
          <p v-if="selectedUsageDetailError" class="operation-error" role="status" aria-live="polite">
            {{ selectedUsageDetailError }}
          </p>
          <div v-if="selectedUsageDetail" class="provider-detail" aria-label="Billing usage detail">
            <div>
              <strong>{{ selectedUsageDetail.metric }}</strong>
              <span>{{ selectedUsageDetail.usageId }}</span>
            </div>
            <dl>
              <div>
                <dt>Used</dt>
                <dd>{{ selectedUsageDetail.used.toLocaleString("en-US") }} {{ selectedUsageDetail.unit }}</dd>
              </div>
              <div>
                <dt>Limit</dt>
                <dd>
                  {{
                    selectedUsageDetail.limit === undefined
                      ? "Unlimited"
                      : `${selectedUsageDetail.limit.toLocaleString("en-US")} ${selectedUsageDetail.unit}`
                  }}
                </dd>
              </div>
              <div>
                <dt>Source</dt>
                <dd>{{ selectedUsageDetail.source }}</dd>
              </div>
            </dl>
          </div>
        </div>
      </AppCard>

      <div class="danger-actions">
        <AppButton
          label="Suspend for non-payment"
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
  gap: var(--space-5);
  min-width: 0;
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
    linear-gradient(135deg, color-mix(in srgb, var(--color-status-warning) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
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
  background: color-mix(in srgb, var(--color-status-warning) 10%, var(--color-surface-muted));
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.operation-count {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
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
  align-items: center;
  justify-content: flex-end;
  gap: var(--space-2);
}

.operation-controls label {
  display: grid;
  gap: 2px;
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 850;
}

.operation-controls select {
  min-height: 30px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  font-weight: 800;
}

.operation-header :deep(.app-button) {
  min-height: 30px;
  padding: 0 var(--space-3);
  border-radius: var(--radius-pill);
  font-size: 11px;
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
  font-weight: 850;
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
  font-weight: 900;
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
  font-weight: 850;
}

.detail-grid strong {
  color: var(--color-text-primary);
  font-weight: 800;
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
  display: grid;
  overflow-x: auto;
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
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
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
    justify-content: flex-start;
  }
}
</style>
