using System.Net;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Security;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RealtimeGateway.Api.Endpoints;
using RealtimeGateway.Api.Hubs;
using RealtimeGateway.Application;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;
using RealtimeGateway.Infrastructure;
using RealtimeGateway.Infrastructure.Realtime;
using Xunit;

namespace RealtimeGateway.Tests;

/// <summary>
/// Unit test cho RealtimeGateway kiểm tra tenant guard, role validation, publish đúng tenant group và SignalR pipeline.
/// </summary>
public sealed class RealtimeGatewayTests
{
    /// <summary>
    /// Xác nhận validator chặn yêu cầu đăng ký kênh realtime khi thiếu hoặc rỗng TenantId.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_EmptyTenantId_ReturnsValidationFailure()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();

        var result = validator.Validate(Guid.Empty, RoleNames.ClinicAdmin);

        Assert.False(result.IsSuccess);
        Assert.Equal("realtime.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận validator chặn vai trò rỗng hoặc không nằm trong danh sách role hợp lệ.
    /// </summary>
    /// <param name="invalidRole">Vai trò không hợp lệ cần kiểm tra.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("guest.anonymous")]
    [InlineData(RoleNames.PublicTenant)]
    [InlineData(RoleNames.Patient)]
    public void SubscriptionValidator_InvalidRole_ReturnsValidationFailure(string? invalidRole)
    {
        var validator = new ClinicRealtimeSubscriptionValidator();

        var result = validator.Validate(Guid.NewGuid(), invalidRole);

        Assert.False(result.IsSuccess);
        Assert.Equal("realtime.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("role", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận validator chấp nhận các vai trò hợp lệ và trả về đúng tên tenant group chuẩn hóa.
    /// </summary>
    /// <param name="role">Vai trò hợp lệ thuộc contract RBAC.</param>
    [Theory]
    [InlineData(RoleNames.OwnerSuperAdmin)]
    [InlineData(RoleNames.ClinicAdmin)]
    public void SubscriptionValidator_ValidTenantAndRole_ReturnsExpectedTenantGroup(string role)
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var tenantId = Guid.NewGuid();

        var result = validator.Validate(tenantId, role);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal(role, result.Value.Role);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantId), result.Value.TenantGroup);
    }

    /// <summary>
    /// Xác nhận yêu cầu join kênh bị từ chối khi kết nối không có tenant context hoặc tenant yêu cầu khác tenant của kết nối.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_JoinWithMissingOrMismatchedConnectionTenant_ReturnsValidationFailure()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var requestedTenantId = Guid.NewGuid();

        var missingContext = validator.ValidateJoin(Guid.Empty, requestedTenantId, RoleNames.ClinicAdmin);
        var crossTenant = validator.ValidateJoin(Guid.NewGuid(), requestedTenantId, RoleNames.ClinicAdmin);

