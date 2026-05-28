import type { TenantPlanCode } from "./tenant";

export type OwnerBillingInvoiceStatus = "Paid" | "Pending" | "Overdue" | "Failed";

export type OwnerBillingPaymentStatus = "Succeeded" | "Pending" | "Failed";

export type OwnerBillingInvoice = {
  id: string;
  invoiceNumber: string;
  period: string;
  amount: number;
  dueDate: string;
  status: OwnerBillingInvoiceStatus;
};

export type OwnerBillingInvoiceDetail = {
  invoiceId: string;
  tenantId: string;
  invoiceNumber: string;
  issuedDate: string;
  dueDate: string;
  amount: number;
  status: OwnerBillingInvoiceStatus;
  source: string;
};

export type OwnerBillingPayment = {
  id: string;
  date: string;
  amount: number;
  method: string;
  status: OwnerBillingPaymentStatus;
  receipt: string;
};

export type OwnerBillingPaymentDetail = {
  paymentId: string;
  tenantId: string;
  paidAt: string;
  amount: number;
  method: string;
  status: OwnerBillingPaymentStatus;
  receiptReference: string;
  source: string;
};

export type OwnerBillingPlanChange = {
  id: string;
  date: string;
  fromPlan: string;
  toPlan: string;
  actor: string;
};

export type OwnerBillingPlanChangeDetail = {
  planChangeId: string;
  tenantId: string;
  changedAt: string;
  fromPlanCode?: string;
  toPlanCode: string;
  reason: string;
  source: string;
};

export type OwnerBillingUsageMetric = {
  id: string;
  label: string;
  value: string;
  helper: string;
};

export type OwnerBillingUsageDetail = {
  usageId: string;
  tenantId: string;
  metric: string;
  used: number;
  limit?: number;
  unit: string;
  source: string;
};

export type OwnerTenantBillingDetail = {
  tenantId: string;
  planName: string;
  planCode: TenantPlanCode;
  mrr: number;
  outstanding: number;
  nextInvoiceDate: string;
  invoices: OwnerBillingInvoice[];
  payments: OwnerBillingPayment[];
  planChanges: OwnerBillingPlanChange[];
  usage: OwnerBillingUsageMetric[];
  source: string;
};

export type OwnerTenantBillingDetailQuery = {
  invoiceStatus?: string;
  invoiceDueState?: string;
  invoiceIssuedWindow?: string;
  invoiceAmountBand?: string;
  paymentStatus?: string;
  paymentMethod?: string;
  paymentWindow?: string;
  paymentAmountBand?: string;
  planChangeToPlan?: string;
  planChangeFromPlan?: string;
  planChangeReason?: string;
  planChangeDirection?: string;
  planChangeWindow?: string;
  usageMetric?: string;
  usageLimitState?: string;
  usageUnit?: string;
};

export type OwnerBillingOperationType = "export" | "reminder" | "refund" | "plan-change" | "suspension-review";

export type OwnerBillingOperationRequest = {
  invoiceId?: string;
  targetPlanCode?: string;
  reason: string;
  requestedBy: string;
};

export type OwnerBillingOperation = {
  operationId: string;
  tenantId: string;
  operationType: OwnerBillingOperationType;
  status: "queued" | "processing" | "completed" | "failed" | "cancelled" | string;
  invoiceId?: string;
  targetPlanCode?: string;
  requestedBy: string;
  reason: string;
  createdAtUtc: string;
};

export type OwnerBillingOperationList = {
  tenantId: string;
  items: OwnerBillingOperation[];
};

export type OwnerBillingOperationListQuery = {
  limit?: number;
  status?: OwnerBillingOperation["status"];
  operationType?: OwnerBillingOperationType;
};

export type OwnerBillingOperationCancelRequest = {
  reason: string;
  requestedBy: string;
};

export type OwnerBillingOperationRetryRequest = {
  reason: string;
  requestedBy: string;
};

export type OwnerBillingOperationMetadata = {
  operationId: string;
  tenantId: string;
  metadataJson: string;
  source: string;
};

export type OwnerBillingOperationSummary = {
  tenantId: string;
  total: number;
  queued: number;
  processing: number;
  completed: number;
  failed: number;
  cancelled: number;
  oldestQueuedAtUtc?: string;
  latestFailedAtUtc?: string;
  latestCompletedAtUtc?: string;
  source: string;
};

export type OwnerBillingRefundLedger = {
  refundLedgerId: string;
  tenantId: string;
  operationId: string;
  invoiceId: string;
  requestedAmount?: number;
  status: "requested" | "processing" | "settled" | "failed" | "cancelled" | string;
  requestedBy: string;
  reason: string;
  providerReference?: string;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type OwnerBillingRefundLedgerList = {
  tenantId: string;
  items: OwnerBillingRefundLedger[];
};

export type OwnerBillingRefundLedgerListQuery = {
  limit?: number;
  status?: OwnerBillingRefundLedger["status"];
};

export type OwnerBillingRefundLedgerSummary = {
  tenantId: string;
  total: number;
  requested: number;
  processing: number;
  settled: number;
  failed: number;
  cancelled: number;
  requestedAmountTotal: number;
  settledAmountTotal: number;
  failedAmountTotal: number;
  oldestRequestedAtUtc?: string;
  latestFailedAtUtc?: string;
  latestSettledAtUtc?: string;
  source: string;
};

export type OwnerBillingRefundProviderOutbox = {
  outboxId: string;
  tenantId: string;
  operationId: string;
  refundLedgerId: string;
  invoiceId: string;
  status: "queued-provider-free" | "claimed" | "sent" | "failed" | "cancelled" | string;
  providerReference?: string;
  attemptCount: number;
  nextAttemptAtUtc?: string;
  lastError?: string;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type OwnerBillingRefundProviderOutboxList = {
  tenantId: string;
  items: OwnerBillingRefundProviderOutbox[];
};

export type OwnerBillingRefundProviderOutboxListQuery = {
  limit?: number;
  status?: OwnerBillingRefundProviderOutbox["status"];
};

export type OwnerBillingRefundProviderOutboxSummary = {
  tenantId: string;
  total: number;
  queuedProviderFree: number;
  claimed: number;
  failed: number;
  sent: number;
  cancelled: number;
  oldestQueuedAtUtc?: string;
  latestFailedAtUtc?: string;
  source: string;
};

export type OwnerBillingRefundProviderOutboxDetail = OwnerBillingRefundProviderOutbox & {
  providerPayloadJson: string;
};

export type OwnerBillingRefundProviderOutboxRetryRequest = {
  reason: string;
  requestedBy: string;
};

export type OwnerBillingRefundProviderOutboxCancelRequest = {
  reason: string;
  requestedBy: string;
};
