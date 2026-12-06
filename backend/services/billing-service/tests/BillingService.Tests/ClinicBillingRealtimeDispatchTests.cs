using System.Net;
using BillingService.Application.ClinicBilling;
using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Kiểm thử phát sự kiện realtime của <see cref="ClinicBillingHandler"/> và hành vi không làm fail transaction khi Realtime Gateway lỗi.
/// </summary>
public sealed class ClinicBillingRealtimeDispatchTests
{
    [Fact]
    public async Task BillingLifecycle_SuccessOperations_DispatchDashboardKpiRefreshed()
    {
        var repository = new ClinicBillingHandlerTests.InMemoryClinicBillingRepository();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new ClinicBillingHandler(repository, dispatcher);
        var tenantId = Guid.NewGuid();

        var invoiceResult = await handler.CreateInvoiceAsync(
            tenantId,
            new CreateClinicInvoiceRequest(
                null,
                "Le Minh",
                null,
                null,
                null,
                0,
                [new ClinicInvoiceLineItemDto("Kham tong quat", 1, 500_000, 500_000)],
                null,
                "INV-RT-01"),
            CancellationToken.None);
        Assert.True(invoiceResult.IsSuccess);

        var collectResult = await handler.CollectPaymentAsync(
            tenantId,
            invoiceResult.Value!.Id,
            new CollectClinicPaymentRequest("VietQR", 500_000, "VQR-RT-01", "Thu du", null),
            CancellationToken.None);
        Assert.True(collectResult.IsSuccess);

        var refundReqResult = await handler.RequestPaymentRefundAsync(
            tenantId,
            collectResult.Value!.Payment.Id,
            new RequestClinicPaymentRefundRequest("Doi lich", "cashier"),
            CancellationToken.None);
        Assert.True(refundReqResult.IsSuccess);

        var refundCompleteResult = await handler.CompletePaymentRefundAsync(
            tenantId,
            collectResult.Value.Payment.Id,
            new CompleteClinicPaymentRefundRequest("Da hoan", "accountant", null),
            CancellationToken.None);
        Assert.True(refundCompleteResult.IsSuccess);

        Assert.Equal(4, dispatcher.Events.Count);
        Assert.All(dispatcher.Events, evt =>
        {
            Assert.Equal(tenantId, evt.TenantId);
            Assert.Equal(ClinicRealtimeEventNames.DashboardKpiRefreshed, evt.EventName);
        });
    }

    [Fact]
    public async Task BillingOperations_ValidationAndConflictErrors_DoNotDispatchRealtimeEvents()
    {
        var repository = new ClinicBillingHandlerTests.InMemoryClinicBillingRepository();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new ClinicBillingHandler(repository, dispatcher);

        var badInvoice = await handler.CreateInvoiceAsync(
            Guid.NewGuid(),
            new CreateClinicInvoiceRequest(null, "", null, null, null, 0, [], null, null),
            CancellationToken.None);
        Assert.False(badInvoice.IsSuccess);

        var missingPayment = await handler.CompletePaymentRefundAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            CancellationToken.None);
        Assert.False(missingPayment.IsSuccess);

        Assert.Empty(dispatcher.Events);
    }

    [Fact]
    public async Task CreateInvoiceAsync_WhenRealtimeGatewayReturns503_StillSucceedsWithoutThrowing()
    {
        var repository = new ClinicBillingHandlerTests.InMemoryClinicBillingRepository();
        var httpDispatcher = new HttpRealtimeEventDispatcher(
            new StubHttpClientFactory(new HttpClient(new StatusCodeMessageHandler(HttpStatusCode.ServiceUnavailable))
            {
                BaseAddress = new Uri("http://127.0.0.1:5035"),
                Timeout = TimeSpan.FromSeconds(2)
            }),
            Options.Create(new RealtimeDispatcherOptions
            {
                BaseUrl = "http://127.0.0.1:5035",
                InternalApiKey = "dev-key",
                Timeout = TimeSpan.FromSeconds(2)
            }),
            NullLogger<HttpRealtimeEventDispatcher>.Instance);

        var handler = new ClinicBillingHandler(repository, httpDispatcher);
        var result = await handler.CreateInvoiceAsync(
            Guid.NewGuid(),
            new CreateClinicInvoiceRequest(
                null,
                "Nguyen Van C",
                null,
                null,
                null,
                0,
                [new ClinicInvoiceLineItemDto("Xet nghiem", 1, 250_000, 250_000)],
                null,
                "INV-RESILIENT-01"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(repository.Invoices);
    }

    private sealed class RecordingRealtimeDispatcher : IRealtimeEventDispatcher
    {
        public List<(Guid TenantId, string EventName, object? Payload)> Events { get; } = [];

        public Task DispatchAsync(
            Guid tenantId,
            string eventName,
            object? payload = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            Events.Add((tenantId, eventName, payload));
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StatusCodeMessageHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(statusCode));
        }
    }
}
