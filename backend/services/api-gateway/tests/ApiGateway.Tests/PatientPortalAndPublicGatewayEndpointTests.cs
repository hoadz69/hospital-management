using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Billing;
using ApiGateway.Application.Booking;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Customer;
using ApiGateway.Application.Domains;
using ApiGateway.Application.Identity;
using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Notifications;
using ApiGateway.Application.Reports;
using ApiGateway.Application.Templates;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.WebsiteCms;
using ApiGateway.Infrastructure.Catalog;
using ApiGateway.Infrastructure.Customer;
using ApiGateway.Infrastructure.Http;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test end-to-end HTTP boundary tại API Gateway cho:
/// - Public anonymous routes (`/status`, `/website/*`, `/catalog/*`, `/appointments`, `/auth/*`)
/// - Patient Portal routes (`/api/tenants/{tenantId}/patient-portal/*`) trích xuất `patient_id` từ JWT
/// - Cách ly `RoleNames.Patient` (`403`) khỏi toàn bộ route `clinic-admin` và `owner-admin`.
/// </summary>
public sealed class PatientPortalAndPublicGatewayEndpointTests
{
    [Fact]
    public async Task PublicTenantStatusAndWebsiteCatalogBookingRoutes_AnonymousAndWithPatientJwt_WorkWithoutClinicAdminRole()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientJwt = CreateJwt(tenantId, Guid.NewGuid(), RoleNames.Patient);

        fixture.TenantProxy.On(
            nameof(ITenantServiceClient.GetPublicTenantStatusAsync),
            _ => JsonResponse(new { tenantId, slug = "aurora", name = "Aurora Clinic", status = "Active", isSuspended = false }));

        fixture.WebsiteProxy.On(
            nameof(IWebsiteCmsServiceClient.GetWebsiteSettingsAsync),
            _ => JsonResponse(new { tenantId, clinicName = "Aurora Clinic" }));

        fixture.WebsiteProxy.On(
            nameof(IWebsiteCmsServiceClient.GetPageAsync),
            _ => JsonResponse(new { pageKey = "home", publishStatus = "published" }));

        fixture.CatalogProxy.On(
            nameof(ICatalogServiceClient.ListServicesAsync),
            _ => JsonResponse(new { items = new[] { new { name = "Kham tong quat" } }, total = 1 }));

        fixture.CatalogProxy.On(
            nameof(ICatalogServiceClient.ListStaffAsync),
            _ => JsonResponse(new { items = new[] { new { fullName = "BS. Lan" } }, total = 1 }));

        fixture.BookingProxy.On(
            nameof(IBookingServiceClient.CreatePublicAppointmentAsync),
            _ => JsonResponse(new { id = Guid.NewGuid(), tenantId, status = "confirmed" }, HttpStatusCode.Created));

        using var statusRes = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/status");
        Assert.Equal(HttpStatusCode.OK, statusRes.StatusCode);

        using var settingsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/public/tenants/{tenantId}/website/settings");
        settingsReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        using var settingsRes = await fixture.Client.SendAsync(settingsReq);
        Assert.Equal(HttpStatusCode.OK, settingsRes.StatusCode);

        using var pageRes = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/website/pages/home");
        Assert.Equal(HttpStatusCode.OK, pageRes.StatusCode);

        using var svcRes = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/catalog/services");
        Assert.Equal(HttpStatusCode.OK, svcRes.StatusCode);

        using var staffRes = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/catalog/staff");
        Assert.Equal(HttpStatusCode.OK, staffRes.StatusCode);

