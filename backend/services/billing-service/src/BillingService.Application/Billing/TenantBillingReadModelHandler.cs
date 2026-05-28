using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.Billing;

/// <summary>
/// Handler đọc billing read model read-only cho Owner Admin.
/// </summary>
public sealed class TenantBillingReadModelHandler
{
    private static readonly Dictionary<string, string[]> PaymentStatusFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["succeeded"] = ["succeeded", "settled", "paid"],
        ["settled"] = ["succeeded", "settled", "paid"],
        ["paid"] = ["succeeded", "settled", "paid"],
        ["pending"] = ["pending"],
        ["failed"] = ["failed"]
    };

    private static readonly Dictionary<string, string[]> InvoiceStatusFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["paid"] = ["paid", "settled"],
        ["settled"] = ["paid", "settled"],
        ["pending"] = ["pending", "open"],
        ["open"] = ["pending", "open"],
        ["overdue"] = ["overdue"],
        ["failed"] = ["failed"]
    };

    private static readonly HashSet<string> InvoiceDueStateFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "past-due",
        "due-soon",
        "future-due"
    };

    private static readonly HashSet<string> InvoiceIssuedWindowFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "last-30-days",
        "days-31-90",
        "older-than-90-days"
    };

    private static readonly HashSet<string> PaymentWindowFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "last-30-days",
        "days-31-90",
        "older-than-90-days"
    };

    private static readonly HashSet<string> PaymentAmountBandFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "under-1m",
        "1m-5m",
        "over-5m"
    };

    private static readonly HashSet<string> InvoiceAmountBandFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "under-1m",
        "1m-5m",
        "over-5m"
    };

    private static readonly HashSet<string> PlanChangeToPlanFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "starter",
        "growth",
        "premium",
        "enterprise"
    };

    private static readonly HashSet<string> PlanChangeFromPlanFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "initial",
        "starter",
        "growth",
        "premium",
        "enterprise"
    };

    private static readonly HashSet<string> PlanChangeDirectionFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "initial",
        "upgrade",
        "downgrade",
        "same-plan"
    };

    private static readonly HashSet<string> PlanChangeWindowFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "last-30-days",
        "days-31-90",
        "older-than-90-days"
    };

    private static readonly HashSet<string> UsageLimitStateFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "over-limit",
        "within-limit",
        "unlimited"
    };

    private static readonly HashSet<string> UsageUnitFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "users",
        "calls",
        "gb",
        "modules"
    };

    private const int MaxPaymentMethodLength = 64;
    private const int MaxPlanChangeReasonLength = 96;
    private const int MaxUsageMetricLength = 64;

    private readonly ITenantBillingReadModelRepository _repository;

    /// <summary>
    /// Khởi tạo handler với repository đọc read model thuộc Billing Service.
    /// </summary>
    /// <param name="repository">Repository đọc dữ liệu billing đã persist theo tenant.</param>
    public TenantBillingReadModelHandler(ITenantBillingReadModelRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Lay snapshot billing cua mot tenant ma khong truy private schema cua service khac.
    /// </summary>
    /// <param name="tenantId">Tenant can xem billing snapshot.</param>
    /// <param name="paymentStatus">Trạng thái payment tùy chọn để lọc danh sách payment trong snapshot.</param>
    /// <param name="paymentMethod">Phương thức payment tùy chọn để lọc danh sách payment trong snapshot.</param>
    /// <param name="paymentWindow">Khoảng thời gian payment tùy chọn để lọc lịch sử thanh toán trong snapshot.</param>
    /// <param name="paymentAmountBand">Nhóm số tiền payment tùy chọn để lọc lịch sử thanh toán trong snapshot.</param>
    /// <param name="invoiceStatus">Trạng thái invoice tùy chọn để lọc danh sách invoice trong snapshot.</param>
    /// <param name="invoiceDueState">Nhóm ngày đến hạn invoice tùy chọn để lọc danh sách invoice trong snapshot.</param>
    /// <param name="invoiceIssuedWindow">Khoảng thời gian phát hành invoice tùy chọn để lọc danh sách invoice trong snapshot.</param>
    /// <param name="invoiceAmountBand">Nhóm số tiền invoice tùy chọn để lọc danh sách invoice trong snapshot.</param>
    /// <param name="planChangeToPlan">Mã gói đích tùy chọn để lọc lịch sử đổi gói trong snapshot.</param>
    /// <param name="planChangeFromPlan">Mã gói nguồn tùy chọn để lọc lịch sử đổi gói trong snapshot.</param>
    /// <param name="planChangeReason">Lý do đổi gói tùy chọn để lọc lịch sử đổi gói trong snapshot.</param>
    /// <param name="planChangeDirection">Hướng đổi gói tùy chọn để lọc lịch sử đổi gói trong snapshot.</param>
    /// <param name="planChangeWindow">Khoảng thời gian đổi gói tùy chọn để lọc lịch sử đổi gói trong snapshot.</param>
    /// <param name="usageMetric">Metric usage tùy chọn để lọc snapshot usage trong billing read model.</param>
    /// <param name="usageLimitState">Trạng thái so với giới hạn gói tùy chọn để lọc snapshot usage.</param>
    /// <param name="usageUnit">Đơn vị usage tùy chọn để lọc snapshot usage.</param>
    /// <param name="cancellationToken">Token huy request tu API boundary.</param>
    /// <returns>Billing snapshot thanh cong hoac loi validation khi tenant id khong hop le.</returns>
    public async Task<Result<TenantBillingDetailResponse>> GetTenantBillingAsync(
        Guid tenantId,
        string? paymentStatus,
        string? paymentMethod,
        string? paymentWindow,
        string? paymentAmountBand,
        string? invoiceStatus,
        string? invoiceDueState,
        string? invoiceIssuedWindow,
        string? invoiceAmountBand,
        string? planChangeToPlan,
        string? planChangeFromPlan,
        string? planChangeReason,
        string? planChangeDirection,
        string? planChangeWindow,
        string? usageMetric,
        string? usageLimitState,
        string? usageUnit,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        var normalizedPaymentStatuses = NormalizePaymentStatusFilter(paymentStatus, validationErrors);
        var normalizedPaymentMethods = NormalizePaymentMethodFilter(paymentMethod, validationErrors);
        var normalizedPaymentWindows = NormalizePaymentWindowFilter(paymentWindow, validationErrors);
        var normalizedPaymentAmountBands = NormalizePaymentAmountBandFilter(paymentAmountBand, validationErrors);
        var normalizedInvoiceStatuses = NormalizeInvoiceStatusFilter(invoiceStatus, validationErrors);
        var normalizedInvoiceDueStates = NormalizeInvoiceDueStateFilter(invoiceDueState, validationErrors);
        var normalizedInvoiceIssuedWindows = NormalizeInvoiceIssuedWindowFilter(invoiceIssuedWindow, validationErrors);
        var normalizedInvoiceAmountBands = NormalizeInvoiceAmountBandFilter(invoiceAmountBand, validationErrors);
        var normalizedPlanChangeToPlanCodes = NormalizePlanChangeToPlanFilter(planChangeToPlan, validationErrors);
        var normalizedPlanChangeFromPlanCodes = NormalizePlanChangeFromPlanFilter(planChangeFromPlan, validationErrors);
        var normalizedPlanChangeReasons = NormalizePlanChangeReasonFilter(planChangeReason, validationErrors);
        var normalizedPlanChangeDirections = NormalizePlanChangeDirectionFilter(planChangeDirection, validationErrors);
        var normalizedPlanChangeWindows = NormalizePlanChangeWindowFilter(planChangeWindow, validationErrors);
        var normalizedUsageMetrics = NormalizeUsageMetricFilter(usageMetric, validationErrors);
        var normalizedUsageLimitStates = NormalizeUsageLimitStateFilter(usageLimitState, validationErrors);
        var normalizedUsageUnits = NormalizeUsageUnitFilter(usageUnit, validationErrors);
        if (validationErrors.Count > 0)
        {
            var error = new Error(
                "billing.validation",
                "Billing read model request is invalid.",
                validationErrors);
            return Result<TenantBillingDetailResponse>.Failure(error);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = await _repository.GetTenantBillingAsync(
            tenantId,
            normalizedPaymentStatuses,
            normalizedPaymentMethods,
            normalizedPaymentWindows,
            normalizedPaymentAmountBands,
            normalizedInvoiceStatuses,
            normalizedInvoiceDueStates,
            normalizedInvoiceIssuedWindows,
            normalizedInvoiceAmountBands,
            normalizedPlanChangeToPlanCodes,
            normalizedPlanChangeFromPlanCodes,
            normalizedPlanChangeReasons,
            normalizedPlanChangeDirections,
            normalizedPlanChangeWindows,
            normalizedUsageMetrics,
            normalizedUsageLimitStates,
            normalizedUsageUnits,
            cancellationToken);
        if (response is null)
        {
            var error = new Error(
                "billing.not_found",
                "Billing read model was not found for this tenant.",
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["No billing read model row exists for this tenant."]
                });
            return Result<TenantBillingDetailResponse>.Failure(error);
        }

        return Result<TenantBillingDetailResponse>.Success(response);
    }

    private static IReadOnlyCollection<string>? NormalizePaymentStatusFilter(
        string? paymentStatus,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(paymentStatus))
        {
            return null;
        }

        var normalized = paymentStatus.Trim();
        if (PaymentStatusFilters.TryGetValue(normalized, out var statuses))
        {
            return statuses;
        }

        validationErrors["paymentStatus"] = [$"Billing payment status '{paymentStatus}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePaymentMethodFilter(
        string? paymentMethod,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(paymentMethod))
        {
            return null;
        }

        var normalized = paymentMethod.Trim().ToLowerInvariant();
        if (normalized.Length > MaxPaymentMethodLength || normalized.Any(static c =>
            !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')))
        {
            validationErrors["paymentMethod"] = [$"Billing payment method '{paymentMethod}' is not supported."];
            return null;
        }

        return [normalized];
    }

    private static IReadOnlyCollection<string>? NormalizePaymentWindowFilter(
        string? paymentWindow,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(paymentWindow))
        {
            return null;
        }

        var normalized = paymentWindow.Trim().ToLowerInvariant();
        if (PaymentWindowFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["paymentWindow"] = [$"Billing payment window '{paymentWindow}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePaymentAmountBandFilter(
        string? paymentAmountBand,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(paymentAmountBand))
        {
            return null;
        }

        var normalized = paymentAmountBand.Trim().ToLowerInvariant();
        if (PaymentAmountBandFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["paymentAmountBand"] = [$"Billing payment amount band '{paymentAmountBand}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeInvoiceStatusFilter(
        string? invoiceStatus,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(invoiceStatus))
        {
            return null;
        }

        var normalized = invoiceStatus.Trim();
        if (InvoiceStatusFilters.TryGetValue(normalized, out var statuses))
        {
            return statuses;
        }

        validationErrors["invoiceStatus"] = [$"Billing invoice status '{invoiceStatus}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeInvoiceDueStateFilter(
        string? invoiceDueState,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(invoiceDueState))
        {
            return null;
        }

        var normalized = invoiceDueState.Trim().ToLowerInvariant();
        if (InvoiceDueStateFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["invoiceDueState"] = [$"Billing invoice due-state '{invoiceDueState}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeInvoiceIssuedWindowFilter(
        string? invoiceIssuedWindow,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(invoiceIssuedWindow))
        {
            return null;
        }

        var normalized = invoiceIssuedWindow.Trim().ToLowerInvariant();
        if (InvoiceIssuedWindowFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["invoiceIssuedWindow"] = [$"Billing invoice issued window '{invoiceIssuedWindow}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeInvoiceAmountBandFilter(
        string? invoiceAmountBand,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(invoiceAmountBand))
        {
            return null;
        }

        var normalized = invoiceAmountBand.Trim().ToLowerInvariant();
        if (InvoiceAmountBandFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["invoiceAmountBand"] = [$"Billing invoice amount band '{invoiceAmountBand}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePlanChangeToPlanFilter(
        string? planChangeToPlan,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(planChangeToPlan))
        {
            return null;
        }

        var normalized = planChangeToPlan.Trim().ToLowerInvariant();
        if (PlanChangeToPlanFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["planChangeToPlan"] = [$"Billing plan change target plan '{planChangeToPlan}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePlanChangeFromPlanFilter(
        string? planChangeFromPlan,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(planChangeFromPlan))
        {
            return null;
        }

        var normalized = planChangeFromPlan.Trim().ToLowerInvariant();
        if (PlanChangeFromPlanFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["planChangeFromPlan"] = [$"Billing plan change source plan '{planChangeFromPlan}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePlanChangeReasonFilter(
        string? planChangeReason,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(planChangeReason))
        {
            return null;
        }

        var normalized = planChangeReason.Trim().ToLowerInvariant();
        if (normalized.Length > MaxPlanChangeReasonLength || normalized.Any(static c =>
            !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')))
        {
            validationErrors["planChangeReason"] = [$"Billing plan change reason '{planChangeReason}' is not supported."];
            return null;
        }

        return [normalized];
    }

    private static IReadOnlyCollection<string>? NormalizePlanChangeDirectionFilter(
        string? planChangeDirection,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(planChangeDirection))
        {
            return null;
        }

        var normalized = planChangeDirection.Trim().ToLowerInvariant();
        if (PlanChangeDirectionFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["planChangeDirection"] = [$"Billing plan change direction '{planChangeDirection}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizePlanChangeWindowFilter(
        string? planChangeWindow,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(planChangeWindow))
        {
            return null;
        }

        var normalized = planChangeWindow.Trim().ToLowerInvariant();
        if (PlanChangeWindowFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["planChangeWindow"] = [$"Billing plan change window '{planChangeWindow}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeUsageMetricFilter(
        string? usageMetric,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(usageMetric))
        {
            return null;
        }

        var normalized = usageMetric.Trim().ToLowerInvariant();
        if (normalized.Length > MaxUsageMetricLength || normalized.Any(static c =>
            !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')))
        {
            validationErrors["usageMetric"] = [$"Billing usage metric '{usageMetric}' is not supported."];
            return null;
        }

        return [normalized];
    }

    private static IReadOnlyCollection<string>? NormalizeUsageLimitStateFilter(
        string? usageLimitState,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(usageLimitState))
        {
            return null;
        }

        var normalized = usageLimitState.Trim().ToLowerInvariant();
        if (UsageLimitStateFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["usageLimitState"] = [$"Billing usage limit state '{usageLimitState}' is not supported."];
        return null;
    }

    private static IReadOnlyCollection<string>? NormalizeUsageUnitFilter(
        string? usageUnit,
        IDictionary<string, string[]> validationErrors)
    {
        if (string.IsNullOrWhiteSpace(usageUnit))
        {
            return null;
        }

        var normalized = usageUnit.Trim().ToLowerInvariant();
        if (UsageUnitFilters.Contains(normalized))
        {
            return [normalized];
        }

        validationErrors["usageUnit"] = [$"Billing usage unit '{usageUnit}' is not supported."];
        return null;
    }

    /// <summary>
    /// Đọc chi tiết invoice provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant đang được Owner Admin kiểm tra billing.</param>
    /// <param name="invoiceId">Hóa đơn cần xem trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy request từ API boundary.</param>
    /// <returns>Chi tiết hóa đơn hoặc lỗi validation/not-found rõ ràng.</returns>
    public async Task<Result<TenantBillingInvoiceDetailResponse>> GetTenantInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (invoiceId == Guid.Empty)
        {
            validationErrors["invoiceId"] = ["Invoice id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            var error = new Error(
                "billing.validation",
                "Invoice detail request is invalid.",
                validationErrors);
            return Result<TenantBillingInvoiceDetailResponse>.Failure(error);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = await _repository.GetTenantInvoiceAsync(tenantId, invoiceId, cancellationToken);
        if (response is null)
        {
            var error = new Error(
                "billing.not_found",
                "Billing invoice was not found for this tenant.",
                new Dictionary<string, string[]>
                {
                    ["invoiceId"] = ["No billing invoice row exists for this tenant and invoice id."]
                });
            return Result<TenantBillingInvoiceDetailResponse>.Failure(error);
        }

        return Result<TenantBillingInvoiceDetailResponse>.Success(response);
    }

    /// <summary>
    /// Đọc chi tiết payment/receipt provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant đang được Owner Admin kiểm tra billing.</param>
    /// <param name="paymentId">Thanh toán cần xem receipt trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy request từ API boundary.</param>
    /// <returns>Chi tiết thanh toán hoặc lỗi validation/not-found rõ ràng.</returns>
    public async Task<Result<TenantBillingPaymentDetailResponse>> GetTenantPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (paymentId == Guid.Empty)
        {
            validationErrors["paymentId"] = ["Payment id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            var error = new Error(
                "billing.validation",
                "Payment receipt request is invalid.",
                validationErrors);
            return Result<TenantBillingPaymentDetailResponse>.Failure(error);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = await _repository.GetTenantPaymentAsync(tenantId, paymentId, cancellationToken);
        if (response is null)
        {
            var error = new Error(
                "billing.not_found",
                "Billing payment was not found for this tenant.",
                new Dictionary<string, string[]>
                {
                    ["paymentId"] = ["No billing payment row exists for this tenant and payment id."]
                });
            return Result<TenantBillingPaymentDetailResponse>.Failure(error);
        }

        return Result<TenantBillingPaymentDetailResponse>.Success(response);
    }

    /// <summary>
    /// Đọc chi tiết lịch sử đổi gói provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant đang được Owner Admin kiểm tra billing.</param>
    /// <param name="planChangeId">Lịch sử đổi gói cần xem trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy request từ API boundary.</param>
    /// <returns>Chi tiết đổi gói hoặc lỗi validation/not-found rõ ràng.</returns>
    public async Task<Result<TenantBillingPlanChangeDetailResponse>> GetTenantPlanChangeAsync(
        Guid tenantId,
        Guid planChangeId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (planChangeId == Guid.Empty)
        {
            validationErrors["planChangeId"] = ["Plan change id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            var error = new Error(
                "billing.validation",
                "Plan change detail request is invalid.",
                validationErrors);
            return Result<TenantBillingPlanChangeDetailResponse>.Failure(error);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = await _repository.GetTenantPlanChangeAsync(tenantId, planChangeId, cancellationToken);
        if (response is null)
        {
            var error = new Error(
                "billing.not_found",
                "Billing plan change was not found for this tenant.",
                new Dictionary<string, string[]>
                {
                    ["planChangeId"] = ["No billing plan change row exists for this tenant and plan change id."]
                });
            return Result<TenantBillingPlanChangeDetailResponse>.Failure(error);
        }

        return Result<TenantBillingPlanChangeDetailResponse>.Success(response);
    }

    /// <summary>
    /// Đọc chi tiết usage snapshot provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant đang được Owner Admin kiểm tra billing.</param>
    /// <param name="usageId">Usage snapshot cần xem trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy request từ API boundary.</param>
    /// <returns>Chi tiết usage hoặc lỗi validation/not-found rõ ràng.</returns>
    public async Task<Result<TenantBillingUsageDetailResponse>> GetTenantUsageAsync(
        Guid tenantId,
        Guid usageId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (usageId == Guid.Empty)
        {
            validationErrors["usageId"] = ["Usage id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            var error = new Error(
                "billing.validation",
                "Usage detail request is invalid.",
                validationErrors);
            return Result<TenantBillingUsageDetailResponse>.Failure(error);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = await _repository.GetTenantUsageAsync(tenantId, usageId, cancellationToken);
        if (response is null)
        {
            var error = new Error(
                "billing.not_found",
                "Billing usage snapshot was not found for this tenant.",
                new Dictionary<string, string[]>
                {
                    ["usageId"] = ["No billing usage snapshot row exists for this tenant and usage id."]
                });
            return Result<TenantBillingUsageDetailResponse>.Failure(error);
        }

        return Result<TenantBillingUsageDetailResponse>.Success(response);
    }
}
