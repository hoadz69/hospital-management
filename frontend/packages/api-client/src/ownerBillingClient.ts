import type {
  OwnerBillingOperation,
  OwnerBillingOperationCancelRequest,
  OwnerBillingOperationList,
  OwnerBillingOperationListQuery,
  OwnerBillingOperationMetadata,
  OwnerBillingOperationRequest,
  OwnerBillingOperationRetryRequest,
  OwnerBillingOperationSummary,
  OwnerBillingInvoiceDetail,
  OwnerBillingPaymentDetail,
  OwnerBillingPlanChangeDetail,
  OwnerBillingRefundProviderOutbox,
  OwnerBillingRefundProviderOutboxCancelRequest,
  OwnerBillingRefundProviderOutboxDetail,
  OwnerBillingRefundProviderOutboxList,
  OwnerBillingRefundProviderOutboxListQuery,
  OwnerBillingRefundProviderOutboxRetryRequest,
  OwnerBillingRefundProviderOutboxSummary,
  OwnerBillingRefundLedger,
  OwnerBillingRefundLedgerList,
  OwnerBillingRefundLedgerListQuery,
  OwnerBillingRefundLedgerSummary,
  OwnerBillingInvoiceStatus,
  OwnerBillingPaymentStatus,
  OwnerBillingUsageDetail,
  OwnerTenantBillingDetail,
  OwnerTenantBillingDetailQuery,
  TenantPlanCode
} from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createOwnerHttpClient } from "./owner";

type BackendTenantBillingDetail = {
  tenantId?: unknown;
  planCode?: unknown;
  planName?: unknown;
  mrr?: unknown;
  outstanding?: unknown;
  nextInvoiceDate?: unknown;
  invoices?: BackendBillingInvoice[];
  payments?: BackendBillingPayment[];
  planChanges?: BackendBillingPlanChange[];
  usage?: BackendBillingUsageMetric[];
  source?: unknown;
};

type BackendBillingInvoice = {
  invoiceId?: unknown;
  tenantId?: unknown;
  invoiceNumber?: unknown;
  issuedDate?: unknown;
  dueDate?: unknown;
  amount?: unknown;
  status?: unknown;
  source?: unknown;
};

type BackendBillingPayment = {
  paymentId?: unknown;
  paidAt?: unknown;
  amount?: unknown;
  method?: unknown;
  status?: unknown;
};

type BackendBillingPaymentDetail = BackendBillingPayment & {
  tenantId?: unknown;
  receiptReference?: unknown;
  source?: unknown;
};

type BackendBillingPlanChange = {
  planChangeId?: unknown;
  tenantId?: unknown;
  changedAt?: unknown;
  fromPlanCode?: unknown;
  toPlanCode?: unknown;
  reason?: unknown;
  source?: unknown;
};

type BackendBillingUsageMetric = {
  usageId?: unknown;
  tenantId?: unknown;
  metric?: unknown;
  used?: unknown;
  limit?: unknown;
  unit?: unknown;
  source?: unknown;
};

type BackendBillingRefundLedger = {
  refundLedgerId?: unknown;
  tenantId?: unknown;
  operationId?: unknown;
  invoiceId?: unknown;
  requestedAmount?: unknown;
  status?: unknown;
  requestedBy?: unknown;
  reason?: unknown;
  providerReference?: unknown;
  createdAtUtc?: unknown;
  updatedAtUtc?: unknown;
};

type BackendBillingOperationSummary = {
  tenantId?: unknown;
  total?: unknown;
  queued?: unknown;
  processing?: unknown;
  completed?: unknown;
  failed?: unknown;
  cancelled?: unknown;
  oldestQueuedAtUtc?: unknown;
  latestFailedAtUtc?: unknown;
  latestCompletedAtUtc?: unknown;
  source?: unknown;
};

type BackendBillingOperationMetadata = {
  operationId?: unknown;
  tenantId?: unknown;
  metadataJson?: unknown;
  source?: unknown;
};

type BackendBillingRefundLedgerList = {
  tenantId?: unknown;
  items?: BackendBillingRefundLedger[];
};

type BackendBillingRefundLedgerSummary = {
  tenantId?: unknown;
  total?: unknown;
  requested?: unknown;
  processing?: unknown;
  settled?: unknown;
  failed?: unknown;
  cancelled?: unknown;
  requestedAmountTotal?: unknown;
  settledAmountTotal?: unknown;
  failedAmountTotal?: unknown;
  oldestRequestedAtUtc?: unknown;
  latestFailedAtUtc?: unknown;
  latestSettledAtUtc?: unknown;
  source?: unknown;
};