        using var bookRes = await fixture.Client.PostAsJsonAsync(
            $"/api/public/tenants/{tenantId}/appointments",
            new { patientName = "An", patientPhone = "0901234567" });
        Assert.Equal(HttpStatusCode.Created, bookRes.StatusCode);
    }

    [Fact]
    public async Task PublicAnonymousForwardingHandler_StripsAuthAndRoleHeadersOnPublicRoutes_PreservesOnPortalRoutes()
    {
        var recordedRequests = new List<HttpRequestMessage>();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<GatewayForwardingHeadersHandler>();
        builder.Services.AddSingleton(new RecordingHandler(recordedRequests));
        builder.Services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>(c =>
            c.BaseAddress = new Uri("http://catalog.local"))
            .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
            .ConfigurePrimaryHttpMessageHandler(sp => sp.GetRequiredService<RecordingHandler>());
        builder.Services.AddHttpClient<ICustomerServiceClient, CustomerServiceClient>(c =>
            c.BaseAddress = new Uri("http://customer.local"))
            .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
            .ConfigurePrimaryHttpMessageHandler(sp => sp.GetRequiredService<RecordingHandler>());
        builder.Services.AddSingleton(CreateProxy<IWebsiteCmsServiceClient>().Instance);
        builder.Services.AddSingleton(CreateProxy<IBookingServiceClient>().Instance);
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapPublicWebsiteGatewayEndpoints();
        app.MapPatientPortalGatewayEndpoints();
        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();
            var tenantId = Guid.NewGuid();
            var patientId = Guid.NewGuid();
            var patientJwt = CreateJwt(tenantId, patientId, RoleNames.Patient);

            using var publicReq = new HttpRequestMessage(HttpMethod.Get, $"/api/public/tenants/{tenantId}/catalog/services");
            publicReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
            publicReq.Headers.Add("X-Clinic-Role", RoleNames.Patient);
            using var publicRes = await client.SendAsync(publicReq);
            Assert.Equal(HttpStatusCode.OK, publicRes.StatusCode);

            var forwardedPublic = recordedRequests.Single(r => r.RequestUri!.AbsolutePath.Contains("/catalog/services"));
            Assert.False(forwardedPublic.Headers.Contains("Authorization"));
            Assert.False(forwardedPublic.Headers.Contains("X-Clinic-Role"));
            Assert.False(forwardedPublic.Headers.Contains("X-Owner-Role"));

            using var portalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patient-portal/lab-results");
            portalReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
            using var portalRes = await client.SendAsync(portalReq);
            Assert.Equal(HttpStatusCode.OK, portalRes.StatusCode);

            var forwardedPortal = recordedRequests.Single(r => r.RequestUri!.AbsolutePath.Contains("/lab-results"));
            Assert.True(forwardedPortal.Headers.Contains("Authorization"));
        }
        finally
        {
            await app.DisposeAsync();
        }
    }

    [Fact]
    public async Task PublicPatientAuthRoutes_ForwardsAllFourOperationsToIdentityService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        fixture.IdentityProxy.On(
            nameof(IIdentityServiceClient.PatientRegisterAsync),
            _ => JsonResponse(new PatientRegisterResponse(Guid.NewGuid(), Guid.NewGuid(), tenantId, "An", "an@clinic.vn", "pending_verification", true, DateTimeOffset.UtcNow.AddMinutes(15), "123456", "dev-sandbox")));
        fixture.IdentityProxy.On(
            nameof(IIdentityServiceClient.PatientLoginAsync),
            _ => JsonResponse(new PatientLoginResponse("jwt", "Bearer", DateTimeOffset.UtcNow.AddMinutes(30), tenantId, Guid.NewGuid(), Guid.NewGuid(), "An", "an@clinic.vn", RoleNames.Patient, "jwt-internal", "jwt-claims")));
        fixture.IdentityProxy.On(
            nameof(IIdentityServiceClient.PatientForgotPasswordAsync),
            _ => JsonResponse(new PatientForgotPasswordResponse(tenantId, "an@clinic.vn", true, DateTimeOffset.UtcNow.AddMinutes(15), "654321", "dev-sandbox", "ok")));
        fixture.IdentityProxy.On(
            nameof(IIdentityServiceClient.PatientVerifyOtpAsync),
            _ => JsonResponse(new PatientVerifyOtpResponse(tenantId, Guid.NewGuid(), Guid.NewGuid(), "an@clinic.vn", "register_verify", true, false, "jwt", "Bearer", DateTimeOffset.UtcNow.AddMinutes(30), "An", RoleNames.Patient, "jwt-internal", "jwt-claims")));

        using var reg = await fixture.Client.PostAsJsonAsync($"/api/public/tenants/{tenantId}/auth/register", new PatientRegisterRequest("An", "an@clinic.vn", null, "SecretPass!2026"));
        Assert.Equal(HttpStatusCode.OK, reg.StatusCode);

        using var login = await fixture.Client.PostAsJsonAsync($"/api/public/tenants/{tenantId}/auth/login", new PatientLoginRequest("an@clinic.vn", "SecretPass!2026"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var forgot = await fixture.Client.PostAsJsonAsync($"/api/public/tenants/{tenantId}/auth/forgot-password", new PatientForgotPasswordRequest("an@clinic.vn"));
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);

        using var verify = await fixture.Client.PostAsJsonAsync($"/api/public/tenants/{tenantId}/auth/verify-otp", new PatientVerifyOtpRequest("an@clinic.vn", "register_verify", "123456"));
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
    }

    [Fact]
    public async Task PatientPortalRoutes_ValidPatientJwt_ExtractsJwtPatientIdAndForwardsToDownstream()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var labId = Guid.NewGuid();
        var threadId = Guid.NewGuid();
        var jwt = CreateJwt(tenantId, patientId, RoleNames.Patient);

        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.GetPatientAsync),
            _ => JsonResponse(new { id = patientId, tenantId, fullName = "Patient A" }));
        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.ListPatientLabResultsAsync),
            _ => JsonResponse(new { items = Array.Empty<object>(), total = 0 }));
        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.MarkPatientLabResultReadAsync),
            _ => JsonResponse(new { id = labId, unread = false }));
        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.ListPatientMessageThreadsAsync),
            _ => JsonResponse(new { items = Array.Empty<object>(), total = 0 }));
        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.SendPatientMessageAsync),
            _ => JsonResponse(new { id = threadId }, HttpStatusCode.Accepted));
        fixture.CustomerProxy.On(
            nameof(ICustomerServiceClient.RegisterPatientPortalActionAsync),
            _ => JsonResponse(new { id = Guid.NewGuid(), actionType = "cancel-appointment" }, HttpStatusCode.Accepted));
        fixture.BookingProxy.On(
            nameof(IBookingServiceClient.ListPatientAppointmentsAsync),
            _ => JsonResponse(new { items = Array.Empty<object>(), total = 0 }));
        fixture.BookingProxy.On(
            nameof(IBookingServiceClient.RegisterPatientAppointmentRebookRequestAsync),
            _ => JsonResponse(new { id = Guid.NewGuid(), status = "requested" }, HttpStatusCode.Accepted));

        using var dashboardRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Get, $"/api/tenants/{tenantId}/patient-portal/dashboard", jwt);
        Assert.Equal(HttpStatusCode.OK, dashboardRes.StatusCode);

        using var apptsRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Get, $"/api/tenants/{tenantId}/patient-portal/appointments", jwt);
        Assert.Equal(HttpStatusCode.OK, apptsRes.StatusCode);

        using var reschedRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Post, $"/api/tenants/{tenantId}/patient-portal/appointments/{appointmentId}/reschedule", jwt, new { auditReason = "Doi lich" });
        Assert.Equal(HttpStatusCode.Accepted, reschedRes.StatusCode);

        using var rebookRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Post, $"/api/tenants/{tenantId}/patient-portal/appointments/{appointmentId}/rebook", jwt, new { auditReason = "Dat lai" });
        Assert.Equal(HttpStatusCode.Accepted, rebookRes.StatusCode);

        using var cancelRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Post, $"/api/tenants/{tenantId}/patient-portal/appointments/{appointmentId}/cancel", jwt, new { reason = "Ban viec" });
        Assert.Equal(HttpStatusCode.Accepted, cancelRes.StatusCode);

        using var labReadRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Put, $"/api/tenants/{tenantId}/patient-portal/lab-results/{labId}/read", jwt, new { auditReason = "Da doc" });
        Assert.Equal(HttpStatusCode.OK, labReadRes.StatusCode);

        using var msgRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Post, $"/api/tenants/{tenantId}/patient-portal/messages/threads/{threadId}/messages", jwt, new { body = "Xin chao", auditReason = "Gui tin nhan" });
        Assert.Equal(HttpStatusCode.Accepted, msgRes.StatusCode);

        var getPatientCall = Assert.Single(fixture.CustomerProxy.Calls, c => c.Method == nameof(ICustomerServiceClient.GetPatientAsync));
        Assert.Equal(tenantId, (Guid)getPatientCall.Args[0]!);
        Assert.Equal(patientId, (Guid)getPatientCall.Args[1]!);

        var rebookCalls = fixture.BookingProxy.Calls
            .Where(c => c.Method == nameof(IBookingServiceClient.RegisterPatientAppointmentRebookRequestAsync))
            .ToList();
        Assert.Equal(2, rebookCalls.Count);
        Assert.All(rebookCalls, c =>
        {
            Assert.Equal(tenantId, (Guid)c.Args[0]!);
            Assert.Equal(patientId, (Guid)c.Args[1]!);
            Assert.Equal(appointmentId, (Guid)c.Args[2]!);
        });
    }

    [Fact]
    public async Task PatientPortalRoutes_MissingPatientIdClaimOrClinicAdminRole_ReturnsForbidden()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        var patientWithoutPatientId = CreateJwt(tenantId, patientId: null, RoleNames.Patient);
        using var noPatientIdRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Get, $"/api/tenants/{tenantId}/patient-portal/appointments", patientWithoutPatientId);
        Assert.Equal(HttpStatusCode.Forbidden, noPatientIdRes.StatusCode);

        var clinicAdminJwt = CreateJwt(tenantId, Guid.NewGuid(), RoleNames.ClinicAdmin);
        using var clinicAdminRes = await SendWithBearerAsync(fixture.Client, HttpMethod.Get, $"/api/tenants/{tenantId}/patient-portal/appointments", clinicAdminJwt);
        Assert.Equal(HttpStatusCode.Forbidden, clinicAdminRes.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/tenants/")]
    [InlineData("GET", "/api/templates/")]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("GET", "/api/owner/plans")]
    [InlineData("GET", "/api/owner/tenants/{tenantId}/billing")]
    [InlineData("GET", "/api/owner/tenants/{tenantId}/onboarding/operation-requests")]
    [InlineData("GET", "/api/tenants/{tenantId}/catalog/services")]
    [InlineData("GET", "/api/tenants/{tenantId}/appointments/")]
    [InlineData("GET", "/api/tenants/{tenantId}/patients/")]
    [InlineData("GET", "/api/tenants/{tenantId}/clinical-records")]
    [InlineData("GET", "/api/tenants/{tenantId}/clinic-billing/invoices")]
    [InlineData("GET", "/api/tenants/{tenantId}/dashboard/overview")]
    [InlineData("GET", "/api/tenants/{tenantId}/system-settings")]
    [InlineData("GET", "/api/tenants/{tenantId}/notifications/")]
    [InlineData("GET", "/api/tenants/{tenantId}/website/settings")]
    public async Task ClinicAdminAndOwnerAdminRoutes_PatientRoleWithOrWithoutSpoofHeaders_StrictlyReturns403(
        string method,
        string pathTemplate)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var path = pathTemplate.Replace("{tenantId}", tenantId.ToString("D"), StringComparison.Ordinal);
        var patientJwt = CreateJwt(tenantId, Guid.NewGuid(), RoleNames.Patient);

        using var req = new HttpRequestMessage(new HttpMethod(method), path);
        req.Headers.Add("Authorization", $"Bearer {patientJwt}");
        // Thử giả mạo cả 2 header quản trị để chứng minh không thể vượt qua guard.
        req.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        req.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var res = await fixture.Client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendWithBearerAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string jwt,
        object? body = null)
    {
        var req = new HttpRequestMessage(method, path);
        req.Headers.Add("Authorization", $"Bearer {jwt}");
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(req);
    }

    private static HttpResponseMessage JsonResponse(object payload, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(payload)
        };
    }

    private static string CreateJwt(Guid tenantId, Guid? patientId, string role)
    {
        var claims = new Dictionary<string, object?>
        {
            ["sub"] = Guid.NewGuid().ToString("D"),
            ["tenant_id"] = tenantId.ToString("D"),
            ["role"] = role,
            ["email"] = "user@clinic.vn"
        };
        if (patientId.HasValue)
        {
            claims["patient_id"] = patientId.Value.ToString("D");
        }

        var header = EncodeBase64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payload = EncodeBase64Url(JsonSerializer.Serialize(claims));
        return $"{header}.{payload}.sig";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();

        var tenantProxy = CreateProxy<ITenantServiceClient>();
        var onboardingProxy = CreateProxy<IOwnerTenantOnboardingServiceClient>();
        var websiteProxy = CreateProxy<IWebsiteCmsServiceClient>();
        var templateProxy = CreateProxy<ITemplateServiceClient>();
        var domainProxy = CreateProxy<IDomainServiceClient>();
        var catalogProxy = CreateProxy<ICatalogServiceClient>();
        var bookingProxy = CreateProxy<IBookingServiceClient>();
        var customerProxy = CreateProxy<ICustomerServiceClient>();
        var billingProxy = CreateProxy<IBillingServiceClient>();
        var notificationProxy = CreateProxy<INotificationServiceClient>();
        var reportProxy = CreateProxy<IReportServiceClient>();
        var identityProxy = CreateProxy<IIdentityServiceClient>();
        var monitoringProxy = CreateProxy<IPlatformMonitoringService>();

        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(tenantProxy.Instance);
        builder.Services.AddSingleton(onboardingProxy.Instance);
        builder.Services.AddSingleton(websiteProxy.Instance);
        builder.Services.AddSingleton(templateProxy.Instance);
        builder.Services.AddSingleton(domainProxy.Instance);
        builder.Services.AddSingleton(catalogProxy.Instance);
        builder.Services.AddSingleton(bookingProxy.Instance);
        builder.Services.AddSingleton(customerProxy.Instance);
        builder.Services.AddSingleton(billingProxy.Instance);
        builder.Services.AddSingleton(notificationProxy.Instance);
        builder.Services.AddSingleton(reportProxy.Instance);
        builder.Services.AddSingleton(identityProxy.Instance);
        builder.Services.AddSingleton(monitoringProxy.Instance);

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();

        app.MapTenantEndpoints();
        app.MapPhase4ContractEndpoints();
        app.MapOwnerPlanCatalogContractEndpoints();
        app.MapCatalogGatewayEndpoints();
        app.MapBookingGatewayEndpoints();
        app.MapCustomerGatewayEndpoints();
        app.MapNotificationGatewayEndpoints();
        app.MapReportGatewayEndpoints();
        app.MapClinicBillingGatewayEndpoints();
        app.MapOwnerBillingGatewayEndpoints();
        app.MapOwnerTenantOnboardingGatewayEndpoints();
        app.MapOwnerOperationsGatewayEndpoints();
        app.MapPublicIdentityGatewayEndpoints();
        app.MapPublicWebsiteGatewayEndpoints();
        app.MapPatientPortalGatewayEndpoints();
        app.MapPhase5PublicTenantResolverEndpoints();

        await app.StartAsync();

        return new GatewayFixture(
            app,
            app.GetTestClient(),
            tenantProxy,
            websiteProxy,
            catalogProxy,
            bookingProxy,
            customerProxy,
            identityProxy);
    }

    private static ProxyHandle<TInterface> CreateProxy<TInterface>()
        where TInterface : class
    {
        var proxy = DispatchProxy.Create<TInterface, RecordingDispatchProxy>();
        var dispatch = (RecordingDispatchProxy)(object)proxy;
        return new ProxyHandle<TInterface>(proxy, dispatch);
    }

    private sealed class ProxyHandle<TInterface>(TInterface instance, RecordingDispatchProxy dispatch)
        where TInterface : class
    {
        public TInterface Instance { get; } = instance;
        public List<(string Method, object?[] Args)> Calls => dispatch.Calls;

        public void On(string methodName, Func<object?[], HttpResponseMessage> handler)
        {
            dispatch.Handlers[methodName] = handler;
        }
    }

    public class RecordingDispatchProxy : DispatchProxy
    {
        public List<(string Method, object?[] Args)> Calls { get; } = [];
        public Dictionary<string, Func<object?[], HttpResponseMessage>> Handlers { get; } = new(StringComparer.Ordinal);

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            var methodName = targetMethod?.Name ?? string.Empty;
            var safeArgs = args ?? [];
            Calls.Add((methodName, safeArgs));

            var response = Handlers.TryGetValue(methodName, out var handler)
                ? handler(safeArgs)
                : JsonResponse(new { ok = true });

            if (targetMethod?.ReturnType == typeof(Task<HttpResponseMessage>))
            {
                return Task.FromResult(response);
            }

            if (targetMethod?.ReturnType is { IsGenericType: true } returnType &&
                returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var resultType = returnType.GetGenericArguments()[0];
                var defaultResult = resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
                return typeof(Task)
                    .GetMethod(nameof(Task.FromResult))!
                    .MakeGenericMethod(resultType)
                    .Invoke(null, [defaultResult]);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingHandler(List<HttpRequestMessage> recorded) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            recorded.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { items = Array.Empty<object>(), total = 0 })
            });
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        ProxyHandle<ITenantServiceClient> TenantProxy,
        ProxyHandle<IWebsiteCmsServiceClient> WebsiteProxy,
        ProxyHandle<ICatalogServiceClient> CatalogProxy,
        ProxyHandle<IBookingServiceClient> BookingProxy,
        ProxyHandle<ICustomerServiceClient> CustomerProxy,
        ProxyHandle<IIdentityServiceClient> IdentityProxy) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
