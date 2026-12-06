using BillingService.Application.ClinicBilling;
using ClinicSaaS.Contracts.Billing;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Unit test cho <see cref="ClinicBillingHandler"/> (hoa don benh nhan, thu tien, hoan tien, doanh thu).
/// </summary>
public sealed class ClinicBillingHandlerTests
{
    [Fact]
    public async Task CreateInvoiceAsync_ValidLineItems_ComputesSubtotalAndTotal()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);
        var tenantId = Guid.NewGuid();

        var result = await handler.CreateInvoiceAsync(
            tenantId,
            new CreateClinicInvoiceRequest(
                null,
                "Nguyen Minh Anh",
                null,
                null,
                null,
                50_000,
                [
                    new ClinicInvoiceLineItemDto("Kham Noi", 1, 300_000, 300_000),
                    new ClinicInvoiceLineItemDto("Xet nghiem mau", 2, 150_000, 0)
                ],
                "Ghi chu",
                null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(600_000, result.Value.SubtotalVnd);
        Assert.Equal(50_000, result.Value.DiscountVnd);
        Assert.Equal(550_000, result.Value.TotalVnd);
        Assert.Equal(0, result.Value.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.Pending, result.Value.Status);
        Assert.StartsWith("INV-", result.Value.InvoiceNumber, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateInvoiceAsync_DiscountExceedsSubtotal_ReturnsValidationError()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);

        var result = await handler.CreateInvoiceAsync(
            Guid.NewGuid(),
            new CreateClinicInvoiceRequest(
                null,
                "Nguyen Minh Anh",
                null,
                null,
                null,
                500_000,
                [new ClinicInvoiceLineItemDto("Kham Noi", 1, 300_000, 300_000)],
                null,
                null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinic_billing.validation", result.Error.Code);
    }

    [Fact]
    public async Task CollectPaymentAndRefundFlow_TransitionsPaidPartialAndRefundedCorrectly()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);
        var tenantId = Guid.NewGuid();

        var createdInvoice = (await handler.CreateInvoiceAsync(
            tenantId,
            new CreateClinicInvoiceRequest(
                null,
                "Tran Quoc Bao",
                null,
                null,
                null,
                0,
                [new ClinicInvoiceLineItemDto("Goi kham tong quat", 1, 1_000_000, 1_000_000)],
                null,
                "INV-TEST-01"),
            CancellationToken.None)).Value!;

        var firstCollect = await handler.CollectPaymentAsync(
            tenantId,
            createdInvoice.Id,
            new CollectClinicPaymentRequest("vietqr", 400_000, "VQR-1", "Tam ung 1", null),
            CancellationToken.None);

        Assert.True(firstCollect.IsSuccess);
        Assert.Equal("VietQR", firstCollect.Value!.Payment.Method);
        Assert.Equal(400_000, firstCollect.Value.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.PartiallyPaid, firstCollect.Value.InvoiceStatus);

        var secondCollect = await handler.CollectPaymentAsync(
            tenantId,
            createdInvoice.Id,
            new CollectClinicPaymentRequest("Cash", 600_000, null, "Thanh toan du", null),
            CancellationToken.None);

        Assert.True(secondCollect.IsSuccess);
        Assert.Equal(1_000_000, secondCollect.Value!.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.Paid, secondCollect.Value.InvoiceStatus);

        var refundReq = await handler.RequestPaymentRefundAsync(
            tenantId,
            firstCollect.Value.Payment.Id,
            new RequestClinicPaymentRefundRequest("Doi phuong thuc thanh toan", "cashier"),
            CancellationToken.None);

        Assert.True(refundReq.IsSuccess);
        Assert.Equal(ClinicPaymentStatusCodes.RefundRequested, refundReq.Value!.Status);

        var refundComplete = await handler.CompletePaymentRefundAsync(
            tenantId,
            firstCollect.Value.Payment.Id,
            new CompleteClinicPaymentRefundRequest("Da hoan tien qua VietQR", "accountant", null),
            CancellationToken.None);

        Assert.True(refundComplete.IsSuccess);
        Assert.Equal(ClinicPaymentStatusCodes.Refunded, refundComplete.Value!.Payment.Status);
        Assert.Equal(600_000, refundComplete.Value.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.PartiallyPaid, refundComplete.Value.InvoiceStatus);

        var secondRefundReq = await handler.RequestPaymentRefundAsync(
            tenantId,
            secondCollect.Value.Payment.Id,
            new RequestClinicPaymentRefundRequest("Huy don", "cashier"),
            CancellationToken.None);
        Assert.True(secondRefundReq.IsSuccess);

        var secondRefundComplete = await handler.CompletePaymentRefundAsync(
            tenantId,
            secondCollect.Value.Payment.Id,
            null,
            CancellationToken.None);

        Assert.True(secondRefundComplete.IsSuccess);
        Assert.Equal(0, secondRefundComplete.Value!.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.Refunded, secondRefundComplete.Value.InvoiceStatus);
    }

    [Fact]
    public async Task RequestPaymentRefundAsync_MissingReason_ReturnsValidationError()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);

        var result = await handler.RequestPaymentRefundAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new RequestClinicPaymentRefundRequest("   ", null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinic_billing.validation", result.Error.Code);
    }

    [Fact]
    public async Task CompletePaymentRefundAsync_NotRequested_ReturnsConflict()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);
        var tenantId = Guid.NewGuid();
        var invoice = (await handler.CreateInvoiceAsync(
            tenantId,
            new CreateClinicInvoiceRequest(null, "Le A", null, null, null, 0, [new ClinicInvoiceLineItemDto("Kham", 1, 200_000, 200_000)], null, null),
            CancellationToken.None)).Value!;
        var payment = (await handler.CollectPaymentAsync(
            tenantId,
            invoice.Id,
            new CollectClinicPaymentRequest("Cash", 200_000, null, null, null),
            CancellationToken.None)).Value!.Payment;

        var result = await handler.CompletePaymentRefundAsync(tenantId, payment.Id, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinic_billing.conflict", result.Error.Code);
    }

    [Fact]
    public async Task CompletePaymentRefundAsync_WithRemainingMatchedPayment_RecalculatesPaidVndFromMatchedAndPendingOnly()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var invoice = (await handler.CreateInvoiceAsync(
            tenantId,
            new CreateClinicInvoiceRequest(
                null,
                "Nguyen Van C",
                null,
                null,
                null,
                0,
                [new ClinicInvoiceLineItemDto("Goi xet nghiem", 1, 1_000_000, 1_000_000)],
                null,
                "INV-SEED-REFUND-01"),
            CancellationToken.None)).Value!;

        var paymentAId = Guid.NewGuid();
        var paymentBId = Guid.NewGuid();
        repository.Payments.Add(new ClinicPaymentResponse(
            paymentAId,
            tenantId,
            "PAY-A",
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.PatientName,
            ClinicPaymentMethodCodes.VNPay,
            400_000,
            ClinicPaymentStatusCodes.RefundRequested,
            now,
            "VNP-A",
            "Yeu cau hoan",
            "Doi lich",
            now,
            now,
            "postgresql-live"));
        repository.Payments.Add(new ClinicPaymentResponse(
            paymentBId,
            tenantId,
            "PAY-B",
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.PatientName,
            ClinicPaymentMethodCodes.Cash,
            600_000,
            ClinicPaymentStatusCodes.Matched,
            now,
            null,
            "Da thu",
            null,
            now,
            now,
            "postgresql-live"));

        // Gia su paid_vnd ban dau bang B (600_000), khong bao gom A (refund_requested).
        var invoiceIdx = repository.Invoices.FindIndex(x => x.Id == invoice.Id);
        repository.Invoices[invoiceIdx] = invoice with { PaidVnd = 600_000, Status = ClinicInvoiceStatusCodes.PartiallyPaid };

        var completed = await handler.CompletePaymentRefundAsync(
            tenantId,
            paymentAId,
            new CompleteClinicPaymentRefundRequest("Hoan xong A", "accountant", null),
            CancellationToken.None);

        Assert.True(completed.IsSuccess);
        Assert.NotNull(completed.Value);
        Assert.Equal(ClinicPaymentStatusCodes.Refunded, completed.Value.Payment.Status);
        Assert.Equal(600_000, completed.Value.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.PartiallyPaid, completed.Value.InvoiceStatus);
    }

    [Fact]
    public async Task GetRevenueSummaryAsync_InvalidRange_ReturnsValidationError()
    {
        var repository = new InMemoryClinicBillingRepository();
        var handler = new ClinicBillingHandler(repository);

        var result = await handler.GetRevenueSummaryAsync(Guid.NewGuid(), "1y", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinic_billing.validation", result.Error.Code);
    }

    internal sealed class InMemoryClinicBillingRepository : IClinicBillingRepository
    {
        public List<ClinicInvoiceResponse> Invoices { get; } = [];
        public List<ClinicPaymentResponse> Payments { get; } = [];

        public Task<IReadOnlyList<ClinicInvoiceResponse>> ListInvoicesAsync(
            Guid tenantId,
            string? status,
            string? search,
            int limit,
            CancellationToken cancellationToken)
        {
            IEnumerable<ClinicInvoiceResponse> query = Invoices.Where(x => x.TenantId == tenantId);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(x => x.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(x =>
                    x.InvoiceNumber.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || x.PatientName.Contains(search, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult<IReadOnlyList<ClinicInvoiceResponse>>(query.Take(limit).ToArray());
        }

        public Task<ClinicInvoiceResponse?> GetInvoiceAsync(Guid tenantId, Guid invoiceId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Invoices.FirstOrDefault(x => x.TenantId == tenantId && x.Id == invoiceId));
        }

        public Task<ClinicInvoiceResponse> CreateInvoiceAsync(CreateClinicInvoiceModel model, CancellationToken cancellationToken)
        {
            var created = new ClinicInvoiceResponse(
                model.Id,
                model.TenantId,
                model.InvoiceNumber,
                model.PatientId,
                model.PatientName,
                model.AppointmentId,
                model.IssuedDate,
                model.DueDate,
                model.SubtotalVnd,
                model.DiscountVnd,
                model.TotalVnd,
                0,
                ClinicInvoiceStatusCodes.Pending,
                model.LineItems,
                model.Notes,
                model.NowUtc,
                model.NowUtc,
                "postgresql-live");
            Invoices.Insert(0, created);
            return Task.FromResult(created);
        }

        public Task<IReadOnlyList<ClinicPaymentResponse>> ListPaymentsAsync(
            Guid tenantId,
            string? status,
            int limit,
            CancellationToken cancellationToken)
        {
            IEnumerable<ClinicPaymentResponse> query = Payments.Where(x => x.TenantId == tenantId);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(x => x.Status == status);

            return Task.FromResult<IReadOnlyList<ClinicPaymentResponse>>(query.Take(limit).ToArray());
        }

        public Task<ClinicPaymentSettlementOperationResult> CollectPaymentAsync(CollectClinicPaymentModel model, CancellationToken cancellationToken)
        {
            var index = Invoices.FindIndex(x => x.TenantId == model.TenantId && x.Id == model.InvoiceId);
            if (index < 0)
                return Task.FromResult(new ClinicPaymentSettlementOperationResult("not_found"));

            var invoice = Invoices[index];
            if (invoice.Status is ClinicInvoiceStatusCodes.Void or ClinicInvoiceStatusCodes.Refunded or ClinicInvoiceStatusCodes.Paid)
                return Task.FromResult(new ClinicPaymentSettlementOperationResult("conflict"));

            var payment = new ClinicPaymentResponse(
                model.PaymentId,
                model.TenantId,
                model.PaymentNumber,
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.PatientName,
                model.Method,
                model.AmountVnd,
                ClinicPaymentStatusCodes.Matched,
                model.CollectedAtUtc,
                model.ReferenceCode,
                model.Note,
                null,
                model.CollectedAtUtc,
                model.CollectedAtUtc,
                "postgresql-live");
            Payments.Insert(0, payment);

            var paidVnd = Payments
                .Where(p => p.TenantId == model.TenantId && p.InvoiceId == invoice.Id && p.Status is ClinicPaymentStatusCodes.Matched or ClinicPaymentStatusCodes.Pending)
                .Sum(p => p.AmountVnd);
            var nextStatus = paidVnd >= invoice.TotalVnd ? ClinicInvoiceStatusCodes.Paid : ClinicInvoiceStatusCodes.PartiallyPaid;
            Invoices[index] = invoice with { PaidVnd = paidVnd, Status = nextStatus, UpdatedAtUtc = model.CollectedAtUtc };

            return Task.FromResult(new ClinicPaymentSettlementOperationResult(
                "ok",
                new ClinicPaymentSettlementResponse(payment, invoice.Id, paidVnd, invoice.TotalVnd, nextStatus, "postgresql-live")));
        }

        public Task<ClinicPaymentRefundRequestResult> RequestPaymentRefundAsync(
            Guid tenantId,
            Guid paymentId,
            string reason,
            DateTimeOffset nowUtc,
            CancellationToken cancellationToken)
        {
            var index = Payments.FindIndex(x => x.TenantId == tenantId && x.Id == paymentId);
            if (index < 0)
                return Task.FromResult(new ClinicPaymentRefundRequestResult("not_found"));

            var existing = Payments[index];
            if (existing.Status is not (ClinicPaymentStatusCodes.Matched or ClinicPaymentStatusCodes.Pending))
                return Task.FromResult(new ClinicPaymentRefundRequestResult("conflict"));

            var updated = existing with
            {
                Status = ClinicPaymentStatusCodes.RefundRequested,
                RefundReason = reason,
                UpdatedAtUtc = nowUtc
            };
            Payments[index] = updated;
            return Task.FromResult(new ClinicPaymentRefundRequestResult("ok", updated));
        }

        public Task<ClinicPaymentSettlementOperationResult> CompletePaymentRefundAsync(
            Guid tenantId,
            Guid paymentId,
            string? note,
            DateTimeOffset nowUtc,
            CancellationToken cancellationToken)
        {
            var pIndex = Payments.FindIndex(x => x.TenantId == tenantId && x.Id == paymentId);
            if (pIndex < 0)
                return Task.FromResult(new ClinicPaymentSettlementOperationResult("not_found"));

            var existing = Payments[pIndex];
            if (existing.Status != ClinicPaymentStatusCodes.RefundRequested)
                return Task.FromResult(new ClinicPaymentSettlementOperationResult("conflict"));

            var updatedPayment = existing with
            {
                Status = ClinicPaymentStatusCodes.Refunded,
                Note = note ?? existing.Note,
                UpdatedAtUtc = nowUtc
            };
            Payments[pIndex] = updatedPayment;

            var iIndex = Invoices.FindIndex(x => x.TenantId == tenantId && x.Id == existing.InvoiceId);
            var invoice = Invoices[iIndex];
            var newPaidVnd = Payments
                .Where(p => p.TenantId == tenantId
                    && p.InvoiceId == invoice.Id
                    && p.Status is ClinicPaymentStatusCodes.Matched or ClinicPaymentStatusCodes.Pending)
                .Sum(p => p.AmountVnd);
            var nextStatus = newPaidVnd == 0
                ? ClinicInvoiceStatusCodes.Refunded
                : newPaidVnd >= invoice.TotalVnd
                    ? ClinicInvoiceStatusCodes.Paid
                    : ClinicInvoiceStatusCodes.PartiallyPaid;
            Invoices[iIndex] = invoice with { PaidVnd = newPaidVnd, Status = nextStatus, UpdatedAtUtc = nowUtc };

            return Task.FromResult(new ClinicPaymentSettlementOperationResult(
                "ok",
                new ClinicPaymentSettlementResponse(updatedPayment, invoice.Id, newPaidVnd, invoice.TotalVnd, nextStatus, "postgresql-live")));
        }

        public Task<ClinicRevenueSummaryResponse> GetRevenueSummaryAsync(Guid tenantId, string range, CancellationToken cancellationToken)
        {
            var tenantInvoices = Invoices.Where(x => x.TenantId == tenantId && x.Status != ClinicInvoiceStatusCodes.Void).ToArray();
            var tenantPayments = Payments.Where(x => x.TenantId == tenantId).ToArray();
            return Task.FromResult(new ClinicRevenueSummaryResponse(
                tenantId,
                range,
                tenantInvoices.Sum(x => x.TotalVnd),
                tenantPayments.Where(x => x.Status != ClinicPaymentStatusCodes.Refunded).Sum(x => x.AmountVnd),
                tenantInvoices.Where(x => x.Status is ClinicInvoiceStatusCodes.Pending or ClinicInvoiceStatusCodes.PartiallyPaid or ClinicInvoiceStatusCodes.Overdue).Sum(x => Math.Max(0, x.TotalVnd - x.PaidVnd)),
                tenantPayments.Where(x => x.Status == ClinicPaymentStatusCodes.Refunded).Sum(x => x.AmountVnd),
                tenantInvoices.Length,
                tenantInvoices.Count(x => x.Status == ClinicInvoiceStatusCodes.Paid),
                [new ClinicRevenueBarDto("2026-05", "05/2026", tenantPayments.Where(x => x.Status != ClinicPaymentStatusCodes.Refunded).Sum(x => x.AmountVnd), tenantInvoices.Length, tenantPayments.Length)],
                "postgresql-live"));
        }
    }
}
