using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Realtime;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RealtimeGateway.Api.Endpoints;
using RealtimeGateway.Api.Hubs;
using RealtimeGateway.Api.Realtime;
using RealtimeGateway.Application;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;
using RealtimeGateway.Infrastructure;
using RealtimeGateway.Infrastructure.Realtime;
using Xunit;
using ContractEventNames = ClinicSaaS.Contracts.Realtime.ClinicRealtimeEventNames;

namespace RealtimeGateway.Tests;

/// <summary>
/// Kiểm thử endpoint nội bộ <c>POST /api/internal/realtime/publish</c>, SignalR fan-out theo tenant group và cấu hình Redis Backplane.
/// </summary>
public sealed class InternalRealtimePublishAndBackplaneTests
{
    [Fact]
    public async Task InternalPublish_MissingOrInvalidApiKey_ReturnsUnauthorizedWithoutDispatching()
    {
        var publisher = new InMemoryClinicRealtimePublisher();
        await using var fixture = await CreateInternalFixtureAsync(
            environmentName: Environments.Development,
            configuredApiKey: "secret-internal-key",
            publisher: publisher);

        var tenantId = Guid.NewGuid();
        var payload = new PublishRealtimeEventRequest(
            tenantId,
            ContractEventNames.DashboardKpiRefreshed,
            new { totalAppointments = 10 });

        using var missingKeyRes = await fixture.Client.PostAsJsonAsync(
            InternalRealtimeEndpoints.PublishRoute,
            payload);
        Assert.Equal(HttpStatusCode.Unauthorized, missingKeyRes.StatusCode);

        using var wrongKeyReq = new HttpRequestMessage(HttpMethod.Post, InternalRealtimeEndpoints.PublishRoute)
        {
            Content = JsonContent.Create(payload)
        };
        wrongKeyReq.Headers.Add(InternalRealtimeEndpoints.InternalApiKeyHeaderName, "wrong-key");
        using var wrongKeyRes = await fixture.Client.SendAsync(wrongKeyReq);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongKeyRes.StatusCode);