type BackendBillingRefundProviderOutbox = {
  outboxId?: unknown;
  tenantId?: unknown;
  operationId?: unknown;
  refundLedgerId?: unknown;
  invoiceId?: unknown;
  status?: unknown;
  providerReference?: unknown;
  attemptCount?: unknown;
  nextAttemptAtUtc?: unknown;
  lastError?: unknown;
  createdAtUtc?: unknown;
  updatedAtUtc?: unknown;
};

type BackendBillingRefundProviderOutboxDetail = BackendBillingRefundProviderOutbox & {
  providerPayloadJson?: unknown;
};

type BackendBillingRefundProviderOutboxList = {
  tenantId?: unknown;
  items?: BackendBillingRefundProviderOutbox[];
};

type BackendBillingRefundProviderOutboxSummary = {
  tenantId?: unknown;
  total?: unknown;
  queuedProviderFree?: unknown;
  claimed?: unknown;
  failed?: unknown;
  sent?: unknown;
  cancelled?: unknown;
  oldestQueuedAtUtc?: unknown;
  latestFailedAtUtc?: unknown;
  source?: unknown;
};

export type OwnerBillingClientOptions = {
  baseUrl: string;
  ownerRole: string;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

export type OwnerBillingClient = {
  getTenantBillingDetail(tenantId: string, query?: OwnerTenantBillingDetailQuery): Promise<OwnerTenantBillingDetail>;
  getTenantBillingInvoiceDetail(tenantId: string, invoiceId: string): Promise<OwnerBillingInvoiceDetail>;
  getTenantBillingPaymentDetail(tenantId: string, paymentId: string): Promise<OwnerBillingPaymentDetail>;
  getTenantBillingPlanChangeDetail(
    tenantId: string,
    planChangeId: string
  ): Promise<OwnerBillingPlanChangeDetail>;
  getTenantBillingUsageDetail(tenantId: string, usageId: string): Promise<OwnerBillingUsageDetail>;
  requestInvoiceExport(tenantId: string, request: OwnerBillingOperationRequest): Promise<OwnerBillingOperation>;
  requestPaymentReminder(tenantId: string, request: OwnerBillingOperationRequest): Promise<OwnerBillingOperation>;
  requestRefund(tenantId: string, request: OwnerBillingOperationRequest): Promise<OwnerBillingOperation>;
  requestPlanChange(tenantId: string, request: OwnerBillingOperationRequest): Promise<OwnerBillingOperation>;
  requestSuspensionReview(tenantId: string, request: OwnerBillingOperationRequest): Promise<OwnerBillingOperation>;
  listBillingOperations(tenantId: string, query?: OwnerBillingOperationListQuery): Promise<OwnerBillingOperationList>;
  getBillingOperationSummary(tenantId: string): Promise<OwnerBillingOperationSummary>;
  getBillingOperationDetail(tenantId: string, operationId: string): Promise<OwnerBillingOperation>;
  getBillingOperationMetadata(tenantId: string, operationId: string): Promise<OwnerBillingOperationMetadata>;
  cancelBillingOperation(
    tenantId: string,
    operationId: string,
    request: OwnerBillingOperationCancelRequest
  ): Promise<OwnerBillingOperation>;
  retryBillingOperation(
    tenantId: string,
    operationId: string,
    request: OwnerBillingOperationRetryRequest
  ): Promise<OwnerBillingOperation>;
  listRefundLedger(tenantId: string, query?: OwnerBillingRefundLedgerListQuery): Promise<OwnerBillingRefundLedgerList>;
  getRefundLedgerSummary(tenantId: string): Promise<OwnerBillingRefundLedgerSummary>;
  getRefundLedgerDetail(tenantId: string, refundLedgerId: string): Promise<OwnerBillingRefundLedger>;
  listRefundProviderOutbox(
    tenantId: string,
    query?: OwnerBillingRefundProviderOutboxListQuery
  ): Promise<OwnerBillingRefundProviderOutboxList>;
  getRefundProviderOutboxSummary(tenantId: string): Promise<OwnerBillingRefundProviderOutboxSummary>;
  getRefundProviderOutboxDetail(tenantId: string, outboxId: string): Promise<OwnerBillingRefundProviderOutboxDetail>;
  retryRefundProviderOutbox(
    tenantId: string,
    outboxId: string,
    request: OwnerBillingRefundProviderOutboxRetryRequest
  ): Promise<OwnerBillingRefundProviderOutboxDetail>;
  cancelRefundProviderOutbox(
    tenantId: string,
    outboxId: string,
    request: OwnerBillingRefundProviderOutboxCancelRequest
  ): Promise<OwnerBillingRefundProviderOutboxDetail>;
};

function toString(value: unknown, fallback: string) {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toNumber(value: unknown, fallback = 0) {
  if (typeof value === "number" && Number.isFinite(value)) {
    return value;
  }

  if (typeof value === "string") {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }

  return fallback;
}

function toPlanCode(value: unknown): TenantPlanCode {
  return value === "starter" || value === "growth" || value === "premium" ? value : "starter";
}

function toInvoiceStatus(value: unknown): OwnerBillingInvoiceStatus {
  const normalized = toString(value, "Pending").toLowerCase();
  if (normalized === "paid" || normalized === "settled") {
    return "Paid";
  }
  if (normalized === "overdue") {
    return "Overdue";
  }
  if (normalized === "failed") {
    return "Failed";
  }
  return "Pending";
}

function toPaymentStatus(value: unknown): OwnerBillingPaymentStatus {
  const normalized = toString(value, "Pending").toLowerCase();
  if (normalized === "succeeded" || normalized === "settled" || normalized === "paid") {
    return "Succeeded";
  }
  if (normalized === "failed") {
    return "Failed";
  }
  return "Pending";
}

function toDateString(value: unknown, fallback: string) {
  const raw = toString(value, fallback);
  const parsed = new Date(raw);
  return Number.isNaN(parsed.getTime()) ? fallback : parsed.toISOString();
}

function toDateOnlyString(value: unknown, fallback: string) {
  return toDateString(value, fallback).slice(0, 10);
}

function adaptTenantBillingDetail(raw: BackendTenantBillingDetail, requestedTenantId: string): OwnerTenantBillingDetail {
  const tenantId = toString(raw.tenantId, requestedTenantId);

  return {
    tenantId,
    planCode: toPlanCode(raw.planCode),
    planName: toString(raw.planName, toString(raw.planCode, "Starter")),
    mrr: toNumber(raw.mrr),
    outstanding: toNumber(raw.outstanding),
    nextInvoiceDate: toDateOnlyString(raw.nextInvoiceDate, "2026-06-01"),
    invoices: Array.isArray(raw.invoices)
      ? raw.invoices.map((invoice, index) => ({
          id: toString(invoice.invoiceId, `${tenantId}-invoice-${index + 1}`),
          invoiceNumber: toString(invoice.invoiceNumber, `INV-${index + 1}`),
          period: toString(invoice.invoiceNumber, `Invoice ${index + 1}`),
          amount: toNumber(invoice.amount),
          dueDate: toDateOnlyString(invoice.dueDate, "2026-06-01"),
          status: toInvoiceStatus(invoice.status)
        }))
      : [],
    payments: Array.isArray(raw.payments)
      ? raw.payments.map((payment, index) => ({
          id: toString(payment.paymentId, `${tenantId}-payment-${index + 1}`),
          date: toDateString(payment.paidAt, "2026-04-20T09:00:00.000Z"),
          amount: toNumber(payment.amount),
          method: toString(payment.method, "unknown"),
          status: toPaymentStatus(payment.status),
          receipt: toString(payment.paymentId, `Payment ${index + 1}`)
        }))
      : [],
    planChanges: Array.isArray(raw.planChanges)
      ? raw.planChanges.map((change, index) => ({
          id: toString(change.planChangeId, `${tenantId}-plan-change-${index + 1}`),
          date: toDateString(change.changedAt, "2026-04-01T09:00:00.000Z"),
          fromPlan: toString(change.fromPlanCode, "Initial"),
          toPlan: toString(change.toPlanCode, toString(raw.planCode, "starter")),
          actor: toString(change.reason, "Billing Service")
        }))
      : [],
    usage: Array.isArray(raw.usage)
      ? raw.usage.map((metric, index) => {
          const used = toNumber(metric.used);
          const limit = typeof metric.limit === "number" || typeof metric.limit === "string"
            ? toNumber(metric.limit)
            : undefined;
          const unit = toString(metric.unit, "");
          return {
            id: toString(metric.usageId, `${tenantId}-usage-${index + 1}`),
            label: toString(metric.metric, `Usage ${index + 1}`),
            value: `${used.toLocaleString("en-US")}${unit ? ` ${unit}` : ""}`,
            helper: limit === undefined ? "Không có giới hạn gói" : `Giới hạn ${limit.toLocaleString("en-US")} ${unit}`.trim()
          };
        })
      : [],
    source: toString(raw.source, "unknown")
  };
}

function adaptInvoiceDetail(
  raw: BackendBillingInvoice,
  requestedTenantId: string,
  requestedInvoiceId: string
): OwnerBillingInvoiceDetail {
  return {
    invoiceId: toString(raw.invoiceId, requestedInvoiceId),
    tenantId: toString(raw.tenantId, requestedTenantId),
    invoiceNumber: toString(raw.invoiceNumber, `Invoice ${requestedInvoiceId}`),
    issuedDate: toDateOnlyString(raw.issuedDate, "2026-06-01"),
    dueDate: toDateOnlyString(raw.dueDate, "2026-06-30"),
    amount: toNumber(raw.amount),
    status: toInvoiceStatus(raw.status),
    source: toString(raw.source, "unknown")
  };
}

function adaptPaymentDetail(
  raw: BackendBillingPaymentDetail,
  requestedTenantId: string,
  requestedPaymentId: string
): OwnerBillingPaymentDetail {
  return {
    paymentId: toString(raw.paymentId, requestedPaymentId),
    tenantId: toString(raw.tenantId, requestedTenantId),
    paidAt: toDateString(raw.paidAt, "2026-04-20T09:00:00.000Z"),
    amount: toNumber(raw.amount),
    method: toString(raw.method, "unknown"),
    status: toPaymentStatus(raw.status),
    receiptReference: toString(raw.receiptReference, `payment:${requestedPaymentId.replace(/-/g, "")}`),
    source: toString(raw.source, "unknown")
  };
}

function adaptPlanChangeDetail(
  raw: BackendBillingPlanChange,
  requestedTenantId: string,
  requestedPlanChangeId: string
): OwnerBillingPlanChangeDetail {
  const fromPlanCode = toString(raw.fromPlanCode, "");
  return {
    planChangeId: toString(raw.planChangeId, requestedPlanChangeId),
    tenantId: toString(raw.tenantId, requestedTenantId),
    changedAt: toDateString(raw.changedAt, "2026-04-01T09:00:00.000Z"),
    fromPlanCode: fromPlanCode === "" ? undefined : fromPlanCode,
    toPlanCode: toString(raw.toPlanCode, "starter"),
    reason: toString(raw.reason, "Billing Service"),
    source: toString(raw.source, "unknown")
  };
}

function adaptUsageDetail(
  raw: BackendBillingUsageMetric,
  requestedTenantId: string,
  requestedUsageId: string
): OwnerBillingUsageDetail {
  const limit = typeof raw.limit === "number" || typeof raw.limit === "string"
    ? toNumber(raw.limit)
    : undefined;
  return {
    usageId: toString(raw.usageId, requestedUsageId),
    tenantId: toString(raw.tenantId, requestedTenantId),
    metric: toString(raw.metric, "usage"),
    used: toNumber(raw.used),
    limit,
    unit: toString(raw.unit, ""),
    source: toString(raw.source, "unknown")
  };
}

function adaptRefundLedgerList(
  raw: BackendBillingRefundLedgerList,
  requestedTenantId: string
): OwnerBillingRefundLedgerList {
  const tenantId = toString(raw.tenantId, requestedTenantId);
  return {
    tenantId,
    items: Array.isArray(raw.items)
      ? raw.items.map((item, index): OwnerBillingRefundLedger => ({
          refundLedgerId: toString(item.refundLedgerId, `${tenantId}-refund-ledger-${index + 1}`),
          tenantId: toString(item.tenantId, tenantId),
          operationId: toString(item.operationId, `${tenantId}-refund-operation-${index + 1}`),
          invoiceId: toString(item.invoiceId, `${tenantId}-invoice-${index + 1}`),
          requestedAmount:
            item.requestedAmount === null || item.requestedAmount === undefined
              ? undefined
              : toNumber(item.requestedAmount),
          status: toString(item.status, "requested"),
          requestedBy: toString(item.requestedBy, "Owner Admin"),
          reason: toString(item.reason, "Refund request"),
          providerReference:
            item.providerReference === null || item.providerReference === undefined
              ? undefined
              : toString(item.providerReference, ""),
          createdAtUtc: toDateString(item.createdAtUtc, "2026-05-21T10:00:00.000Z"),
          updatedAtUtc: toDateString(item.updatedAtUtc, "2026-05-21T10:00:00.000Z")
        }))
      : []
  };
}

function adaptOperationSummary(
  raw: BackendBillingOperationSummary,
  requestedTenantId: string
): OwnerBillingOperationSummary {
  const tenantId = toString(raw.tenantId, requestedTenantId);
  return {
    tenantId,
    total: toNumber(raw.total),
    queued: toNumber(raw.queued),
    processing: toNumber(raw.processing),
    completed: toNumber(raw.completed),
    failed: toNumber(raw.failed),
    cancelled: toNumber(raw.cancelled),
    oldestQueuedAtUtc:
      raw.oldestQueuedAtUtc === null || raw.oldestQueuedAtUtc === undefined
        ? undefined
        : toDateString(raw.oldestQueuedAtUtc, "2026-05-21T10:00:00.000Z"),
    latestFailedAtUtc:
      raw.latestFailedAtUtc === null || raw.latestFailedAtUtc === undefined
        ? undefined
        : toDateString(raw.latestFailedAtUtc, "2026-05-21T10:00:00.000Z"),
    latestCompletedAtUtc:
      raw.latestCompletedAtUtc === null || raw.latestCompletedAtUtc === undefined
        ? undefined
        : toDateString(raw.latestCompletedAtUtc, "2026-05-21T10:00:00.000Z"),
    source: toString(raw.source, "unknown")
  };
}

function adaptOperationMetadata(
  raw: BackendBillingOperationMetadata,
  requestedTenantId: string,
  requestedOperationId: string
): OwnerBillingOperationMetadata {
  return {
    operationId: toString(raw.operationId, requestedOperationId),
    tenantId: toString(raw.tenantId, requestedTenantId),
    metadataJson: toString(raw.metadataJson, "{}"),
    source: toString(raw.source, "unknown")
  };
}

function adaptRefundLedgerDetail(
  raw: BackendBillingRefundLedger,
  requestedTenantId: string,
  requestedRefundLedgerId: string
): OwnerBillingRefundLedger {
  const tenantId = toString(raw.tenantId, requestedTenantId);

  return {
    refundLedgerId: toString(raw.refundLedgerId, requestedRefundLedgerId),
    tenantId,
    operationId: toString(raw.operationId, `${tenantId}-refund-operation`),
    invoiceId: toString(raw.invoiceId, `${tenantId}-invoice`),
    requestedAmount:
      raw.requestedAmount === null || raw.requestedAmount === undefined
        ? undefined
        : toNumber(raw.requestedAmount),
    status: toString(raw.status, "requested"),
    requestedBy: toString(raw.requestedBy, "Owner Admin"),
    reason: toString(raw.reason, "Refund request"),
    providerReference:
      raw.providerReference === null || raw.providerReference === undefined
        ? undefined
        : toString(raw.providerReference, ""),
    createdAtUtc: toDateString(raw.createdAtUtc, "2026-05-21T10:00:00.000Z"),
    updatedAtUtc: toDateString(raw.updatedAtUtc, "2026-05-21T10:00:00.000Z")
  };
}

function adaptRefundLedgerSummary(
  raw: BackendBillingRefundLedgerSummary,
  requestedTenantId: string
): OwnerBillingRefundLedgerSummary {
  const tenantId = toString(raw.tenantId, requestedTenantId);
  return {
    tenantId,
    total: toNumber(raw.total),
    requested: toNumber(raw.requested),
    processing: toNumber(raw.processing),
    settled: toNumber(raw.settled),
    failed: toNumber(raw.failed),
    cancelled: toNumber(raw.cancelled),
    requestedAmountTotal: toNumber(raw.requestedAmountTotal),
    settledAmountTotal: toNumber(raw.settledAmountTotal),
    failedAmountTotal: toNumber(raw.failedAmountTotal),
    oldestRequestedAtUtc:
      raw.oldestRequestedAtUtc === null || raw.oldestRequestedAtUtc === undefined
        ? undefined
        : toDateString(raw.oldestRequestedAtUtc, "2026-05-21T10:00:00.000Z"),
    latestFailedAtUtc:
      raw.latestFailedAtUtc === null || raw.latestFailedAtUtc === undefined
        ? undefined
        : toDateString(raw.latestFailedAtUtc, "2026-05-21T10:00:00.000Z"),
    latestSettledAtUtc:
      raw.latestSettledAtUtc === null || raw.latestSettledAtUtc === undefined
        ? undefined
        : toDateString(raw.latestSettledAtUtc, "2026-05-21T10:00:00.000Z"),
    source: toString(raw.source, "unknown")
  };
}

function adaptRefundProviderOutboxList(
  raw: BackendBillingRefundProviderOutboxList,
  requestedTenantId: string
): OwnerBillingRefundProviderOutboxList {
  const tenantId = toString(raw.tenantId, requestedTenantId);
  return {
    tenantId,
    items: Array.isArray(raw.items)
      ? raw.items.map((item, index): OwnerBillingRefundProviderOutbox => ({
          outboxId: toString(item.outboxId, `${tenantId}-refund-provider-outbox-${index + 1}`),
          tenantId: toString(item.tenantId, tenantId),
          operationId: toString(item.operationId, `${tenantId}-refund-operation-${index + 1}`),
          refundLedgerId: toString(item.refundLedgerId, `${tenantId}-refund-ledger-${index + 1}`),
          invoiceId: toString(item.invoiceId, `${tenantId}-invoice-${index + 1}`),
          status: toString(item.status, "queued-provider-free"),
          providerReference:
            item.providerReference === null || item.providerReference === undefined
              ? undefined
              : toString(item.providerReference, ""),
          attemptCount: toNumber(item.attemptCount),
          nextAttemptAtUtc:
            item.nextAttemptAtUtc === null || item.nextAttemptAtUtc === undefined
              ? undefined
              : toDateString(item.nextAttemptAtUtc, "2026-05-21T10:00:00.000Z"),
          lastError:
            item.lastError === null || item.lastError === undefined
              ? undefined
              : toString(item.lastError, ""),
          createdAtUtc: toDateString(item.createdAtUtc, "2026-05-21T10:00:00.000Z"),
          updatedAtUtc: toDateString(item.updatedAtUtc, "2026-05-21T10:00:00.000Z")
        }))
      : []
  };
}

function adaptRefundProviderOutboxSummary(
  raw: BackendBillingRefundProviderOutboxSummary,
  requestedTenantId: string
): OwnerBillingRefundProviderOutboxSummary {
  const tenantId = toString(raw.tenantId, requestedTenantId);
  return {
    tenantId,
    total: toNumber(raw.total),
    queuedProviderFree: toNumber(raw.queuedProviderFree),
    claimed: toNumber(raw.claimed),
    failed: toNumber(raw.failed),
    sent: toNumber(raw.sent),
    cancelled: toNumber(raw.cancelled),
    oldestQueuedAtUtc:
      raw.oldestQueuedAtUtc === null || raw.oldestQueuedAtUtc === undefined
        ? undefined
        : toDateString(raw.oldestQueuedAtUtc, "2026-05-21T10:00:00.000Z"),
    latestFailedAtUtc:
      raw.latestFailedAtUtc === null || raw.latestFailedAtUtc === undefined
        ? undefined
        : toDateString(raw.latestFailedAtUtc, "2026-05-21T10:00:00.000Z"),
    source: toString(raw.source, "unknown")
  };
}

function adaptRefundProviderOutboxDetail(
  raw: BackendBillingRefundProviderOutboxDetail,
  requestedTenantId: string,
  requestedOutboxId: string
): OwnerBillingRefundProviderOutboxDetail {
  const tenantId = toString(raw.tenantId, requestedTenantId);

  return {
    tenantId,
    outboxId: toString(raw.outboxId, requestedOutboxId),
    operationId: toString(raw.operationId, `${tenantId}-refund-operation`),
    refundLedgerId: toString(raw.refundLedgerId, `${tenantId}-refund-ledger`),
    invoiceId: toString(raw.invoiceId, `${tenantId}-invoice`),
    status: toString(raw.status, "queued-provider-free"),
    providerReference:
      raw.providerReference === null || raw.providerReference === undefined
        ? undefined
        : toString(raw.providerReference, ""),
    attemptCount: toNumber(raw.attemptCount),
    nextAttemptAtUtc:
      raw.nextAttemptAtUtc === null || raw.nextAttemptAtUtc === undefined
        ? undefined
        : toDateString(raw.nextAttemptAtUtc, "2026-05-21T10:00:00.000Z"),
    lastError:
      raw.lastError === null || raw.lastError === undefined
        ? undefined
        : toString(raw.lastError, ""),
    providerPayloadJson: toString(raw.providerPayloadJson, "{}"),
    createdAtUtc: toDateString(raw.createdAtUtc, "2026-05-21T10:00:00.000Z"),
    updatedAtUtc: toDateString(raw.updatedAtUtc, "2026-05-21T10:00:00.000Z")
  };
}

export function createOwnerBillingClient(options: OwnerBillingClientOptions): OwnerBillingClient {
  const http = createOwnerHttpClient(options);

  return {
    async getTenantBillingDetail(tenantId, query) {
      const params = new URLSearchParams();
      if (query?.invoiceStatus) {
        params.set("invoiceStatus", query.invoiceStatus);
      }
      if (query?.invoiceDueState) {
        params.set("invoiceDueState", query.invoiceDueState);
      }
      if (query?.invoiceIssuedWindow) {
        params.set("invoiceIssuedWindow", query.invoiceIssuedWindow);
      }
      if (query?.invoiceAmountBand) {
        params.set("invoiceAmountBand", query.invoiceAmountBand);
      }
      if (query?.paymentStatus) {
        params.set("paymentStatus", query.paymentStatus);
      }
      if (query?.paymentMethod) {
        params.set("paymentMethod", query.paymentMethod);
      }
      if (query?.paymentWindow) {
        params.set("paymentWindow", query.paymentWindow);
      }
      if (query?.paymentAmountBand) {
        params.set("paymentAmountBand", query.paymentAmountBand);
      }
      if (query?.planChangeToPlan) {
        params.set("planChangeToPlan", query.planChangeToPlan);
      }
      if (query?.planChangeFromPlan) {
        params.set("planChangeFromPlan", query.planChangeFromPlan);
      }
      if (query?.planChangeReason) {
        params.set("planChangeReason", query.planChangeReason);
      }
      if (query?.planChangeDirection) {
        params.set("planChangeDirection", query.planChangeDirection);
      }
      if (query?.planChangeWindow) {
        params.set("planChangeWindow", query.planChangeWindow);
      }
      if (query?.usageMetric) {
        params.set("usageMetric", query.usageMetric);
      }
      if (query?.usageLimitState) {
        params.set("usageLimitState", query.usageLimitState);
      }
      if (query?.usageUnit) {
        params.set("usageUnit", query.usageUnit);
      }
      const search = params.toString();
      const suffix = search.length > 0 ? `?${search}` : "";
      const raw = await http.request<BackendTenantBillingDetail>(`/api/owner/tenants/${tenantId}/billing${suffix}`);
      return adaptTenantBillingDetail(raw, tenantId);
    },
    async getTenantBillingInvoiceDetail(tenantId, invoiceId) {
      const raw = await http.request<BackendBillingInvoice>(
        `/api/owner/tenants/${tenantId}/billing/invoices/${invoiceId}`
      );
      return adaptInvoiceDetail(raw, tenantId, invoiceId);
    },
    async getTenantBillingPaymentDetail(tenantId, paymentId) {
      const raw = await http.request<BackendBillingPaymentDetail>(
        `/api/owner/tenants/${tenantId}/billing/payments/${paymentId}`
      );
      return adaptPaymentDetail(raw, tenantId, paymentId);
    },
    async getTenantBillingPlanChangeDetail(tenantId, planChangeId) {
      const raw = await http.request<BackendBillingPlanChange>(
        `/api/owner/tenants/${tenantId}/billing/plan-changes/${planChangeId}`
      );
      return adaptPlanChangeDetail(raw, tenantId, planChangeId);
    },
    async getTenantBillingUsageDetail(tenantId, usageId) {
      const raw = await http.request<BackendBillingUsageMetric>(
        `/api/owner/tenants/${tenantId}/billing/usage/${usageId}`
      );
      return adaptUsageDetail(raw, tenantId, usageId);
    },
    requestInvoiceExport(tenantId, request) {
      return http.request<OwnerBillingOperation>(`/api/owner/tenants/${tenantId}/billing/export-requests`, {
        method: "POST",
        body: request
      });
    },
    requestPaymentReminder(tenantId, request) {
      return http.request<OwnerBillingOperation>(`/api/owner/tenants/${tenantId}/billing/reminder-requests`, {
        method: "POST",
        body: request
      });
    },
    requestRefund(tenantId, request) {
      return http.request<OwnerBillingOperation>(`/api/owner/tenants/${tenantId}/billing/refund-requests`, {
        method: "POST",
        body: request
      });
    },
    requestPlanChange(tenantId, request) {
      return http.request<OwnerBillingOperation>(`/api/owner/tenants/${tenantId}/billing/plan-change-requests`, {
        method: "POST",
        body: request
      });
    },
    requestSuspensionReview(tenantId, request) {
      return http.request<OwnerBillingOperation>(`/api/owner/tenants/${tenantId}/billing/suspension-requests`, {
        method: "POST",
        body: request
      });
    },
    listBillingOperations(tenantId, query) {
      const params = new URLSearchParams();
      if (query?.limit !== undefined) {
        params.set("limit", String(query.limit));
      }
      if (query?.status) {
        params.set("status", query.status);
      }
      if (query?.operationType) {
        params.set("operationType", query.operationType);
      }
      const search = params.toString();
      const suffix = search.length > 0 ? `?${search}` : "";
      return http.request<OwnerBillingOperationList>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests${suffix}`
      );
    },
    async getBillingOperationSummary(tenantId) {
      const raw = await http.request<BackendBillingOperationSummary>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests/summary`
      );
      return adaptOperationSummary(raw, tenantId);
    },
    getBillingOperationDetail(tenantId, operationId) {
      return http.request<OwnerBillingOperation>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests/${operationId}`
      );
    },
    async getBillingOperationMetadata(tenantId, operationId) {
      const raw = await http.request<BackendBillingOperationMetadata>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests/${operationId}/metadata`
      );
      return adaptOperationMetadata(raw, tenantId, operationId);
    },
    cancelBillingOperation(tenantId, operationId, request) {
      return http.request<OwnerBillingOperation>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests/${operationId}/cancel`,
        {
          method: "POST",
          body: request
        }
      );
    },
    retryBillingOperation(tenantId, operationId, request) {
      return http.request<OwnerBillingOperation>(
        `/api/owner/tenants/${tenantId}/billing/operation-requests/${operationId}/retry`,
        {
          method: "POST",
          body: request
        }
      );
    },
    async listRefundLedger(tenantId, query) {
      const params = new URLSearchParams();
      params.set("limit", String(query?.limit ?? 10));
      if (query?.status) {
        params.set("status", query.status);
      }
      const raw = await http.request<BackendBillingRefundLedgerList>(
        `/api/owner/tenants/${tenantId}/billing/refund-ledger?${params.toString()}`
      );
      return adaptRefundLedgerList(raw, tenantId);
    },
    async getRefundLedgerSummary(tenantId) {
      const raw = await http.request<BackendBillingRefundLedgerSummary>(
        `/api/owner/tenants/${tenantId}/billing/refund-ledger/summary`
      );
      return adaptRefundLedgerSummary(raw, tenantId);
    },
    async getRefundLedgerDetail(tenantId, refundLedgerId) {
      const raw = await http.request<BackendBillingRefundLedger>(
        `/api/owner/tenants/${tenantId}/billing/refund-ledger/${refundLedgerId}`
      );
      return adaptRefundLedgerDetail(raw, tenantId, refundLedgerId);
    },
    async listRefundProviderOutbox(tenantId, query) {
      const params = new URLSearchParams();
      params.set("limit", String(query?.limit ?? 10));
      if (query?.status) {
        params.set("status", query.status);
      }
      const raw = await http.request<BackendBillingRefundProviderOutboxList>(
        `/api/owner/tenants/${tenantId}/billing/refund-provider-outbox?${params.toString()}`
      );
      return adaptRefundProviderOutboxList(raw, tenantId);
    },
    async getRefundProviderOutboxSummary(tenantId) {
      const raw = await http.request<BackendBillingRefundProviderOutboxSummary>(
        `/api/owner/tenants/${tenantId}/billing/refund-provider-outbox/summary`
      );
      return adaptRefundProviderOutboxSummary(raw, tenantId);
    },
    async getRefundProviderOutboxDetail(tenantId, outboxId) {
      const raw = await http.request<BackendBillingRefundProviderOutboxDetail>(
        `/api/owner/tenants/${tenantId}/billing/refund-provider-outbox/${outboxId}`
      );
      return adaptRefundProviderOutboxDetail(raw, tenantId, outboxId);
    },
    async retryRefundProviderOutbox(tenantId, outboxId, request) {
      const raw = await http.request<BackendBillingRefundProviderOutboxDetail>(
        `/api/owner/tenants/${tenantId}/billing/refund-provider-outbox/${outboxId}/retry`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptRefundProviderOutboxDetail(raw, tenantId, outboxId);
    },
    async cancelRefundProviderOutbox(tenantId, outboxId, request) {
      const raw = await http.request<BackendBillingRefundProviderOutboxDetail>(
        `/api/owner/tenants/${tenantId}/billing/refund-provider-outbox/${outboxId}/cancel`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptRefundProviderOutboxDetail(raw, tenantId, outboxId);
    }
  };
}
