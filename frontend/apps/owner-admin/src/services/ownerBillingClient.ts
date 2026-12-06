import { createOwnerBillingClient, type OwnerBillingClient as RealOwnerBillingClient } from "@clinic-saas/api-client";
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
  OwnerBillingUsageDetail,
  OwnerTenantBillingDetail,
  OwnerTenantBillingDetailQuery
} from "@clinic-saas/shared-types";
import { buildOwnerAuthHeaders, ownerApiContext, refreshOwnerAccessToken } from "./ownerApiContext";

export type OwnerBillingClient = {
  getTenantBillingDetail(tenantId: string, query?: OwnerTenantBillingDetailQuery): Promise<OwnerTenantBillingDetail>;
  getTenantBillingInvoiceDetail(tenantId: string, invoiceId: string): Promise<OwnerBillingInvoiceDetail>;
  getTenantBillingPaymentDetail(tenantId: string, paymentId: string): Promise<OwnerBillingPaymentDetail>;
  getTenantBillingPlanChangeDetail(tenantId: string, planChangeId: string): Promise<OwnerBillingPlanChangeDetail>;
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

function createAppOwnerBillingClient(options: {
  baseUrl?: string;
  ownerRole: string;
}): OwnerBillingClient {
  if (options.baseUrl === undefined) {
    return {
      async getTenantBillingDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening tenant billing detail.");
      },
      async getTenantBillingInvoiceDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening billing invoice detail.");
      },
      async getTenantBillingPaymentDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening billing payment receipt.");
      },
      async getTenantBillingPlanChangeDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening billing plan change detail.");
      },
      async getTenantBillingUsageDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening billing usage detail.");
      },
      async requestInvoiceExport() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before creating billing operations.");
      },
      async requestPaymentReminder() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before creating billing operations.");
      },
      async requestRefund() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before creating billing operations.");
      },
      async requestPlanChange() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before creating billing operations.");
      },
      async requestSuspensionReview() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before creating billing operations.");
      },
      async listBillingOperations() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before listing billing operations.");
      },
      async getBillingOperationSummary() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing operation summary.");
      },
      async getBillingOperationDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing operation detail.");
      },
      async getBillingOperationMetadata() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing operation metadata.");
      },
      async cancelBillingOperation() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before cancelling billing operation.");
      },
      async retryBillingOperation() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before retrying billing operation.");
      },
      async listRefundLedger() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before listing billing refund ledger.");
      },
      async getRefundLedgerSummary() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing refund ledger summary.");
      },
      async getRefundLedgerDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing refund ledger detail.");
      },
      async listRefundProviderOutbox() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before listing billing refund provider outbox.");
      },
      async getRefundProviderOutboxSummary() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing refund provider outbox summary.");
      },
      async getRefundProviderOutboxDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before reading billing refund provider outbox detail.");
      },
      async retryRefundProviderOutbox() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before retrying billing refund provider outbox.");
      },
      async cancelRefundProviderOutbox() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before cancelling billing refund provider outbox.");
      }
    };
  }

  const realClient: RealOwnerBillingClient = createOwnerBillingClient({
    baseUrl: options.baseUrl,
    ownerRole: options.ownerRole,
    headers: () => buildOwnerAuthHeaders(),
    refreshAccessToken: () => refreshOwnerAccessToken(options.baseUrl)
  });

  return {
    getTenantBillingDetail(tenantId, query) {
      return realClient.getTenantBillingDetail(tenantId, query);
    },
    getTenantBillingInvoiceDetail(tenantId, invoiceId) {
      return realClient.getTenantBillingInvoiceDetail(tenantId, invoiceId);
    },
    getTenantBillingPaymentDetail(tenantId, paymentId) {
      return realClient.getTenantBillingPaymentDetail(tenantId, paymentId);
    },
    getTenantBillingPlanChangeDetail(tenantId, planChangeId) {
      return realClient.getTenantBillingPlanChangeDetail(tenantId, planChangeId);
    },
    getTenantBillingUsageDetail(tenantId, usageId) {
      return realClient.getTenantBillingUsageDetail(tenantId, usageId);
    },
    requestInvoiceExport(tenantId, request) {
      return realClient.requestInvoiceExport(tenantId, request);
    },
    requestPaymentReminder(tenantId, request) {
      return realClient.requestPaymentReminder(tenantId, request);
    },
    requestRefund(tenantId, request) {
      return realClient.requestRefund(tenantId, request);
    },
    requestPlanChange(tenantId, request) {
      return realClient.requestPlanChange(tenantId, request);
    },
    requestSuspensionReview(tenantId, request) {
      return realClient.requestSuspensionReview(tenantId, request);
    },
    listBillingOperations(tenantId, query) {
      return realClient.listBillingOperations(tenantId, query);
    },
    getBillingOperationSummary(tenantId) {
      return realClient.getBillingOperationSummary(tenantId);
    },
    getBillingOperationDetail(tenantId, operationId) {
      return realClient.getBillingOperationDetail(tenantId, operationId);
    },
    getBillingOperationMetadata(tenantId, operationId) {
      return realClient.getBillingOperationMetadata(tenantId, operationId);
    },
    cancelBillingOperation(tenantId, operationId, request) {
      return realClient.cancelBillingOperation(tenantId, operationId, request);
    },
    retryBillingOperation(tenantId, operationId, request) {
      return realClient.retryBillingOperation(tenantId, operationId, request);
    },
    listRefundLedger(tenantId, query) {
      return realClient.listRefundLedger(tenantId, query);
    },
    getRefundLedgerSummary(tenantId) {
      return realClient.getRefundLedgerSummary(tenantId);
    },
    getRefundLedgerDetail(tenantId, refundLedgerId) {
      return realClient.getRefundLedgerDetail(tenantId, refundLedgerId);
    },
    listRefundProviderOutbox(tenantId, query) {
      return realClient.listRefundProviderOutbox(tenantId, query);
    },
    getRefundProviderOutboxSummary(tenantId) {
      return realClient.getRefundProviderOutboxSummary(tenantId);
    },
    getRefundProviderOutboxDetail(tenantId, outboxId) {
      return realClient.getRefundProviderOutboxDetail(tenantId, outboxId);
    },
    retryRefundProviderOutbox(tenantId, outboxId, request) {
      return realClient.retryRefundProviderOutbox(tenantId, outboxId, request);
    },
    cancelRefundProviderOutbox(tenantId, outboxId, request) {
      return realClient.cancelRefundProviderOutbox(tenantId, outboxId, request);
    }
  };
}

export const ownerBillingClient = createAppOwnerBillingClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  ownerRole: ownerApiContext.ownerRole
});
