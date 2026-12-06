using System.Data;
using System.Globalization;
using System.Text.Json;
using BillingService.Application.ClinicBilling;
using ClinicSaaS.Contracts.Billing;
using Dapper;
using Npgsql;

namespace BillingService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql quản lý hóa đơn bệnh nhân, thu tiền, hoàn tiền và doanh thu thu ngân.
/// </summary>
public sealed class DapperClinicBillingRepository : IClinicBillingRepository
{
    private const string PostgresSource = "postgresql-live";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository với connection string PostgreSQL của Billing Service.
    /// </summary>
    public DapperClinicBillingRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperClinicBillingRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ClinicInvoiceResponse>> ListInvoicesAsync(
        Guid tenantId,
        string? status,
        string? search,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var searchPattern = string.IsNullOrWhiteSpace(search) ? null : $"%{search}%";
        var rows = await db.QueryAsync<ClinicInvoiceRow>(
            new CommandDefinition(
                """
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    invoice_number AS InvoiceNumber,
                    patient_id AS PatientId,
                    patient_name AS PatientName,
                    appointment_id AS AppointmentId,
                    issued_date AS IssuedDate,
                    due_date AS DueDate,
                    subtotal_vnd AS SubtotalVnd,
                    discount_vnd AS DiscountVnd,
                    total_vnd AS TotalVnd,
                    paid_vnd AS PaidVnd,
                    status AS Status,
                    line_items_json::text AS LineItemsJson,
                    notes AS Notes,
                    created_at_utc AS CreatedAtUtc,
                    updated_at_utc AS UpdatedAtUtc
                FROM billing.clinic_patient_invoices
                WHERE tenant_id = @TenantId
                    AND (@Status IS NULL OR status = @Status)
                    AND (
                        @SearchPattern IS NULL
                        OR invoice_number ILIKE @SearchPattern
                        OR patient_name ILIKE @SearchPattern
                        OR notes ILIKE @SearchPattern
                    )
                ORDER BY issued_date DESC, created_at_utc DESC
                LIMIT @Limit
                """,
                new
                {
                    TenantId = tenantId,
                    Status = status,
                    SearchPattern = searchPattern,
                    Limit = limit
                },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToArray();
    }

    /// <inheritdoc />
    public async Task<ClinicInvoiceResponse?> GetInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<ClinicInvoiceRow>(
            new CommandDefinition(
                """
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    invoice_number AS InvoiceNumber,
                    patient_id AS PatientId,
                    patient_name AS PatientName,
                    appointment_id AS AppointmentId,
                    issued_date AS IssuedDate,
                    due_date AS DueDate,
                    subtotal_vnd AS SubtotalVnd,
                    discount_vnd AS DiscountVnd,
                    total_vnd AS TotalVnd,
                    paid_vnd AS PaidVnd,
                    status AS Status,
                    line_items_json::text AS LineItemsJson,
                    notes AS Notes,
                    created_at_utc AS CreatedAtUtc,
                    updated_at_utc AS UpdatedAtUtc
                FROM billing.clinic_patient_invoices
                WHERE tenant_id = @TenantId AND id = @InvoiceId
                LIMIT 1
                """,
                new { TenantId = tenantId, InvoiceId = invoiceId },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ClinicInvoiceResponse> CreateInvoiceAsync(
        CreateClinicInvoiceModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var lineItemsJson = JsonSerializer.Serialize(model.LineItems, JsonOptions);
        var row = await db.QuerySingleAsync<ClinicInvoiceRow>(
            new CommandDefinition(
                """
                INSERT INTO billing.clinic_patient_invoices (
                    id,
                    tenant_id,
                    invoice_number,
                    patient_id,
                    patient_name,
                    appointment_id,
                    issued_date,
                    due_date,
                    subtotal_vnd,
                    discount_vnd,
                    total_vnd,
                    paid_vnd,
                    status,
                    line_items_json,
                    notes,
                    created_at_utc,
                    updated_at_utc
                )
                VALUES (
                    @Id,
                    @TenantId,
                    @InvoiceNumber,
                    @PatientId,
                    @PatientName,
                    @AppointmentId,
                    CAST(@IssuedDate AS date),
                    CAST(@DueDate AS date),
                    @SubtotalVnd,
                    @DiscountVnd,
                    @TotalVnd,
                    0,
                    'pending',
                    CAST(@LineItemsJson AS jsonb),
                    @Notes,
                    @NowUtc,
                    @NowUtc
                )
                RETURNING
                    id AS Id,
                    tenant_id AS TenantId,
                    invoice_number AS InvoiceNumber,
                    patient_id AS PatientId,
                    patient_name AS PatientName,
                    appointment_id AS AppointmentId,
                    issued_date AS IssuedDate,
                    due_date AS DueDate,
                    subtotal_vnd AS SubtotalVnd,
                    discount_vnd AS DiscountVnd,
                    total_vnd AS TotalVnd,
                    paid_vnd AS PaidVnd,
                    status AS Status,
                    line_items_json::text AS LineItemsJson,
                    notes AS Notes,
                    created_at_utc AS CreatedAtUtc,
                    updated_at_utc AS UpdatedAtUtc
                """,
                new
                {
                    model.Id,
                    model.TenantId,
                    model.InvoiceNumber,
                    model.PatientId,
                    model.PatientName,
                    model.AppointmentId,
                    IssuedDate = ToDbDateParameter(model.IssuedDate),
                    DueDate = ToDbDateParameter(model.DueDate),
                    model.SubtotalVnd,
                    model.DiscountVnd,
                    model.TotalVnd,
                    LineItemsJson = lineItemsJson,
                    model.Notes,
                    NowUtc = model.NowUtc.UtcDateTime
                },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ClinicPaymentResponse>> ListPaymentsAsync(
        Guid tenantId,
        string? status,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var rows = await db.QueryAsync<ClinicPaymentRow>(
            new CommandDefinition(
                """
                SELECT
                    p.id AS Id,
                    p.tenant_id AS TenantId,
                    p.payment_number AS PaymentNumber,
                    p.invoice_id AS InvoiceId,
                    i.invoice_number AS InvoiceNumber,
                    p.patient_name AS PatientName,
                    p.method AS Method,
                    p.amount_vnd AS AmountVnd,
                    p.status AS Status,
                    p.collected_at_utc AS CollectedAtUtc,
                    p.reference_code AS ReferenceCode,
                    p.note AS Note,
                    p.refund_reason AS RefundReason,
                    p.created_at_utc AS CreatedAtUtc,
                    p.updated_at_utc AS UpdatedAtUtc
                FROM billing.clinic_patient_payments p
                LEFT JOIN billing.clinic_patient_invoices i
                    ON i.id = p.invoice_id
                    AND i.tenant_id = p.tenant_id
                WHERE p.tenant_id = @TenantId
                    AND (@Status IS NULL OR p.status = @Status)
                ORDER BY p.collected_at_utc DESC, p.created_at_utc DESC
                LIMIT @Limit
                """,
                new
                {
                    TenantId = tenantId,
                    Status = status,
                    Limit = limit
                },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToArray();
    }

    /// <inheritdoc />
    public async Task<ClinicPaymentSettlementOperationResult> CollectPaymentAsync(
        CollectClinicPaymentModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            var invoice = await db.QuerySingleOrDefaultAsync<InvoiceLockRow>(
                new CommandDefinition(
                    """
                    SELECT
                        id AS Id,
                        invoice_number AS InvoiceNumber,
                        patient_name AS PatientName,
                        total_vnd AS TotalVnd,
                        paid_vnd AS PaidVnd,
                        status AS Status
                    FROM billing.clinic_patient_invoices
                    WHERE tenant_id = @TenantId AND id = @InvoiceId
                    FOR UPDATE
                    """,
                    new { model.TenantId, model.InvoiceId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (invoice is null)
            {
                transaction.Rollback();
                return new ClinicPaymentSettlementOperationResult("not_found", Message: "Clinic invoice was not found in this tenant.");
            }

            if (invoice.Status is ClinicInvoiceStatusCodes.Void or ClinicInvoiceStatusCodes.Refunded or ClinicInvoiceStatusCodes.Paid)
            {
                transaction.Rollback();
                return new ClinicPaymentSettlementOperationResult(
                    "conflict",
                    Message: $"Invoice in status '{invoice.Status}' cannot accept additional payments.");
            }

            var paymentRow = await db.QuerySingleAsync<ClinicPaymentRow>(
                new CommandDefinition(
                    """
                    INSERT INTO billing.clinic_patient_payments (
                        id,
                        tenant_id,
                        payment_number,
                        invoice_id,
                        patient_name,
                        method,
                        amount_vnd,
                        status,
                        collected_at_utc,
                        reference_code,
                        note,
                        refund_reason,
                        created_at_utc,
                        updated_at_utc
                    )
                    VALUES (
                        @PaymentId,
                        @TenantId,
                        @PaymentNumber,
                        @InvoiceId,
                        @PatientName,
                        @Method,
                        @AmountVnd,
                        'matched',
                        @CollectedAtUtc,
                        @ReferenceCode,
                        @Note,
                        NULL,
                        @CollectedAtUtc,
                        @CollectedAtUtc
                    )
                    RETURNING
                        id AS Id,
                        tenant_id AS TenantId,
                        payment_number AS PaymentNumber,
                        invoice_id AS InvoiceId,
                        @InvoiceNumber AS InvoiceNumber,
                        patient_name AS PatientName,
                        method AS Method,
                        amount_vnd AS AmountVnd,
                        status AS Status,
                        collected_at_utc AS CollectedAtUtc,
                        reference_code AS ReferenceCode,
                        note AS Note,
                        refund_reason AS RefundReason,
                        created_at_utc AS CreatedAtUtc,
                        updated_at_utc AS UpdatedAtUtc
                    """,
                    new
                    {
                        model.PaymentId,
                        model.TenantId,
                        model.PaymentNumber,
                        model.InvoiceId,
                        invoice.InvoiceNumber,
                        invoice.PatientName,
                        model.Method,
                        model.AmountVnd,
                        CollectedAtUtc = model.CollectedAtUtc.UtcDateTime,
                        model.ReferenceCode,
                        model.Note
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            var recalculatedPaidVnd = await db.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    """
                    SELECT COALESCE(SUM(amount_vnd) FILTER (WHERE status IN ('matched', 'pending')), 0)::bigint
                    FROM billing.clinic_patient_payments
                    WHERE tenant_id = @TenantId AND invoice_id = @InvoiceId
                    """,
                    new { model.TenantId, model.InvoiceId },
                    transaction,
                    cancellationToken: cancellationToken));

            var nextStatus = recalculatedPaidVnd >= invoice.TotalVnd
                ? ClinicInvoiceStatusCodes.Paid
                : recalculatedPaidVnd > 0
                    ? ClinicInvoiceStatusCodes.PartiallyPaid
                    : invoice.Status;

            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    UPDATE billing.clinic_patient_invoices
                    SET paid_vnd = @PaidVnd,
                        status = @Status,
                        updated_at_utc = @NowUtc
                    WHERE tenant_id = @TenantId AND id = @InvoiceId
                    """,
                    new
                    {
                        model.TenantId,
                        model.InvoiceId,
                        PaidVnd = recalculatedPaidVnd,
                        Status = nextStatus,
                        NowUtc = model.CollectedAtUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return new ClinicPaymentSettlementOperationResult(
                "ok",
                new ClinicPaymentSettlementResponse(
                    paymentRow.ToResponse(),
                    invoice.Id,
                    recalculatedPaidVnd,
                    invoice.TotalVnd,
                    nextStatus,
                    PostgresSource));
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ClinicPaymentRefundRequestResult> RequestPaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        string reason,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            var existing = await db.QuerySingleOrDefaultAsync<PaymentLockRow>(
                new CommandDefinition(
                    """
                    SELECT
                        p.id AS Id,
                        p.invoice_id AS InvoiceId,
                        i.invoice_number AS InvoiceNumber,
                        p.amount_vnd AS AmountVnd,
                        p.status AS Status
                    FROM billing.clinic_patient_payments p
                    LEFT JOIN billing.clinic_patient_invoices i
                        ON i.id = p.invoice_id
                        AND i.tenant_id = p.tenant_id
                    WHERE p.tenant_id = @TenantId AND p.id = @PaymentId
                    FOR UPDATE OF p
                    """,
                    new { TenantId = tenantId, PaymentId = paymentId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (existing is null)
            {
                transaction.Rollback();
                return new ClinicPaymentRefundRequestResult("not_found", Message: "Clinic payment was not found in this tenant.");
            }

            if (existing.Status is not (ClinicPaymentStatusCodes.Matched or ClinicPaymentStatusCodes.Pending))
            {
                transaction.Rollback();
                return new ClinicPaymentRefundRequestResult(
                    "conflict",
                    Message: $"Payment in status '{existing.Status}' cannot be requested for refund.");
            }

            var updated = await db.QuerySingleAsync<ClinicPaymentRow>(
                new CommandDefinition(
                    """
                    UPDATE billing.clinic_patient_payments
                    SET status = 'refund_requested',
                        refund_reason = @Reason,
                        updated_at_utc = @NowUtc
                    WHERE tenant_id = @TenantId AND id = @PaymentId
                    RETURNING
                        id AS Id,
                        tenant_id AS TenantId,
                        payment_number AS PaymentNumber,
                        invoice_id AS InvoiceId,
                        @InvoiceNumber AS InvoiceNumber,
                        patient_name AS PatientName,
                        method AS Method,
                        amount_vnd AS AmountVnd,
                        status AS Status,
                        collected_at_utc AS CollectedAtUtc,
                        reference_code AS ReferenceCode,
                        note AS Note,
                        refund_reason AS RefundReason,
                        created_at_utc AS CreatedAtUtc,
                        updated_at_utc AS UpdatedAtUtc
                    """,
                    new
                    {
                        TenantId = tenantId,
                        PaymentId = paymentId,
                        Reason = reason,
                        NowUtc = nowUtc.UtcDateTime,
                        existing.InvoiceNumber
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return new ClinicPaymentRefundRequestResult("ok", updated.ToResponse());
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ClinicPaymentSettlementOperationResult> CompletePaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        string? note,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            var payment = await db.QuerySingleOrDefaultAsync<PaymentLockRow>(
                new CommandDefinition(
                    """
                    SELECT
                        p.id AS Id,
                        p.invoice_id AS InvoiceId,
                        i.invoice_number AS InvoiceNumber,
                        p.amount_vnd AS AmountVnd,
                        p.status AS Status
                    FROM billing.clinic_patient_payments p
                    LEFT JOIN billing.clinic_patient_invoices i
                        ON i.id = p.invoice_id
                        AND i.tenant_id = p.tenant_id
                    WHERE p.tenant_id = @TenantId AND p.id = @PaymentId
                    FOR UPDATE OF p
                    """,
                    new { TenantId = tenantId, PaymentId = paymentId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (payment is null)
            {
                transaction.Rollback();
                return new ClinicPaymentSettlementOperationResult("not_found", Message: "Clinic payment was not found in this tenant.");
            }

            if (!string.Equals(payment.Status, ClinicPaymentStatusCodes.RefundRequested, StringComparison.Ordinal))
            {
                transaction.Rollback();
                return new ClinicPaymentSettlementOperationResult(
                    "conflict",
                    Message: $"Payment in status '{payment.Status}' must be 'refund_requested' before completing refund.");
            }

            var invoice = await db.QuerySingleAsync<InvoiceLockRow>(
                new CommandDefinition(
                    """
                    SELECT
                        id AS Id,
                        invoice_number AS InvoiceNumber,
                        patient_name AS PatientName,
                        total_vnd AS TotalVnd,
                        paid_vnd AS PaidVnd,
                        status AS Status
                    FROM billing.clinic_patient_invoices
                    WHERE tenant_id = @TenantId AND id = @InvoiceId
                    FOR UPDATE
                    """,
                    new { TenantId = tenantId, payment.InvoiceId },
                    transaction,
                    cancellationToken: cancellationToken));

            var updatedPayment = await db.QuerySingleAsync<ClinicPaymentRow>(
                new CommandDefinition(
                    """
                    UPDATE billing.clinic_patient_payments
                    SET status = 'refunded',
                        note = COALESCE(@Note, note),
                        updated_at_utc = @NowUtc
                    WHERE tenant_id = @TenantId AND id = @PaymentId
                    RETURNING
                        id AS Id,
                        tenant_id AS TenantId,
                        payment_number AS PaymentNumber,
                        invoice_id AS InvoiceId,
                        @InvoiceNumber AS InvoiceNumber,
                        patient_name AS PatientName,
                        method AS Method,
                        amount_vnd AS AmountVnd,
                        status AS Status,
                        collected_at_utc AS CollectedAtUtc,
                        reference_code AS ReferenceCode,
                        note AS Note,
                        refund_reason AS RefundReason,
                        created_at_utc AS CreatedAtUtc,
                        updated_at_utc AS UpdatedAtUtc
                    """,
                    new
                    {
                        TenantId = tenantId,
                        PaymentId = paymentId,
                        Note = note,
                        NowUtc = nowUtc.UtcDateTime,
                        invoice.InvoiceNumber
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            var newPaidVnd = await db.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    """
                    SELECT COALESCE(SUM(amount_vnd) FILTER (WHERE status IN ('matched', 'pending')), 0)::bigint
                    FROM billing.clinic_patient_payments
                    WHERE tenant_id = @TenantId AND invoice_id = @InvoiceId
                    """,
                    new { TenantId = tenantId, InvoiceId = invoice.Id },
                    transaction,
                    cancellationToken: cancellationToken));

            var nextInvoiceStatus = newPaidVnd == 0
                ? ClinicInvoiceStatusCodes.Refunded
                : newPaidVnd >= invoice.TotalVnd
                    ? ClinicInvoiceStatusCodes.Paid
                    : ClinicInvoiceStatusCodes.PartiallyPaid;

            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    UPDATE billing.clinic_patient_invoices
                    SET paid_vnd = @PaidVnd,
                        status = @Status,
                        updated_at_utc = @NowUtc
                    WHERE tenant_id = @TenantId AND id = @InvoiceId
                    """,
                    new
                    {
                        TenantId = tenantId,
                        InvoiceId = invoice.Id,
                        PaidVnd = newPaidVnd,
                        Status = nextInvoiceStatus,
                        NowUtc = nowUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return new ClinicPaymentSettlementOperationResult(
                "ok",
                new ClinicPaymentSettlementResponse(
                    updatedPayment.ToResponse(),
                    invoice.Id,
                    newPaidVnd,
                    invoice.TotalVnd,
                    nextInvoiceStatus,
                    PostgresSource));
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ClinicRevenueSummaryResponse> GetRevenueSummaryAsync(
        Guid tenantId,
        string range,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var windowStartDate = range switch
        {
            ClinicRevenueRangeCodes.Range7d => today.AddDays(-6),
            ClinicRevenueRangeCodes.Range30d => today.AddDays(-29),
            ClinicRevenueRangeCodes.Range90d => today.AddDays(-89),
            ClinicRevenueRangeCodes.Range12m => new DateOnly(today.Year, today.Month, 1).AddMonths(-11),
            _ => today.AddDays(-29)
        };
        var windowStartUtc = windowStartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        using var db = _connectionFactory();
        var invoices = (await db.QueryAsync<RevenueInvoiceSampleRow>(
            new CommandDefinition(
                """
                SELECT
                    issued_date AS IssuedDate,
                    total_vnd AS TotalVnd,
                    paid_vnd AS PaidVnd,
                    status AS Status
                FROM billing.clinic_patient_invoices
                WHERE tenant_id = @TenantId
                    AND issued_date >= CAST(@StartDate AS date)
                """,
                new { TenantId = tenantId, StartDate = ToDbDateParameter(windowStartDate) },
                cancellationToken: cancellationToken))).AsList();

        var payments = (await db.QueryAsync<RevenuePaymentSampleRow>(
            new CommandDefinition(
                """
                SELECT
                    collected_at_utc AS CollectedAtUtc,
                    amount_vnd AS AmountVnd,
                    status AS Status
                FROM billing.clinic_patient_payments
                WHERE tenant_id = @TenantId
                    AND collected_at_utc >= @StartUtc
                """,
                new { TenantId = tenantId, StartUtc = windowStartUtc },
                cancellationToken: cancellationToken))).AsList();

        var bars = BuildRevenueBars(range, windowStartDate, today, invoices, payments);
        var activeInvoices = invoices.Where(item => !string.Equals(item.Status, ClinicInvoiceStatusCodes.Void, StringComparison.Ordinal)).ToArray();
        var totalRevenueVnd = activeInvoices.Sum(item => item.TotalVnd);
        var collectedVnd = payments
            .Where(item => !string.Equals(item.Status, ClinicPaymentStatusCodes.Refunded, StringComparison.Ordinal))
            .Sum(item => item.AmountVnd);
        var outstandingVnd = activeInvoices
            .Where(item => item.Status is ClinicInvoiceStatusCodes.Pending or ClinicInvoiceStatusCodes.PartiallyPaid or ClinicInvoiceStatusCodes.Overdue)
            .Sum(item => Math.Max(0L, item.TotalVnd - item.PaidVnd));
        var refundedVnd = payments
            .Where(item => string.Equals(item.Status, ClinicPaymentStatusCodes.Refunded, StringComparison.Ordinal))
            .Sum(item => item.AmountVnd);
        var paidInvoiceCount = activeInvoices.Count(item => string.Equals(item.Status, ClinicInvoiceStatusCodes.Paid, StringComparison.Ordinal));

        return new ClinicRevenueSummaryResponse(
            tenantId,
            range,
            totalRevenueVnd,
            collectedVnd,
            outstandingVnd,
            refundedVnd,
            activeInvoices.Length,
            paidInvoiceCount,
            bars,
            PostgresSource);
    }

    private static IReadOnlyList<ClinicRevenueBarDto> BuildRevenueBars(
        string range,
        DateOnly windowStartDate,
        DateOnly today,
        IReadOnlyList<RevenueInvoiceSampleRow> invoices,
        IReadOnlyList<RevenuePaymentSampleRow> payments)
    {
        var bars = new List<ClinicRevenueBarDto>();

        if (string.Equals(range, ClinicRevenueRangeCodes.Range12m, StringComparison.Ordinal))
        {
            for (var i = 0; i < 12; i++)
            {
                var monthStart = windowStartDate.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);
                var key = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                var label = monthStart.ToString("MM/yyyy", CultureInfo.InvariantCulture);

                var monthInvoices = invoices.Count(item =>
                    !string.Equals(item.Status, ClinicInvoiceStatusCodes.Void, StringComparison.Ordinal)
                    && item.IssuedDate >= monthStart && item.IssuedDate < monthEnd);
                var monthPayments = payments.Where(item =>
                    !string.Equals(item.Status, ClinicPaymentStatusCodes.Refunded, StringComparison.Ordinal)
                    && DateOnly.FromDateTime(item.CollectedAtUtc) >= monthStart
                    && DateOnly.FromDateTime(item.CollectedAtUtc) < monthEnd).ToArray();

                bars.Add(new ClinicRevenueBarDto(
                    key,
                    label,
                    monthPayments.Sum(item => item.AmountVnd),
                    monthInvoices,
                    monthPayments.Length));
            }

            return bars;
        }

        if (string.Equals(range, ClinicRevenueRangeCodes.Range90d, StringComparison.Ordinal))
        {
            for (var cursor = windowStartDate; cursor <= today; cursor = cursor.AddDays(7))
            {
                var bucketEnd = cursor.AddDays(6);
                if (bucketEnd > today)
                {
                    bucketEnd = today;
                }

                var key = cursor.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var label = cursor.ToString("dd/MM", CultureInfo.InvariantCulture);
                var bucketInvoices = invoices.Count(item =>
                    !string.Equals(item.Status, ClinicInvoiceStatusCodes.Void, StringComparison.Ordinal)
                    && item.IssuedDate >= cursor && item.IssuedDate <= bucketEnd);
                var bucketPayments = payments.Where(item =>
                    !string.Equals(item.Status, ClinicPaymentStatusCodes.Refunded, StringComparison.Ordinal)
                    && DateOnly.FromDateTime(item.CollectedAtUtc) >= cursor
                    && DateOnly.FromDateTime(item.CollectedAtUtc) <= bucketEnd).ToArray();

                bars.Add(new ClinicRevenueBarDto(
                    key,
                    label,
                    bucketPayments.Sum(item => item.AmountVnd),
                    bucketInvoices,
                    bucketPayments.Length));
            }

            return bars;
        }

        for (var day = windowStartDate; day <= today; day = day.AddDays(1))
        {
            var key = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var label = day.ToString("dd/MM", CultureInfo.InvariantCulture);
            var dayInvoices = invoices.Count(item =>
                !string.Equals(item.Status, ClinicInvoiceStatusCodes.Void, StringComparison.Ordinal)
                && item.IssuedDate == day);
            var dayPayments = payments.Where(item =>
                !string.Equals(item.Status, ClinicPaymentStatusCodes.Refunded, StringComparison.Ordinal)
                && DateOnly.FromDateTime(item.CollectedAtUtc) == day).ToArray();

            bars.Add(new ClinicRevenueBarDto(
                key,
                label,
                dayPayments.Sum(item => item.AmountVnd),
                dayInvoices,
                dayPayments.Length));
        }

        return bars;
    }

    private static DateTime ToDbDateParameter(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    private static DateTime? ToDbDateParameter(DateOnly? value) => value?.ToDateTime(TimeOnly.MinValue);

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue);
    }

    private sealed record ClinicInvoiceRow(
        Guid Id,
        Guid TenantId,
        string InvoiceNumber,
        Guid? PatientId,
        string PatientName,
        Guid? AppointmentId,
        DateOnly IssuedDate,
        DateOnly? DueDate,
        long SubtotalVnd,
        long DiscountVnd,
        long TotalVnd,
        long PaidVnd,
        string Status,
        string LineItemsJson,
        string Notes,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public ClinicInvoiceResponse ToResponse() => new(
            Id,
            TenantId,
            InvoiceNumber,
            PatientId,
            PatientName,
            AppointmentId,
            IssuedDate,
            DueDate,
            SubtotalVnd,
            DiscountVnd,
            TotalVnd,
            PaidVnd,
            Status,
            ParseLineItems(LineItemsJson),
            Notes,
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(UpdatedAtUtc),
            PostgresSource);

        private static IReadOnlyList<ClinicInvoiceLineItemDto> ParseLineItems(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            return JsonSerializer.Deserialize<ClinicInvoiceLineItemDto[]>(json, JsonOptions) ?? [];
        }
    }

    private sealed record ClinicPaymentRow(
        Guid Id,
        Guid TenantId,
        string PaymentNumber,
        Guid InvoiceId,
        string? InvoiceNumber,
        string PatientName,
        string Method,
        long AmountVnd,
        string Status,
        DateTime CollectedAtUtc,
        string? ReferenceCode,
        string Note,
        string? RefundReason,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public ClinicPaymentResponse ToResponse() => new(
            Id,
            TenantId,
            PaymentNumber,
            InvoiceId,
            InvoiceNumber,
            PatientName,
            Method,
            AmountVnd,
            Status,
            ToUtcOffset(CollectedAtUtc),
            ReferenceCode,
            Note,
            RefundReason,
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(UpdatedAtUtc),
            PostgresSource);
    }

    private sealed record InvoiceLockRow(
        Guid Id,
        string InvoiceNumber,
        string PatientName,
        long TotalVnd,
        long PaidVnd,
        string Status);

    private sealed record PaymentLockRow(
        Guid Id,
        Guid InvoiceId,
        string? InvoiceNumber,
        long AmountVnd,
        string Status);

    private sealed record RevenueInvoiceSampleRow(
        DateOnly IssuedDate,
        long TotalVnd,
        long PaidVnd,
        string Status);

    private sealed record RevenuePaymentSampleRow(
        DateTime CollectedAtUtc,
        long AmountVnd,
        string Status);
}
