using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Contracts.Realtime;

namespace BillingService.Application.ClinicBilling;

/// <summary>
/// Handler xử lý nghiệp vụ thu ngân phòng khám: hóa đơn bệnh nhân, thu tiền, hoàn tiền và thống kê doanh thu.
/// </summary>
public sealed class ClinicBillingHandler
{
    private const string PostgresSource = "postgresql-live";
    private const int DefaultListLimit = 50;
    private const int MaxListLimit = 100;

    private readonly IClinicBillingRepository _repository;
    private readonly IRealtimeEventDispatcher _realtimeDispatcher;

    /// <summary>
    /// Khởi tạo handler với repository thu ngân phòng khám và dispatcher realtime tùy chọn.
    /// </summary>
    /// <param name="repository">Repository thu ngân phòng khám.</param>
    /// <param name="realtimeDispatcher">Dispatcher gửi sự kiện realtime sang Realtime Gateway (mặc định no-op nếu null).</param>
    public ClinicBillingHandler(
        IClinicBillingRepository repository,
        IRealtimeEventDispatcher? realtimeDispatcher = null)
    {
        _repository = repository;
        _realtimeDispatcher = realtimeDispatcher ?? NoOpRealtimeEventDispatcher.Instance;
    }

    /// <summary>
    /// Liệt kê hóa đơn bệnh nhân của tenant.
    /// </summary>
    public async Task<Result<ClinicInvoiceListResponse>> ListInvoicesAsync(
        Guid tenantId,
        string? status,
        string? search,
        int? limit,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicInvoiceListResponse>("tenantId", "Tenant id is required.");
        }

        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            normalizedStatus = status.Trim().ToLowerInvariant();
            if (!ClinicInvoiceStatusCodes.All.Contains(normalizedStatus, StringComparer.Ordinal))
            {
                return ValidationError<ClinicInvoiceListResponse>("status", "Invalid clinic invoice status filter.");
            }
        }

        var safeLimit = Math.Clamp(limit ?? DefaultListLimit, 1, MaxListLimit);
        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var items = await _repository.ListInvoicesAsync(tenantId, normalizedStatus, normalizedSearch, safeLimit, cancellationToken);
        return Result<ClinicInvoiceListResponse>.Success(new ClinicInvoiceListResponse(items, items.Count, PostgresSource));
    }

    /// <summary>
    /// Lấy chi tiết một hóa đơn bệnh nhân theo tenant.
    /// </summary>
    public async Task<Result<ClinicInvoiceResponse>> GetInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicInvoiceResponse>("tenantId", "Tenant id is required.");
        }

        if (invoiceId == Guid.Empty)
        {
            return ValidationError<ClinicInvoiceResponse>("invoiceId", "Invoice id is required.");
        }

        var invoice = await _repository.GetInvoiceAsync(tenantId, invoiceId, cancellationToken);
        return invoice is null
            ? Result<ClinicInvoiceResponse>.Failure(new Error("clinic_billing.not_found", "Clinic invoice was not found in this tenant."))
            : Result<ClinicInvoiceResponse>.Success(invoice);
    }

    /// <summary>
    /// Tạo mới một hóa đơn bệnh nhân cho tenant.
    /// </summary>
    public async Task<Result<ClinicInvoiceResponse>> CreateInvoiceAsync(
        Guid tenantId,
        CreateClinicInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicInvoiceResponse>("tenantId", "Tenant id is required.");
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(request.PatientName))
        {
            errors["patientName"] = ["Patient name is required."];
        }

        if (request.DiscountVnd < 0)
        {
            errors["discountVnd"] = ["Discount amount cannot be negative."];
        }

        if (request.LineItems is null || request.LineItems.Count == 0)
        {
            errors["lineItems"] = ["At least one invoice line item is required."];
        }

        var normalizedItems = new List<ClinicInvoiceLineItemDto>();
        long subtotalVnd = 0;

        if (request.LineItems is not null)
        {
            for (var i = 0; i < request.LineItems.Count; i++)
            {
                var item = request.LineItems[i];
                if (string.IsNullOrWhiteSpace(item.Description)
                    || item.Quantity <= 0
                    || item.UnitPriceVnd < 0
                    || item.LineTotalVnd < 0)
                {
                    errors["lineItems"] = [$"Line item at index {i} must have description, quantity > 0, and non-negative prices."];
                    break;
                }

                var lineTotal = item.LineTotalVnd > 0 ? item.LineTotalVnd : item.Quantity * item.UnitPriceVnd;
                subtotalVnd += lineTotal;
                normalizedItems.Add(new ClinicInvoiceLineItemDto(
                    item.Description.Trim(),
                    item.Quantity,
                    item.UnitPriceVnd,
                    lineTotal,
                    item.ServiceId));
            }
        }

        if (request.DiscountVnd > subtotalVnd && !errors.ContainsKey("discountVnd"))
        {
            errors["discountVnd"] = ["Discount amount cannot exceed subtotal."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicInvoiceResponse>.Failure(new Error(
                "clinic_billing.validation",
                "Invalid clinic invoice request.",
                errors));
        }

        var now = DateTimeOffset.UtcNow;
        var issuedDate = request.IssuedDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        var invoiceNumber = string.IsNullOrWhiteSpace(request.InvoiceNumber)
            ? $"INV-{issuedDate:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.InvoiceNumber.Trim();

        var created = await _repository.CreateInvoiceAsync(
            new CreateClinicInvoiceModel(
                Guid.NewGuid(),
                tenantId,
                invoiceNumber,
                request.PatientId,
                request.PatientName.Trim(),
                request.AppointmentId,
                issuedDate,
                request.DueDate,
                subtotalVnd,
                request.DiscountVnd,
                subtotalVnd - request.DiscountVnd,
                normalizedItems,
                request.Notes?.Trim() ?? string.Empty,
                now),
            cancellationToken);

        await _realtimeDispatcher.DispatchAsync(
            tenantId,
            ClinicRealtimeEventNames.DashboardKpiRefreshed,
            new
            {
                reason = "clinic_invoice.created",
                invoiceId = created.Id,
                invoiceNumber = created.InvoiceNumber,
                totalVnd = created.TotalVnd,
                status = created.Status
            },
            cancellationToken: cancellationToken);

        return Result<ClinicInvoiceResponse>.Success(created);
    }

    /// <summary>
    /// Liệt kê giao dịch thanh toán bệnh nhân của tenant.
    /// </summary>
    public async Task<Result<ClinicPaymentListResponse>> ListPaymentsAsync(
        Guid tenantId,
        string? status,
        int? limit,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentListResponse>("tenantId", "Tenant id is required.");
        }

        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            normalizedStatus = status.Trim().ToLowerInvariant();
            if (!ClinicPaymentStatusCodes.All.Contains(normalizedStatus, StringComparer.Ordinal))
            {
                return ValidationError<ClinicPaymentListResponse>("status", "Invalid clinic payment status filter.");
            }
        }

        var safeLimit = Math.Clamp(limit ?? DefaultListLimit, 1, MaxListLimit);
        var items = await _repository.ListPaymentsAsync(tenantId, normalizedStatus, safeLimit, cancellationToken);
        return Result<ClinicPaymentListResponse>.Success(new ClinicPaymentListResponse(items, items.Count, PostgresSource));
    }

    /// <summary>
    /// Thu tiền cho một hóa đơn bệnh nhân trong transaction và tính lại <c>paid_vnd</c>.
    /// </summary>
    public async Task<Result<ClinicPaymentSettlementResponse>> CollectPaymentAsync(
        Guid tenantId,
        Guid invoiceId,
        CollectClinicPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentSettlementResponse>("tenantId", "Tenant id is required.");
        }

        if (invoiceId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentSettlementResponse>("invoiceId", "Invoice id is required.");
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var canonicalMethod = ClinicPaymentMethodCodes.All.FirstOrDefault(
            method => string.Equals(method, request.Method?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (canonicalMethod is null)
        {
            errors["method"] = ["Payment method must be Cash, VietQR, VNPay, MoMo, Card, or Insurance."];
        }

        if (request.AmountVnd <= 0)
        {
            errors["amountVnd"] = ["Payment amount must be greater than 0."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicPaymentSettlementResponse>.Failure(new Error(
                "clinic_billing.validation",
                "Invalid payment collection request.",
                errors));
        }

        var now = DateTimeOffset.UtcNow;
        var paymentNumber = string.IsNullOrWhiteSpace(request.PaymentNumber)
            ? $"PAY-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.PaymentNumber.Trim();

        var outcome = await _repository.CollectPaymentAsync(
            new CollectClinicPaymentModel(
                Guid.NewGuid(),
                tenantId,
                invoiceId,
                paymentNumber,
                canonicalMethod!,
                request.AmountVnd,
                string.IsNullOrWhiteSpace(request.ReferenceCode) ? null : request.ReferenceCode.Trim(),
                request.Note?.Trim() ?? string.Empty,
                now),
            cancellationToken);

        if (outcome.Outcome == "ok" && outcome.Settlement is not null)
        {
            await _realtimeDispatcher.DispatchAsync(
                tenantId,
                ClinicRealtimeEventNames.DashboardKpiRefreshed,
                new
                {
                    reason = "clinic_payment.collected",
                    invoiceId = outcome.Settlement.InvoiceId,
                    paymentId = outcome.Settlement.Payment.Id,
                    amountVnd = outcome.Settlement.Payment.AmountVnd,
                    paidVnd = outcome.Settlement.PaidVnd,
                    invoiceStatus = outcome.Settlement.InvoiceStatus
                },
                cancellationToken: cancellationToken);

            return Result<ClinicPaymentSettlementResponse>.Success(outcome.Settlement);
        }

        return outcome.Outcome switch
        {
            "not_found" => Result<ClinicPaymentSettlementResponse>.Failure(new Error(
                "clinic_billing.not_found",
                outcome.Message ?? "Clinic invoice was not found in this tenant.")),
            _ => Result<ClinicPaymentSettlementResponse>.Failure(new Error(
                "clinic_billing.conflict",
                outcome.Message ?? "Invoice cannot accept payments in its current status."))
        };
    }

    /// <summary>
    /// Ghi nhận yêu cầu hoàn tiền cho giao dịch thanh toán (<c>status = 'refund_requested'</c>).
    /// </summary>
    public async Task<Result<ClinicPaymentResponse>> RequestPaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        RequestClinicPaymentRefundRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentResponse>("tenantId", "Tenant id is required.");
        }

        if (paymentId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentResponse>("paymentId", "Payment id is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return ValidationError<ClinicPaymentResponse>("reason", "Refund reason is required.");
        }

        var outcome = await _repository.RequestPaymentRefundAsync(
            tenantId,
            paymentId,
            request.Reason.Trim(),
            DateTimeOffset.UtcNow,
            cancellationToken);

        if (outcome.Outcome == "ok" && outcome.Payment is not null)
        {
            await _realtimeDispatcher.DispatchAsync(
                tenantId,
                ClinicRealtimeEventNames.DashboardKpiRefreshed,
                new
                {
                    reason = "clinic_payment.refund_requested",
                    invoiceId = outcome.Payment.InvoiceId,
                    paymentId = outcome.Payment.Id,
                    amountVnd = outcome.Payment.AmountVnd,
                    status = outcome.Payment.Status
                },
                cancellationToken: cancellationToken);

            return Result<ClinicPaymentResponse>.Success(outcome.Payment);
        }

        return outcome.Outcome switch
        {
            "not_found" => Result<ClinicPaymentResponse>.Failure(new Error(
                "clinic_billing.not_found",
                outcome.Message ?? "Clinic payment was not found in this tenant.")),
            _ => Result<ClinicPaymentResponse>.Failure(new Error(
                "clinic_billing.conflict",
                outcome.Message ?? "Payment cannot transition to refund_requested in its current status."))
        };
    }

    /// <summary>
    /// Hoàn tất hoàn tiền cho giao dịch đang ở trạng thái <c>refund_requested</c> trong transaction.
    /// </summary>
    public async Task<Result<ClinicPaymentSettlementResponse>> CompletePaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        CompleteClinicPaymentRefundRequest? request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentSettlementResponse>("tenantId", "Tenant id is required.");
        }

        if (paymentId == Guid.Empty)
        {
            return ValidationError<ClinicPaymentSettlementResponse>("paymentId", "Payment id is required.");
        }

        var outcome = await _repository.CompletePaymentRefundAsync(
            tenantId,
            paymentId,
            string.IsNullOrWhiteSpace(request?.Note) ? null : request.Note.Trim(),
            DateTimeOffset.UtcNow,
            cancellationToken);

        if (outcome.Outcome == "ok" && outcome.Settlement is not null)
        {
            await _realtimeDispatcher.DispatchAsync(
                tenantId,
                ClinicRealtimeEventNames.DashboardKpiRefreshed,
                new
                {
                    reason = "clinic_payment.refund_completed",
                    invoiceId = outcome.Settlement.InvoiceId,
                    paymentId = outcome.Settlement.Payment.Id,
                    amountVnd = outcome.Settlement.Payment.AmountVnd,
                    paidVnd = outcome.Settlement.PaidVnd,
                    invoiceStatus = outcome.Settlement.InvoiceStatus
                },
                cancellationToken: cancellationToken);

            return Result<ClinicPaymentSettlementResponse>.Success(outcome.Settlement);
        }

        return outcome.Outcome switch
        {
            "not_found" => Result<ClinicPaymentSettlementResponse>.Failure(new Error(
                "clinic_billing.not_found",
                outcome.Message ?? "Clinic payment was not found in this tenant.")),
            _ => Result<ClinicPaymentSettlementResponse>.Failure(new Error(
                "clinic_billing.conflict",
                outcome.Message ?? "Payment must be in refund_requested status to complete refund."))
        };
    }

    /// <summary>
    /// Thống kê doanh thu phòng khám theo khoảng thời gian (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>12m</c>).
    /// </summary>
    public async Task<Result<ClinicRevenueSummaryResponse>> GetRevenueSummaryAsync(
        Guid tenantId,
        string? range,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicRevenueSummaryResponse>("tenantId", "Tenant id is required.");
        }

        var normalizedRange = string.IsNullOrWhiteSpace(range)
            ? ClinicRevenueRangeCodes.Range30d
            : range.Trim().ToLowerInvariant();

        if (!ClinicRevenueRangeCodes.All.Contains(normalizedRange, StringComparer.Ordinal))
        {
            return ValidationError<ClinicRevenueSummaryResponse>("range", "Range must be 7d, 30d, 90d, or 12m.");
        }

        var summary = await _repository.GetRevenueSummaryAsync(tenantId, normalizedRange, cancellationToken);
        return Result<ClinicRevenueSummaryResponse>.Success(summary);
    }

    private static Result<T> ValidationError<T>(string field, string message) =>
        Result<T>.Failure(new Error(
            "clinic_billing.validation",
            message,
            new Dictionary<string, string[]> { [field] = [message] }));
}
