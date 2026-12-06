using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BillingService.Api.Endpoints;
using BillingService.Application;
using BillingService.Application.Billing;
using BillingService.Application.ClinicBilling;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// HTTP boundary tests cho Clinic Cashier Billing endpoints va TenantContextMiddleware.
/// </summary>
public sealed class ClinicBillingEndpointTests
{
    [Fact]
    public void MapClinicBillingEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddBillingServiceApplication();
        builder.Services.AddSingleton<IClinicBillingRepository, ClinicBillingHandlerTests.InMemoryClinicBillingRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.MapClinicBillingEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();

        var expectedRoutes = new (string Method, string Route)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/invoices"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/invoices/{invoiceId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/invoices"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/payments"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/invoices/{invoiceId:guid}/payments"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/payments/{paymentId:guid}/refund-requests"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/payments/{paymentId:guid}/refund-complete"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/revenue")
        };

        foreach (var (method, route) in expectedRoutes)
        {
            var endpoint = Assert.Single(
                endpoints,
                candidate => candidate.RoutePattern.RawText == route
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task ClinicBilling_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/clinic-billing/invoices");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ClinicBilling_TenantHeaderMismatch_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinic-billing/invoices");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ClinicBilling_PatientRoleRejected_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/invoices");
        request.Headers.Add("Authorization", $"Bearer {BuildUnsignedJwt(tenantId, "patient")}");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ClinicBilling_FullCashierLifecycle_ReturnsExpectedResponses()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var createReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/invoices");
        createReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        createReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        createReq.Content = JsonContent.Create(new CreateClinicInvoiceRequest(
            null,
            "Nguyen Minh Anh",
            null,
            null,
            null,
            50_000,
            [new ClinicInvoiceLineItemDto("Kham tim mach", 1, 550_000, 550_000)],
            "Hoa don test",
            null));
        using var createRes = await fixture.Client.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var createdInvoice = await createRes.Content.ReadFromJsonAsync<ClinicInvoiceResponse>();
        Assert.NotNull(createdInvoice);
        Assert.Equal(500_000, createdInvoice.TotalVnd);

        using var collectReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/invoices/{createdInvoice.Id}/payments");
        collectReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        collectReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        collectReq.Content = JsonContent.Create(new CollectClinicPaymentRequest("VietQR", 500_000, "VQR-123", "Thu du", null));
        using var collectRes = await fixture.Client.SendAsync(collectReq);
        Assert.Equal(HttpStatusCode.Created, collectRes.StatusCode);
        var settlement = await collectRes.Content.ReadFromJsonAsync<ClinicPaymentSettlementResponse>();
        Assert.NotNull(settlement);
        Assert.Equal(ClinicInvoiceStatusCodes.Paid, settlement.InvoiceStatus);
        Assert.Equal(500_000, settlement.PaidVnd);

        using var refundReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/payments/{settlement.Payment.Id}/refund-requests");
        refundReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        refundReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        refundReq.Content = JsonContent.Create(new RequestClinicPaymentRefundRequest("Benh nhan doi lich", "cashier"));
        using var refundRes = await fixture.Client.SendAsync(refundReq);
        Assert.Equal(HttpStatusCode.OK, refundRes.StatusCode);
        var requestedPayment = await refundRes.Content.ReadFromJsonAsync<ClinicPaymentResponse>();
        Assert.Equal(ClinicPaymentStatusCodes.RefundRequested, requestedPayment?.Status);

        using var completeReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/payments/{settlement.Payment.Id}/refund-complete");
        completeReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        completeReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        completeReq.Content = JsonContent.Create(new CompleteClinicPaymentRefundRequest("Da hoan du", "accountant", "Doi soat"));
        using var completeRes = await fixture.Client.SendAsync(completeReq);
        Assert.Equal(HttpStatusCode.OK, completeRes.StatusCode);
        var completed = await completeRes.Content.ReadFromJsonAsync<ClinicPaymentSettlementResponse>();
        Assert.NotNull(completed);
        Assert.Equal(ClinicPaymentStatusCodes.Refunded, completed.Payment.Status);
        Assert.Equal(0, completed.PaidVnd);
        Assert.Equal(ClinicInvoiceStatusCodes.Refunded, completed.InvoiceStatus);

        using var revReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/revenue?range=7d");
        revReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        revReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var revRes = await fixture.Client.SendAsync(revReq);
        Assert.Equal(HttpStatusCode.OK, revRes.StatusCode);
        var revenue = await revRes.Content.ReadFromJsonAsync<ClinicRevenueSummaryResponse>();
        Assert.NotNull(revenue);
        Assert.Equal(500_000, revenue.RefundedVnd);
    }

    [Fact]
    public void Migration0006_ContainsClinicBillingTablesIndexesAndIdempotentSeed()
    {
        var root = FindRepositoryRoot();
        var path = Path.Combine(
            root,
            "backend",
            "services",
            "billing-service",
            "src",
            "BillingService.Infrastructure",
            "Migrations",
            "0006_create_clinic_patient_billing.sql");

        var sql = File.ReadAllText(path);
        Assert.Contains("billing.clinic_patient_invoices", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("billing.clinic_patient_payments", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_clinic_patient_invoices_tenant_issued", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_clinic_patient_payments_tenant_collected", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("b73f1d08-c105-4171-8e56-9b133c437de6", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ON CONFLICT", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildUnsignedJwt(Guid tenantId, string role)
    {
        static string Encode(object payload) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        return $"{Encode(new { alg = "none", typ = "JWT" })}.{Encode(new { sub = Guid.NewGuid(), tenant_id = tenantId, role })}.";
    }

    private static string FindRepositoryRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (File.Exists(Path.Combine(current, "backend", "ClinicSaaS.Backend.sln")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName ?? string.Empty;
        }

        throw new InvalidOperationException("Repository root not found.");
    }

    private static async Task<ClinicBillingFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddBillingServiceApplication();
        builder.Services.AddSingleton<IClinicBillingRepository, ClinicBillingHandlerTests.InMemoryClinicBillingRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapClinicBillingEndpoints();

        await app.StartAsync();
        return new ClinicBillingFixture(app, app.GetTestClient());
    }

    private sealed record ClinicBillingFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
