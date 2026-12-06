using System.Net;
using System.Text.Json;
using BookingService.Application;
using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace BookingService.Tests;

/// <summary>
/// Kiểm thử phát sự kiện realtime của <see cref="BookingHandler"/> và tính resilient của <see cref="HttpRealtimeEventDispatcher"/>.
/// </summary>
public sealed class BookingRealtimeDispatchTests
{
    [Fact]
    public async Task CreateAppointmentAsync_ValidInput_DispatchesAppointmentUpdatedAndDashboardKpiRefreshed()
    {
        var repo = Substitute.For<IAppointmentRepository>();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new BookingHandler(repo, dispatcher);
        var tenantId = Guid.NewGuid();

        var created = await handler.CreateAppointmentAsync(
            tenantId,
            "Nguyen Minh Anh",
            "0901234567",
            Guid.NewGuid(),
            "Kham tong quat",
            Guid.NewGuid(),
            "BS. Lan",
            new DateOnly(2026, 6, 20),
            new TimeOnly(9, 0),
            new TimeOnly(9, 30),
            "online",
            "Ghi chu");

        Assert.Equal(2, dispatcher.Events.Count);
        Assert.Contains(dispatcher.Events, e => e.TenantId == tenantId && e.EventName == ClinicRealtimeEventNames.AppointmentUpdated);
        Assert.Contains(dispatcher.Events, e => e.TenantId == tenantId && e.EventName == ClinicRealtimeEventNames.DashboardKpiRefreshed);
        await repo.Received(1).InsertAsync(Arg.Is<AppointmentEntity>(a => a.Id == created.Id));
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidInput_DispatchesAppointmentUpdatedAndDashboardKpiRefreshed()
    {
        var repo = Substitute.For<IAppointmentRepository>();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new BookingHandler(repo, dispatcher);
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        repo.GetByIdAsync(tenantId, appointmentId).Returns(new AppointmentEntity
        {
            Id = appointmentId,
            TenantId = tenantId,
            Status = "confirmed",
            Date = new DateOnly(2026, 6, 20),
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(9, 30)
        });

        var updated = await handler.UpdateStatusAsync(
            tenantId,
            appointmentId,
            "completed",
            "clinic-admin.complete",
            "admin");

        Assert.NotNull(updated);
        Assert.Equal(2, dispatcher.Events.Count);
        Assert.Equal(ClinicRealtimeEventNames.AppointmentUpdated, dispatcher.Events[0].EventName);
        Assert.Equal(ClinicRealtimeEventNames.DashboardKpiRefreshed, dispatcher.Events[1].EventName);
    }

    [Fact]
    public async Task UpdateStatusAsync_NotFound_DoesNotDispatchRealtimeEvents()
    {
        var repo = Substitute.For<IAppointmentRepository>();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new BookingHandler(repo, dispatcher);

        var updated = await handler.UpdateStatusAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "cancelled",
            "clinic-admin.cancel");

        Assert.Null(updated);
        Assert.Empty(dispatcher.Events);
    }

    [Fact]
    public async Task HttpRealtimeEventDispatcher_FailureOrTimeout_NeverThrowsAndLogsWithoutBreakingTransaction()
    {
        var repo = Substitute.For<IAppointmentRepository>();
        var failingFactory = new StubHttpClientFactory(new HttpClient(new FailingHttpMessageHandler())
        {
            BaseAddress = new Uri("http://127.0.0.1:5035"),
            Timeout = TimeSpan.FromSeconds(2)
        });
        var dispatcher = new HttpRealtimeEventDispatcher(
            failingFactory,
            Options.Create(new RealtimeDispatcherOptions
            {
                BaseUrl = "http://127.0.0.1:5035",
                InternalApiKey = "dev-key",
                Timeout = TimeSpan.FromMilliseconds(150)
            }),
            NullLogger<HttpRealtimeEventDispatcher>.Instance);

        var handler = new BookingHandler(repo, dispatcher);
        var tenantId = Guid.NewGuid();

        var created = await handler.CreateAppointmentAsync(
            tenantId,
            "Tran Thi B",
            "0912345678",
            Guid.NewGuid(),
            "Kham tim mach",
            Guid.NewGuid(),
            "BS. Minh",
            new DateOnly(2026, 6, 21),
            new TimeOnly(10, 0),
            new TimeOnly(10, 30),
            "walk_in",
            string.Empty);

        Assert.Equal(tenantId, created.TenantId);
        await repo.Received(1).InsertAsync(Arg.Any<AppointmentEntity>());
    }

