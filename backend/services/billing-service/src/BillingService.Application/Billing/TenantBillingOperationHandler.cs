using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.Billing;

/// <summary>
/// Handler ghi va doc operation-intent billing cua Owner Admin.
/// </summary>
public sealed class TenantBillingOperationHandler
{
    private const string ExportOperation = "export";
    private const string ReminderOperation = "reminder";
    private const string PlanChangeOperation = "plan-change";
    private const string SuspensionReviewOperation = "suspension-review";
    private const string RefundOperation = "refund";
    private static readonly HashSet<string> OperationTypes = new(StringComparer.Ordinal)
    {
        ExportOperation,
        ReminderOperation,
        RefundOperation,
        PlanChangeOperation,
        SuspensionReviewOperation
    };
    private static readonly HashSet<string> OperationStatuses = new(StringComparer.Ordinal)
    {
        "queued",
        "processing",
        "completed",
        "failed",
        "cancelled"
    };
    private static readonly HashSet<string> CancellableOperationStatuses = new(StringComparer.Ordinal)
    {
        "queued",
        "failed"
    };
    private static readonly HashSet<string> RetryableOperationStatuses = new(StringComparer.Ordinal)
    {
        "failed",
        "cancelled"
    };
    private static readonly HashSet<string> RetryableRefundProviderOutboxStatuses = new(StringComparer.Ordinal)
    {
        "failed",
        "cancelled"
    };
    private static readonly HashSet<string> RefundLedgerStatuses = new(StringComparer.Ordinal)
    {
        "requested",
        "processing",
        "settled",
        "failed",
        "cancelled"
    };
    private static readonly HashSet<string> CancellableRefundProviderOutboxStatuses = new(StringComparer.Ordinal)
    {
        "queued-provider-free",
        "failed"
    };
    private static readonly HashSet<string> RefundProviderOutboxStatuses = new(StringComparer.Ordinal)
    {
        "queued-provider-free",
        "claimed",
        "failed",
        "sent",
        "cancelled"
    };

    private readonly ITenantBillingOperationRequestRepository _repository;

    /// <summary>
    /// Khoi tao handler voi repository operation-intent.
    /// </summary>
    /// <param name="repository">Repository ghi/doc operation-intent billing.</param>
    public TenantBillingOperationHandler(ITenantBillingOperationRequestRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Tao export operation intent cho mot invoice.
    /// </summary>
    public Task<Result<TenantBillingOperationResponse>> RequestExportAsync(
        Guid tenantId,
        TenantBillingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, ExportOperation, request, requireInvoice: true, requireTargetPlan: false, cancellationToken);
    }