        Assert.Empty(publisher.GetPublishedForTenant(tenantId));
    }

    [Fact]
    public async Task InternalPublish_ProductionWithoutConfiguredKey_FailsClosedWithUnauthorized()
    {
        var publisher = new InMemoryClinicRealtimePublisher();
        await using var fixture = await CreateInternalFixtureAsync(
            environmentName: Environments.Production,
            configuredApiKey: null,
            publisher: publisher);

        var tenantId = Guid.NewGuid();
        using var req = new HttpRequestMessage(HttpMethod.Post, InternalRealtimeEndpoints.PublishRoute)
        {
            Content = JsonContent.Create(new PublishRealtimeEventRequest(
                tenantId,
                ContractEventNames.NotificationCreated,
                new { title = "Test" }))
        };
        req.Headers.Add(
            InternalRealtimeEndpoints.InternalApiKeyHeaderName,
            InternalRealtimeEndpoints.DevDefaultInternalApiKey);

        using var res = await fixture.Client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Empty(publisher.GetPublishedForTenant(tenantId));
    }

    [Fact]
    public async Task InternalPublish_InvalidPayload_ReturnsBadRequest()
    {
        var publisher = new InMemoryClinicRealtimePublisher();
        await using var fixture = await CreateInternalFixtureAsync(
            environmentName: Environments.Development,
            configuredApiKey: null,
            publisher: publisher);

        using var emptyTenantReq = new HttpRequestMessage(HttpMethod.Post, InternalRealtimeEndpoints.PublishRoute)
        {
            Content = JsonContent.Create(new PublishRealtimeEventRequest(
                Guid.Empty,
                ContractEventNames.AppointmentUpdated,
                new { id = 1 }))
        };
        emptyTenantReq.Headers.Add(
            InternalRealtimeEndpoints.InternalApiKeyHeaderName,
            InternalRealtimeEndpoints.DevDefaultInternalApiKey);
        using var emptyTenantRes = await fixture.Client.SendAsync(emptyTenantReq);
        Assert.Equal(HttpStatusCode.BadRequest, emptyTenantRes.StatusCode);

        using var badEventReq = new HttpRequestMessage(HttpMethod.Post, InternalRealtimeEndpoints.PublishRoute)
        {
            Content = JsonContent.Create(new PublishRealtimeEventRequest(
                Guid.NewGuid(),
                "unsupported.event",
                new { id = 1 }))
        };
        badEventReq.Headers.Add(
            InternalRealtimeEndpoints.InternalApiKeyHeaderName,
            InternalRealtimeEndpoints.DevDefaultInternalApiKey);
        using var badEventRes = await fixture.Client.SendAsync(badEventReq);
        Assert.Equal(HttpStatusCode.BadRequest, badEventRes.StatusCode);
    }

    [Fact]
    public async Task InternalPublish_ValidKeyAndPayload_FansOutToSignalRTargetTenantGroupOnly()
    {
        await using var fixture = await CreateInternalFixtureAsync(
            environmentName: Environments.Development,
            configuredApiKey: "test-internal-key-01",
            publisher: null);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        using var socketA = await ConnectHubWebSocketAsync(fixture, tenantA);
        using var socketB = await ConnectHubWebSocketAsync(fixture, tenantB);

        using var publishReq = new HttpRequestMessage(HttpMethod.Post, InternalRealtimeEndpoints.PublishRoute)
        {
            Content = JsonContent.Create(new PublishRealtimeEventRequest(
                tenantA,
                ContractEventNames.AppointmentUpdated,
                new { appointmentId = "apt-101", status = "confirmed" },
                CorrelationId: "corr-fanout-01"))
        };
        publishReq.Headers.Add(InternalRealtimeEndpoints.InternalApiKeyHeaderName, "test-internal-key-01");

        using var publishRes = await fixture.Client.SendAsync(publishReq);
        Assert.Equal(HttpStatusCode.OK, publishRes.StatusCode);

        var publishBody = await publishRes.Content.ReadFromJsonAsync<PublishRealtimeEventResponse>();
        Assert.NotNull(publishBody);
        Assert.Equal(tenantA, publishBody!.TenantId);
        Assert.Equal(ContractEventNames.AppointmentUpdated, publishBody.EventName);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), publishBody.TenantGroup);
        Assert.Equal("corr-fanout-01", publishBody.CorrelationId);

        var invocationJson = await ReceiveNextInvocationAsync(socketA, TimeSpan.FromSeconds(3));
        Assert.NotNull(invocationJson);
        Assert.Equal(ContractEventNames.AppointmentUpdated, invocationJson!.Value.GetProperty("target").GetString());
        var arg0 = invocationJson.Value.GetProperty("arguments")[0];
        Assert.Equal(tenantA.ToString("D"), arg0.GetProperty("tenantId").GetString());
        Assert.Equal("corr-fanout-01", arg0.GetProperty("correlationId").GetString());
        Assert.Equal("apt-101", arg0.GetProperty("payload").GetProperty("appointmentId").GetString());

        var tenantBReceived = await TryReceiveInvocationWithinAsync(socketB, TimeSpan.FromMilliseconds(350));
        Assert.Null(tenantBReceived);

        await socketA.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
        await socketB.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    [Fact]
    public void RedisBackplane_ConfiguredOutsideTesting_RegistersRedisHubLifetimeManager()
    {
        var devEnv = new TestHostEnvironment { EnvironmentName = Environments.Development };
        var testingEnv = new TestHostEnvironment { EnvironmentName = "Testing" };
        var configWithRedis = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["REDIS_CONNECTION_STRING"] = "127.0.0.1:6379"
            })
            .Build();
        var configWithoutRedis = new ConfigurationBuilder().Build();

        Assert.True(SignalRRedisBackplaneExtensions.ShouldEnableRedisBackplane(configWithRedis, devEnv));
        Assert.False(SignalRRedisBackplaneExtensions.ShouldEnableRedisBackplane(configWithRedis, testingEnv));
        Assert.False(SignalRRedisBackplaneExtensions.ShouldEnableRedisBackplane(configWithoutRedis, devEnv));

        var parsedUri = SignalRRedisBackplaneExtensions.ParseRedisConfiguration("redis://default:pass123@127.0.0.1:6380/2");
        Assert.Equal("default", parsedUri.User);
        Assert.Equal("pass123", parsedUri.Password);
        Assert.Equal(2, parsedUri.DefaultDatabase);
        Assert.False(parsedUri.AbortOnConnectFail);

        var servicesWithRedis = new ServiceCollection();
        servicesWithRedis.AddSignalR().AddClinicRedisBackplaneIfConfigured(configWithRedis, devEnv);
        Assert.Contains(
            servicesWithRedis,
            d => d.ServiceType == typeof(HubLifetimeManager<>)
                && d.ImplementationType == typeof(RedisHubLifetimeManager<>));

        var servicesInTesting = new ServiceCollection();
        servicesInTesting.AddSignalR().AddClinicRedisBackplaneIfConfigured(configWithRedis, testingEnv);
        Assert.DoesNotContain(
            servicesInTesting,
            d => d.ImplementationType == typeof(RedisHubLifetimeManager<>));
    }

    private static async Task<InternalRealtimeFixture> CreateInternalFixtureAsync(
        string environmentName,
        string? configuredApiKey,
        IClinicRealtimePublisher? publisher)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        if (!string.IsNullOrWhiteSpace(configuredApiKey))
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InternalRealtime:ApiKey"] = configuredApiKey
            });
        }

        builder.Services.AddRealtimeGatewayApplication();
        builder.Services.AddRealtimeGatewayInfrastructure();
        if (publisher is not null)
        {
            builder.Services.AddSingleton(publisher);
        }
        else
        {
            builder.Services.AddSingleton<IClinicRealtimePublisher, SignalRClinicRealtimePublisher>();
        }

        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSignalR();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapInternalRealtimeEndpoints();
        app.MapClinicRealtimeHubs();
        await app.StartAsync();

        return new InternalRealtimeFixture(app, app.GetTestServer(), app.GetTestClient());
    }

    private static async Task<WebSocket> ConnectHubWebSocketAsync(InternalRealtimeFixture fixture, Guid tenantId)
    {
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = RoleNames.ClinicAdmin,
            ["sub"] = $"admin-{tenantId:N}"
        });

        using var negotiateRes = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, negotiateRes.StatusCode);

        using var negotiateDoc = JsonDocument.Parse(await negotiateRes.Content.ReadAsStringAsync());
        var connectionToken = negotiateDoc.RootElement.TryGetProperty("connectionToken", out var tokenElement)
            ? tokenElement.GetString()
            : negotiateDoc.RootElement.GetProperty("connectionId").GetString();

        var wsClient = fixture.Server.CreateWebSocketClient();
        var socket = await wsClient.ConnectAsync(
            new Uri($"ws://localhost/hubs/clinic-events?id={Uri.EscapeDataString(connectionToken!)}&access_token={Uri.EscapeDataString(token)}"),
            CancellationToken.None);

        var handshakeBytes = Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e");
        await socket.SendAsync(handshakeBytes, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);

        var handshakeReply = await ReceiveSingleFrameAsync(socket, TimeSpan.FromSeconds(2));
        Assert.Equal("{}", handshakeReply);
        return socket;
    }

    private static async Task<JsonElement?> ReceiveNextInvocationAsync(WebSocket socket, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        while (!cts.IsCancellationRequested)
        {
            var payload = await ReceiveRawTextAsync(socket, cts.Token);
            if (payload is null)
            {
                return null;
            }

            foreach (var frame in payload.Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
            {
                using var doc = JsonDocument.Parse(frame);
                if (doc.RootElement.TryGetProperty("type", out var typeProp) && typeProp.GetInt32() == 1)
                {
                    return doc.RootElement.Clone();
                }
            }
        }

        return null;
    }

    private static async Task<JsonElement?> TryReceiveInvocationWithinAsync(WebSocket socket, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            while (!cts.IsCancellationRequested)
            {
                var payload = await ReceiveRawTextAsync(socket, cts.Token);
                if (payload is null)
                {
                    return null;
                }

                foreach (var frame in payload.Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
                {
                    using var doc = JsonDocument.Parse(frame);
                    if (doc.RootElement.TryGetProperty("type", out var typeProp) && typeProp.GetInt32() == 1)
                    {
                        return doc.RootElement.Clone();
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }

        return null;
    }

    private static async Task<string> ReceiveSingleFrameAsync(WebSocket socket, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var text = await ReceiveRawTextAsync(socket, cts.Token) ?? string.Empty;
        var sep = text.IndexOf('\u001e');
        return sep >= 0 ? text[..sep] : text;
    }

    private static async Task<string?> ReceiveRawTextAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var ms = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }

    private static string CreateUnsignedJwt(IReadOnlyDictionary<string, object?> claims)
    {
        static string Encode(object value) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        return $"{Encode(new { alg = "none", typ = "JWT" })}.{Encode(claims)}.sig";
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "RealtimeGateway.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private sealed record InternalRealtimeFixture(
        WebApplication App,
        TestServer Server,
        HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