    [Fact]
    public async Task HttpRealtimeEventDispatcher_SuccessPath_PostsExpectedPayloadAndApiKeyHeader()
    {
        var capturingHandler = new CapturingHttpMessageHandler();
        var factory = new StubHttpClientFactory(new HttpClient(capturingHandler)
        {
            BaseAddress = new Uri("http://127.0.0.1:5035"),
            Timeout = TimeSpan.FromSeconds(2)
        });
        var dispatcher = new HttpRealtimeEventDispatcher(
            factory,
            Options.Create(new RealtimeDispatcherOptions
            {
                BaseUrl = "http://127.0.0.1:5035",
                InternalApiKey = "internal-secret-test",
                Timeout = TimeSpan.FromSeconds(2)
            }),
            NullLogger<HttpRealtimeEventDispatcher>.Instance);

        var tenantId = Guid.NewGuid();
        await dispatcher.DispatchAsync(
            tenantId,
            ClinicRealtimeEventNames.AppointmentUpdated,
            new { appointmentId = "apt-99" },
            correlationId: "corr-booking-99");

        Assert.Single(capturingHandler.CapturedRequests);
        var captured = capturingHandler.CapturedRequests[0];
        Assert.Equal("/api/internal/realtime/publish", captured.Path);
        Assert.Equal("internal-secret-test", captured.ApiKeyHeader);
        Assert.Equal("corr-booking-99", captured.CorrelationHeader);

        using var doc = JsonDocument.Parse(captured.Body);
        Assert.Equal(tenantId.ToString("D"), doc.RootElement.GetProperty("tenantId").GetString());
        Assert.Equal(ClinicRealtimeEventNames.AppointmentUpdated, doc.RootElement.GetProperty("eventName").GetString());
    }

    [Fact]
    public void AddRealtimeEventDispatcher_WithoutRealtimeGatewayUrl_RegistersNoOpFallback()
    {
        var services = new ServiceCollection();
        services.AddRealtimeEventDispatcher(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        var dispatcher = provider.GetRequiredService<IRealtimeEventDispatcher>();
        Assert.IsType<NoOpRealtimeEventDispatcher>(dispatcher);
    }

    private sealed class RecordingRealtimeDispatcher : IRealtimeEventDispatcher
    {
        public List<(Guid TenantId, string EventName, object? Payload, string? CorrelationId)> Events { get; } = [];

        public Task DispatchAsync(
            Guid tenantId,
            string eventName,
            object? payload = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            Events.Add((tenantId, eventName, payload, correlationId));
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class FailingHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new HttpRequestException("Simulated connection refused");
        }
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public List<(string Path, string? ApiKeyHeader, string? CorrelationHeader, string Body)> CapturedRequests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            var apiKey = request.Headers.TryGetValues(RealtimeDispatcherOptions.InternalApiKeyHeaderName, out var apiKeyValues)
                ? apiKeyValues.FirstOrDefault()
                : null;
            var correlation = request.Headers.TryGetValues(RealtimeDispatcherOptions.CorrelationIdHeaderName, out var corrValues)
                ? corrValues.FirstOrDefault()
                : null;

            CapturedRequests.Add((request.RequestUri?.AbsolutePath ?? string.Empty, apiKey, correlation, body));
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
