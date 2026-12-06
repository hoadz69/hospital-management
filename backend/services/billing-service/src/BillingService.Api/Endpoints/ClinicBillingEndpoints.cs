using BillingService.Application.ClinicBilling;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace BillingService.Api.Endpoints;

/// <summary>
/// HTTP endpoints thu ngân phòng khám: hóa đơn bệnh nhân, thu tiền, hoàn tiền và biểu đồ doanh thu.
/// Tách biệt hoàn toàn với <see cref="TenantBillingEndpoints"/> (Owner SaaS billing).
/// </summary>
public static class ClinicBillingEndpoints
{
    private const string PatientRoleName = "patient";

    /// <summary>
    /// Map các route thu ngân phòng khám theo tenant cho Clinic Admin.
    /// </summary>
    public static IEndpointRouteBuilder MapClinicBillingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/clinic-billing")
            .WithTags("ClinicBilling")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/invoices", async (
            Guid tenantId,
            string? status,
            string? search,
            int? limit,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListInvoicesAsync(tenantId, status, search, limit, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListClinicInvoices");

        group.MapGet("/invoices/{invoiceId:guid}", async (
            Guid tenantId,
            Guid invoiceId,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetInvoiceAsync(tenantId, invoiceId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetClinicInvoice");

        group.MapPost("/invoices", async (
            Guid tenantId,
            CreateClinicInvoiceRequest request,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CreateInvoiceAsync(tenantId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Created($"/api/tenants/{tenantId}/clinic-billing/invoices/{result.Value.Id}", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CreateClinicInvoice");

        group.MapGet("/payments", async (
            Guid tenantId,
            string? status,
            int? limit,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListPaymentsAsync(tenantId, status, limit, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListClinicPayments");

        group.MapPost("/invoices/{invoiceId:guid}/payments", async (
            Guid tenantId,
            Guid invoiceId,
            CollectClinicPaymentRequest request,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CollectPaymentAsync(tenantId, invoiceId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Created(
                    $"/api/tenants/{tenantId}/clinic-billing/payments/{result.Value.Payment.Id}",
                    result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CollectClinicPayment");

        group.MapPost("/payments/{paymentId:guid}/refund-requests", async (
            Guid tenantId,
            Guid paymentId,
            RequestClinicPaymentRefundRequest request,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.RequestPaymentRefundAsync(tenantId, paymentId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("RequestClinicPaymentRefund");

        group.MapPost("/payments/{paymentId:guid}/refund-complete", async (
            Guid tenantId,
            Guid paymentId,
            CompleteClinicPaymentRefundRequest? request,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CompletePaymentRefundAsync(tenantId, paymentId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CompleteClinicPaymentRefund");

        group.MapGet("/revenue", async (
            Guid tenantId,
            string? range,
            ClinicBillingHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetRevenueSummaryAsync(tenantId, range, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetClinicRevenueSummary");

        return endpoints;
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "clinic_billing.validation" => HttpResults.ValidationProblem(
                error.Details?.ToDictionary(pair => pair.Key, pair => pair.Value)
                ?? new Dictionary<string, string[]> { ["request"] = [error.Message] }),
            "clinic_billing.not_found" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status404NotFound,
                title: error.Code),
            "clinic_billing.conflict" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status409Conflict,
                title: error.Code),
            _ => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: error.Code)
        };
    }

    private static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var routeTenantId = context.HttpContext.Request.RouteValues["tenantId"]?.ToString();
        var tenantContextAccessor = context.HttpContext.RequestServices.GetRequiredService<ITenantContextAccessor>();

        if (!string.Equals(routeTenantId, tenantContextAccessor.Current.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Tenant context does not match the tenant route parameter.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authentication with Clinic Admin role is required for tenant Clinic Billing endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(PatientRoleName) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Clinic Billing endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);
        var isPatientRole = userContext.HasRole(PatientRoleName)
            || string.Equals(clinicRoleHeader?.Trim(), PatientRoleName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(ownerRoleHeader?.Trim(), PatientRoleName, StringComparison.OrdinalIgnoreCase);

        if (isPatientRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsClinicAdminRole(ownerRoleHeader))
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Clinic Billing endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
    }
}
