using System.Net;
using System.Text.Json;
using ApiGateway.Infrastructure.Billing;
using ApiGateway.Infrastructure.Customer;
using ApiGateway.Infrastructure.Reports;
using ApiGateway.Infrastructure.Tenants;
using ClinicSaaS.Contracts.Tenancy;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho các method client Wave 2 trên <see cref="CustomerServiceClient"/>,
/// <see cref="BillingServiceClient"/>, <see cref="ReportServiceClient"/> và <see cref="TenantServiceClient"/>.
/// </summary>
public sealed class Wave2GatewayServiceClientsTests
{
    [Fact]
    public async Task CustomerClient_ListClinicalRecordsAsync_ForwardsQueryTenantAndCorrelation()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = new CustomerServiceClient(new HttpClient(handler) { BaseAddress = new Uri("http://customer-service") });

        using var response = await client.ListClinicalRecordsAsync(tenantId, patientId.ToString("D"), 25, "corr-emr-list", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/clinical-records?patientId={patientId}&limit=25", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
        Assert.Equal("corr-emr-list", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));
    }

    [Fact]
    public async Task CustomerClient_GetCreateUpdateSignPrescribeAttachClinicalRecord_ForwardExpectedPaths()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = new CustomerServiceClient(new HttpClient(handler) { BaseAddress = new Uri("http://customer-service") });

        using (await client.GetClinicalRecordAsync(tenantId, recordId, "corr-get", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records/{recordId}", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
        }

        await using (var body = new MemoryStream("""{"visitSummary":"Kham tim mach"}"""u8.ToArray()))
        using (await client.CreateClinicalRecordAsync(tenantId, body, "corr-create", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        }

        await using (var body = new MemoryStream("""{"assessmentText":"Cap nhat"}"""u8.ToArray()))
        using (await client.UpdateClinicalRecordAsync(tenantId, recordId, body, "corr-put", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Put, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records/{recordId}", handler.Request.RequestUri!.PathAndQuery);
        }

        await using (var body = new MemoryStream("""{"auditReason":"Bac si ky"}"""u8.ToArray()))
        using (await client.SignClinicalRecordAsync(tenantId, recordId, body, "corr-sign", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records/{recordId}/sign", handler.Request.RequestUri!.PathAndQuery);
        }

        await using (var body = new MemoryStream("""{"prescribedBy":"BS Lan"}"""u8.ToArray()))
        using (await client.CreateClinicalPrescriptionAsync(tenantId, recordId, body, "corr-rx", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions", handler.Request.RequestUri!.PathAndQuery);
        }

        await using (var body = new MemoryStream("""{"fileName":"ecg.pdf"}"""u8.ToArray()))
        using (await client.CreateClinicalRecordAttachmentAsync(tenantId, recordId, body, "corr-att", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments", handler.Request.RequestUri!.PathAndQuery);
        }
    }

    [Fact]
    public async Task BillingClient_AllClinicBillingMethods_ForwardPathsQueriesAndTenantHeaders()
    {
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = new BillingServiceClient(new HttpClient(handler) { BaseAddress = new Uri("http://billing-service") });

        using (await client.ListClinicInvoicesAsync(tenantId, "pending", "INV-2026", 15, "corr-inv-list", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/invoices?status=pending&search=INV-2026&limit=15", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal("corr-inv-list", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));
        }

        using (await client.GetClinicInvoiceAsync(tenantId, invoiceId, "corr-inv-get", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
        }

        await using (var body = new MemoryStream("""{"patientName":"Nguyen Van A"}"""u8.ToArray()))
        using (await client.CreateClinicInvoiceAsync(tenantId, body, "corr-inv-post", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/invoices", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        }

        using (await client.ListClinicPaymentsAsync(tenantId, "matched", 20, "corr-pay-list", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/payments?status=matched&limit=20", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
        }

        await using (var body = new MemoryStream("""{"method":"Cash","amountVnd":250000}"""u8.ToArray()))
        using (await client.CollectClinicPaymentAsync(tenantId, invoiceId, body, "corr-pay-collect", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}/payments", handler.Request.RequestUri!.PathAndQuery);
        }

        await using (var body = new MemoryStream("""{"reason":"Huy dich vu"}"""u8.ToArray()))
        using (await client.RequestClinicPaymentRefundAsync(tenantId, paymentId, body, "corr-refund-req", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-requests", handler.Request.RequestUri!.PathAndQuery);
        }

        await using (var body = new MemoryStream("""{"auditReason":"Da chuyen khoan hoan"}"""u8.ToArray()))
        using (await client.CompleteClinicPaymentRefundAsync(tenantId, paymentId, body, "corr-refund-done", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Post, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-complete", handler.Request.RequestUri!.PathAndQuery);
        }

        using (await client.GetClinicBillingRevenueAsync(tenantId, "90d", "corr-rev", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/clinic-billing/revenue?range=90d", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
        }
    }

    [Fact]
    public async Task ReportClient_GetDashboardOverviewAndExports_ForwardsTenantAndCorrelationHeaders()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = new ReportServiceClient(new HttpClient(handler) { BaseAddress = new Uri("http://report-service") });

        using (await client.GetDashboardOverviewAsync(tenantId, "corr-dashboard", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/dashboard/overview", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal("corr-dashboard", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));
        }

        using (await client.ListReportExportRequestsAsync(tenantId, 10, "corr-export", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/reports/export-requests?limit=10", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal("corr-export", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));
        }
    }

    [Fact]
    public async Task TenantClient_SystemSettingsMethods_ForwardPathBodyAndTenantHeaders()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = new TenantServiceClient(new HttpClient(handler) { BaseAddress = new Uri("http://tenant-service") });

        using (await client.GetTenantSystemSettingsAsync(tenantId, "corr-settings-get", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/system-settings", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal("corr-settings-get", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));
        }

        var payload = BuildSampleSystemSettingsRequest();
        using (await client.UpdateTenantSystemSettingsAsync(tenantId, payload, "corr-settings-put", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Put, handler.Request!.Method);
            Assert.Equal($"/api/tenants/{tenantId}/system-settings", handler.Request.RequestUri!.PathAndQuery);
            Assert.Equal(tenantId.ToString(), Assert.Single(handler.Request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal("corr-settings-put", Assert.Single(handler.Request.Headers.GetValues("X-Correlation-Id")));

            var json = await handler.Request.Content!.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("Cap nhat gio lam viec", doc.RootElement.GetProperty("auditReason").GetString());
        }
    }

    internal static UpsertTenantSystemSettingsRequest BuildSampleSystemSettingsRequest() => new(
        new ClinicInfoSettingsDto("Phong kham An Khang", "0101234567", "GP-001", "123 Le Loi", "19001000", "contact@ankhang.vn"),
        [new WorkingHoursDayDto("mon", "Thu 2", "07:30 - 17:00", true)],
        [new HolidayCalendarEntryDto("tet", "Tet Nguyen Dan", "2027-02-01..2027-02-07", "Truc cap cuu", true)],
        [new IntegrationToggleDto("zalo-oa", "Zalo OA", "zalo", "Gui nhac lich", true)],
        [new PaymentProviderToggleDto("vietqr", "VietQR", "vietqr", "Chuyen khoan QR", true)],
        new AnalyticsTrackerSettingsDto("G-TEST123", "", true, true, false),
        [new SecurityPolicyToggleDto("mfa", "Bat buoc 2FA", "Yeu cau OTP khi dang nhap", true)],
        "Cap nhat gio lam viec",
        "admin@ankhang.vn");

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
