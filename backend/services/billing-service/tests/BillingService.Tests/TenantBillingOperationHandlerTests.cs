using BillingService.Application.Billing;
using ClinicSaaS.Contracts.Billing;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Unit test cho handler ghi operation-intent billing cua Owner Admin.
/// </summary>
public sealed class TenantBillingOperationHandlerTests
{
    /// <summary>
    /// Xac nhan reminder intent hop le duoc persist voi tenant scope va status queued.
    /// </summary>
    [Fact]
    public async Task RequestReminderAsync_ValidRequest_PersistsQueuedOperation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var invoiceId = Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb");
        var repository = new RecordingBillingOperationRequestRepository();
        var handler = new TenantBillingOperationHandler(repository);
        var request = new TenantBillingOperationRequest(
            invoiceId,
            null,
            "Nhac thanh toan hoa don qua email",
            "owner@clinic.local");

        var result = await handler.RequestReminderAsync(tenantId, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value!.OperationId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("reminder", result.Value.OperationType);
        Assert.Equal("queued", result.Value.Status);
        Assert.Equal(invoiceId, repository.LastOperation!.InvoiceId);
    }

    /// <summary>
    /// Xac nhan plan-change intent bat buoc co target plan code.
    /// </summary>
    [Fact]
    public async Task RequestPlanChangeAsync_MissingTargetPlan_ReturnsValidation()
    {
        var handler = new TenantBillingOperationHandler(new RecordingBillingOperationRequestRepository());
        var request = new TenantBillingOperationRequest(
            null,
            null,
            "Nang cap goi cho tenant",
            "owner@clinic.local");

        var result = await handler.RequestPlanChangeAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("targetPlanCode", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xac nhan list operation chi doc cac row thuoc tenant duoc yeu cau.
    /// </summary>
    [Fact]
    public async Task ListOperationRequestsAsync_ValidTenant_ReturnsRepositoryRows()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var operation = BillingOperationFactory.Create(tenantId, "export");
        var handler = new TenantBillingOperationHandler(new RecordingBillingOperationRequestRepository(operation));

        var result = await handler.ListOperationRequestsAsync(tenantId, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(operation.OperationId, item.OperationId);
        Assert.Equal(tenantId, item.TenantId);
        Assert.Equal("export", item.OperationType);
    }

    private sealed class RecordingBillingOperationRequestRepository : ITenantBillingOperationRequestRepository
    {
        private readonly TenantBillingOperationResponse? _existingOperation;

        public RecordingBillingOperationRequestRepository(TenantBillingOperationResponse? existingOperation = null)
        {
            _existingOperation = existingOperation;
        }

        public TenantBillingOperationCreateModel? LastOperation { get; private set; }

        public Task<TenantBillingOperationResponse> CreateAsync(
            TenantBillingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            LastOperation = operation;
            return Task.FromResult(new TenantBillingOperationResponse(
                Guid.NewGuid(),
                operation.TenantId,
                operation.OperationType,
                "queued",
                operation.InvoiceId,
                operation.TargetPlanCode,
                operation.RequestedBy,
                operation.Reason,
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)));
        }

        public Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
            Guid tenantId,
            int limit,
            string? status,
            string? operationType,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<TenantBillingOperationResponse> items =
                _existingOperation?.TenantId == tenantId
                    ? [_existingOperation]
                    : [];
            items = items
                .Where(item => status is null || item.Status == status)
                .Where(item => operationType is null || item.OperationType == operationType)
                .Take(limit)
                .ToList();
            return Task.FromResult(items);
        }

        public Task<TenantBillingOperationResponse?> GetAsync(
            Guid tenantId,
            Guid operationId,
            CancellationToken cancellationToken)
        {
            var item = _existingOperation?.TenantId == tenantId && _existingOperation.OperationId == operationId
                ? _existingOperation
                : null;
            return Task.FromResult(item);
        }

        public Task<TenantBillingOperationMetadataResponse?> GetMetadataAsync(
            Guid tenantId,
            Guid operationId,
            CancellationToken cancellationToken)
        {
            var item = _existingOperation?.TenantId == tenantId && _existingOperation.OperationId == operationId
                ? new TenantBillingOperationMetadataResponse(operationId, tenantId, "{}", "test-stub")
                : null;
            return Task.FromResult(item);
        }

        public Task<TenantBillingOperationResponse?> CancelOperationAsync(
            Guid tenantId,
            Guid operationId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            var item = _existingOperation?.TenantId == tenantId && _existingOperation.OperationId == operationId
                ? _existingOperation with { Status = "cancelled" }
                : null;
            return Task.FromResult(item);
        }

        public Task<TenantBillingOperationResponse?> RetryOperationAsync(
            Guid tenantId,
            Guid operationId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            var item = _existingOperation?.TenantId == tenantId && _existingOperation.OperationId == operationId
                ? _existingOperation with { Status = "queued" }
                : null;
            return Task.FromResult(item);
        }

        public Task<TenantBillingOperationSummaryResponse> GetSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            var matches = _existingOperation?.TenantId == tenantId ? 1 : 0;
            return Task.FromResult(new TenantBillingOperationSummaryResponse(
                tenantId,
                matches,
                matches,
                0,
                0,
                0,
                0,
                matches == 1 ? _existingOperation!.CreatedAtUtc : null,
                null,
                null,
                "test-stub"));
        }

        public Task<IReadOnlyCollection<TenantBillingRefundLedgerResponse>> ListRefundLedgerAsync(
            Guid tenantId,
            int limit,
            string? status,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantBillingRefundLedgerResponse>>([]);
        }

        public Task<TenantBillingRefundLedgerSummaryResponse> GetRefundLedgerSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new TenantBillingRefundLedgerSummaryResponse(
                tenantId,
                0,
                0,
                0,
                0,
                0,
                0,
                0m,
                0m,
                0m,
                null,
                null,
                null,
                "test-stub"));
        }

        public Task<TenantBillingRefundLedgerResponse?> GetRefundLedgerAsync(
            Guid tenantId,
            Guid refundLedgerId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundLedgerResponse?>(null);
        }

        public Task<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>> ListRefundProviderOutboxAsync(
            Guid tenantId,
            int limit,
            string? status,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>>([]);
        }

        public Task<TenantBillingRefundProviderOutboxSummaryResponse> GetRefundProviderOutboxSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new TenantBillingRefundProviderOutboxSummaryResponse(
                tenantId,
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                null,
                "test-stub"));
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> GetRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> RetryRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> CancelRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }
    }

    private static class BillingOperationFactory
    {
        public static TenantBillingOperationResponse Create(Guid tenantId, string operationType)
        {
            return new TenantBillingOperationResponse(
                Guid.Parse("dddddddd-1111-4222-8333-eeeeeeeeeeee"),
                tenantId,
                operationType,
                "queued",
                null,
                null,
                "owner@clinic.local",
                "Review billing operation",
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero));
        }
    }
}
