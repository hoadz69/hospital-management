using ApiGateway.Application.Billing;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Clinic Billing (hóa đơn và thu ngân bệnh nhân trong phạm vi tenant).
/// Gateway không truy DB, chỉ relay request/response sang BillingService.
/// </summary>
public static class ClinicBillingGatewayEndpoints
{
    /// <summary>
    /// Map các route Clinic Billing tenant-scoped cho Clinic Admin tại API Gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map Clinic Billing routes.</returns>
    public static IEndpointRouteBuilder MapClinicBillingGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/clinic-billing")
            .WithTags("ClinicBilling")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        // Forward danh sách hóa đơn bệnh nhân theo bộ lọc status, search, limit.
        group.MapGet("/invoices", async (
            Guid tenantId,
            string? status,
            string? search,
            int? limit,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListClinicInvoicesAsync(
                tenantId,
                status,
                search,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListClinicInvoices");

        // Forward chi tiết một hóa đơn bệnh nhân trong tenant.
        group.MapGet("/invoices/{invoiceId:guid}", async (
            Guid tenantId,
            Guid invoiceId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetClinicInvoiceAsync(
                tenantId,
                invoiceId,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetClinicInvoice");

        // Forward tạo mới hóa đơn bệnh nhân tại quầy thu ngân.
        group.MapPost("/invoices", async (
            Guid tenantId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CreateClinicInvoiceAsync(
                tenantId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCreateClinicInvoice");

        // Forward danh sách giao dịch thanh toán của bệnh nhân trong tenant.
        group.MapGet("/payments", async (
            Guid tenantId,
            string? status,
            int? limit,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListClinicPaymentsAsync(
                tenantId,
                status,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListClinicPayments");

        // Forward thu tiền cho một hóa đơn bệnh nhân.
        group.MapPost("/invoices/{invoiceId:guid}/payments", async (
            Guid tenantId,
            Guid invoiceId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CollectClinicPaymentAsync(
                tenantId,
                invoiceId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCollectClinicPayment");

        // Forward tạo yêu cầu hoàn tiền cho giao dịch thanh toán của bệnh nhân.
        group.MapPost("/payments/{paymentId:guid}/refund-requests", async (
            Guid tenantId,
            Guid paymentId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RequestClinicPaymentRefundAsync(
                tenantId,
                paymentId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRequestClinicPaymentRefund");

        // Forward xác nhận hoàn tất hoàn tiền cho giao dịch đang chờ hoàn.
        group.MapPost("/payments/{paymentId:guid}/refund-complete", async (
            Guid tenantId,
            Guid paymentId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CompleteClinicPaymentRefundAsync(
                tenantId,
                paymentId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCompleteClinicPaymentRefund");

        // Forward tổng hợp biểu đồ doanh thu thu ngân phòng khám.
        group.MapGet("/revenue", async (
            Guid tenantId,
            string? range,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetClinicBillingRevenueAsync(
                tenantId,
                range,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetClinicBillingRevenue");

        return endpoints;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (response.Headers.Location is not null)
        {
            httpContext.Response.Headers.Location = response.Headers.Location.ToString();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        return HttpResults.Text(body, "application/json", statusCode: (int)response.StatusCode);
    }
}