        Assert.False(missingContext.IsSuccess);
        Assert.Contains("tenantId", missingContext.Error.Details!.Keys);
        Assert.False(crossTenant.IsSuccess);
        Assert.Contains("tenantId", crossTenant.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận yêu cầu join kênh hợp lệ khi tenant yêu cầu trùng tenant context của kết nối.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_JoinWithMatchingConnectionTenant_ReturnsTenantGroup()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var tenantId = Guid.NewGuid();

        var result = validator.ValidateJoin(tenantId, tenantId, RoleNames.ClinicAdmin);

        Assert.True(result.IsSuccess);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantId), result.Value!.TenantGroup);
    }

    /// <summary>
    /// Xác nhận InMemoryClinicRealtimePublisher phát sự kiện vào đúng tenant group và cô lập hoàn toàn giữa các tenant.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra publish và tenant isolation.</returns>
    [Fact]
    public async Task InMemoryPublisher_ValidEnvelopes_PublishesToIsolatedTenantGroups()
    {
        var publisher = new InMemoryClinicRealtimePublisher();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var appointmentEvent = ClinicRealtimeEnvelope.Create(
            tenantA,
            ClinicRealtimeEventNames.AppointmentUpdated,
            new { appointmentId = Guid.NewGuid(), status = "confirmed" },
            correlationId: "corr-rt-01");
        var notificationEvent = ClinicRealtimeEnvelope.Create(
            tenantA,
            ClinicRealtimeEventNames.NotificationCreated,
            new { title = "Lich hen moi" },
            correlationId: "corr-rt-02");
        var kpiEvent = ClinicRealtimeEnvelope.Create(
            tenantB,
            ClinicRealtimeEventNames.DashboardKpiRefreshed,
            new { totalAppointments = 42 },
            correlationId: "corr-rt-03");

        var groupA1 = await publisher.PublishAsync(appointmentEvent, CancellationToken.None);
        var groupA2 = await publisher.PublishAsync(notificationEvent, CancellationToken.None);
        var groupB = await publisher.PublishAsync(kpiEvent, CancellationToken.None);

        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), groupA1);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), groupA2);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantB), groupB);

        var tenantAMessages = publisher.GetPublishedForTenant(tenantA);
        var tenantBMessages = publisher.GetPublishedForTenant(tenantB);

        Assert.Equal(2, tenantAMessages.Count);
        Assert.All(tenantAMessages, message => Assert.Equal(tenantA, message.TenantId));
        Assert.Equal(ClinicRealtimeEventNames.AppointmentUpdated, tenantAMessages[0].EventName);
        Assert.Equal(ClinicRealtimeEventNames.NotificationCreated, tenantAMessages[1].EventName);

        var singleTenantB = Assert.Single(tenantBMessages);
        Assert.Equal(tenantB, singleTenantB.TenantId);
        Assert.Equal(ClinicRealtimeEventNames.DashboardKpiRefreshed, singleTenantB.EventName);
    }

    /// <summary>
    /// Xác nhận ClinicRealtimeEnvelope chặn tenantId rỗng và tên sự kiện ngoài whitelist được hỗ trợ.
    /// </summary>
    [Fact]
    public void EnvelopeFactory_EmptyTenantOrUnsupportedEvent_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ClinicRealtimeEnvelope.Create(Guid.Empty, ClinicRealtimeEventNames.AppointmentUpdated));

        Assert.Throws<ArgumentException>(() =>
            ClinicRealtimeEnvelope.Create(Guid.NewGuid(), "unknown.event"));
    }

    /// <summary>
    /// Xác nhận SignalR negotiate endpoint chặn request thiếu X-Tenant-Id bằng HTTP 400 qua TenantContextMiddleware.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP status code trên TestServer.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateGatewayFixtureAsync();

        using var missingTenantResponse = await fixture.Client.PostAsync(
            "/hubs/clinic-events/negotiate?negotiateVersion=1",
            content: null);

        Assert.Equal(HttpStatusCode.BadRequest, missingTenantResponse.StatusCode);

        using var validTenantRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/hubs/clinic-events/negotiate?negotiateVersion=1");
        validTenantRequest.Headers.Add(TenantContextMiddleware.TenantHeaderName, Guid.NewGuid().ToString());
        validTenantRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var validTenantResponse = await fixture.Client.SendAsync(validTenantRequest);
        Assert.Equal(HttpStatusCode.OK, validTenantResponse.StatusCode);
    }

    /// <summary>
    /// Xác nhận SignalR negotiate endpoint chấp nhận JWT hợp lệ qua query access_token cho clinic.admin và owner.super_admin.
    /// </summary>
    /// <param name="role">Vai trò hợp lệ nằm trong JWT query access_token.</param>
    /// <returns>Task hoàn tất sau khi kiểm tra negotiate response.</returns>
    [Theory]
    [InlineData(RoleNames.ClinicAdmin)]
    [InlineData(RoleNames.OwnerSuperAdmin)]
    public async Task SignalRHubNegotiate_ValidAccessTokenQuery_ReturnsOk(string role)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = role,
            ["sub"] = "user-rt-01",
            ["email"] = "admin@clinic.local"
        });

        using var response = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.True(
            document.RootElement.TryGetProperty("connectionToken", out _)
            || document.RootElement.TryGetProperty("connectionId", out _));
    }

    /// <summary>
    /// Xác nhận negotiate chấp nhận JWT dùng ClaimTypes.Role URI hoặc mảng roles và trích xuất đầy đủ user claims.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra negotiate với ClaimTypes.Role URI.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_ValidAccessTokenWithClaimTypesRoleUri_ReturnsOk()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            [ClaimTypes.Role] = new[] { RoleNames.ClinicAdmin },
            ["permission"] = "appointments.read notifications.read",
            ["user_id"] = "staff-99",
            ["email"] = "staff99@clinic.local"
        });

        using var response = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận SignalR negotiate trả HTTP 403 khi thiếu vai trò RBAC trên cả JWT lẫn header.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP 403.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_MissingRole_ReturnsForbidden()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var tokenWithoutRole = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["sub"] = "user-no-role"
        });

        using var response = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(tokenWithoutRole)}",
            content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận SignalR negotiate trả HTTP 403 cho role public.tenant hoặc role lạ dù truyền qua access_token hay header.
    /// </summary>
    /// <param name="role">Vai trò không được phép đăng ký kênh nội bộ.</param>
    /// <param name="viaQueryToken">True nếu truyền qua access_token query; false nếu truyền qua X-Clinic-Role header.</param>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP 403.</returns>
    [Theory]
    [InlineData(RoleNames.PublicTenant, true)]
    [InlineData(RoleNames.PublicTenant, false)]
    [InlineData(RoleNames.Patient, true)]
    [InlineData(RoleNames.Patient, false)]
    [InlineData("guest.anonymous", true)]
    public async Task SignalRHubNegotiate_DisallowedOrUnknownRole_ReturnsForbidden(
        string role,
        bool viaQueryToken)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var request = viaQueryToken
            ? new HttpRequestMessage(
                HttpMethod.Post,
                $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(CreateUnsignedJwt(new Dictionary<string, object?> { ["tenant_id"] = tenantId.ToString("D"), ["role"] = role }))}")
            : new HttpRequestMessage(
                HttpMethod.Post,
                "/hubs/clinic-events/negotiate?negotiateVersion=1");

        if (!viaQueryToken)
        {
            request.Headers.Add(TenantContextMiddleware.TenantHeaderName, tenantId.ToString("D"));
            request.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, role);
        }

        using var response = await fixture.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận request bị chặn HTTP 400 khi Authorization Bearer và query access_token mang tenant_id xung đột.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP 400.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_ConflictingBearerAndAccessTokenTenantId_ReturnsBadRequest()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var bearerToken = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = Guid.NewGuid().ToString("D"),
            ["role"] = RoleNames.ClinicAdmin
        });
        var queryToken = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = Guid.NewGuid().ToString("D"),
            ["role"] = RoleNames.ClinicAdmin
        });

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(queryToken)}");
        request.Headers.Add("Authorization", $"Bearer {bearerToken}");

        using var response = await fixture.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận request bị chặn HTTP 400 khi X-Tenant-Id header không khớp claim tenant_id trong access_token.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP 400.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_ConflictingHeaderAndAccessTokenTenantId_ReturnsBadRequest()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = Guid.NewGuid().ToString("D"),
            ["role"] = RoleNames.ClinicAdmin
        });

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}");
        request.Headers.Add(TenantContextMiddleware.TenantHeaderName, Guid.NewGuid().ToString("D"));

        using var response = await fixture.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận negotiate trả HTTP 403 khi role từ JWT xung đột với header X-Clinic-Role/X-Owner-Role hoặc giữa Bearer và access_token.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra các tình huống xung đột vai trò.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_ConflictingRolesAcrossTokenAndHeaders_ReturnsForbidden()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        var clinicJwt = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = RoleNames.ClinicAdmin
        });
        using var headerSpoofRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(clinicJwt)}");
        headerSpoofRequest.Headers.Add(AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName, RoleNames.OwnerSuperAdmin);
        using var headerSpoofResponse = await fixture.Client.SendAsync(headerSpoofRequest);
        Assert.Equal(HttpStatusCode.Forbidden, headerSpoofResponse.StatusCode);

        var publicJwt = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = RoleNames.PublicTenant
        });
        using var publicSpoofRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(publicJwt)}");
        publicSpoofRequest.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, RoleNames.ClinicAdmin);
        using var publicSpoofResponse = await fixture.Client.SendAsync(publicSpoofRequest);
        Assert.Equal(HttpStatusCode.Forbidden, publicSpoofResponse.StatusCode);

        var ownerJwt = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = RoleNames.OwnerSuperAdmin
        });
        using var dualJwtConflictRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(ownerJwt)}");
        dualJwtConflictRequest.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        using var dualJwtConflictResponse = await fixture.Client.SendAsync(dualJwtConflictRequest);
        Assert.Equal(HttpStatusCode.Forbidden, dualJwtConflictResponse.StatusCode);
    }

    /// <summary>
    /// Xác nhận route không phải /hubs* bỏ qua query access_token và hub route tuyệt đối không chấp nhận query tenantId.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra ranh giới route non-hub và query tenantId.</returns>
    [Fact]
    public async Task NonHubRoute_IgnoresAccessTokenQuery_AndHubRejectsTenantIdQuery()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = RoleNames.ClinicAdmin
        });

        using var missingHeaderNonHubResponse = await fixture.Client.GetAsync(
            $"/api/test-tenant?access_token={Uri.EscapeDataString(token)}");
        Assert.Equal(HttpStatusCode.BadRequest, missingHeaderNonHubResponse.StatusCode);

        using var headerNonHubRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/test-tenant?access_token={Uri.EscapeDataString(token)}");
        headerNonHubRequest.Headers.Add(TenantContextMiddleware.TenantHeaderName, tenantId.ToString("D"));
        using var headerNonHubResponse = await fixture.Client.SendAsync(headerNonHubRequest);
        Assert.Equal(HttpStatusCode.OK, headerNonHubResponse.StatusCode);

        var body = await headerNonHubResponse.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal(0, json.RootElement.GetProperty("roles").GetArrayLength());

        using var tenantIdQueryHubRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&tenantId={tenantId:D}");
        tenantIdQueryHubRequest.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, RoleNames.ClinicAdmin);
        using var tenantIdQueryHubResponse = await fixture.Client.SendAsync(tenantIdQueryHubRequest);
        Assert.Equal(HttpStatusCode.BadRequest, tenantIdQueryHubResponse.StatusCode);
    }

    /// <summary>
    /// Xác nhận kết nối WebSocket SignalR thật dùng access_token join đúng tenant group từ JWT và chặn cross-tenant join.
    /// </summary>
    /// <returns>Task hoàn tất sau khi handshake và gọi hub method qua TestServer WebSocket.</returns>
    [Fact]
    public async Task SignalRWebSocket_AccessTokenQuery_JoinsJwtTenantGroupAndBlocksCrossTenantJoin()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var token = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantA.ToString("D"),
            ["role"] = RoleNames.ClinicAdmin,
            ["sub"] = "doctor-ws-01",
            ["email"] = "doctor@clinic-a.local"
        });

        using var negotiateResponse = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, negotiateResponse.StatusCode);

        using var negotiateDoc = JsonDocument.Parse(await negotiateResponse.Content.ReadAsStringAsync());
        var connectionToken = negotiateDoc.RootElement.TryGetProperty("connectionToken", out var tokenElement)
            ? tokenElement.GetString()
            : negotiateDoc.RootElement.GetProperty("connectionId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(connectionToken));

        var webSocketClient = fixture.Server.CreateWebSocketClient();
        using var socket = await webSocketClient.ConnectAsync(
            new Uri($"ws://localhost/hubs/clinic-events?id={Uri.EscapeDataString(connectionToken!)}&access_token={Uri.EscapeDataString(token)}"),
            CancellationToken.None);

        await SendSignalRFrameAsync(socket, "{\"protocol\":\"json\",\"version\":1}");
        var handshakeReply = await ReceiveSignalRFrameAsync(socket);
        Assert.Equal("{}", handshakeReply);

        await SendSignalRFrameAsync(
            socket,
            JsonSerializer.Serialize(new
            {
                type = 1,
                invocationId = "join-same",
                target = "JoinTenantChannelAsync",
                arguments = new object[] { tenantA, RoleNames.ClinicAdmin }
            }));

        var sameTenantCompletion = await ReceiveSignalRCompletionAsync(socket, "join-same");
        Assert.False(sameTenantCompletion.TryGetProperty("error", out _));
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), sameTenantCompletion.GetProperty("result").GetString());

        await SendSignalRFrameAsync(
            socket,
            JsonSerializer.Serialize(new
            {
                type = 1,
                invocationId = "join-cross",
                target = "JoinTenantChannelAsync",
                arguments = new object[] { tenantB, RoleNames.ClinicAdmin }
            }));

        var crossTenantCompletion = await ReceiveSignalRCompletionAsync(socket, "join-cross");
        Assert.True(crossTenantCompletion.TryGetProperty("error", out var errorElement));
        Assert.False(string.IsNullOrWhiteSpace(errorElement.GetString()));

        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    /// <summary>
    /// Xác nhận ClinicEventsHub.OnConnectedAsync ném HubException khi role là public.tenant và join đúng group khi role hợp lệ.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra trực tiếp ClinicEventsHub.</returns>
    [Fact]
    public async Task ClinicEventsHub_OnConnectedAsync_BlocksPublicTenantAndJoinsAllowedTenantGroup()
    {
        var tenantId = Guid.NewGuid();
        var validator = new ClinicRealtimeSubscriptionValidator();

        var publicTenantAccessor = new TenantContextAccessor();
        publicTenantAccessor.SetCurrent(new TenantContext(tenantId.ToString("D"), "jwt:tenant_id:hub-access-token-placeholder"));
        var publicUserAccessor = new UserContextAccessor();
        publicUserAccessor.SetCurrent(new UserContext(
            "public-1",
            null,
            new TenantReference(tenantId.ToString("D"), tenantId.ToString("D")),
            [RoleNames.PublicTenant],
            [],
            IsAuthenticated: false,
            Source: "jwt-hub-access-token-placeholder"));

        var blockedHub = new ClinicEventsHub(validator, publicTenantAccessor, publicUserAccessor)
        {
            Context = new FakeHubCallerContext("conn-public"),
            Groups = new FakeGroupManager()
        };

        await Assert.ThrowsAsync<HubException>(() => blockedHub.OnConnectedAsync());

        var clinicTenantAccessor = new TenantContextAccessor();
        clinicTenantAccessor.SetCurrent(new TenantContext(tenantId.ToString("D"), "jwt:tenant_id:hub-access-token-placeholder"));
        var clinicUserAccessor = new UserContextAccessor();
        clinicUserAccessor.SetCurrent(new UserContext(
            "clinic-admin-1",
            "admin@clinic.local",
            new TenantReference(tenantId.ToString("D"), tenantId.ToString("D")),
            [RoleNames.ClinicAdmin],
            [],
            IsAuthenticated: false,
            Source: "jwt-hub-access-token-placeholder"));
        var groupManager = new FakeGroupManager();

        var allowedHub = new ClinicEventsHub(validator, clinicTenantAccessor, clinicUserAccessor)
        {
            Context = new FakeHubCallerContext("conn-clinic"),
            Groups = groupManager
        };

        await allowedHub.OnConnectedAsync();

        var joined = Assert.Single(groupManager.JoinedGroups);
        Assert.Equal(("conn-clinic", TenantRealtimeGroup.ForTenant(tenantId)), joined);
    }

    /// <summary>
    /// Xác nhận ClinicEventsHub và /hubs/clinic-events/negotiate chặn RoleNames.Patient (403 / HubException),
    /// kể cả khi cố giả mạo X-Clinic-Role header.
    /// </summary>
    [Fact]
    public async Task PatientRole_HubNegotiateAndOnConnected_StrictlyBlockedWith403()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientToken = CreateUnsignedJwt(new Dictionary<string, object?>
        {
            ["tenant_id"] = tenantId.ToString("D"),
            ["patient_id"] = Guid.NewGuid().ToString("D"),
            ["role"] = RoleNames.Patient,
            ["sub"] = "patient-acc-1"
        });

        using var spoofReq = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(patientToken)}");
        spoofReq.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, RoleNames.ClinicAdmin);
        using var spoofRes = await fixture.Client.SendAsync(spoofReq);
        Assert.Equal(HttpStatusCode.Forbidden, spoofRes.StatusCode);

        var validator = new ClinicRealtimeSubscriptionValidator();
        var tenantAccessor = new TenantContextAccessor();
        tenantAccessor.SetCurrent(new TenantContext(tenantId.ToString("D"), "jwt:tenant_id"));
        var userAccessor = new UserContextAccessor();
        userAccessor.SetCurrent(new UserContext(
            "patient-acc-1",
            "patient@clinic.vn",
            new TenantReference(tenantId.ToString("D"), tenantId.ToString("D")),
            [RoleNames.Patient],
            [],
            IsAuthenticated: false,
            Source: "jwt-hub-access-token-placeholder"));

        var hub = new ClinicEventsHub(validator, tenantAccessor, userAccessor)
        {
            Context = new FakeHubCallerContext("conn-patient"),
            Groups = new FakeGroupManager()
        };

        await Assert.ThrowsAsync<HubException>(() => hub.OnConnectedAsync());
    }

    /// <summary>
    /// Xác nhận RealtimeGateway trả CORS header Allow-Origin và Allow-Credentials cho origin trình duyệt hợp lệ.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra CORS preflight.</returns>
    [Fact]
    public async Task RealtimeGateway_CorsPreflightForAllowedOrigin_ReturnsAllowOriginAndCredentials()
    {
        await using var fixture = await CreateGatewayFixtureAsync();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/hubs/clinic-events/negotiate?negotiateVersion=1");
        request.Headers.Add("Origin", "http://localhost:5174");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://localhost:5174", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
    }

    /// <summary>
    /// Xác nhận JWT payload JSON hợp lệ nhưng không phải object ([], 123, null, "hello") không gây HTTP 500 mà trả HTTP 400 sạch sẽ khi thiếu X-Tenant-Id.
    /// </summary>
    /// <param name="rawPayloadJson">Chuỗi JSON không phải object được mã hóa Base64Url trong phần payload của JWT.</param>
    /// <returns>Task hoàn tất sau khi kiểm tra cả query access_token và header Authorization Bearer.</returns>
    [Theory]
    [InlineData("[]")]
    [InlineData("123")]
    [InlineData("null")]
    [InlineData("\"hello\"")]
    public async Task NonObjectJsonJwtPayload_InAccessTokenOrBearer_ReturnsBadRequestWithoutServerError(string rawPayloadJson)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var headerEncoded = EncodeBase64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payloadEncoded = EncodeBase64Url(rawPayloadJson);
        var malformedClaimToken = $"{headerEncoded}.{payloadEncoded}.sig";

        using var hubAccessTokenResponse = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(malformedClaimToken)}",
            content: null);
        Assert.Equal(HttpStatusCode.BadRequest, hubAccessTokenResponse.StatusCode);

        using var hubBearerRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/hubs/clinic-events/negotiate?negotiateVersion=1");
        hubBearerRequest.Headers.Add("Authorization", $"Bearer {malformedClaimToken}");
        using var hubBearerResponse = await fixture.Client.SendAsync(hubBearerRequest);
        Assert.Equal(HttpStatusCode.BadRequest, hubBearerResponse.StatusCode);

        using var apiBearerRequest = new HttpRequestMessage(HttpMethod.Get, "/api/test-tenant");
        apiBearerRequest.Headers.Add("Authorization", $"Bearer {malformedClaimToken}");
        using var apiBearerResponse = await fixture.Client.SendAsync(apiBearerRequest);
        Assert.Equal(HttpStatusCode.BadRequest, apiBearerResponse.StatusCode);
    }

    private static async Task<RealtimeGatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddRealtimeGatewayApplication();
        builder.Services.AddRealtimeGatewayInfrastructure();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("RealtimeBrowserCors", policy =>
            {
                policy
                    .WithOrigins("http://localhost:5173", "http://localhost:5174", "http://localhost:5175")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });
        builder.Services.AddSignalR();
        builder.Services.AddHealthChecks();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseCors("RealtimeBrowserCors");
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapHealthChecks("/health").AllowPlatformScope();
        app.MapGet("/api/test-tenant", (ITenantContextAccessor tenantAccessor, IUserContextAccessor userAccessor) =>
            Results.Ok(new
            {
                tenantId = tenantAccessor.Current.TenantId,
                tenantSource = tenantAccessor.Current.Source,
                roles = userAccessor.Current.Roles,
                userSource = userAccessor.Current.Source
            }))
            .RequireTenantContext();
        app.MapClinicRealtimeHubs();

        await app.StartAsync();
        return new RealtimeGatewayFixture(app, app.GetTestServer(), app.GetTestClient());
    }

    private static string CreateUnsignedJwt(IReadOnlyDictionary<string, object?> payloadClaims)
    {
        var headerJson = JsonSerializer.Serialize(new { alg = "none", typ = "JWT" });
        var payloadJson = JsonSerializer.Serialize(payloadClaims);
        return $"{EncodeBase64Url(headerJson)}.{EncodeBase64Url(payloadJson)}.sig";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static async Task SendSignalRFrameAsync(WebSocket socket, string jsonPayload)
    {
        var bytes = Encoding.UTF8.GetBytes($"{jsonPayload}\u001e");
        await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
    }

    private static async Task<string> ReceiveSignalRFrameAsync(WebSocket socket)
    {
        var buffer = new byte[4096];
        using var stream = new MemoryStream();

        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new InvalidOperationException("WebSocket closed before receiving complete SignalR frame.");
            }

            stream.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                break;
            }
        }

        var text = Encoding.UTF8.GetString(stream.ToArray());
        var separatorIndex = text.IndexOf('\u001e');
        return separatorIndex >= 0 ? text[..separatorIndex] : text;
    }

    private static async Task<JsonElement> ReceiveSignalRCompletionAsync(WebSocket socket, string invocationId)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var rawPayload = await ReceiveSignalRFrameAsync(socket);
            foreach (var frame in rawPayload.Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
            {
                using var doc = JsonDocument.Parse(frame);
                var root = doc.RootElement;
                if (root.TryGetProperty("type", out var typeProp)
                    && typeProp.GetInt32() == 3
                    && root.TryGetProperty("invocationId", out var idProp)
                    && string.Equals(idProp.GetString(), invocationId, StringComparison.Ordinal))
                {
                    return root.Clone();
                }
            }
        }

        throw new TimeoutException($"Did not receive SignalR completion frame for invocation '{invocationId}'.");
    }

    private sealed class FakeHubCallerContext(string connectionId) : HubCallerContext
    {
        private readonly Dictionary<object, object?> _items = new();
        private readonly IFeatureCollection _features = new FeatureCollection();

        public override string ConnectionId => connectionId;
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => null;
        public override IDictionary<object, object?> Items => _items;
        public override IFeatureCollection Features => _features;
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort()
        {
        }
    }

    private sealed class FakeGroupManager : IGroupManager
    {
        public List<(string ConnectionId, string GroupName)> JoinedGroups { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            JoinedGroups.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed record RealtimeGatewayFixture(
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
