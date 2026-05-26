using ApiGateway.Application.Customer;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Customer Service (ho so benh nhan).
/// Gateway khong truy DB, chi relay request/response sang CustomerService.
/// </summary>
public static class CustomerGatewayEndpoints
{
    /// <summary>
    /// Map customer forward-only routes tai gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map customer routes.</returns>
    public static IEndpointRouteBuilder MapCustomerGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/patients")
            .WithTags("Customer")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (
            Guid tenantId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var query = httpContext.Request.Query["query"].FirstOrDefault();
            var status = httpContext.Request.Query["status"].FirstOrDefault();
            var lastVisit = httpContext.Request.Query["lastVisit"].FirstOrDefault();
            using var response = await client.ListPatientsAsync(tenantId, GetCorrelationId(httpContext), ct, query, status, lastVisit);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatients");

        group.MapGet("/{patientId:guid}", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetPatientAsync(tenantId, patientId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetPatient");

        // Forward read-model audit mở hồ sơ PII; Customer Service sở hữu persistence và tenant scope.
        group.MapGet("/{patientId:guid}/profile-accesses", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientProfileAccessesAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientProfileAccesses");

        // Forward audit đọc hồ sơ PII; Gateway không ghi DB và không gắn side effect vào GET detail.
        group.MapPost("/{patientId:guid}/profile-accesses", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterPatientProfileAccessAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterPatientProfileAccess");

        group.MapPost("/", async (
            Guid tenantId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CreatePatientAsync(tenantId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCreatePatient");

        group.MapPut("/{patientId:guid}", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdatePatientAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdatePatient");

        // Forward thao tác ghi bảo hiểm nhạy cảm; Customer Service chịu trách nhiệm validate audit reason và mã hóa field.
        group.MapPut("/{patientId:guid}/insurance", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdatePatientInsuranceAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdatePatientInsurance");

        // Forward thao tác ghi liên hệ khẩn cấp nhạy cảm, giữ nguyên body để Customer Service audit theo field.
        group.MapPut("/{patientId:guid}/emergency-contact", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdatePatientEmergencyContactAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdatePatientEmergencyContact");

        // Forward thao tác ghi tiền sử bệnh/dị ứng nhạy cảm, không xử lý PII ở Gateway.
        group.MapPut("/{patientId:guid}/medical-background", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdatePatientMedicalBackgroundAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdatePatientMedicalBackground");

        // Forward read-model audit hành động patient portal theo tenant/bệnh nhân.
        group.MapGet("/{patientId:guid}/portal-actions", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientPortalActionsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientPortalActions");

        // Forward ghi audit hành động patient portal; Gateway chỉ relay và giữ correlation id.
        group.MapPost("/{patientId:guid}/portal-actions", async (
            Guid tenantId,
            Guid patientId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterPatientPortalActionAsync(tenantId, patientId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterPatientPortalAction");

        // Forward read-model kết quả xét nghiệm patient portal; Gateway không đọc DB hoặc xử lý PDF/notification.
        group.MapGet("/{patientId:guid}/lab-results", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientLabResultsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientLabResults");

        // Forward chi tiết kết quả xét nghiệm theo đúng tenant/bệnh nhân.
        group.MapGet("/{patientId:guid}/lab-results/{labResultId:guid}", async (
            Guid tenantId,
            Guid patientId,
            Guid labResultId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetPatientLabResultAsync(tenantId, patientId, labResultId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetPatientLabResult");

        // Forward đánh dấu kết quả xét nghiệm đã đọc; Customer Service cập nhật read-model và ghi audit.
        group.MapPut("/{patientId:guid}/lab-results/{labResultId:guid}/read", async (
            Guid tenantId,
            Guid patientId,
            Guid labResultId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.MarkPatientLabResultReadAsync(tenantId, patientId, labResultId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayMarkPatientLabResultRead");

        // Forward read-model thread tin nhắn patient portal; Gateway không xử lý realtime hoặc attachment provider.
        group.MapGet("/{patientId:guid}/messages", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientMessageThreadsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientMessageThreads");

        // Forward chi tiết thread tin nhắn theo đúng tenant/bệnh nhân.
        group.MapGet("/{patientId:guid}/messages/{threadId:guid}", async (
            Guid tenantId,
            Guid patientId,
            Guid threadId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetPatientMessageThreadAsync(tenantId, patientId, threadId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetPatientMessageThread");

        // Forward đánh dấu thread tin nhắn đã đọc; Customer Service chịu trách nhiệm update read-state và audit.
        group.MapPut("/{patientId:guid}/messages/{threadId:guid}/read", async (
            Guid tenantId,
            Guid patientId,
            Guid threadId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.MarkPatientMessageThreadReadAsync(tenantId, patientId, threadId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayMarkPatientMessageThreadRead");

        // Forward gửi tin nhắn patient portal; Customer Service append read-model và ghi audit.
        group.MapPost("/{patientId:guid}/messages/{threadId:guid}/messages", async (
            Guid tenantId,
            Guid patientId,
            Guid threadId,
            ICustomerServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.SendPatientMessageAsync(tenantId, patientId, threadId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewaySendPatientMessage");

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