    /// <summary>
    /// Tao reminder operation intent cho mot invoice.
    /// </summary>
    public Task<Result<TenantBillingOperationResponse>> RequestReminderAsync(
        Guid tenantId,
        TenantBillingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, ReminderOperation, request, requireInvoice: true, requireTargetPlan: false, cancellationToken);
    }

    /// <summary>
    /// Tao refund operation intent cho mot invoice, chua goi payment provider reversal.
    /// </summary>
    public Task<Result<TenantBillingOperationResponse>> RequestRefundAsync(
        Guid tenantId,
        TenantBillingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, RefundOperation, request, requireInvoice: true, requireTargetPlan: false, cancellationToken);
    }

    /// <summary>
    /// Tao plan-change operation intent.
    /// </summary>
    public Task<Result<TenantBillingOperationResponse>> RequestPlanChangeAsync(
        Guid tenantId,
        TenantBillingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, PlanChangeOperation, request, requireInvoice: false, requireTargetPlan: true, cancellationToken);
    }

    /// <summary>
    /// Tao suspension review operation intent.
    /// </summary>
    public Task<Result<TenantBillingOperationResponse>> RequestSuspensionReviewAsync(
        Guid tenantId,
        TenantBillingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, SuspensionReviewOperation, request, requireInvoice: false, requireTargetPlan: false, cancellationToken);
    }

    /// <summary>
    /// Doc operation-intent billing cua mot tenant.
    /// </summary>
    public async Task<Result<TenantBillingOperationListResponse>> ListOperationRequestsAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? operationType,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationListResponse>.Failure(tenantError);
        }

        var normalizedStatus = NormalizeOptional(status);
        var normalizedOperationType = NormalizeOptional(operationType);
        if (normalizedStatus is not null && !OperationStatuses.Contains(normalizedStatus))
        {
            validationErrors["status"] = ["Unsupported billing operation status."];
        }

        if (normalizedOperationType is not null && !OperationTypes.Contains(normalizedOperationType))
        {
            validationErrors["operationType"] = ["Unsupported billing operation type."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationListResponse>.Failure(Validation(validationErrors));
        }

        var rowLimit = Math.Clamp(limit.GetValueOrDefault(20), 1, 50);
        var rows = await _repository.ListAsync(
            tenantId,
            rowLimit,
            normalizedStatus,
            normalizedOperationType,
            cancellationToken);
        return Result<TenantBillingOperationListResponse>.Success(new TenantBillingOperationListResponse(tenantId, rows));
    }

    /// <summary>
    /// Doc chi tiet operation-intent billing trong tenant scope.
    /// </summary>
    public async Task<Result<TenantBillingOperationResponse>> GetOperationRequestAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationResponse>.Failure(tenantError);
        }

        if (operationId == Guid.Empty)
        {
            validationErrors["operationId"] = ["Operation id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(validationErrors));
        }

        var detail = await _repository.GetAsync(tenantId, operationId, cancellationToken);
        return detail is null
            ? Result<TenantBillingOperationResponse>.Failure(NotFound("Billing operation intent was not found for this tenant."))
            : Result<TenantBillingOperationResponse>.Success(detail);
    }

    /// <summary>
    /// Doc metadata JSON cua operation-intent billing trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can doc metadata.</param>
    /// <param name="operationId">Dinh danh operation intent can doc metadata.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Ket qua chua metadata JSON an toan neu operation intent ton tai trong tenant scope.</returns>
    public async Task<Result<TenantBillingOperationMetadataResponse>> GetOperationMetadataAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationMetadataResponse>.Failure(tenantError);
        }

        if (operationId == Guid.Empty)
        {
            validationErrors["operationId"] = ["Operation id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationMetadataResponse>.Failure(Validation(validationErrors));
        }

        var metadata = await _repository.GetMetadataAsync(tenantId, operationId, cancellationToken);
        return metadata is null
            ? Result<TenantBillingOperationMetadataResponse>.Failure(NotFound("Billing operation intent metadata was not found for this tenant."))
            : Result<TenantBillingOperationMetadataResponse>.Success(metadata);
    }

    /// <summary>
    /// Huy operation-intent billing non-refund khi operation chua duoc provider/worker xu ly.
    /// </summary>
    public async Task<Result<TenantBillingOperationResponse>> CancelOperationRequestAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationCancelRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationResponse>.Failure(tenantError);
        }

        if (operationId == Guid.Empty)
        {
            validationErrors["operationId"] = ["Operation id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Cancel operation request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for billing operation cancel."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for billing operation cancel."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(validationErrors));
        }

        var current = await _repository.GetAsync(tenantId, operationId, cancellationToken);
        if (current is null)
        {
            return Result<TenantBillingOperationResponse>.Failure(NotFound("Billing operation intent was not found for this tenant."));
        }

        if (string.Equals(current.OperationType, RefundOperation, StringComparison.Ordinal))
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["operationType"] = ["Refund operations must be cancelled through refund provider outbox workflow."]
            }));
        }

        if (!CancellableOperationStatuses.Contains(current.Status))
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["status"] = [$"Billing operation status '{current.Status}' cannot be cancelled."]
            }));
        }

        var cancelled = await _repository.CancelOperationAsync(
            tenantId,
            operationId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return cancelled is null
            ? Result<TenantBillingOperationResponse>.Failure(NotFound("Billing operation intent was not found for this tenant."))
            : Result<TenantBillingOperationResponse>.Success(cancelled);
    }

    /// <summary>
    /// Dua operation-intent billing non-refund failed/cancelled ve queue provider-free.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can retry.</param>
    /// <param name="operationId">Dinh danh operation intent can retry.</param>
    /// <param name="request">Payload ly do va actor retry operation intent.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Ket qua chua operation intent sau khi dua ve queued.</returns>
    public async Task<Result<TenantBillingOperationResponse>> RetryOperationRequestAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationRetryRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationResponse>.Failure(tenantError);
        }

        if (operationId == Guid.Empty)
        {
            validationErrors["operationId"] = ["Operation id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Retry operation request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for billing operation retry."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for billing operation retry."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(validationErrors));
        }

        var current = await _repository.GetAsync(tenantId, operationId, cancellationToken);
        if (current is null)
        {
            return Result<TenantBillingOperationResponse>.Failure(NotFound("Billing operation intent was not found for this tenant."));
        }

        if (string.Equals(current.OperationType, RefundOperation, StringComparison.Ordinal))
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["operationType"] = ["Refund operations must be retried through refund provider outbox workflow."]
            }));
        }

        if (!RetryableOperationStatuses.Contains(current.Status))
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["status"] = [$"Billing operation status '{current.Status}' cannot be retried."]
            }));
        }

        var retried = await _repository.RetryOperationAsync(
            tenantId,
            operationId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return retried is null
            ? Result<TenantBillingOperationResponse>.Failure(NotFound("Billing operation intent was not found for this tenant."))
            : Result<TenantBillingOperationResponse>.Success(retried);
    }

    /// <summary>
    /// Tong hop operation-intent billing cua mot tenant theo trang thai.
    /// </summary>
    public async Task<Result<TenantBillingOperationSummaryResponse>> GetOperationSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationSummaryResponse>.Failure(tenantError);
        }

        var summary = await _repository.GetSummaryAsync(tenantId, cancellationToken);
        return Result<TenantBillingOperationSummaryResponse>.Success(summary);
    }

    /// <summary>
    /// Doc refund ledger provider-free cua mot tenant.
    /// </summary>
    public async Task<Result<TenantBillingRefundLedgerListResponse>> ListRefundLedgerAsync(
        Guid tenantId,
        int? limit,
        string? status,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundLedgerListResponse>.Failure(tenantError);
        }

        var normalizedStatus = NormalizeOptional(status);
        if (normalizedStatus is not null && !RefundLedgerStatuses.Contains(normalizedStatus))
        {
            validationErrors["status"] = ["Unsupported billing refund ledger status."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingRefundLedgerListResponse>.Failure(Validation(validationErrors));
        }

        var rowLimit = Math.Clamp(limit.GetValueOrDefault(20), 1, 50);
        var rows = await _repository.ListRefundLedgerAsync(tenantId, rowLimit, normalizedStatus, cancellationToken);
        return Result<TenantBillingRefundLedgerListResponse>.Success(new TenantBillingRefundLedgerListResponse(tenantId, rows));
    }

    /// <summary>
    /// Tong hop refund ledger provider-free cua mot tenant theo trang thai settlement.
    /// </summary>
    public async Task<Result<TenantBillingRefundLedgerSummaryResponse>> GetRefundLedgerSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundLedgerSummaryResponse>.Failure(tenantError);
        }

        var summary = await _repository.GetRefundLedgerSummaryAsync(tenantId, cancellationToken);
        return Result<TenantBillingRefundLedgerSummaryResponse>.Success(summary);
    }

    /// <summary>
    /// Doc chi tiet refund ledger provider-free trong tenant scope.
    /// </summary>
    public async Task<Result<TenantBillingRefundLedgerResponse>> GetRefundLedgerAsync(
        Guid tenantId,
        Guid refundLedgerId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundLedgerResponse>.Failure(tenantError);
        }

        if (refundLedgerId == Guid.Empty)
        {
            validationErrors["refundLedgerId"] = ["Refund ledger id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingRefundLedgerResponse>.Failure(Validation(validationErrors));
        }

        var detail = await _repository.GetRefundLedgerAsync(tenantId, refundLedgerId, cancellationToken);
        return detail is null
            ? Result<TenantBillingRefundLedgerResponse>.Failure(NotFound("Refund ledger was not found for this tenant."))
            : Result<TenantBillingRefundLedgerResponse>.Success(detail);
    }

    /// <summary>
    /// Doc refund provider outbox provider-free cua mot tenant.
    /// </summary>
    public async Task<Result<TenantBillingRefundProviderOutboxListResponse>> ListRefundProviderOutboxAsync(
        Guid tenantId,
        int? limit,
        string? status,
        CancellationToken cancellationToken)
    {
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundProviderOutboxListResponse>.Failure(tenantError);
        }

        if (!string.IsNullOrWhiteSpace(status) && !RefundProviderOutboxStatuses.Contains(status))
        {
            return Result<TenantBillingRefundProviderOutboxListResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["status"] = [$"Refund provider outbox status '{status}' is not supported."]
            }));
        }

        var rowLimit = Math.Clamp(limit.GetValueOrDefault(20), 1, 50);
        var rows = await _repository.ListRefundProviderOutboxAsync(tenantId, rowLimit, status, cancellationToken);
        return Result<TenantBillingRefundProviderOutboxListResponse>.Success(new TenantBillingRefundProviderOutboxListResponse(tenantId, rows));
    }

    /// <summary>
    /// Tong hop refund provider outbox provider-free cua mot tenant theo trang thai worker.
    /// </summary>
    public async Task<Result<TenantBillingRefundProviderOutboxSummaryResponse>> GetRefundProviderOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundProviderOutboxSummaryResponse>.Failure(tenantError);
        }

        var summary = await _repository.GetRefundProviderOutboxSummaryAsync(tenantId, cancellationToken);
        return Result<TenantBillingRefundProviderOutboxSummaryResponse>.Success(summary);
    }

    /// <summary>
    /// Doc chi tiet refund provider outbox provider-free trong tenant scope.
    /// </summary>
    public async Task<Result<TenantBillingRefundProviderOutboxDetailResponse>> GetRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(tenantError);
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Refund provider outbox id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(Validation(validationErrors));
        }

        var detail = await _repository.GetRefundProviderOutboxAsync(tenantId, outboxId, cancellationToken);
        return detail is null
            ? Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(NotFound("Refund provider outbox was not found for this tenant."))
            : Result<TenantBillingRefundProviderOutboxDetailResponse>.Success(detail);
    }

    /// <summary>
    /// Dua refund provider outbox loi ve queue provider-free de worker sau nay co the thu lai.
    /// </summary>
    public async Task<Result<TenantBillingRefundProviderOutboxDetailResponse>> RetryRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxRetryRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(tenantError);
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Refund provider outbox id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Refund provider outbox retry request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for refund provider outbox retry."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for refund provider outbox retry."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(Validation(validationErrors));
        }

        var current = await _repository.GetRefundProviderOutboxAsync(tenantId, outboxId, cancellationToken);
        if (current is null)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(NotFound("Refund provider outbox was not found for this tenant."));
        }

        if (!RetryableRefundProviderOutboxStatuses.Contains(current.Status))
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["status"] = [$"Refund provider outbox status '{current.Status}' cannot be retried."]
            }));
        }

        var retried = await _repository.RetryRefundProviderOutboxAsync(
            tenantId,
            outboxId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return retried is null
            ? Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(NotFound("Refund provider outbox was not found for this tenant."))
            : Result<TenantBillingRefundProviderOutboxDetailResponse>.Success(retried);
    }

    /// <summary>
    /// Huy refund provider outbox chua gui provider de worker sau nay khong claim row nay.
    /// </summary>
    public async Task<Result<TenantBillingRefundProviderOutboxDetailResponse>> CancelRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxCancelRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(tenantError);
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Refund provider outbox id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Refund provider outbox cancel request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for refund provider outbox cancel."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for refund provider outbox cancel."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(Validation(validationErrors));
        }

        var current = await _repository.GetRefundProviderOutboxAsync(tenantId, outboxId, cancellationToken);
        if (current is null)
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(NotFound("Refund provider outbox was not found for this tenant."));
        }

        if (!CancellableRefundProviderOutboxStatuses.Contains(current.Status))
        {
            return Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(Validation(new Dictionary<string, string[]>
            {
                ["status"] = [$"Refund provider outbox status '{current.Status}' cannot be cancelled."]
            }));
        }

        var cancelled = await _repository.CancelRefundProviderOutboxAsync(
            tenantId,
            outboxId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return cancelled is null
            ? Result<TenantBillingRefundProviderOutboxDetailResponse>.Failure(NotFound("Refund provider outbox was not found for this tenant."))
            : Result<TenantBillingRefundProviderOutboxDetailResponse>.Success(cancelled);
    }

    private async Task<Result<TenantBillingOperationResponse>> CreateAsync(
        Guid tenantId,
        string operationType,
        TenantBillingOperationRequest request,
        bool requireInvoice,
        bool requireTargetPlan,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantBillingOperationResponse>.Failure(tenantError);
        }

        if (request is null)
        {
            validationErrors["request"] = ["Billing operation request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for billing operation intent."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for billing operation intent."];
            }

            if (requireInvoice && (request.InvoiceId is null || request.InvoiceId == Guid.Empty))
            {
                validationErrors["invoiceId"] = ["Invoice id is required for this billing operation."];
            }

            if (requireTargetPlan && string.IsNullOrWhiteSpace(request.TargetPlanCode))
            {
                validationErrors["targetPlanCode"] = ["Target plan code is required for plan change operation."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantBillingOperationResponse>.Failure(Validation(validationErrors));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var operation = new TenantBillingOperationCreateModel(
            tenantId,
            operationType,
            request!.InvoiceId,
            NormalizeOptional(request.TargetPlanCode),
            request.RequestedBy.Trim(),
            request.Reason.Trim());

        var response = await _repository.CreateAsync(operation, cancellationToken);
        return Result<TenantBillingOperationResponse>.Success(response);
    }

    private static Error? ValidateTenantId(Guid tenantId)
    {
        return tenantId == Guid.Empty
            ? Validation(new Dictionary<string, string[]>
            {
                ["tenantId"] = ["Tenant id must be a non-empty GUID."]
            })
            : null;
    }

    private static Error Validation(Dictionary<string, string[]> details)
    {
        return new Error(
            "billing.validation",
            "Billing operation request is invalid.",
            details);
    }

    private static Error NotFound(string message)
    {
        return new Error("billing.not_found", message);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
